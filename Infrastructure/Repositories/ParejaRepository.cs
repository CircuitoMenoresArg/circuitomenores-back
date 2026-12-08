using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class ParejaRepository(AppDbContext dbContext) : IParejaRepository
{
    public async Task<IReadOnlyList<Pareja>> GetByEtapaAsync(
        Guid etapaId,
        Guid? etapaCategoriaId = null,
        Guid? escuelitaId = null,
        CancellationToken ct = default)
    {
        var query = dbContext.Parejas
            .AsNoTracking()
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.Jugador1)
            .Include(p => p.Jugador2)
            .Include(p => p.EscuelitaJugador1)
            .Include(p => p.EscuelitaJugador2)
            .Where(p => p.EtapaCategoria.EtapaId == etapaId);

        if (etapaCategoriaId.HasValue)
        {
            query = query.Where(p => p.EtapaCategoriaId == etapaCategoriaId.Value);
        }

        if (escuelitaId.HasValue)
        {
            query = query.Where(p =>
                p.EscuelitaJugador1Id == escuelitaId.Value ||
                p.EscuelitaJugador2Id == escuelitaId.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<Pareja?> GetByIdConDetalleAsync(Guid etapaId, Guid parejaId, CancellationToken ct = default)
    {
        return await dbContext.Parejas
            .AsNoTracking()
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.Jugador1)
            .Include(p => p.Jugador2)
            .Include(p => p.EscuelitaJugador1)
            .Include(p => p.EscuelitaJugador2)
            .FirstOrDefaultAsync(p => p.Id == parejaId && p.EtapaCategoria.EtapaId == etapaId, ct);
    }

    public async Task<Pareja?> GetTrackedByIdAsync(Guid etapaId, Guid parejaId, CancellationToken ct = default)
    {
        return await dbContext.Parejas
            .Include(p => p.EtapaCategoria)
            .Include(p => p.EscuelitaJugador1)
            .Include(p => p.EscuelitaJugador2)
            .FirstOrDefaultAsync(p => p.Id == parejaId && p.EtapaCategoria.EtapaId == etapaId, ct);
    }

    public async Task<EtapaCategoria?> GetEtapaCategoriaAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        return await dbContext.EtapaCategorias
            .AsNoTracking()
            .Include(ec => ec.Categoria)
            .FirstOrDefaultAsync(ec => ec.EtapaId == etapaId && ec.Id == etapaCategoriaId, ct);
    }

    public async Task<bool> TieneJugadorInscriptoEnEtapaAsync(
        Guid etapaId,
        Guid jugadorId,
        CancellationToken ct = default)
    {
        return await dbContext.InscripcionesJugadoresEtapa
            .AsNoTracking()
            .AnyAsync(i => i.EtapaId == etapaId && i.JugadorId == jugadorId, ct);
    }

    public async Task AddConInscripcionesAsync(
        Pareja pareja,
        InscripcionJugadorEtapa insc1,
        InscripcionJugadorEtapa insc2,
        CancellationToken ct = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            await dbContext.Parejas.AddAsync(pareja, ct);
            await dbContext.InscripcionesJugadoresEtapa.AddRangeAsync([insc1, insc2], ct);
            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("Uno de los jugadores ya se encuentra inscripto en esta etapa.");
        }
    }

    public async Task<bool> ParejaTienePartidosDisputadosAsync(Guid parejaId, CancellationToken ct = default)
    {
        return await dbContext.Partidos
            .AsNoTracking()
            .AnyAsync(p =>
                (p.Pareja1Id == parejaId || p.Pareja2Id == parejaId) &&
                p.Estado != EstadoPartido.Programado,
                ct);
    }

    public async Task ReemplazarJugadorEnEtapaAsync(
        Pareja pareja,
        Guid etapaId,
        Guid jugadorSalienteId,
        Guid jugadorEntranteId,
        Guid escuelitaEntranteId,
        CancellationToken ct = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            pareja.ReemplazarJugador(jugadorSalienteId, jugadorEntranteId, escuelitaEntranteId);

            var inscripcionSaliente = await dbContext.InscripcionesJugadoresEtapa
                .FirstOrDefaultAsync(
                    i => i.EtapaId == etapaId &&
                         i.JugadorId == jugadorSalienteId &&
                         i.ParejaId == pareja.Id,
                    ct);

            if (inscripcionSaliente is not null)
            {
                dbContext.InscripcionesJugadoresEtapa.Remove(inscripcionSaliente);
            }

            var inscripcionEntrante = new InscripcionJugadorEtapa(
                Guid.NewGuid(),
                etapaId,
                jugadorEntranteId,
                pareja.Id);

            await dbContext.InscripcionesJugadoresEtapa.AddAsync(inscripcionEntrante, ct);
            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("El jugador entrante ya se encuentra inscripto en esta etapa.");
        }
    }

    public async Task DeleteAsync(Pareja pareja, CancellationToken ct = default)
    {
        dbContext.Parejas.Remove(pareja);
        await dbContext.SaveChangesAsync(ct);
    }
}
