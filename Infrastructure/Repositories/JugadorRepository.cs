using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class JugadorRepository(AppDbContext dbContext) : IJugadorRepository
{
    public async Task<IReadOnlyList<Jugador>> GetAllAsync(
        Guid? escuelitaId = null,
        string? buscar = null,
        Guid? categoriaId = null,
        CancellationToken ct = default)
    {
        var query = dbContext.Jugadores
            .AsNoTracking()
            .Include(j => j.Escuelita)
            .Include(j => j.CategoriaHabitual)
            .AsQueryable();

        if (escuelitaId.HasValue)
        {
            query = query.Where(j => j.EscuelitaId == escuelitaId.Value);
        }

        if (categoriaId.HasValue)
        {
            query = query.Where(j => j.CategoriaHabitualId == categoriaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var term = buscar.Trim().ToLower();
            query = query.Where(j =>
                j.Nombre.ToLower().Contains(term) ||
                j.Apellido.ToLower().Contains(term) ||
                j.Escuelita.Nombre.ToLower().Contains(term));
        }

        return await query.ToListAsync(ct);
    }

    public async Task<Jugador?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Jugadores
            .AsNoTracking()
            .Include(j => j.Escuelita)
            .Include(j => j.CategoriaHabitual)
            .FirstOrDefaultAsync(j => j.Id == id, ct);
    }

    public async Task<Jugador?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Jugadores
            .FirstOrDefaultAsync(j => j.Id == id, ct);
    }

    public async Task<bool> ExistsByDniAsync(
        string dniNormalizado,
        Guid? excluirId = null,
        CancellationToken ct = default)
    {
        return await dbContext.Jugadores
            .AsNoTracking()
            .AnyAsync(j => j.Dni == dniNormalizado && (!excluirId.HasValue || j.Id != excluirId.Value), ct);
    }

    public async Task AddAsync(Jugador jugador, CancellationToken ct = default)
    {
        await dbContext.Jugadores.AddAsync(jugador, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await dbContext.SaveChangesAsync(ct);
    }
}
