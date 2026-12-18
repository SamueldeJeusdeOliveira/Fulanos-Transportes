using FulanosTransportes.Domain.Enums;

namespace FulanosTransportes.Domain.Entities;

public sealed class OperacaoFrete
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string OperacaoIdExterno { get; private set; } = string.Empty;
    public DateOnly DataOperacao { get; private set; }
    public string TpDoc { get; private set; } = "57";
    public string Crt { get; private set; } = "1";
    public string CAtivSn { get; private set; } = "05";
    public string CClassTrib { get; private set; } = string.Empty;
    public string? Ncm { get; private set; }
    public decimal BaseCalculo { get; private set; }
    public decimal ValorImpostoSeletivo { get; private set; }

    public string ClienteNome { get; private set; } = string.Empty;
    public string ClienteDocumento { get; private set; } = string.Empty;
    public string OrigemUf { get; private set; } = string.Empty;
    public string OrigemMunicipio { get; private set; } = string.Empty;
    public string DestinoUf { get; private set; } = string.Empty;
    public string DestinoMunicipio { get; private set; } = string.Empty;

    public StatusOperacao Status { get; private set; } = StatusOperacao.Pendente;
    public string? CalculadoraVersaoApp { get; private set; }
    public string? CalculadoraVersaoDb { get; private set; }
    public string? ResultadoJson { get; private set; }
    public string? ErrosJson { get; private set; }
    public decimal? TotalCbs { get; private set; }
    public decimal? TotalIbs { get; private set; }
    public decimal? TotalTributos { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? CalculatedAtUtc { get; private set; }

    private OperacaoFrete() { }

    public OperacaoFrete(
        string operacaoIdExterno,
        DateOnly dataOperacao,
        string cClassTrib,
        string? ncm,
        decimal baseCalculo,
        decimal valorImpostoSeletivo,
        string clienteNome,
        string clienteDocumento,
        string origemUf,
        string origemMunicipio,
        string destinoUf,
        string destinoMunicipio)
    {
        OperacaoIdExterno = operacaoIdExterno;
        DataOperacao = dataOperacao;
        CClassTrib = cClassTrib;
        Ncm = ncm;
        BaseCalculo = baseCalculo;
        ValorImpostoSeletivo = valorImpostoSeletivo;
        ClienteNome = clienteNome;
        ClienteDocumento = clienteDocumento;
        OrigemUf = origemUf;
        OrigemMunicipio = origemMunicipio;
        DestinoUf = destinoUf;
        DestinoMunicipio = destinoMunicipio;
    }

    public void MarcarCalculado(string? versaoApp, string? versaoDb, string resultadoJson, decimal? totalCbs, decimal? totalIbs, decimal? totalTributos)
    {
        Status = StatusOperacao.Calculado;
        CalculadoraVersaoApp = versaoApp;
        CalculadoraVersaoDb = versaoDb;
        ResultadoJson = resultadoJson;
        TotalCbs = totalCbs;
        TotalIbs = totalIbs;
        TotalTributos = totalTributos;
        CalculatedAtUtc = DateTime.UtcNow;
        ErrosJson = null;
    }

    public void MarcarInconsistente(string? versaoApp, string? versaoDb, string resultadoJson, string errosJson)
    {
        Status = StatusOperacao.Inconsistente;
        CalculadoraVersaoApp = versaoApp;
        CalculadoraVersaoDb = versaoDb;
        ResultadoJson = resultadoJson;
        ErrosJson = errosJson;
        CalculatedAtUtc = DateTime.UtcNow;
    }

    public void MarcarErroIntegracao(string errosJson)
    {
        Status = StatusOperacao.ErroIntegracao;
        ErrosJson = errosJson;
        CalculatedAtUtc = DateTime.UtcNow;
    }
}
