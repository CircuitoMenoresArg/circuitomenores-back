using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class PartidoRepository(AppDbContext dbContext) : IPartidoRepository
{
    public async Task<IReadOnlyList<Partido>> GetPartidosEtapaParaHorariosAsync(
        Guid etapaId,
        Guid? sedeId = null,
        Guid? jornadaId = null,
        Guid? etapaCategoriaId = null,
        CancellationToken ct = default)
    {
        var query = dbContext.Partidos
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Etapa)
            .Include(p => p.Zona)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.Jugador1)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.Jugador2)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.Jugador1)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.Jugador2)
            .Include(p => p.EtapaSedeJornada!)
                .ThenInclude(j => j.EtapaSede)
            .Where(p =>
                p.EtapaCategoria.EtapaId == etapaId &&
                (p.ZonaId != null || (p.InstanciaLlave != null && p.EtiquetaOrigen1 != "BYE" && p.EtiquetaOrigen2 != "BYE")));

        if (sedeId.HasValue)
        {
            query = query.Where(p => p.EtapaSedeJornada != null && p.EtapaSedeJornada.EtapaSedeId == sedeId.Value);
        }

        if (jornadaId.HasValue)
        {
            query = query.Where(p => p.EtapaSedeJornadaId == jornadaId.Value);
        }

        if (etapaCategoriaId.HasValue)
        {
            query = query.Where(p => p.EtapaCategoriaId == etapaCategoriaId.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<EtapaSedeJornada>> GetJornadasByIdsAsync(
        Guid etapaId,
        IReadOnlyList<Guid> jornadaIds,
        CancellationToken ct = default)
    {
        return await dbContext.EtapaSedeJornadas
            .AsNoTracking()
            .Include(j => j.EtapaSede)
            .Where(j => j.EtapaSede.EtapaId == etapaId && jornadaIds.Contains(j.Id))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Partido>> GetTrackedPartidosParaGrilladoAsync(
        Guid etapaId,
        TipoJornada tipoJornada,
        IReadOnlyList<Guid>? etapaCategoriaIds,
        IReadOnlyList<Guid> jornadaIds,
        CancellationToken ct = default)
    {
        var query = dbContext.Partidos
            .Include(p => p.Zona)
            .Include(p => p.EtapaCategoria)
            .Include(p => p.EtapaSedeJornada!)
                .ThenInclude(j => j.EtapaSede)
            .Where(p => p.EtapaCategoria.EtapaId == etapaId);

        query = tipoJornada == TipoJornada.SabadoZonas
            ? query.Where(p => p.ZonaId != null)
            : query.Where(p => p.InstanciaLlave != null && p.EtiquetaOrigen1 != "BYE" && p.EtiquetaOrigen2 != "BYE");

        if (etapaCategoriaIds is { Count: > 0 })
        {
            query = query.Where(p =>
                etapaCategoriaIds.Contains(p.EtapaCategoriaId) ||
                (p.EtapaSedeJornadaId != null && jornadaIds.Contains(p.EtapaSedeJornadaId.Value)));
        }

        return await query.ToListAsync(ct);
    }

    public async Task<Partido?> GetTrackedByIdEnEtapaAsync(
        Guid etapaId,
        Guid partidoId,
        CancellationToken ct = default)
    {
        return await QueryTrackedDetallePartido()
            .FirstOrDefaultAsync(p => p.Id == partidoId && p.EtapaCategoria.EtapaId == etapaId, ct);
    }

    public async Task<Partido?> GetTrackedByIdParaPlanilleroAsync(
        Guid partidoId,
        CancellationToken ct = default)
    {
        return await QueryTrackedDetallePartido()
            .FirstOrDefaultAsync(p => p.Id == partidoId, ct);
    }

    public async Task<IReadOnlyList<Partido>> GetPartidosPorSedeAsync(
        Guid etapaId,
        Guid etapaSedeId,
        Guid? jornadaId = null,
        int? numeroCancha = null,
        EstadoPartido? estado = null,
        CancellationToken ct = default)
    {
        var query = dbContext.Partidos
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Etapa)
            .Include(p => p.Zona)
            .Include(p => p.EtapaSedeJornada)
            .Include(p => p.Sets)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.Jugador1)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.Jugador2)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.EscuelitaJugador1)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.EscuelitaJugador2)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.Jugador1)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.Jugador2)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.EscuelitaJugador1)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.EscuelitaJugador2)
            .Where(p =>
                p.EtapaCategoria.EtapaId == etapaId &&
                p.EtapaSedeJornada != null &&
                p.EtapaSedeJornada.EtapaSedeId == etapaSedeId);

        if (jornadaId.HasValue)
        {
            query = query.Where(p => p.EtapaSedeJornadaId == jornadaId.Value);
        }

        if (numeroCancha.HasValue)
        {
            query = query.Where(p => p.NumeroCancha == numeroCancha.Value);
        }

        if (estado.HasValue)
        {
            query = query.Where(p => p.Estado == estado.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Partido>> GetPartidosEnJornadaAsync(
        Guid etapaId,
        Guid jornadaId,
        Guid excluirPartidoId,
        CancellationToken ct = default)
    {
        return await dbContext.Partidos
            .AsNoTracking()
            .Include(p => p.EtapaSedeJornada)
            .Where(p =>
                p.EtapaCategoria.EtapaId == etapaId &&
                p.EtapaSedeJornadaId == jornadaId &&
                p.Id != excluirPartidoId &&
                p.FechaHoraProgramada != null &&
                p.NumeroCancha != null)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Partido>> GetPartidosDeParejasEnEtapaAsync(
        Guid etapaId,
        Guid? pareja1Id,
        Guid? pareja2Id,
        Guid excluirPartidoId,
        CancellationToken ct = default)
    {
        if (!pareja1Id.HasValue && !pareja2Id.HasValue)
        {
            return [];
        }

        return await dbContext.Partidos
            .AsNoTracking()
            .Include(p => p.EtapaSedeJornada)
            .Where(p =>
                p.EtapaCategoria.EtapaId == etapaId &&
                p.Id != excluirPartidoId &&
                p.FechaHoraProgramada != null &&
                p.EtapaSedeJornada != null &&
                ((pareja1Id.HasValue && (p.Pareja1Id == pareja1Id || p.Pareja2Id == pareja1Id)) ||
                 (pareja2Id.HasValue && (p.Pareja1Id == pareja2Id || p.Pareja2Id == pareja2Id))))
            .ToListAsync(ct);
    }

    public async Task EjecutarEnTransaccionAsync(
        Func<CancellationToken, Task> accion,
        CancellationToken ct = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            await accion(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("El partido o la zona fueron modificados por otro usuario. Recargá e intentá nuevamente.");
        }
    }

    public async Task ReemplazarSetsAsync(
        Partido partido,
        IReadOnlyList<SetPartido> nuevosSets,
        CancellationToken ct = default)
    {
        if (partido.Sets.Count > 0)
        {
            dbContext.SetPartidos.RemoveRange(partido.Sets);
            await dbContext.SaveChangesAsync(ct);
        }

        if (nuevosSets.Count > 0)
        {
            await dbContext.SetPartidos.AddRangeAsync(nuevosSets, ct);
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
            throw new ConflictException("El partido o la zona fueron modificados por otro usuario. Recargá e intentá nuevamente.");
        }
    }

    private IQueryable<Partido> QueryTrackedDetallePartido()
    {
        return dbContext.Partidos
            .AsSplitQuery()
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Etapa)
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.Zona!)
                .ThenInclude(z => z.Parejas)
                    .ThenInclude(par => par.Jugador1)
            .Include(p => p.Zona!)
                .ThenInclude(z => z.Parejas)
                    .ThenInclude(par => par.Jugador2)
            .Include(p => p.Zona!)
                .ThenInclude(z => z.Parejas)
                    .ThenInclude(par => par.EscuelitaJugador1)
            .Include(p => p.Zona!)
                .ThenInclude(z => z.Parejas)
                    .ThenInclude(par => par.EscuelitaJugador2)
            .Include(p => p.Zona!)
                .ThenInclude(z => z.Partidos)
                    .ThenInclude(zp => zp.Sets)
            .Include(p => p.Zona!)
                .ThenInclude(z => z.Partidos)
                    .ThenInclude(zp => zp.EtapaSedeJornada)
                        .ThenInclude(j => j!.EtapaSede)
            .Include(p => p.EtapaSedeJornada!)
                .ThenInclude(j => j.EtapaSede)
            .Include(p => p.Sets)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.Jugador1)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.Jugador2)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.EscuelitaJugador1)
            .Include(p => p.Pareja1!)
                .ThenInclude(par => par.EscuelitaJugador2)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.Jugador1)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.Jugador2)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.EscuelitaJugador1)
            .Include(p => p.Pareja2!)
                .ThenInclude(par => par.EscuelitaJugador2);
    }
}
