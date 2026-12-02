using Application.DTOs.Categorias;
using Application.Interfaces.Persistence;

namespace Application.UseCases.Categorias;

/// <summary>
/// Obtiene el listado ordenado de categorías del circuito.
/// </summary>
public sealed class GetCategoriasUseCase(ICategoriaRepository categoriaRepository)
{
    public async Task<IReadOnlyList<CategoriaDto>> ExecuteAsync(CancellationToken ct = default)
    {
        var categorias = await categoriaRepository.GetAllOrderedAsync(ct);

        return categorias
            .Select(c => new CategoriaDto(c.Id, c.Nombre, c.TipoFormato.ToString(), c.Orden))
            .ToList();
    }
}
