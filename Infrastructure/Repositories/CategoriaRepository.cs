using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class CategoriaRepository(AppDbContext dbContext) : ICategoriaRepository
{
    public async Task<IReadOnlyList<Categoria>> GetAllOrderedAsync(CancellationToken ct = default)
    {
        return await dbContext.Categorias
            .AsNoTracking()
            .OrderBy(c => c.Orden)
            .ToListAsync(ct);
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Categorias
            .AsNoTracking()
            .AnyAsync(c => c.Id == id, ct);
    }
}
