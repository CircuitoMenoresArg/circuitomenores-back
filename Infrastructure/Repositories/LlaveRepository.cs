using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class LlaveRepository(AppDbContext dbContext) : ILlaveRepository
{
    public async Task<EtapaCategoria?> GetEtapaCategoriaParaLlaveAsync(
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
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Sets)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Pareja1!)
                    .ThenInclude(par => par.Jugador1)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Pareja1!)
                    .ThenInclude(par => par.Jugador2)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Pareja1!)
                    .ThenInclude(par => par.EscuelitaJugador1)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Pareja1!)
                    .ThenInclude(par => par.EscuelitaJugador2)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Pareja2!)
                    .ThenInclude(par => par.Jugador1)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Pareja2!)
                    .ThenInclude(par => par.Jugador2)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Pareja2!)
                    .ThenInclude(par => par.EscuelitaJugador1)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.Pareja2!)
                    .ThenInclude(par => par.EscuelitaJugador2)
            .Include(ec => ec.Partidos)
                .ThenInclude(p => p.EtapaSedeJornada!)
                    .ThenInclude(j => j.EtapaSede)
            .FirstOrDefaultAsync(ec => ec.EtapaId == etapaId && ec.Id == etapaCategoriaId, ct);
    }

    public async Task<IReadOnlyList<Pareja>> GetParejasPromovidasHaciaCategoriaAsync(
        Guid etapaCategoriaDestinoId,
        bool tracking = false,
        CancellationToken ct = default)
    {
        IQueryable<Pareja> query = dbContext.Parejas;
        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        return await query
            .Include(p => p.Jugador1)
            .Include(p => p.Jugador2)
            .Include(p => p.EscuelitaJugador1)
            .Include(p => p.EscuelitaJugador2)
            .Where(p => p.EtapaCategoriaLlaveId == etapaCategoriaDestinoId)
            .ToListAsync(ct);
    }

    public async Task<Pareja?> GetTrackedParejaParaPromocionAsync(
        Guid etapaId,
        Guid parejaId,
        CancellationToken ct = default)
    {
        return await dbContext.Parejas
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Etapa)
            .Include(p => p.Jugador1)
            .Include(p => p.Jugador2)
            .Include(p => p.EscuelitaJugador1)
            .Include(p => p.EscuelitaJugador2)
            .FirstOrDefaultAsync(p => p.Id == parejaId && p.EtapaCategoria.EtapaId == etapaId, ct);
    }

    public async Task<IReadOnlyList<Partido>> GetTrackedPartidosLlaveAsync(
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        return await dbContext.Partidos
            .AsSplitQuery()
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
            .Include(p => p.EtapaSedeJornada!)
                .ThenInclude(j => j.EtapaSede)
            .Where(p => p.EtapaCategoriaId == etapaCategoriaId && p.InstanciaLlave != null)
            .ToListAsync(ct);
    }

    public async Task ReemplazarLlaveAsync(
        IReadOnlyList<Partido> partidosAnteriores,
        IReadOnlyList<Partido> partidosNuevos,
        CancellationToken ct = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            await EjecutarReemplazoInternoAsync(partidosAnteriores, partidosNuevos, ct);
            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("La llave fue modificada por otro usuario. Recargá e intentá nuevamente.");
        }
    }

    public async Task ReemplazarDosLlavesEnPromocionAsync(
        IReadOnlyList<Partido> anterioresOrigen,
        IReadOnlyList<Partido> nuevosOrigen,
        IReadOnlyList<Partido> anterioresDestino,
        IReadOnlyList<Partido> nuevosDestino,
        CancellationToken ct = default)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(ct);
        try
        {
            await EjecutarReemplazoInternoAsync(anterioresOrigen, nuevosOrigen, ct);
            await EjecutarReemplazoInternoAsync(anterioresDestino, nuevosDestino, ct);
            await dbContext.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync(ct);
            throw new ConflictException("Una de las llaves fue modificada por otro usuario. Recargá e intentá nuevamente.");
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
            throw new ConflictException("La llave fue modificada por otro usuario. Recargá e intentá nuevamente.");
        }
    }

    private async Task EjecutarReemplazoInternoAsync(
        IReadOnlyList<Partido> partidosAnteriores,
        IReadOnlyList<Partido> partidosNuevos,
        CancellationToken ct)
    {
        if (partidosAnteriores.Count > 0)
        {
            // Desvincular PartidoSiguienteId antes de borrar por DeleteBehavior.Restrict self-reference.
            foreach (var p in partidosAnteriores)
            {
                p.DesvincularSiguiente();
            }

            await dbContext.SaveChangesAsync(ct);

            dbContext.Partidos.RemoveRange(partidosAnteriores);
            await dbContext.SaveChangesAsync(ct);
        }

        // Insertar desde Final hacia rondas iniciales para que PartidoSiguienteId ya exista en BD.
        foreach (var capa in partidosNuevos
            .GroupBy(p => p.InstanciaLlave!.Value)
            .OrderByDescending(g => g.Key))
        {
            await dbContext.Partidos.AddRangeAsync(capa, ct);
            await dbContext.SaveChangesAsync(ct);
        }
    }
}
