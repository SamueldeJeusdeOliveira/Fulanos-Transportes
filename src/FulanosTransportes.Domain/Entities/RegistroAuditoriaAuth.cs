using FulanosTransportes.Domain.Enums;

namespace FulanosTransportes.Domain.Entities;

/// <summary>
/// Registro persistido de uma decisão de autenticação/autorização em /api.
/// Nunca contém chave/segredo: apenas ClientId (ou vazio quando desconhecido),
/// motivo, escopo exigido, método/rota, IP de origem e status final.
/// </summary>
public sealed class RegistroAuditoriaAuth
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateTime OccurredAtUtc { get; private set; }
    public string ClientId { get; private set; } = string.Empty;
    public ResultadoAuditoriaAuth Result { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string? RequiredScope { get; private set; }
    public string Method { get; private set; } = string.Empty;
    public string Path { get; private set; } = string.Empty;
    public string? RemoteIp { get; private set; }
    public int StatusCode { get; private set; }

    private RegistroAuditoriaAuth() { }

    public RegistroAuditoriaAuth(
        DateTime occurredAtUtc,
        string clientId,
        ResultadoAuditoriaAuth result,
        string reason,
        string? requiredScope,
        string method,
        string path,
        string? remoteIp,
        int statusCode)
    {
        OccurredAtUtc = occurredAtUtc;
        ClientId = clientId;
        Result = result;
        Reason = reason;
        RequiredScope = requiredScope;
        Method = method;
        Path = path;
        RemoteIp = remoteIp;
        StatusCode = statusCode;
    }
}
