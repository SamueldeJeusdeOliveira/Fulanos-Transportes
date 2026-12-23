using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FulanosTransportes.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261223183322_AuditoriaAuthPersistida : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RegistrosAuditoriaAuth",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ClientId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Result = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                RequiredScope = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                Method = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                Path = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                RemoteIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                StatusCode = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RegistrosAuditoriaAuth", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RegistrosAuditoriaAuth_ClientId",
            table: "RegistrosAuditoriaAuth",
            column: "ClientId");

        migrationBuilder.CreateIndex(
            name: "IX_RegistrosAuditoriaAuth_OccurredAtUtc",
            table: "RegistrosAuditoriaAuth",
            column: "OccurredAtUtc");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RegistrosAuditoriaAuth");
    }
}
