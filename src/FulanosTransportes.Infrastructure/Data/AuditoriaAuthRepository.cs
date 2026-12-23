using FulanosTransportes.Application.Interfaces;
using FulanosTransportes.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FulanosTransportes.Infrastructure.Data;

public sealed class AuditoriaAuthRepository : IAuditoriaAuthRepository
{
    private readonly FulanosDbContext _db;
    public AuditoriaAuthRepository(FulanosDbContext db) => _db = db;

    public async Task RegistrarAsync(RegistroAuditoriaAuth registro, CancellationToken cancellationToken)
    {
        await _db.RegistrosAuditoriaAuth.AddAsync(registro, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RegistroAuditoriaAuth>> ListarRecentesAsync(int take, CancellationToken cancellationToken)
    {
        return await _db.RegistrosAuditoriaAuth
            .AsNoTracking()
            .OrderByDescending(x => x.OccurredAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
