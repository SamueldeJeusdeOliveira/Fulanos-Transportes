using FulanosTransportes.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FulanosTransportes.Infrastructure.Data;

public sealed class FulanosDbContextFactory : IDesignTimeDbContextFactory<FulanosDbContext>
{
    public FulanosDbContext CreateDbContext(string[] args)
    {
        var cs = Environment.GetEnvironmentVariable("ConnectionStrings__SqlServer")
                 ?? "Server=localhost,1433;Database=FulanosTransportesDb;User Id=sa;Password=CHANGE_ME;TrustServerCertificate=True;Encrypt=False;";
        var options = new DbContextOptionsBuilder<FulanosDbContext>()
            .UseSqlServer(cs)
            .Options;
        return new FulanosDbContext(options);
    }
}
