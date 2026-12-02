using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class PagoRepository(AppDbContext dbContext) : IPagoRepository
{
    public async Task<IReadOnlyList<PagoEscuelita>> GetByEtapaAsync(
        Guid etapaId,
        Guid? escuelitaId = null,
        CancellationToken ct = default)
    {
        var query = dbContext.PagosEscuelita
            .AsNoTracking()
            .Include(p => p.Escuelita)
            .Where(p => p.EtapaId == etapaId);

        if (escuelitaId.HasValue)
        {
            query = query.Where(p => p.EscuelitaId == escuelitaId.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<PagoEscuelita?> GetTrackedByIdAsync(Guid etapaId, Guid pagoId, CancellationToken ct = default)
    {
        return await dbContext.PagosEscuelita
            .FirstOrDefaultAsync(p => p.EtapaId == etapaId && p.Id == pagoId, ct);
    }

    public async Task AddAsync(PagoEscuelita pago, CancellationToken ct = default)
    {
        await dbContext.PagosEscuelita.AddAsync(pago, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(PagoEscuelita pago, CancellationToken ct = default)
    {
        dbContext.PagosEscuelita.Remove(pago);
        await dbContext.SaveChangesAsync(ct);
    }
}
