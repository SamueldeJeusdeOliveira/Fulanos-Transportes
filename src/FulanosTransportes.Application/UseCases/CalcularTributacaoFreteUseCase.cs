using FulanosTransportes.Application.DTOs;
using FulanosTransportes.Application.Interfaces;
using FulanosTransportes.Domain.Entities;
using FulanosTransportes.Domain.Enums;
using System.Globalization;
using System.Text.Json;

namespace FulanosTransportes.Application.UseCases;

public sealed class CalcularTributacaoFreteUseCase
{
    private readonly ICalculadoraFiscalGateway _gateway;
    private readonly IOperacaoFreteRepository _repo;

    public CalcularTributacaoFreteUseCase(ICalculadoraFiscalGateway gateway, IOperacaoFreteRepository repo)
    {
        _gateway = gateway;
        _repo = repo;
    }

    public async Task<(CalcularTributacaoFreteResponse response, int statusCode)> ExecuteAsync(CalcularTributacaoFreteRequest request, CancellationToken ct)
    {
        var errosValidacao = Validar(request);
        if (errosValidacao.Count > 0)
        {
            return (new CalcularTributacaoFreteResponse(Guid.Empty, "Invalido", request.DataOperacao, "57", "05", request.BaseCalculo, null, null, null, null, null, null, errosValidacao), 400);
        }

        var cClassTrib = request.CClassTrib!.Trim();
        var cliente = request.Cliente!;
        var origem = request.Origem!;
        var destino = request.Destino!;
        var aliquotasEfetivas = request.AliquotasEfetivas!;

        var operacaoIdExterno = string.IsNullOrWhiteSpace(request.OperacaoIdExterno) ? $"op-{Guid.NewGuid():N}" : request.OperacaoIdExterno!;
        var entidade = new OperacaoFrete(
            operacaoIdExterno,
            request.DataOperacao,
            cClassTrib,
            string.IsNullOrWhiteSpace(request.Ncm) ? null : request.Ncm.Trim(),
            request.BaseCalculo,
            request.ValorImpostoSeletivo,
            cliente.Nome!.Trim(),
            cliente.Documento!.Trim(),
            origem.Uf!.Trim().ToUpperInvariant(),
            origem.Municipio?.Trim() ?? string.Empty,
            destino.Uf!.Trim().ToUpperInvariant(),
            destino.Municipio?.Trim() ?? string.Empty);

        var calcRequest = new CalculadoraNaoAssistidoRequest(
            Id: operacaoIdExterno,
            Versao: "1.0.0",
            Data: request.DataOperacao.ToString("yyyy-MM-dd"),
            TpDoc: "57",
            CRT: "1",
            TpRegimeIBSCBS: null,
            TpEnteGov: null,
            AliquotasEfetivas: MapAliquotas(aliquotasEfetivas),
            Itens:
            [
                new CalculadoraItemRequest(
                    Numero: 1,
                    CAtivSN: "05",
                    CClassTrib: cClassTrib,
                    Nbs: null,
                    Ncm: string.IsNullOrWhiteSpace(request.Ncm) ? null : request.Ncm.Trim(),
                    BaseCalculo: request.BaseCalculo.ToString("0.00", CultureInfo.InvariantCulture),
                    ValorImpostoSeletivo: request.ValorImpostoSeletivo.ToString("0.00", CultureInfo.InvariantCulture),
                    TribISSQN: null,
                    TpRetISSQN: null,
                    TpBM: null)
            ]);

        CalculadoraFiscalResultado resultado;
        try
        {
            resultado = await _gateway.CalcularNaoAssistidoAsync(calcRequest, ct);
        }
        catch (TaskCanceledException)
        {
            entidade.MarcarErroIntegracao(JsonSerializer.Serialize(new[] { new { codigo = "FT-INT-TIMEOUT", mensagem = "Timeout ao chamar calculadora fiscal." } }));
            await _repo.AddAsync(entidade, ct);
            await _repo.SaveChangesAsync(ct);
            return (MontarResposta(entidade, null, [new ErroAplicacaoDto("FT-INT-TIMEOUT", "Timeout ao chamar calculadora fiscal.")]), 504);
        }
        catch (HttpRequestException ex)
        {
            entidade.MarcarErroIntegracao(JsonSerializer.Serialize(new[] { new { codigo = "FT-INT-INSTABILIDADE", mensagem = "Falha de comunicação com a calculadora fiscal.", detalhe = ex.Message } }));
            await _repo.AddAsync(entidade, ct);
            await _repo.SaveChangesAsync(ct);
            return (MontarResposta(entidade, null, [new ErroAplicacaoDto("FT-INT-INSTABILIDADE", "Falha de comunicação com a calculadora fiscal.", Detalhe: "Serviço fiscal indisponível ou inacessível.")]), 503);
        }

        var erros = resultado.Erros.Select(e => new ErroAplicacaoDto(e.Codigo, e.Mensagem, e.Campo, e.Detalhe)).ToList();
        var corpoJson = resultado.CorpoBruto ?? "{}";

        if (!resultado.SucessoHttp)
        {
            entidade.MarcarErroIntegracao(JsonSerializer.Serialize(erros));
            await _repo.AddAsync(entidade, ct);
            await _repo.SaveChangesAsync(ct);
            var status = resultado.StatusCode is >= 400 and < 500 ? 422 : 502;
            if (resultado.StatusCode == 400) status = 400;
            return (MontarResposta(entidade, resultado.CorpoJson, erros), status);
        }

        var (totalCbs, totalIbs, totalTributos, inconsistente) = ExtrairTotais(resultado.CorpoBruto);
        if (inconsistente || erros.Count > 0)
        {
            entidade.MarcarInconsistente(resultado.VersaoApp, resultado.VersaoDb, corpoJson, JsonSerializer.Serialize(erros));
            await _repo.AddAsync(entidade, ct);
            await _repo.SaveChangesAsync(ct);
            if (erros.Count == 0) erros.Add(new ErroAplicacaoDto("FT-CALC-INCONSISTENTE", "A calculadora retornou item com inconsistência de entrada."));
            return (MontarResposta(entidade, resultado.CorpoJson, erros), 422);
        }

        entidade.MarcarCalculado(resultado.VersaoApp, resultado.VersaoDb, corpoJson, totalCbs, totalIbs, totalTributos);
        await _repo.AddAsync(entidade, ct);
        await _repo.SaveChangesAsync(ct);
        return (MontarResposta(entidade, resultado.CorpoJson, erros), 201);
    }

    private static object MapAliquotas(AliquotasEfetivasRequest a) => new
    {
        fatorR = a.FatorR,
        impedimentoSublimite = a.ImpedimentoSublimite,
        anexoI = a.AnexoI is null ? null : new { pCBSSN = a.AnexoI.PCbsSn, pIBSSN = a.AnexoI.PIbsSn },
        anexoII = a.AnexoII is null ? null : new { pCBSSN = a.AnexoII.PCbsSn, pIBSSN = a.AnexoII.PIbsSn },
        anexoIII = a.AnexoIII is null ? null : new { pCBSSN = a.AnexoIII.PCbsSn, pIBSSN = a.AnexoIII.PIbsSn, semRedistribuicaoISS = a.AnexoIII.SemRedistribuicaoIss is null ? null : new { pCBSSN = a.AnexoIII.SemRedistribuicaoIss.PCbsSn, pIBSSN = a.AnexoIII.SemRedistribuicaoIss.PIbsSn } },
        anexoIV = a.AnexoIV is null ? null : new { pCBSSN = a.AnexoIV.PCbsSn, pIBSSN = a.AnexoIV.PIbsSn, semRedistribuicaoISS = a.AnexoIV.SemRedistribuicaoIss is null ? null : new { pCBSSN = a.AnexoIV.SemRedistribuicaoIss.PCbsSn, pIBSSN = a.AnexoIV.SemRedistribuicaoIss.PIbsSn } },
        anexoV = a.AnexoV is null ? null : new { pCBSSN = a.AnexoV.PCbsSn, pIBSSN = a.AnexoV.PIbsSn, semRedistribuicaoISS = a.AnexoV.SemRedistribuicaoIss is null ? null : new { pCBSSN = a.AnexoV.SemRedistribuicaoIss.PCbsSn, pIBSSN = a.AnexoV.SemRedistribuicaoIss.PIbsSn } }
    };

    private static (decimal? cbs, decimal? ibs, decimal? total, bool inconsistente) ExtrairTotais(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return (null, null, null, true);
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var inconsistente = false;
            if (root.TryGetProperty("objetos", out var objetos) && objetos.ValueKind == JsonValueKind.Array)
            {
                foreach (var obj in objetos.EnumerateArray())
                {
                    if (obj.TryGetProperty("estadoItem", out var estado) && estado.GetString() != "CALCULADO")
                        inconsistente = true;
                }
            }
            decimal? cbs = null, ibs = null, total = null;
            if (root.TryGetProperty("total", out var t))
            {
                cbs = LerDecimal(t, "vCBSSNtot");
                ibs = LerDecimal(t, "vIBSSNtot");
                total = LerDecimal(t, "totalTributos");
            }
            return (cbs, ibs, total, inconsistente);
        }
        catch { return (null, null, null, true); }
    }

    private static decimal? LerDecimal(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var v)) return null;
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d)) return d;
        if (v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var ds)) return ds;
        return null;
    }

    private static List<ErroAplicacaoDto> Validar(CalcularTributacaoFreteRequest r)
    {
        var erros = new List<ErroAplicacaoDto>();
        if (r.DataOperacao == default) erros.Add(new("FT-VAL-001", "Data da operação é obrigatória.", "dataOperacao"));
        if (string.IsNullOrWhiteSpace(r.CClassTrib)) erros.Add(new("FT-VAL-002", "cClassTrib é obrigatório.", "cClassTrib"));
        if (r.BaseCalculo <= 0) erros.Add(new("FT-VAL-003", "Base de cálculo deve ser maior que zero.", "baseCalculo"));
        if (r.ValorImpostoSeletivo < 0) erros.Add(new("FT-VAL-004", "Valor do imposto seletivo não pode ser negativo.", "valorImpostoSeletivo"));
        if (r.Cliente is null || string.IsNullOrWhiteSpace(r.Cliente.Nome)) erros.Add(new("FT-VAL-005", "Nome do cliente é obrigatório.", "cliente.nome"));
        if (r.Cliente is null || string.IsNullOrWhiteSpace(r.Cliente.Documento)) erros.Add(new("FT-VAL-006", "Documento do cliente é obrigatório.", "cliente.documento"));
        if (r.Origem is null || string.IsNullOrWhiteSpace(r.Origem.Uf)) erros.Add(new("FT-VAL-007", "UF de origem é obrigatória.", "origem.uf"));
        if (r.Destino is null || string.IsNullOrWhiteSpace(r.Destino.Uf)) erros.Add(new("FT-VAL-008", "UF de destino é obrigatória.", "destino.uf"));
        if (r.AliquotasEfetivas is null) erros.Add(new("FT-VAL-009", "AliquotasEfetivas é obrigatório.", "aliquotasEfetivas"));
        return erros;
    }

    private static CalcularTributacaoFreteResponse MontarResposta(OperacaoFrete e, object? resultado, IReadOnlyList<ErroAplicacaoDto> erros)
        => new(e.Id, e.Status.ToString(), e.DataOperacao, e.TpDoc, e.CAtivSn, e.BaseCalculo, e.TotalCbs, e.TotalIbs, e.TotalTributos, e.CalculadoraVersaoApp, e.CalculadoraVersaoDb, resultado, erros);
}
