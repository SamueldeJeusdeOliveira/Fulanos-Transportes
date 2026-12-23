using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using FulanosTransportes.Api.RateLimiting;
using FulanosTransportes.Application.Interfaces;
using FulanosTransportes.Application.UseCases;
using FulanosTransportes.Domain.Entities;
using FulanosTransportes.Domain.Enums;
using FulanosTransportes.Infrastructure;
using FulanosTransportes.Infrastructure.Data;
using FulanosTransportes.Infrastructure.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<CalcularTributacaoFreteUseCase>();
builder.Services.AddHealthChecks()
    .AddCheck<SqlServerHealthCheck>("sqlserver", tags: ["dependencia"])
    .AddCheck<CalculadoraFiscalHealthCheck>("calculadora-fiscal", tags: ["dependencia"]);

var demoEnabled = builder.Configuration.GetValue<bool>("Demo:Enabled");
var openApiEnabled = builder.Configuration.GetValue<bool>("OpenApi:Enabled");

var securityOptions = builder.Configuration.GetSection("Security").Get<SecurityOptions>() ?? new SecurityOptions();
var apiKeyCredentials = BuildApiKeyCredentials(securityOptions);

builder.Services.AddSingleton(securityOptions);

// Rate limit distribuído em Redis quando configurado; sem Redis, usa o limiter em memória do framework.
var redisConnectionString = builder.Configuration["Redis:ConnectionString"];
IConnectionMultiplexer? redisMultiplexer = null;
if (!string.IsNullOrWhiteSpace(redisConnectionString))
{
    var redisOptions = ConfigurationOptions.Parse(redisConnectionString);
    redisOptions.AbortOnConnectFail = false;
    redisMultiplexer = await ConnectionMultiplexer.ConnectAsync(redisOptions);
    builder.Services.AddSingleton(redisMultiplexer);
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/problem+json";
        double? retryAfterSeconds = null;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retryAfterSeconds = Math.Ceiling(retryAfter.TotalSeconds);
            context.HttpContext.Response.Headers.RetryAfter = retryAfterSeconds.Value.ToString("0");
        }

        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            type = "about:blank",
            title = "Limite de requisições excedido",
            status = StatusCodes.Status429TooManyRequests,
            detail = "Muitas requisições. Aguarde antes de tentar novamente.",
            retryAfterSeconds
        }, cancellationToken);
    };

    options.AddPolicy("api", httpContext =>
    {
        var apiKey = httpContext.Request.Headers[securityOptions.ApiKeyHeader].FirstOrDefault();
        var rawPartition = !string.IsNullOrWhiteSpace(apiKey)
            ? $"key:{apiKey}"
            : $"ip:{httpContext.Connection.RemoteIpAddress}";
        // Hash da partição: a chave de API em claro nunca é usada como chave de partição/Redis.
        var partitionHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawPartition)));

        if (redisMultiplexer is not null)
        {
            var redisKey = $"ratelimit:api:{partitionHash}:p{securityOptions.RateLimitPermitLimit}w{securityOptions.RateLimitWindowSeconds}";
            var logger = httpContext.RequestServices.GetService<ILogger<RedisFixedWindowRateLimiter>>();
            return RateLimitPartition.Get(partitionHash, _ => new RedisFixedWindowRateLimiter(
                redisMultiplexer,
                redisKey,
                new RedisFixedWindowRateLimiterOptions
                {
                    PermitLimit = securityOptions.RateLimitPermitLimit,
                    Window = TimeSpan.FromSeconds(securityOptions.RateLimitWindowSeconds)
                },
                logger));
        }

        return RateLimitPartition.GetFixedWindowLimiter(partitionHash, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = securityOptions.RateLimitPermitLimit,
            Window = TimeSpan.FromSeconds(securityOptions.RateLimitWindowSeconds),
            QueueLimit = 0,
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            AutoReplenishment = true
        });
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FulanosDbContext>();
    await AplicarMigracoesComBaselineAsync(db);
}

// OpenAPI habilitado por configuração (ex.: CI/staging) para evitar exposição acidental em produção.
if (app.Environment.IsDevelopment() || openApiEnabled)
{
    app.MapOpenApi();
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new
        {
            type = "about:blank",
            title = "Erro interno",
            status = 500,
            detail = "Ocorreu um erro inesperado."
        });
    });
});

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api"))
    {
        var logger = context.RequestServices.GetService<ILogger<Program>>();
        var method = context.Request.Method;
        var path = context.Request.Path.Value ?? string.Empty;
        var requiredScope = ResolveRequiredScope(method, path);

        if (!context.Request.Headers.TryGetValue(securityOptions.ApiKeyHeader, out var providedApiKey))
        {
            logger?.LogWarning("AuthDenied Reason=missing_header Method={Method} Path={Path}", method, path);
            await RegistrarAuditoriaAsync(context, logger, string.Empty, ResultadoAuditoriaAuth.Denied, "missing_header", requiredScope, StatusCodes.Status401Unauthorized);
            await WriteUnauthorizedAsync(context, "Cabeçalho de autenticação ausente.", securityOptions.ApiKeyHeader);
            return;
        }

        var providedHash = SHA256.HashData(Encoding.UTF8.GetBytes(providedApiKey.ToString()));
        ApiKeyCredential? matched = null;
        var now = DateTimeOffset.UtcNow;
        foreach (var credential in apiKeyCredentials)
        {
            var isMatch = CryptographicOperations.FixedTimeEquals(providedHash, credential.KeyHash);
            if (isMatch && credential.Active && !IsExpired(credential, now))
            {
                matched = credential;
            }
        }

        if (matched is null)
        {
            logger?.LogWarning("AuthDenied Reason=invalid_key Method={Method} Path={Path}", method, path);
            await RegistrarAuditoriaAsync(context, logger, string.Empty, ResultadoAuditoriaAuth.Denied, "invalid_key", requiredScope, StatusCodes.Status401Unauthorized);
            await WriteUnauthorizedAsync(context, "Chave de API inválida.", securityOptions.ApiKeyHeader);
            return;
        }

        if (requiredScope is not null && !matched.Scopes.Contains(requiredScope))
        {
            logger?.LogWarning("AuthDenied Reason=scope_denied ClientId={ClientId} RequiredScope={RequiredScope} Method={Method} Path={Path}", matched.ClientId, requiredScope, method, path);
            await RegistrarAuditoriaAsync(context, logger, matched.ClientId, ResultadoAuditoriaAuth.Denied, "scope_denied", requiredScope, StatusCodes.Status403Forbidden);
            await WriteForbiddenAsync(context, requiredScope);
            return;
        }

        logger?.LogInformation("AuthSuccess ClientId={ClientId} RequiredScope={RequiredScope} Method={Method} Path={Path}", matched.ClientId, requiredScope ?? "-", method, path);

        try
        {
            await next();
        }
        catch
        {
            await RegistrarAuditoriaAsync(context, logger, matched.ClientId, ResultadoAuditoriaAuth.Success, "authenticated", requiredScope, StatusCodes.Status500InternalServerError);
            throw;
        }

        await RegistrarAuditoriaAsync(context, logger, matched.ClientId, ResultadoAuditoriaAuth.Success, "authenticated", requiredScope, context.Response.StatusCode);
        return;
    }

    await next();
});

app.UseRateLimiter();

// Demo HTML opcional (mesma origem da API, sem CORS). Habilitado por config/Development.
if (app.Environment.IsDevelopment() || demoEnabled)
{
    var demoIndex = Path.Combine(AppContext.BaseDirectory, "demo", "api-tester.html");
    app.MapGet("/demo", () => Results.Redirect("/demo/api-tester.html")).ExcludeFromDescription();
    app.MapGet("/demo/", () => Results.Redirect("/demo/api-tester.html")).ExcludeFromDescription();
    app.MapGet("/demo/api-tester.html", async context =>
    {
        if (!File.Exists(demoIndex))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new { title = "Demo indisponível", status = 404, detail = "Arquivo demo/api-tester.html não encontrado no ambiente." });
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";
        await context.Response.SendFileAsync(demoIndex);
    }).ExcludeFromDescription();

    app.MapGet("/demo/calc/versao", async (ICalculadoraFiscalGateway gateway, CancellationToken cancellationToken) =>
    {
        try
        {
            var versao = await gateway.ObterVersaoAsync(cancellationToken);
            return versao is null
                ? Results.Problem("Calculadora fiscal indisponível.", statusCode: StatusCodes.Status503ServiceUnavailable)
                : Results.Ok(versao);
        }
        catch
        {
            return Results.Problem("Calculadora fiscal indisponível.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }).ExcludeFromDescription();
}

app.MapControllers().RequireRateLimiting("api");
// Liveness: não consulta dependências para não transformar falha externa em reinício da API.
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("dependencia"),
    ResultStatusCodes = new Dictionary<HealthStatus, int>
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    },
    ResponseWriter = WriteReadinessResponseAsync
});

app.Run();

static IReadOnlyList<ApiKeyCredential> BuildApiKeyCredentials(SecurityOptions options)
{
    var allScopes = new[] { "frete:calcular", "frete:consultar", "auditoria:consultar" };
    var knownScopes = new HashSet<string>(allScopes, StringComparer.Ordinal);
    var credentials = new List<ApiKeyCredential>();

    // Compatibilidade: chave única legada (Security:ApiKey) segue válida com todos os escopos.
    if (!string.IsNullOrWhiteSpace(options.ApiKey))
    {
        credentials.Add(new ApiKeyCredential(
            "legacy",
            SHA256.HashData(Encoding.UTF8.GetBytes(options.ApiKey)),
            allScopes,
            Active: true,
            ExpiresAt: null));
    }

    foreach (var client in options.ApiKeys ?? [])
    {
        if (string.IsNullOrWhiteSpace(client.Id))
        {
            throw new InvalidOperationException("Security:ApiKeys[].Id é obrigatório para cada chave de cliente.");
        }

        if (string.IsNullOrWhiteSpace(client.Key))
        {
            throw new InvalidOperationException($"Security:ApiKeys[{client.Id.Trim()}].Key é obrigatória.");
        }

        var scopes = client.Scopes ?? [];
        foreach (var scope in scopes)
        {
            if (!knownScopes.Contains(scope))
            {
                throw new InvalidOperationException($"Escopo desconhecido '{scope}' para o cliente '{client.Id.Trim()}'. Escopos válidos: {string.Join(", ", allScopes)}.");
            }
        }

        credentials.Add(new ApiKeyCredential(
            client.Id.Trim(),
            SHA256.HashData(Encoding.UTF8.GetBytes(client.Key)),
            [.. scopes],
            client.Active,
            client.ExpiresAt));
    }

    var now = DateTimeOffset.UtcNow;
    if (credentials.All(c => !c.Active || IsExpired(c, now)))
    {
        throw new InvalidOperationException("Nenhuma chave de API ativa: defina Security__ApiKey ou ao menos uma Security__ApiKeys__*__Key ativa e não expirada.");
    }

    return credentials;
}

static bool IsExpired(ApiKeyCredential credential, DateTimeOffset now)
    => credential.ExpiresAt is { } expiresAt && expiresAt <= now;

static string? ResolveRequiredScope(string method, string path)
{
    if (HttpMethods.IsPost(method) && path.Equals("/api/v1/operacoes-frete/calcular-tributacao", StringComparison.OrdinalIgnoreCase))
    {
        return "frete:calcular";
    }

    if (HttpMethods.IsGet(method) && path.StartsWith("/api/v1/operacoes-frete/", StringComparison.OrdinalIgnoreCase))
    {
        return "frete:consultar";
    }

    if (HttpMethods.IsGet(method) && path.StartsWith("/api/v1/auditoria", StringComparison.OrdinalIgnoreCase))
    {
        return "auditoria:consultar";
    }

    return null;
}

static async Task RegistrarAuditoriaAsync(HttpContext context, ILogger? logger, string clientId, ResultadoAuditoriaAuth result, string reason, string? requiredScope, int statusCode)
{
    try
    {
        var repo = context.RequestServices.GetService<IAuditoriaAuthRepository>();
        if (repo is null)
        {
            return;
        }

        var registro = new RegistroAuditoriaAuth(
            DateTime.UtcNow,
            Truncar(clientId, 120),
            result,
            Truncar(reason, 30),
            requiredScope is null ? null : Truncar(requiredScope, 50),
            Truncar(context.Request.Method, 10),
            Truncar(context.Request.Path.Value ?? string.Empty, 500),
            context.Connection.RemoteIpAddress?.ToString(),
            statusCode);
        await repo.RegistrarAsync(registro, context.RequestAborted);
    }
    catch (Exception ex)
    {
        // Auditoria persistida é best-effort: falha de escrita não muda o desfecho da requisição.
        logger?.LogError(ex, "Falha ao persistir auditoria de auth (fail-open).");
    }
}

static string Truncar(string value, int maxLength)
    => value.Length <= maxLength ? value : value[..maxLength];

static async Task WriteForbiddenAsync(HttpContext context, string requiredScope)
{
    context.Response.StatusCode = StatusCodes.Status403Forbidden;
    context.Response.ContentType = "application/problem+json";
    await context.Response.WriteAsJsonAsync(new
    {
        type = "about:blank",
        title = "Não autorizado",
        status = StatusCodes.Status403Forbidden,
        detail = $"Chave válida, mas sem acesso ao escopo necessário: {requiredScope}."
    });
}

static async Task WriteUnauthorizedAsync(HttpContext context, string detail, string apiKeyHeader)
{
    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
    context.Response.ContentType = "application/problem+json";
    context.Response.Headers.WWWAuthenticate = $"ApiKey realm=\"fulanos-api\", header=\"{apiKeyHeader}\"";
    await context.Response.WriteAsJsonAsync(new
    {
        type = "about:blank",
        title = "Não autenticado",
        status = StatusCodes.Status401Unauthorized,
        detail
    });
}

static async Task WriteReadinessResponseAsync(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";

    var checks = report.Entries.ToDictionary(
        entry => entry.Key,
        entry => new
        {
            status = entry.Value.Status.ToString(),
            description = entry.Value.Description,
            data = entry.Value.Data
        });

    await context.Response.WriteAsJsonAsync(new
    {
        status = report.Status.ToString(),
        totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
        checks
    });
}

static async Task AplicarMigracoesComBaselineAsync(FulanosDbContext db)
{
    // Banco ainda não existe (volume limpo): MigrateAsync cria o database e aplica a migration inicial.
    if (!await db.Database.CanConnectAsync())
    {
        await db.Database.MigrateAsync();
        return;
    }

    var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
    if (pending.Count == 0) return;

    // Compatibilidade: bancos criados no MVP anterior via EnsureCreated não possuem histórico de migrations.
    const string initialMigration = "20261218105330_InitialOperacoesFrete";
    const string productVersion = "11.0.1";
    if (pending.Contains(initialMigration))
    {
        var conn = db.Database.GetDbConnection();
        await conn.OpenAsync();
        try
        {
            static async Task<bool> ExisteTabelaAsync(System.Data.Common.DbConnection c, string nome)
            {
                using var cmd = c.CreateCommand();
                cmd.CommandText = "SELECT CASE WHEN OBJECT_ID(@n, 'U') IS NULL THEN 0 ELSE 1 END";
                var p = cmd.CreateParameter();
                p.ParameterName = "@n";
                p.Value = nome;
                cmd.Parameters.Add(p);
                var value = await cmd.ExecuteScalarAsync();
                return Convert.ToInt32(value) == 1;
            }

            var temTabelaOperacao = await ExisteTabelaAsync(conn, "OperacoesFrete");
            var temHistorico = await ExisteTabelaAsync(conn, "__EFMigrationsHistory");

            if (temTabelaOperacao && !temHistorico)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "CREATE TABLE [__EFMigrationsHistory] ([MigrationId] nvarchar(150) NOT NULL CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY, [ProductVersion] nvarchar(32) NOT NULL);");
            }

            if (temTabelaOperacao)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = {0}) INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES ({0}, {1})",
                    initialMigration,
                    productVersion);
            }
        }
        finally
        {
            await conn.CloseAsync();
        }
    }

    await db.Database.MigrateAsync();
}

public partial class Program { }

internal sealed class SecurityOptions
{
    public string ApiKeyHeader { get; set; } = "X-Api-Key";
    public string ApiKey { get; set; } = string.Empty;
    public List<ApiKeyClientOptions> ApiKeys { get; set; } = [];
    public int RateLimitPermitLimit { get; set; } = 60;
    public int RateLimitWindowSeconds { get; set; } = 30;
}

/// <summary>
/// Credencial de um cliente (rotação = nova entrada ativa + antiga inativa/expirada).
/// Id pode se repetir entre entradas do mesmo cliente; cada entrada é uma chave.
/// </summary>
internal sealed class ApiKeyClientOptions
{
    public string Id { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public List<string> Scopes { get; set; } = [];
    public bool Active { get; set; } = true;
    public DateTimeOffset? ExpiresAt { get; set; }
}

internal sealed record ApiKeyCredential(string ClientId, byte[] KeyHash, IReadOnlyList<string> Scopes, bool Active, DateTimeOffset? ExpiresAt);
