using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class SedeRepository(AppDbContext dbContext) : ISedeRepository
{
    public async Task<IReadOnlyList<EtapaSede>> GetByEtapaAsync(Guid etapaId, CancellationToken ct = default)
    {
        return await dbContext.EtapaSedes
            .AsNoTracking()
            .Include(s => s.Jornadas)
            .Where(s => s.EtapaId == etapaId)
            .ToListAsync(ct);
    }

    public async Task<EtapaSede?> GetTrackedByIdAsync(Guid etapaId, Guid sedeId, CancellationToken ct = default)
    {
        return await dbContext.EtapaSedes
            .Include(s => s.Jornadas)
            .FirstOrDefaultAsync(s => s.EtapaId == etapaId && s.Id == sedeId, ct);
    }

    public async Task<EtapaSede?> GetByIdConEtapaAsync(Guid etapaSedeId, CancellationToken ct = default)
    {
        return await dbContext.EtapaSedes
            .AsNoTracking()
            .Include(s => s.Etapa)
            .FirstOrDefaultAsync(s => s.Id == etapaSedeId, ct);
    }

    public async Task<EtapaSedeJornada?> GetTrackedJornadaByIdAsync(
        Guid etapaId,
        Guid sedeId,
        Guid jornadaId,
        CancellationToken ct = default)
    {
        return await dbContext.EtapaSedeJornadas
            .FirstOrDefaultAsync(
                j => j.Id == jornadaId && j.EtapaSedeId == sedeId && j.EtapaSede.EtapaId == etapaId,
                ct);
    }

    public async Task AddSedeAsync(EtapaSede sede, CancellationToken ct = default)
    {
        await dbContext.EtapaSedes.AddAsync(sede, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task AddJornadaAsync(EtapaSedeJornada jornada, CancellationToken ct = default)
    {
        await dbContext.EtapaSedeJornadas.AddAsync(jornada, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await dbContext.SaveChangesAsync(ct);
    }
}
