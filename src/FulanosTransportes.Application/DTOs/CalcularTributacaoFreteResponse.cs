namespace FulanosTransportes.Application.DTOs;

public sealed record CalcularTributacaoFreteResponse(
    Guid OperacaoId,
    string Status,
    DateOnly DataOperacao,
    string TpDoc,
    string CAtivSn,
    decimal BaseCalculo,
    decimal? TotalCbs,
    decimal? TotalIbs,
    decimal? TotalTributos,
    string? CalculadoraVersaoApp,
    string? CalculadoraVersaoDb,
    object? ResultadoCalculadora,
    IReadOnlyList<ErroAplicacaoDto> Erros
);

public sealed record ErroAplicacaoDto(string Codigo, string Mensagem, string? Campo = null, string? Detalhe = null);
