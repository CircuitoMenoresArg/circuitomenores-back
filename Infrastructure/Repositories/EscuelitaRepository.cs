using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class EscuelitaRepository(AppDbContext dbContext) : IEscuelitaRepository
{
    public async Task<IReadOnlyList<Escuelita>> GetAllAsync(CancellationToken ct = default)
    {
        return await dbContext.Escuelitas
            .AsNoTracking()
            .Include(e => e.Profesor)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Escuelita>> GetByProfesorAsync(Guid profesorId, CancellationToken ct = default)
    {
        return await dbContext.Escuelitas
            .AsNoTracking()
            .Include(e => e.Profesor)
            .Where(e => e.ProfesorId == profesorId)
            .ToListAsync(ct);
    }

    public async Task<Escuelita?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Escuelitas
            .AsNoTracking()
            .Include(e => e.Profesor)
            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<Escuelita?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.Escuelitas
            .FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task AddAsync(Escuelita escuelita, CancellationToken ct = default)
    {
        await dbContext.Escuelitas.AddAsync(escuelita, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await dbContext.SaveChangesAsync(ct);
    }
}
