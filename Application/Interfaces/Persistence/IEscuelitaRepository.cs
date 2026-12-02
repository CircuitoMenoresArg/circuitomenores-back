using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface IEscuelitaRepository
{
    Task<IReadOnlyList<Escuelita>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Escuelita>> GetByProfesorAsync(Guid profesorId, CancellationToken ct = default);
    Task<Escuelita?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Escuelita?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Escuelita escuelita, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
