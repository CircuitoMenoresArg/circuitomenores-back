using Application.Interfaces.Security;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Security;

public sealed class EtapaOwnershipChecker(AppDbContext dbContext) : IEtapaOwnershipChecker
{
    public async Task<bool> EsOrganizadorDeEtapaAsync(
        Guid etapaId,
        Guid usuarioId,
        CancellationToken ct = default)
    {
        if (etapaId == Guid.Empty || usuarioId == Guid.Empty)
        {
            return false;
        }

        return await dbContext.Etapas
            .AsNoTracking()
            .AnyAsync(
                e => e.Id == etapaId
                    && e.OrganizadorId == usuarioId
                    && e.Organizador.Activo,
                ct);
    }

    public async Task<bool> ExisteEtapaAsync(Guid etapaId, CancellationToken ct = default)
    {
        if (etapaId == Guid.Empty)
        {
            return false;
        }

        return await dbContext.Etapas
            .AsNoTracking()
            .AnyAsync(e => e.Id == etapaId, ct);
    }
}
