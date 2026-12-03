using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class ZonaRepository(AppDbContext dbContext) : IZonaRepository
{
    public async Task<EtapaCategoria?> GetEtapaCategoriaConZonasAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        bool tracking = false,
        CancellationToken ct = default)
    {
        IQueryable<EtapaCategoria> query = dbContext.EtapaCategorias;
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return await query
            .AsSplitQuery()
            .Include(ec => ec.Etapa)
            .Include(ec => ec.Categoria)
            .Include(ec => ec.Parejas)
                .ThenInclude(p => p.Jugador1)
            .Include(ec => ec.Parejas)
                .ThenInclude(p => p.Jugador2)
            .Include(ec => ec.Parejas)
                .ThenInclude(p => p.EscuelitaJugador1)
            .Include(ec => ec.Parejas)
                .ThenInclude(p => p.EscuelitaJugador2)
            .Include(ec => ec.Zonas)
                .ThenInclude(z => z.Parejas)
                    .ThenInclude(p => p.Jugador1)
            .Include(ec => ec.Zonas)
                .ThenInclude(z => z.Parejas)
                    .ThenInclude(p => p.Jugador2)
            .Include(ec => ec.Zonas)
                .ThenInclude(z => z.Parejas)
                    .ThenInclude(p => p.EscuelitaJugador1)
            .Include(ec => ec.Zonas)
                .ThenInclude(z => z.Parejas)
                    .ThenInclude(p => p.EscuelitaJugador2)
            .Include(ec => ec.Zonas)
                .ThenInclude(z => z.Partidos)
                    .ThenInclude(p => p.Sets)
            .Include(ec => ec.Zonas)
                .ThenInclude(z => z.Partidos)
                    .ThenInclude(p => p.EtapaSedeJornada)
                        .ThenInclude(j => j!.EtapaSede)
            .FirstOrDefaultAsync(ec => ec.EtapaId == etapaId && ec.Id == etapaCategoriaId, ct);
    }

    public async Task<Zona?> GetTrackedZonaDetalleAsync(
        Guid etapaId,
        Guid zonaId,
        CancellationToken ct = default)
    {
        return await dbContext.Zonas
            .AsSplitQuery()
            .Include(z => z.EtapaCategoria)
                .ThenInclude(ec => ec.Etapa)
            .Include(z => z.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(z => z.EtapaCategoria)
                .ThenInclude(ec => ec.Zonas)
            .Include(z => z.Parejas)
                .ThenInclude(p => p.Jugador1)
            .Include(z => z.Parejas)
                .ThenInclude(p => p.Jugador2)
            .Include(z => z.Parejas)
                .ThenInclude(p => p.EscuelitaJugador1)
            .Include(z => z.Parejas)
                .ThenInclude(p => p.EscuelitaJugador2)
            .Include(z => z.Partidos)
                .ThenInclude(p => p.Sets)
            .Include(z => z.Partidos)
                .ThenInclude(p => p.EtapaSedeJornada)
                    .ThenInclude(j => j!.EtapaSede)
            .FirstOrDefaultAsync(z => z.Id == zonaId && z.EtapaCategoria.EtapaId == etapaId, ct);
    }

    public async Task ReemplazarZonasAsync(
        EtapaCategoria etapaCategoria,
        IReadOnlyList<Zona> zonasAnteriores,
        IReadOnlyList<Partido> partidosAnteriores,
        IReadOnlyList<Zona> zonasNuevas,
        IReadOnlyList<Partido> partidosNuevos,
        IReadOnlyDictionary<Pareja, Guid> asignacionesParejas,
        CancellationToken ct = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            if (zonasAnteriores.Count > 0 || partidosAnteriores.Count > 0)
            {
                if (partidosAnteriores.Count > 0)
                {
                    dbContext.Partidos.RemoveRange(partidosAnteriores);
                }

                await dbContext.SaveChangesAsync(ct);

                if (zonasAnteriores.Count > 0)
                {
                    dbContext.Zonas.RemoveRange(zonasAnteriores);
                    await dbContext.SaveChangesAsync(ct);
                }
            }

            await dbContext.Zonas.AddRangeAsync(zonasNuevas, ct);
            await dbContext.Partidos.AddRangeAsync(partidosNuevos, ct);

            foreach (var (pareja, zonaId) in asignacionesParejas)
            {
                pareja.AsignarZona(zonaId);
            }

            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("Las zonas fueron modificadas por otro usuario. Recargá e intentá nuevamente.");
        }
    }

    public async Task ReubicarParejasYRegenerarPartidosAsync(
        IReadOnlyList<Partido> partidosAnteriores,
        IReadOnlyList<Partido> partidosNuevos,
        CancellationToken ct = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            if (partidosAnteriores.Count > 0)
            {
                dbContext.Partidos.RemoveRange(partidosAnteriores);
                await dbContext.SaveChangesAsync(ct);
            }

            if (partidosNuevos.Count > 0)
            {
                await dbContext.Partidos.AddRangeAsync(partidosNuevos, ct);
            }

            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("Las zonas fueron modificadas por otro usuario. Recargá e intentá nuevamente.");
        }
    }

    public async Task SaveChangesConConcurrenciaAsync(CancellationToken ct = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Los datos de la zona fueron modificados por otro usuario. Recargá e intentá nuevamente.");
        }
    }
}
