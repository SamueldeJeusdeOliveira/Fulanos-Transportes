using FulanosTransportes.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FulanosTransportes.Infrastructure.Data;

public sealed class FulanosDbContext : DbContext
{
    public FulanosDbContext(DbContextOptions<FulanosDbContext> options) : base(options) { }
    public DbSet<OperacaoFrete> OperacoesFrete => Set<OperacaoFrete>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var e = modelBuilder.Entity<OperacaoFrete>();
        e.ToTable("OperacoesFrete");
        e.HasKey(x => x.Id);
        e.Property(x => x.OperacaoIdExterno).HasMaxLength(100).IsRequired();
        e.Property(x => x.TpDoc).HasMaxLength(10).IsRequired();
        e.Property(x => x.Crt).HasMaxLength(5).IsRequired();
        e.Property(x => x.CAtivSn).HasMaxLength(10).IsRequired();
        e.Property(x => x.CClassTrib).HasMaxLength(20).IsRequired();
        e.Property(x => x.Ncm).HasMaxLength(20);
        e.Property(x => x.BaseCalculo).HasPrecision(18, 2);
        e.Property(x => x.ValorImpostoSeletivo).HasPrecision(18, 2);
        e.Property(x => x.ClienteNome).HasMaxLength(200).IsRequired();
        e.Property(x => x.ClienteDocumento).HasMaxLength(30).IsRequired();
        e.Property(x => x.OrigemUf).HasMaxLength(2).IsRequired();
        e.Property(x => x.OrigemMunicipio).HasMaxLength(120).IsRequired();
        e.Property(x => x.DestinoUf).HasMaxLength(2).IsRequired();
        e.Property(x => x.DestinoMunicipio).HasMaxLength(120).IsRequired();
        e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        e.Property(x => x.CalculadoraVersaoApp).HasMaxLength(30);
        e.Property(x => x.CalculadoraVersaoDb).HasMaxLength(30);
        e.Property(x => x.TotalCbs).HasPrecision(18, 2);
        e.Property(x => x.TotalIbs).HasPrecision(18, 2);
        e.Property(x => x.TotalTributos).HasPrecision(18, 2);
        e.HasIndex(x => x.OperacaoIdExterno);
        e.HasIndex(x => x.CreatedAtUtc);
    }
}
