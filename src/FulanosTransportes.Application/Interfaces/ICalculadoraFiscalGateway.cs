namespace FulanosTransportes.Application.Interfaces;

public interface ICalculadoraFiscalGateway
{
    Task<CalculadoraFiscalResultado> CalcularNaoAssistidoAsync(CalculadoraNaoAssistidoRequest request, CancellationToken cancellationToken);
    Task<CalculadoraVersaoInfo?> ObterVersaoAsync(CancellationToken cancellationToken);
}

public sealed record CalculadoraNaoAssistidoRequest(
    string Id,
    string Versao,
    string Data,
    string TpDoc,
    string? CRT,
    string? TpRegimeIBSCBS,
    object? AliquotasEfetivas,
    IReadOnlyList<CalculadoraItemRequest> Itens
);

public sealed record CalculadoraItemRequest(
    int Numero,
    string? CAtivSN,
    string CClassTrib,
    string? Nbs,
    string? Ncm,
    string BaseCalculo,
    string ValorImpostoSeletivo,
    string? TribISSQN,
    string? TpRetISSQN,
    string? TpBM
);

public sealed record CalculadoraFiscalResultado(
    bool SucessoHttp,
    int StatusCode,
    string? CorpoBruto,
    object? CorpoJson,
    IReadOnlyList<CalculadoraErro> Erros,
    string? VersaoApp,
    string? VersaoDb
);

public sealed record CalculadoraErro(string Codigo, string Mensagem, string? Campo = null, string? Detalhe = null);
public sealed record CalculadoraVersaoInfo(string? VersaoApp, string? VersaoDb, string? Ambiente);
