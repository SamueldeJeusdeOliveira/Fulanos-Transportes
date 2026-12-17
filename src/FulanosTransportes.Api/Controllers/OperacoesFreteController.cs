using FulanosTransportes.Application.DTOs;
using FulanosTransportes.Application.Interfaces;
using FulanosTransportes.Application.UseCases;
using Microsoft.AspNetCore.Mvc;

namespace FulanosTransportes.Api.Controllers;

[ApiController]
[Route("api/v1/operacoes-frete")]
public sealed class OperacoesFreteController : ControllerBase
{
    [HttpPost("calcular-tributacao")]
    public async Task<IActionResult> Calcular(
        [FromBody] CalcularTributacaoFreteRequest? request,
        [FromServices] CalcularTributacaoFreteUseCase useCase,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(new CalcularTributacaoFreteResponse(
                Guid.Empty, "Invalido", default, "57", "05", 0, null, null, null, null, null, null,
                [new ErroAplicacaoDto("FT-VAL-000", "Body da requisição é obrigatório.")]));
        }

        var (response, statusCode) = await useCase.ExecuteAsync(request, cancellationToken);
        return StatusCode(statusCode, response);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> ObterPorId([FromRoute] Guid id, [FromServices] IOperacaoFreteRepository repo, CancellationToken cancellationToken)
    {
        var op = await repo.GetByIdAsync(id, cancellationToken);
        if (op is null)
        {
            return NotFound(new { type = "about:blank", title = "Operação não encontrada", status = 404, operacaoId = id });
        }

        object? resultado = null;
        if (!string.IsNullOrWhiteSpace(op.ResultadoJson))
        {
            try { resultado = System.Text.Json.JsonSerializer.Deserialize<object>(op.ResultadoJson); } catch { resultado = op.ResultadoJson; }
        }

        object? erros = null;
        if (!string.IsNullOrWhiteSpace(op.ErrosJson))
        {
            try { erros = System.Text.Json.JsonSerializer.Deserialize<object>(op.ErrosJson); } catch { erros = op.ErrosJson; }
        }

        return Ok(new
        {
            operacaoId = op.Id,
            operacaoIdExterno = op.OperacaoIdExterno,
            status = op.Status.ToString(),
            dataOperacao = op.DataOperacao.ToString("yyyy-MM-dd"),
            tpDoc = op.TpDoc,
            cAtivSn = op.CAtivSn,
            cClassTrib = op.CClassTrib,
            ncm = op.Ncm,
            baseCalculo = op.BaseCalculo,
            valorImpostoSeletivo = op.ValorImpostoSeletivo,
            cliente = new { nome = op.ClienteNome, documento = op.ClienteDocumento },
            origem = new { uf = op.OrigemUf, municipio = op.OrigemMunicipio },
            destino = new { uf = op.DestinoUf, municipio = op.DestinoMunicipio },
            totalCbs = op.TotalCbs,
            totalIbs = op.TotalIbs,
            totalTributos = op.TotalTributos,
            calculadoraVersaoApp = op.CalculadoraVersaoApp,
            calculadoraVersaoDb = op.CalculadoraVersaoDb,
            resultadoCalculadora = resultado,
            erros,
            createdAtUtc = op.CreatedAtUtc,
            calculatedAtUtc = op.CalculatedAtUtc
        });
    }
}
