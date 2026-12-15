using Domain.Entities;

namespace Application.Interfaces.Persistence;

public interface IJugadorRepository
{
    Task<IReadOnlyList<Jugador>> GetAllAsync(
        Guid? escuelitaId = null,
        string? buscar = null,
        Guid? categoriaId = null,
        CancellationToken ct = default);
    Task<Jugador?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Jugador?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsByDniAsync(string dniNormalizado, Guid? excluirId = null, CancellationToken ct = default);
    Task AddAsync(Jugador jugador, CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
