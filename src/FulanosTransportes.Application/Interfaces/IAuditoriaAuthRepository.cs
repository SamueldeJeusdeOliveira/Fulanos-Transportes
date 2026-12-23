using FulanosTransportes.Domain.Entities;

namespace FulanosTransportes.Application.Interfaces;

public interface IAuditoriaAuthRepository
{
    Task RegistrarAsync(RegistroAuditoriaAuth registro, CancellationToken cancellationToken);
    Task<IReadOnlyList<RegistroAuditoriaAuth>> ListarRecentesAsync(int take, CancellationToken cancellationToken);
}
