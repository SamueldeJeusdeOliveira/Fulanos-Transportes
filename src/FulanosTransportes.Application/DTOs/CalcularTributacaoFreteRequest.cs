namespace FulanosTransportes.Application.DTOs;

public sealed record CalcularTributacaoFreteRequest(
    string? OperacaoIdExterno,
    DateOnly DataOperacao,
    string? CClassTrib,
    string? Ncm,
    decimal BaseCalculo,
    decimal ValorImpostoSeletivo,
    ClienteRequest? Cliente,
    LocalRequest? Origem,
    LocalRequest? Destino,
    AliquotasEfetivasRequest? AliquotasEfetivas
);

public sealed record ClienteRequest(string? Nome, string? Documento);
public sealed record LocalRequest(string? Uf, string? Municipio);

public sealed record AliquotasEfetivasRequest(
    bool? FatorR,
    bool? ImpedimentoSublimite,
    ParAliquotaRequest? AnexoI,
    ParAliquotaRequest? AnexoII,
    AnexoComIssRequest? AnexoIII,
    AnexoComIssRequest? AnexoIV,
    AnexoComIssRequest? AnexoV
);

public sealed record ParAliquotaRequest(string? PCbsSn, string? PIbsSn);
public sealed record AnexoComIssRequest(string? PCbsSn, string? PIbsSn, ParAliquotaRequest? SemRedistribuicaoIss);
