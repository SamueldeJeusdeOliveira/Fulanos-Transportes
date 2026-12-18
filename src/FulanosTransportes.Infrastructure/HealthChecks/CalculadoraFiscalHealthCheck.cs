using FulanosTransportes.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FulanosTransportes.Infrastructure.HealthChecks;

public sealed class CalculadoraFiscalHealthCheck : IHealthCheck
{
    private readonly IServiceScopeFactory _scopeFactory;

    public CalculadoraFiscalHealthCheck(IServiceScopeFactory scopeFactory) => _scopeFactory = scopeFactory;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var gateway = scope.ServiceProvider.GetRequiredService<ICalculadoraFiscalGateway>();
            var versao = await gateway.ObterVersaoAsync(cancellationToken);

            if (versao is null || string.IsNullOrWhiteSpace(versao.VersaoApp) || string.IsNullOrWhiteSpace(versao.VersaoDb))
            {
                return HealthCheckResult.Degraded("Calculadora respondeu sem metadados de versão completos.");
            }

            var data = new Dictionary<string, object>
            {
                ["versaoApp"] = versao.VersaoApp,
                ["versaoDb"] = versao.VersaoDb
            };

            if (!string.IsNullOrWhiteSpace(versao.Ambiente))
            {
                data["ambiente"] = versao.Ambiente;
            }

            return HealthCheckResult.Healthy("Calculadora oficial respondeu.", data);
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Falha ao consultar a calculadora oficial.", ex);
        }
    }
}
