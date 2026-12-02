using CircuitoMenores.Application.Abstractions;
using CircuitoMenores.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CircuitoMenores.Infrastructure.Persistence.Repositories;

public sealed class CategoriaRepository(AppDbContext dbContext) : ICategoriaRepository
{
    public async Task<IReadOnlyList<Categoria>> GetAllOrderedAsync(CancellationToken ct = default)
    {
        return await dbContext.Categorias
            .AsNoTracking()
            .OrderBy(c => c.Orden)
            .ToListAsync(ct);
    }
}
