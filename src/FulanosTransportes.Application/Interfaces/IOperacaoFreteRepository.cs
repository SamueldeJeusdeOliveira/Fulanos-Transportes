using FulanosTransportes.Domain.Entities;

namespace FulanosTransportes.Application.Interfaces;

public interface IOperacaoFreteRepository
{
    Task AddAsync(OperacaoFrete operacao, CancellationToken cancellationToken);
    Task<OperacaoFrete?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
