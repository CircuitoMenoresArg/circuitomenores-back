using Application.DTOs.Planillero;
using Application.DTOs.Zonas;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;
using Domain.Services.Models;

namespace Application.Services.Helpers;

/// <summary>
/// Utilidades compartidas para calcular tablas de posiciones desde entidades persistidas y mapear DTOs deportivos.
/// </summary>
internal static class ZonaTablaHelper
{
    public static (TablaZonaResult Result, TablaZonaDto Dto) CalcularTabla(
        Zona zona,
        TipoFormatoCategoria formato,
        MarcadorService marcadorService,
        TablaZonaService tablaZonaService,
        IReadOnlyList<Guid>? ordenManual = null,
        IReadOnlyDictionary<Guid, IReadOnlyList<SetPartido>>? setsOverride = null)
    {
        var parejasIds = zona.Parejas
            .OrderBy(p => p.CreatedAtUtc)
            .ThenBy(p => p.Id)
            .Select(p => p.Id)
            .ToList();

        var nombresPareja = zona.Parejas
            .ToDictionary(p => p.Id, FormatearNombrePareja);

        var partidosInput = new List<PartidoZonaInput>(zona.Partidos.Count);
        foreach (var p in zona.Partidos)
        {
            if (!p.Pareja1Id.HasValue || !p.Pareja2Id.HasValue)
            {
                continue;
            }

            if (p.Estado == EstadoPartido.Programado)
            {
                partidosInput.Add(new PartidoZonaInput(
                    p.Pareja1Id.Value,
                    p.Pareja2Id.Value,
                    EstadoPartido.Programado,
                    null,
                    0,
                    0,
                    0,
                    0));
                continue;
            }

            IReadOnlyList<SetInput>? setsInput = null;
            if (p.Estado != EstadoPartido.Walkover)
            {
                var sets = setsOverride is not null && setsOverride.TryGetValue(p.Id, out var reemplazo)
                    ? reemplazo
                    : p.Sets.ToList();

                setsInput = sets
                    .OrderBy(s => s.NumeroSet)
                    .Select(s => new SetInput(
                        s.NumeroSet,
                        s.GamesPareja1,
                        s.GamesPareja2,
                        s.TiebreakPareja1,
                        s.TiebreakPareja2,
                        s.EsSuperTiebreak))
                    .ToList();
            }

            var evaluado = marcadorService.Validar(
                formato,
                p.Estado,
                p.Pareja1Id.Value,
                p.Pareja2Id.Value,
                setsInput,
                p.ParejaGanadoraId);

            partidosInput.Add(new PartidoZonaInput(
                p.Pareja1Id.Value,
                p.Pareja2Id.Value,
                p.Estado,
                evaluado.GanadorId,
                evaluado.SetsP1,
                evaluado.SetsP2,
                evaluado.GamesP1,
                evaluado.GamesP2));
        }

        var ordenEfectivo = ordenManual;
        if (ordenEfectivo is null &&
            zona.DesempateManualAplicado &&
            zona.Parejas.Count > 0 &&
            zona.Parejas.All(p => p.PosicionEnZona.HasValue))
        {
            ordenEfectivo = zona.Parejas
                .OrderBy(p => p.PosicionEnZona!.Value)
                .Select(p => p.Id)
                .ToList();
        }

        var result = tablaZonaService.Calcular(parejasIds, partidosInput, ordenEfectivo);
        var filasDto = result.Filas
            .Select(f => new FilaTablaZonaDto(
                f.Posicion,
                f.ParejaId,
                nombresPareja.GetValueOrDefault(f.ParejaId, string.Empty),
                f.PJ,
                f.PG,
                f.PP,
                f.SF,
                f.SC,
                f.DifSets,
                f.GF,
                f.GC,
                f.DifGames,
                f.EmpatePendiente))
            .ToList();

        var dto = new TablaZonaDto(
            filasDto,
            result.ZonaCompleta,
            result.RequiereDesempate,
            result.GruposEmpatados);

        return (result, dto);
    }

    public static ZonaDetalleDto MapearZonaDetalle(
        Zona zona,
        TipoFormatoCategoria formato,
        MarcadorService marcadorService,
        TablaZonaService tablaZonaService)
    {
        var (_, tablaDto) = CalcularTabla(zona, formato, marcadorService, tablaZonaService);
        var posiciones = tablaDto.Filas.ToDictionary(f => f.ParejaId, f => (int?)f.Posicion);

        var parejasDto = zona.Parejas
            .OrderBy(p => posiciones.GetValueOrDefault(p.Id) ?? int.MaxValue)
            .ThenBy(p => p.CreatedAtUtc)
            .Select(p => new ParejaResumenZonaDto(
                p.Id,
                $"{p.Jugador1.Nombre} {p.Jugador1.Apellido}",
                p.EscuelitaJugador1.Nombre,
                $"{p.Jugador2.Nombre} {p.Jugador2.Apellido}",
                p.EscuelitaJugador2.Nombre,
                p.PosicionEnZona ?? posiciones.GetValueOrDefault(p.Id)))
            .ToList();

        var partidosDto = zona.Partidos
            .OrderBy(p => p.FechaHoraProgramada ?? DateTimeOffset.MaxValue)
            .ThenBy(p => p.NumeroCancha ?? int.MaxValue)
            .ThenBy(p => p.Id)
            .Select(p => MapearPartidoZonaDto(p))
            .ToList();

        return new ZonaDetalleDto(
            zona.Id,
            zona.EtapaCategoriaId,
            zona.Nombre,
            zona.Cerrada,
            zona.DesempateManualAplicado,
            zona.MotivoDesempateManual,
            zona.ConcurrencyToken,
            parejasDto,
            partidosDto,
            tablaDto);
    }

    public static PartidoZonaDto MapearPartidoZonaDto(
        Partido p,
        IReadOnlyList<SetPartido>? setsOverride = null)
    {
        var sets = (setsOverride ?? p.Sets)
            .OrderBy(s => s.NumeroSet)
            .Select(s => new SetPartidoDto(
                s.NumeroSet,
                s.GamesPareja1,
                s.GamesPareja2,
                s.TiebreakPareja1,
                s.TiebreakPareja2,
                s.EsSuperTiebreak))
            .ToList();

        return new PartidoZonaDto(
            p.Id,
            p.EtapaCategoriaId,
            p.ZonaId,
            p.Pareja1Id,
            p.Pareja1 is null ? null : FormatearNombrePareja(p.Pareja1),
            p.Pareja2Id,
            p.Pareja2 is null ? null : FormatearNombrePareja(p.Pareja2),
            p.EtapaSedeJornadaId,
            p.EtapaSedeJornada?.EtapaSede?.NombreComplejo,
            p.NumeroCancha,
            p.FechaHoraProgramada,
            p.Estado.ToString(),
            p.ParejaGanadoraId,
            p.Observacion,
            p.ConcurrencyToken,
            sets);
    }

    public static PartidoPlanilleroDto MapearPartidoPlanilleroDto(
        Partido p,
        IReadOnlyList<SetPartido>? setsOverride = null)
    {
        var esZonaEditable = !p.InstanciaLlave.HasValue
            && p.ZonaId.HasValue
            && p.Zona is not null
            && !p.Zona.Cerrada
            && p.EtapaCategoria.Estado != EstadoEtapaCategoria.Finalizada;

        var esLlaveDomingoEditable = p.InstanciaLlave.HasValue
            && !p.ZonaId.HasValue
            && p.EtapaSedeJornada is not null
            && p.EtapaSedeJornada.TipoJornada == TipoJornada.DomingoLlaves
            && !LlaveHelper.EsBye(p)
            && p.EtapaCategoria.Estado != EstadoEtapaCategoria.Finalizada;

        var puedeEditar = p.EtapaSedeJornada is not null
            && !p.EtapaSedeJornada.Cerrada
            && p.EtapaCategoria.Etapa?.Estado != EstadoEtapa.Finalizada
            && p.Pareja1Id.HasValue
            && p.Pareja2Id.HasValue
            && (esZonaEditable || esLlaveDomingoEditable);

        var sets = (setsOverride ?? p.Sets)
            .OrderBy(s => s.NumeroSet)
            .Select(s => new SetPartidoDto(
                s.NumeroSet,
                s.GamesPareja1,
                s.GamesPareja2,
                s.TiebreakPareja1,
                s.TiebreakPareja2,
                s.EsSuperTiebreak))
            .ToList();

        return new PartidoPlanilleroDto(
            p.Id,
            p.EtapaCategoriaId,
            p.EtapaCategoria.Categoria.Nombre,
            p.EtapaCategoria.Categoria.TipoFormato.ToString(),
            p.ZonaId,
            p.Zona?.Nombre,
            p.Pareja1Id,
            p.Pareja1 is null ? null : FormatearNombrePareja(p.Pareja1),
            p.Pareja1 is null ? null : FormatearEscuelitasPareja(p.Pareja1),
            p.Pareja2Id,
            p.Pareja2 is null ? null : FormatearNombrePareja(p.Pareja2),
            p.Pareja2 is null ? null : FormatearEscuelitasPareja(p.Pareja2),
            p.EtapaSedeJornadaId!.Value,
            p.EtapaSedeJornada!.Fecha,
            p.NumeroCancha,
            p.FechaHoraProgramada,
            p.Estado.ToString(),
            p.ParejaGanadoraId,
            p.Observacion,
            puedeEditar,
            p.ConcurrencyToken,
            sets,
            p.InstanciaLlave?.ToString());
    }

    public static string FormatearNombrePareja(Pareja p) =>
        $"{p.Jugador1.Nombre} {p.Jugador1.Apellido} / {p.Jugador2.Nombre} {p.Jugador2.Apellido}";

    public static string FormatearEscuelitasPareja(Pareja p) =>
        p.EscuelitaJugador1Id == p.EscuelitaJugador2Id
            ? p.EscuelitaJugador1.Nombre
            : $"{p.EscuelitaJugador1.Nombre} / {p.EscuelitaJugador2.Nombre}";
}
