using FulanosTransportes.Application.Interfaces;
using FulanosTransportes.Application.UseCases;
using FulanosTransportes.Infrastructure;
using FulanosTransportes.Infrastructure.Data;
using FulanosTransportes.Infrastructure.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<CalcularTributacaoFreteUseCase>();
builder.Services.AddHealthChecks()
    .AddCheck<SqlServerHealthCheck>("sqlserver", tags: ["dependencia"])
    .AddCheck<CalculadoraFiscalHealthCheck>("calculadora-fiscal", tags: ["dependencia"]);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FulanosDbContext>();
    await AplicarMigracoesComBaselineAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(new
        {
            type = "about:blank",
            title = "Erro interno",
            status = 500,
            detail = "Ocorreu um erro inesperado."
        });
    });
});

app.MapControllers();
// Liveness: não consulta dependências para não transformar falha externa em reinício da API.
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("dependencia"),
    ResultStatusCodes = new Dictionary<HealthStatus, int>
    {
        [HealthStatus.Healthy] = StatusCodes.Status200OK,
        [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
        [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
    },
    ResponseWriter = WriteReadinessResponseAsync
});

app.Run();

static async Task WriteReadinessResponseAsync(HttpContext context, HealthReport report)
{
    context.Response.ContentType = "application/json";

    var checks = report.Entries.ToDictionary(
        entry => entry.Key,
        entry => new
        {
            status = entry.Value.Status.ToString(),
            description = entry.Value.Description,
            data = entry.Value.Data
        });

    await context.Response.WriteAsJsonAsync(new
    {
        status = report.Status.ToString(),
        totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
        checks
    });
}

static async Task AplicarMigracoesComBaselineAsync(FulanosDbContext db)
{
    // Banco ainda não existe (volume limpo): MigrateAsync cria o database e aplica a migration inicial.
    if (!await db.Database.CanConnectAsync())
    {
        await db.Database.MigrateAsync();
        return;
    }

    var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
    if (pending.Count == 0) return;

    // Compatibilidade: bancos criados no MVP anterior via EnsureCreated não possuem histórico de migrations.
    const string initialMigration = "20261218105330_InitialOperacoesFrete";
    const string productVersion = "11.0.1";
    if (pending.Contains(initialMigration))
    {
        var conn = db.Database.GetDbConnection();
        await conn.OpenAsync();
        try
        {
            static async Task<bool> ExisteTabelaAsync(System.Data.Common.DbConnection c, string nome)
            {
                using var cmd = c.CreateCommand();
                cmd.CommandText = "SELECT CASE WHEN OBJECT_ID(@n, 'U') IS NULL THEN 0 ELSE 1 END";
                var p = cmd.CreateParameter();
                p.ParameterName = "@n";
                p.Value = nome;
                cmd.Parameters.Add(p);
                var value = await cmd.ExecuteScalarAsync();
                return Convert.ToInt32(value) == 1;
            }

            var temTabelaOperacao = await ExisteTabelaAsync(conn, "OperacoesFrete");
            var temHistorico = await ExisteTabelaAsync(conn, "__EFMigrationsHistory");

            if (temTabelaOperacao && !temHistorico)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "CREATE TABLE [__EFMigrationsHistory] ([MigrationId] nvarchar(150) NOT NULL CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY, [ProductVersion] nvarchar(32) NOT NULL);");
            }

            if (temTabelaOperacao)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = {0}) INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion]) VALUES ({0}, {1})",
                    initialMigration,
                    productVersion);
            }
        }
        finally
        {
            await conn.CloseAsync();
        }
    }

    await db.Database.MigrateAsync();
}

public partial class Program { }
