using FulanosTransportes.Application.Interfaces;
using FulanosTransportes.Infrastructure.Data;
using FulanosTransportes.Infrastructure.Gateways;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FulanosTransportes.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var cs = configuration.GetConnectionString("SqlServer")
                 ?? "Server=localhost,1433;Database=FulanosTransportesDb;User Id=sa;Password=CHANGE_ME;TrustServerCertificate=True;Encrypt=False;";

        services.AddDbContext<FulanosDbContext>(opt => opt.UseSqlServer(cs));
        services.AddScoped<IOperacaoFreteRepository, OperacaoFreteRepository>();
        services.AddScoped<IAuditoriaAuthRepository, AuditoriaAuthRepository>();

        var baseUrl = configuration["CalculadoraFiscal:BaseUrl"] ?? "http://localhost:8082";
        var timeoutMs = int.TryParse(configuration["CalculadoraFiscal:TimeoutMs"], out var t) ? t : 10000;
        services.AddHttpClient<ICalculadoraFiscalGateway, ReceitaSimplesNacionalGateway>(client =>
        {
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromMilliseconds(timeoutMs);
        });

        return services;
    }
}

