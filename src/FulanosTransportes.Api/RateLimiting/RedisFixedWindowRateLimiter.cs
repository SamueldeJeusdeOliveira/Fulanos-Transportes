using System.Threading.RateLimiting;
using StackExchange.Redis;

namespace FulanosTransportes.Api.RateLimiting;

/// <summary>
/// Opções do limitador de janela fixa distribuído em Redis.
/// A chave no Redis inclui limite/janela para que configurações distintas
/// (ex.: testes isolados com limite baixo) não disputem o mesmo contador.
/// </summary>
public sealed class RedisFixedWindowRateLimiterOptions
{
    public int PermitLimit { get; set; } = 60;
    public TimeSpan Window { get; set; } = TimeSpan.FromSeconds(30);
}

/// <summary>
/// Rate limiter de janela fixa com estado compartilhado em Redis (Lua atômico INCRBY+PEXPIRE+PTTL).
/// Em falha do Redis, permite a requisição (fail-open) e registra warning: indisponibilidade
/// do store não deve derrubar a API.
/// </summary>
public sealed class RedisFixedWindowRateLimiter : RateLimiter
{
    private const string Script = """
        local current = redis.call('INCRBY', KEYS[1], ARGV[3])
        if current == tonumber(ARGV[3]) then
            redis.call('PEXPIRE', KEYS[1], ARGV[2])
        end
        local ttl = redis.call('PTTL', KEYS[1])
        if ttl < 0 then ttl = tonumber(ARGV[2]) end
        return {current, ttl}
        """;

    private readonly IConnectionMultiplexer _redis;
    private readonly string _redisKey;
    private readonly RedisFixedWindowRateLimiterOptions _options;
    private readonly ILogger<RedisFixedWindowRateLimiter>? _logger;
    private long _successfulLeases;
    private long _failedLeases;

    public RedisFixedWindowRateLimiter(
        IConnectionMultiplexer redis,
        string redisKey,
        RedisFixedWindowRateLimiterOptions options,
        ILogger<RedisFixedWindowRateLimiter>? logger = null)
    {
        _redis = redis;
        _redisKey = redisKey;
        _options = options;
        _logger = logger;
    }

    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var db = _redis.GetDatabase();
            var result = await db.ScriptEvaluateAsync(
                Script,
                [_redisKey],
                [_options.PermitLimit, (long)_options.Window.TotalMilliseconds, permitCount]);
            var values = (RedisValue[])result!;
            var count = (long)values[0];
            var ttlMs = (long)values[1];
            if (ttlMs < 0)
            {
                ttlMs = (long)_options.Window.TotalMilliseconds;
            }

            var acquired = count <= _options.PermitLimit;
            if (acquired)
            {
                Interlocked.Increment(ref _successfulLeases);
            }
            else
            {
                Interlocked.Increment(ref _failedLeases);
            }

            return new RedisRateLimitLease(acquired, acquired ? null : TimeSpan.FromMilliseconds(ttlMs));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Rate limiter Redis indisponível; requisição permitida (fail-open).");
            Interlocked.Increment(ref _successfulLeases);
            return new RedisRateLimitLease(true, null);
        }
    }

    // O middleware usa AcquireAsync; a variante síncrona apenas reutiliza o mesmo núcleo.
    protected override RateLimitLease AttemptAcquireCore(int permitCount)
        => AcquireAsyncCore(permitCount, CancellationToken.None).AsTask().GetAwaiter().GetResult();

    public override TimeSpan? IdleDuration => _options.Window;

    // Sem round-trip extra ao Redis apenas para telemetria.
    public override RateLimiterStatistics GetStatistics() => new()
    {
        CurrentAvailablePermits = _options.PermitLimit,
        CurrentQueuedCount = 0,
        TotalSuccessfulLeases = Interlocked.Read(ref _successfulLeases),
        TotalFailedLeases = Interlocked.Read(ref _failedLeases)
    };
}

internal sealed class RedisRateLimitLease : RateLimitLease
{
    private readonly TimeSpan? _retryAfter;

    public RedisRateLimitLease(bool isAcquired, TimeSpan? retryAfter)
    {
        IsAcquired = isAcquired;
        _retryAfter = retryAfter;
    }

    public override bool IsAcquired { get; }

    public override IEnumerable<string> MetadataNames =>
        _retryAfter is null ? [] : [MetadataName.RetryAfter.Name];

    public override bool TryGetMetadata(string metadataName, out object? metadata)
    {
        if (_retryAfter is { } retryAfter && string.Equals(metadataName, MetadataName.RetryAfter.Name, StringComparison.Ordinal))
        {
            metadata = retryAfter;
            return true;
        }

        metadata = null;
        return false;
    }
}
