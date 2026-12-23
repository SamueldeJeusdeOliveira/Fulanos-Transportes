using FulanosTransportes.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FulanosTransportes.Api.Controllers;

/// <summary>
/// Consulta recente da auditoria de auth persistida.
/// Exige o escopo auditoria:consultar (resolvido no middleware de auth).
/// </summary>
[ApiController]
[Route("api/v1/auditoria")]
public sealed class AuditoriaController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> ListarRecentes(
        [FromServices] IAuditoriaAuthRepository repo,
        CancellationToken cancellationToken,
        [FromQuery] int take = 50)
    {
        var limit = Math.Clamp(take, 1, 200);
        var itens = await repo.ListarRecentesAsync(limit, cancellationToken);
        return Ok(itens.Select(x => new
        {
            id = x.Id,
            occurredAtUtc = x.OccurredAtUtc,
            clientId = x.ClientId,
            result = x.Result.ToString(),
            reason = x.Reason,
            requiredScope = x.RequiredScope,
            method = x.Method,
            path = x.Path,
            remoteIp = x.RemoteIp,
            statusCode = x.StatusCode
        }));
    }
}
