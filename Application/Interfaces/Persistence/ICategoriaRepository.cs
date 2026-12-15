using Domain.Entities;

namespace Application.Interfaces.Persistence;

/// <summary>
/// Repositorio de lectura de categorías del circuito.
/// </summary>
public interface ICategoriaRepository
{
    Task<IReadOnlyList<Categoria>> GetAllOrderedAsync(CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
}
