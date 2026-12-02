using CircuitoMenores.Domain.Entities;

namespace CircuitoMenores.Application.Abstractions;

/// <summary>
/// Repositorio de lectura de categorías del circuito.
/// </summary>
public interface ICategoriaRepository
{
    Task<IReadOnlyList<Categoria>> GetAllOrderedAsync(CancellationToken ct = default);
}
