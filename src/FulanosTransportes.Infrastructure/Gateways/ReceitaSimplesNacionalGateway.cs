using FulanosTransportes.Application.Interfaces;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace FulanosTransportes.Infrastructure.Gateways;

public sealed class ReceitaSimplesNacionalGateway : ICalculadoraFiscalGateway
{
    private readonly HttpClient _http;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public ReceitaSimplesNacionalGateway(HttpClient http) => _http = http;

    public async Task<CalculadoraFiscalResultado> CalcularNaoAssistidoAsync(CalculadoraNaoAssistidoRequest request, CancellationToken cancellationToken)
    {
        using var response = await _http.PostAsJsonAsync("/api/calculadora/observabilidade/simples-nacional/nao-assistido", request, JsonOptions, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        object? json = null;
        List<CalculadoraErro> erros = [];
        try
        {
            json = JsonSerializer.Deserialize<object>(body);
            using var doc = JsonDocument.Parse(body);
            ExtrairErros(doc.RootElement, erros);
        }
        catch
        {
            // corpo não-JSON: manter corpo bruto
        }

        var versao = await ObterVersaoSafeAsync(cancellationToken);
        return new CalculadoraFiscalResultado(response.IsSuccessStatusCode, (int)response.StatusCode, body, json, erros, versao?.VersaoApp, versao?.VersaoDb);
    }

    private static void ExtrairErros(JsonElement root, List<CalculadoraErro> erros)
    {
        if (root.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Array)
        {
            foreach (var e in errs.EnumerateArray()) AdicionarErro(erros, e);
        }

        if (root.TryGetProperty("objetos", out var objetos) && objetos.ValueKind == JsonValueKind.Array)
        {
            foreach (var obj in objetos.EnumerateArray())
            {
                if (obj.TryGetProperty("erros", out var objErros) && objErros.ValueKind == JsonValueKind.Array)
                {
                    foreach (var e in objErros.EnumerateArray()) AdicionarErro(erros, e);
                }
            }
        }
    }

    private static void AdicionarErro(List<CalculadoraErro> erros, JsonElement e)
    {
        var codigo = e.TryGetProperty("code", out var c) ? c.GetString() ?? "VSN-UNKNOWN" : "VSN-UNKNOWN";
        var mensagem = e.TryGetProperty("title", out var t) ? t.GetString() ?? "Erro na calculadora fiscal." : "Erro na calculadora fiscal.";
        var campo = e.TryGetProperty("pointer", out var p) ? p.GetString() : null;
        var detalhe = e.TryGetProperty("detail", out var d) ? d.GetString() : null;
        if (!erros.Any(x => x.Codigo == codigo && x.Campo == campo && x.Detalhe == detalhe))
            erros.Add(new CalculadoraErro(codigo, mensagem, campo, detalhe));
    }

    public async Task<CalculadoraVersaoInfo?> ObterVersaoAsync(CancellationToken cancellationToken)
    {
        using var response = await _http.GetAsync("/api/versao", cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellationToken);
        return new CalculadoraVersaoInfo(
            json.TryGetProperty("versaoApp", out var app) ? app.GetString() : null,
            json.TryGetProperty("versaoDb", out var db) ? db.GetString() : null,
            json.TryGetProperty("ambiente", out var amb) ? amb.GetString() : null);
    }

    private async Task<CalculadoraVersaoInfo?> ObterVersaoSafeAsync(CancellationToken cancellationToken)
    {
        try { return await ObterVersaoAsync(cancellationToken); }
        catch { return null; }
    }
}
