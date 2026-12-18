using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FulanosTransportes.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261218105330_InitialOperacoesFrete : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OperacoesFrete",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OperacaoIdExterno = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                DataOperacao = table.Column<DateOnly>(type: "date", nullable: false),
                TpDoc = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                Crt = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                CAtivSn = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                CClassTrib = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Ncm = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                BaseCalculo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                ValorImpostoSeletivo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                ClienteNome = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ClienteDocumento = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                OrigemUf = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                OrigemMunicipio = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                DestinoUf = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                DestinoMunicipio = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                CalculadoraVersaoApp = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                CalculadoraVersaoDb = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                ResultadoJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ErrosJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                TotalCbs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                TotalIbs = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                TotalTributos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                CalculatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OperacoesFrete", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_OperacoesFrete_CreatedAtUtc",
            table: "OperacoesFrete",
            column: "CreatedAtUtc");

        migrationBuilder.CreateIndex(
            name: "IX_OperacoesFrete_OperacaoIdExterno",
            table: "OperacoesFrete",
            column: "OperacaoIdExterno");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "OperacoesFrete");
    }
}
