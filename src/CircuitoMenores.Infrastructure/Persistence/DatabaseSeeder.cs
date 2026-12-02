using CircuitoMenores.Domain.Constants;
using Microsoft.EntityFrameworkCore;

namespace CircuitoMenores.Infrastructure.Persistence;

/// <summary>
/// Seed idempotente de datos iniciales para entornos o pruebas.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken ct = default)
    {
        var existingIds = await dbContext.Categorias
            .Select(c => c.Id)
            .ToListAsync(ct);

        var missing = CategoriasIniciales.Todas
            .Where(c => !existingIds.Contains(c.Id))
            .ToList();

        if (missing.Count > 0)
        {
            await dbContext.Categorias.AddRangeAsync(missing, ct);
            await dbContext.SaveChangesAsync(ct);
        }
    }
}
