using Application.DTOs.Public;
using Application.DTOs.Zonas;
using Application.Exceptions;
using Application.Interfaces.Caching;
using Application.Interfaces.Persistence;
using Application.Services.Helpers;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Services;

/// <summary>
/// Consultas públicas de solo lectura cacheadas en memoria, habilitadas únicamente para etapas publicadas.
/// </summary>
public sealed class PublicQueryService(
    IPublicRepository publicRepo,
    IPublicCacheService publicCache,
    MarcadorService marcadorService,
    TablaZonaService tablaZonaService)
{
    public async Task<IReadOnlyList<PublicEtapaResumenDto>> ListarEtapasPublicadasAsync(
        CancellationToken ct = default)
    {
        return await publicCache.GetOrCreateEtapasPublicadasAsync(async () =>
        {
            var etapas = await publicRepo.GetEtapasPublicadasAsync(ct);
            return etapas
                .Select(e => new PublicEtapaResumenDto(
                    e.Id,
                    e.Nombre,
                    e.Anio,
                    e.NumeroEtapa,
                    e.Estado.ToString()))
                .ToList();
        }, ct);
    }

    public async Task<PublicEtapaDetalleDto> ObtenerEtapaDetalleAsync(
        Guid etapaId,
        CancellationToken ct = default)
    {
        var dto = await publicCache.GetOrCreatePorEtapaAsync(etapaId, "detalle", async () =>
        {
            var etapa = await publicRepo.GetEtapaPublicadaDetalleAsync(etapaId, ct);
            if (etapa is null)
            {
                return null;
            }

            var categorias = etapa.EtapaCategorias
                .OrderBy(ec => ec.Categoria.Orden)
                .Select(ec => new PublicCategoriaEtapaDto(
                    ec.Id,
                    ec.CategoriaId,
                    ec.Categoria.Nombre,
                    ec.Categoria.TipoFormato.ToString(),
                    ec.Categoria.Orden,
                    ec.CantidadZonas,
                    ec.Estado.ToString()))
                .ToList();

            var sedes = etapa.Sedes
                .OrderBy(s => s.NombreComplejo, StringComparer.OrdinalIgnoreCase)
                .Select(s => new PublicSedeDto(
                    s.Id,
                    s.NombreComplejo,
                    s.Direccion,
                    s.Jornadas
                        .OrderBy(j => j.Fecha)
                        .ThenBy(j => j.HoraInicio)
                        .Select(j => new PublicJornadaDto(
                            j.Id,
                            j.Fecha,
                            j.TipoJornada.ToString(),
                            j.HoraInicio,
                            j.HoraInicioBreak,
                            j.HoraFinBreak,
                            j.DuracionTurnoMinutos))
                        .ToList()))
                .ToList();

            return new PublicEtapaDetalleDto(
                etapa.Id,
                etapa.Nombre,
                etapa.Anio,
                etapa.NumeroEtapa,
                etapa.Estado.ToString(),
                categorias,
                sedes);
        }, ct);

        return dto ?? throw new NotFoundException($"No se encontró la etapa pública '{etapaId}'.");
    }

    public async Task<IReadOnlyList<PublicZonaDto>> ObtenerZonasCategoriaAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        var dto = await publicCache.GetOrCreatePorCategoriaAsync(etapaId, etapaCategoriaId, "zonas", async () =>
        {
            var ec = await publicRepo.GetCategoriaPublicadaConZonasAsync(etapaId, etapaCategoriaId, ct);
            if (ec is null)
            {
                return null;
            }

            var formato = ec.Categoria.TipoFormato;
            return ec.Zonas
                .OrderBy(z => z.Nombre, StringComparer.OrdinalIgnoreCase)
                .Select(z =>
                {
                    var (_, tablaDto) = ZonaTablaHelper.CalcularTabla(z, formato, marcadorService, tablaZonaService);
                    var partidosDto = z.Partidos
                        .OrderBy(p => p.FechaHoraProgramada ?? DateTimeOffset.MaxValue)
                        .ThenBy(p => p.NumeroCancha ?? int.MaxValue)
                        .ThenBy(p => p.Id)
                        .Select(p => MapearPartidoPublico(p, ec.Categoria.Nombre, formato.ToString(), z.Nombre))
                        .ToList();

                    return new PublicZonaDto(
                        z.Id,
                        z.Nombre,
                        z.Cerrada,
                        tablaDto.Filas,
                        tablaDto.ZonaCompleta,
                        partidosDto);
                })
                .ToList();
        }, ct);

        return dto ?? throw new NotFoundException($"No se encontró la categoría pública '{etapaCategoriaId}'.");
    }

    public async Task<PublicLlaveDto> ObtenerLlaveCategoriaAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        var dto = await publicCache.GetOrCreatePorCategoriaAsync(etapaId, etapaCategoriaId, "llaves", async () =>
        {
            var ec = await publicRepo.GetCategoriaPublicadaConLlavesAsync(etapaId, etapaCategoriaId, ct);
            if (ec is null)
            {
                return null;
            }

            var partidosLlave = ec.Partidos
                .Where(p => p.InstanciaLlave.HasValue)
                .OrderBy(p => p.InstanciaLlave!.Value)
                .ThenBy(p => p.OrdenEnLlave ?? 0)
                .ToList();

            var tamano = LlaveHelper.CalcularTamanoCuadro(partidosLlave);
            var byes = partidosLlave.Count(LlaveHelper.EsBye);
            var formatoStr = ec.Categoria.TipoFormato.ToString();

            var partidosDto = partidosLlave
                .Select(p => MapearPartidoPublico(p, ec.Categoria.Nombre, formatoStr, null))
                .ToList();

            return new PublicLlaveDto(
                ec.Id,
                ec.Categoria.Nombre,
                formatoStr,
                ec.Estado.ToString(),
                tamano,
                byes,
                partidosDto);
        }, ct);

        return dto ?? throw new NotFoundException($"No se encontró la categoría pública '{etapaCategoriaId}'.");
    }

    public async Task<IReadOnlyList<PublicPartidoDto>> ObtenerHorariosEtapaAsync(
        Guid etapaId,
        Guid? sedeId = null,
        Guid? jornadaId = null,
        Guid? etapaCategoriaId = null,
        TipoJornada? tipoJornada = null,
        CancellationToken ct = default)
    {
        _ = await ObtenerEtapaDetalleAsync(etapaId, ct);

        var cacheKey = $"horarios:{sedeId?.ToString("N") ?? "all"}:{jornadaId?.ToString("N") ?? "all"}:{etapaCategoriaId?.ToString("N") ?? "all"}:{tipoJornada?.ToString() ?? "all"}";
        var lista = await publicCache.GetOrCreatePorEtapaAsync(etapaId, cacheKey, async () =>
        {
            var partidos = await publicRepo.GetPartidosPublicosEtapaAsync(
                etapaId,
                sedeId,
                jornadaId,
                etapaCategoriaId,
                tipoJornada,
                ct);

            return partidos
                .OrderBy(p => p.FechaHoraProgramada ?? DateTimeOffset.MaxValue)
                .ThenBy(p => p.NumeroCancha ?? int.MaxValue)
                .ThenBy(p => p.EtapaCategoria.Categoria.Orden)
                .ThenBy(p => p.InstanciaLlave ?? InstanciaLlave.Final)
                .ThenBy(p => p.OrdenEnLlave ?? 0)
                .Select(p => MapearPartidoPublico(
                    p,
                    p.EtapaCategoria.Categoria.Nombre,
                    p.EtapaCategoria.Categoria.TipoFormato.ToString(),
                    p.Zona?.Nombre))
                .ToList();
        }, ct);

        return lista ?? [];
    }

    public async Task<PublicBusquedaResultadoDto> BuscarEnEtapaAsync(
        Guid etapaId,
        string? q = null,
        Guid? escuelitaId = null,
        Guid? etapaCategoriaId = null,
        CancellationToken ct = default)
    {
        _ = await ObtenerEtapaDetalleAsync(etapaId, ct);

        var queryNorm = q?.Trim() ?? string.Empty;
        var cacheKey = $"buscar:{queryNorm.ToLowerInvariant()}:{escuelitaId?.ToString("N") ?? "all"}:{etapaCategoriaId?.ToString("N") ?? "all"}";

        var resultado = await publicCache.GetOrCreatePorEtapaAsync(etapaId, cacheKey, async () =>
        {
            var parejas = await publicRepo.GetParejasPublicasEtapaAsync(etapaId, ct);
            var partidos = await publicRepo.GetPartidosPublicosEtapaAsync(etapaId, ct: ct);

            var filtradas = parejas.Where(p =>
            {
                if (etapaCategoriaId.HasValue &&
                    p.EtapaCategoriaId != etapaCategoriaId.Value &&
                    p.EtapaCategoriaLlaveId != etapaCategoriaId.Value)
                {
                    return false;
                }

                if (escuelitaId.HasValue &&
                    p.EscuelitaJugador1Id != escuelitaId.Value &&
                    p.EscuelitaJugador2Id != escuelitaId.Value)
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(queryNorm))
                {
                    var texto = string.Join(
                        ' ',
                        p.Jugador1.Nombre,
                        p.Jugador1.Apellido,
                        p.Jugador2.Nombre,
                        p.Jugador2.Apellido,
                        p.EscuelitaJugador1.Nombre,
                        p.EscuelitaJugador2.Nombre,
                        p.EtapaCategoria.Categoria.Nombre,
                        p.EtapaCategoriaLlave?.Categoria.Nombre ?? string.Empty);

                    if (!texto.Contains(queryNorm, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }

                return true;
            })
            .OrderBy(p => p.EtapaCategoria.Categoria.Orden)
            .ThenBy(p => p.Zona?.Nombre ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.PosicionEnZona ?? int.MaxValue)
            .ThenBy(p => p.Jugador1.Apellido, StringComparer.OrdinalIgnoreCase)
            .ToList();

            var items = filtradas.Select(p =>
            {
                var partidosPareja = partidos
                    .Where(m => m.Pareja1Id == p.Id || m.Pareja2Id == p.Id)
                    .OrderBy(m => m.FechaHoraProgramada ?? DateTimeOffset.MaxValue)
                    .ThenBy(m => m.InstanciaLlave.HasValue ? 1 : 0)
                    .ThenBy(m => m.InstanciaLlave ?? InstanciaLlave.Dieciseisavos)
                    .Select(m => MapearPartidoPublico(
                        m,
                        m.EtapaCategoria.Categoria.Nombre,
                        m.EtapaCategoria.Categoria.TipoFormato.ToString(),
                        m.Zona?.Nombre))
                    .ToList();

                return new PublicParejaBusquedaDto(
                    p.Id,
                    p.EtapaCategoriaId,
                    p.EtapaCategoria.Categoria.Nombre,
                    p.EtapaCategoriaLlave?.Categoria.Nombre,
                    p.Zona?.Nombre,
                    p.PosicionEnZona,
                    ZonaTablaHelper.FormatearNombrePareja(p),
                    p.EscuelitaJugador1.Nombre,
                    p.EscuelitaJugador2.Nombre,
                    partidosPareja);
            }).ToList();

            return new PublicBusquedaResultadoDto(
                string.IsNullOrWhiteSpace(queryNorm) ? null : queryNorm,
                items.Count,
                items);
        }, ct);

        return resultado ?? new PublicBusquedaResultadoDto(null, 0, []);
    }

    private static PublicPartidoDto MapearPartidoPublico(
        Partido p,
        string categoriaNombre,
        string tipoFormato,
        string? zonaNombre)
    {
        var sets = p.Sets
            .OrderBy(s => s.NumeroSet)
            .Select(s => new SetPartidoDto(
                s.NumeroSet,
                s.GamesPareja1,
                s.GamesPareja2,
                s.TiebreakPareja1,
                s.TiebreakPareja2,
                s.EsSuperTiebreak))
            .ToList();

        return new PublicPartidoDto(
            p.Id,
            p.EtapaCategoriaId,
            categoriaNombre,
            tipoFormato,
            p.ZonaId,
            zonaNombre,
            p.InstanciaLlave?.ToString(),
            p.OrdenEnLlave,
            p.EtiquetaOrigen1,
            p.EtiquetaOrigen2,
            p.InstanciaLlave.HasValue && LlaveHelper.EsBye(p),
            p.PartidoSiguienteId,
            p.SlotSiguiente,
            p.Pareja1Id,
            p.Pareja1 is null ? null : ZonaTablaHelper.FormatearNombrePareja(p.Pareja1),
            p.Pareja1 is null ? null : ZonaTablaHelper.FormatearEscuelitasPareja(p.Pareja1),
            p.Pareja2Id,
            p.Pareja2 is null ? null : ZonaTablaHelper.FormatearNombrePareja(p.Pareja2),
            p.Pareja2 is null ? null : ZonaTablaHelper.FormatearEscuelitasPareja(p.Pareja2),
            p.EtapaSedeJornada?.EtapaSedeId,
            p.EtapaSedeJornada?.EtapaSede?.NombreComplejo,
            p.EtapaSedeJornada?.EtapaSede?.Direccion,
            p.EtapaSedeJornada?.Fecha,
            p.NumeroCancha,
            p.FechaHoraProgramada,
            p.Estado.ToString(),
            p.ParejaGanadoraId,
            sets);
    }
}
