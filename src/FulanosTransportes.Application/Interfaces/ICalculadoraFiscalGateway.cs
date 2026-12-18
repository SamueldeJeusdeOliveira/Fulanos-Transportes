using System.Text.Json.Serialization;

namespace FulanosTransportes.Application.Interfaces;

public interface ICalculadoraFiscalGateway
{
    Task<CalculadoraFiscalResultado> CalcularNaoAssistidoAsync(CalculadoraNaoAssistidoRequest request, CancellationToken cancellationToken);
    Task<CalculadoraVersaoInfo?> ObterVersaoAsync(CancellationToken cancellationToken);
}

public sealed record CalculadoraNaoAssistidoRequest(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("versao")] string Versao,
    [property: JsonPropertyName("data")] string Data,
    [property: JsonPropertyName("tpDoc")] string TpDoc,
    [property: JsonPropertyName("CRT")] string? CRT,
    [property: JsonPropertyName("tpRegimeIBSCBS")] string? TpRegimeIBSCBS,
    [property: JsonPropertyName("tpEnteGov")] string? TpEnteGov,
    [property: JsonPropertyName("aliquotasEfetivas")] object? AliquotasEfetivas,
    [property: JsonPropertyName("itens")] IReadOnlyList<CalculadoraItemRequest> Itens
);

public sealed record CalculadoraItemRequest(
    [property: JsonPropertyName("numero")] int Numero,
    [property: JsonPropertyName("cAtivSN")] string? CAtivSN,
    [property: JsonPropertyName("cClassTrib")] string CClassTrib,
    [property: JsonPropertyName("nbs")] string? Nbs,
    [property: JsonPropertyName("ncm")] string? Ncm,
    [property: JsonPropertyName("baseCalculo")] string BaseCalculo,
    [property: JsonPropertyName("valorImpostoSeletivo")] string ValorImpostoSeletivo,
    [property: JsonPropertyName("tribISSQN")] string? TribISSQN,
    [property: JsonPropertyName("tpRetISSQN")] string? TpRetISSQN,
    [property: JsonPropertyName("tpBM")] string? TpBM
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
