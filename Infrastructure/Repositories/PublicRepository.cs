using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class PublicRepository(AppDbContext dbContext) : IPublicRepository
{
    public async Task<IReadOnlyList<Etapa>> GetEtapasPublicadasAsync(CancellationToken ct = default)
    {
        return await dbContext.Etapas
            .AsNoTracking()
            .Where(e => e.Publicada)
            .OrderByDescending(e => e.Anio)
            .ThenByDescending(e => e.NumeroEtapa)
            .ToListAsync(ct);
    }

    public async Task<Etapa?> GetEtapaPublicadaDetalleAsync(Guid etapaId, CancellationToken ct = default)
    {
        return await dbContext.Etapas
            .AsNoTracking()
            .AsSplitQuery()
            .Include(e => e.EtapaCategorias)
                .ThenInclude(ec => ec.Categoria)
            .Include(e => e.Sedes)
                .ThenInclude(s => s.Jornadas)
            .FirstOrDefaultAsync(e => e.Id == etapaId && e.Publicada, ct);
    }

    public async Task<bool> EsCategoriaDeEtapaPublicadaAsync(Guid etapaCategoriaId, CancellationToken ct = default)
    {
        return await dbContext.EtapaCategorias
            .AsNoTracking()
            .AnyAsync(ec => ec.Id == etapaCategoriaId && ec.Etapa.Publicada, ct);
    }

    public async Task<EtapaCategoria?> GetCategoriaPublicadaConZonasAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        return await dbContext.EtapaCategorias
            .AsNoTracking()
            .AsSplitQuery()
            .Include(ec => ec.Categoria)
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
                    .ThenInclude(p => p.EtapaSedeJornada!)
                        .ThenInclude(j => j.EtapaSede)
            .FirstOrDefaultAsync(ec =>
                ec.Id == etapaCategoriaId &&
                ec.EtapaId == etapaId &&
                ec.Etapa.Publicada, ct);
    }

    public async Task<EtapaCategoria?> GetCategoriaPublicadaConLlavesAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        return await dbContext.EtapaCategorias
            .AsNoTracking()
            .AsSplitQuery()
            .Include(ec => ec.Categoria)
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
            .FirstOrDefaultAsync(ec =>
                ec.Id == etapaCategoriaId &&
                ec.EtapaId == etapaId &&
                ec.Etapa.Publicada, ct);
    }

    public async Task<IReadOnlyList<Partido>> GetPartidosPublicosEtapaAsync(
        Guid etapaId,
        Guid? sedeId = null,
        Guid? jornadaId = null,
        Guid? etapaCategoriaId = null,
        TipoJornada? tipoJornada = null,
        CancellationToken ct = default)
    {
        var query = dbContext.Partidos
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.Zona)
            .Include(p => p.Sets)
            .Include(p => p.EtapaSedeJornada!)
                .ThenInclude(j => j.EtapaSede)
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
                p.EtapaCategoria.Etapa.Publicada &&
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

        if (tipoJornada.HasValue)
        {
            query = query.Where(p => p.EtapaSedeJornada != null && p.EtapaSedeJornada.TipoJornada == tipoJornada.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Pareja>> GetParejasPublicasEtapaAsync(Guid etapaId, CancellationToken ct = default)
    {
        return await dbContext.Parejas
            .AsNoTracking()
            .AsSplitQuery()
            .Include(p => p.EtapaCategoria)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.EtapaCategoriaLlave!)
                .ThenInclude(ec => ec.Categoria)
            .Include(p => p.Zona)
            .Include(p => p.Jugador1)
            .Include(p => p.Jugador2)
            .Include(p => p.EscuelitaJugador1)
            .Include(p => p.EscuelitaJugador2)
            .Where(p => p.EtapaCategoria.EtapaId == etapaId && p.EtapaCategoria.Etapa.Publicada)
            .ToListAsync(ct);
    }
}
