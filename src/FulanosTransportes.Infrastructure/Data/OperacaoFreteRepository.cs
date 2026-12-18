using FulanosTransportes.Application.Interfaces;
using FulanosTransportes.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FulanosTransportes.Infrastructure.Data;

public sealed class OperacaoFreteRepository : IOperacaoFreteRepository
{
    private readonly FulanosDbContext _db;
    public OperacaoFreteRepository(FulanosDbContext db) => _db = db;

    public async Task AddAsync(OperacaoFrete operacao, CancellationToken cancellationToken) => await _db.OperacoesFrete.AddAsync(operacao, cancellationToken);
    public Task<OperacaoFrete?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => _db.OperacoesFrete.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    public Task SaveChangesAsync(CancellationToken cancellationToken) => _db.SaveChangesAsync(cancellationToken);
}
