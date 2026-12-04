using Application.DTOs.Llaves;
using Application.DTOs.Zonas;
using Application.Exceptions;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Services;
using Domain.Services.Models;

namespace Application.Services.Helpers;

/// <summary>
/// Utilidades compartidas para convertir entre entidades de llave, nodos de dominio y DTOs.
/// </summary>
internal static class LlaveHelper
{
    public const string EtiquetaBye = "BYE";
    public const string EtiquetaPromovida = "[Promovida]";

    public static bool EsBye(Partido p) =>
        string.Equals(p.EtiquetaOrigen1, EtiquetaBye, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(p.EtiquetaOrigen2, EtiquetaBye, StringComparison.OrdinalIgnoreCase);

    public static List<ZonaClasificados> ConstruirZonasClasificados(
        EtapaCategoria ec,
        MarcadorService marcadorService,
        TablaZonaService tablaZonaService,
        bool excluirPromovidasExternas = true,
        IReadOnlyDictionary<Guid, IReadOnlyList<SetPartido>>? setsOverride = null)
    {
        var formato = ec.Categoria.TipoFormato;
        var resultado = new List<ZonaClasificados>(ec.Zonas.Count);

        foreach (var zona in ec.Zonas.OrderBy(z => z.Nombre, StringComparer.OrdinalIgnoreCase))
        {
            var (tabla, _) = ZonaTablaHelper.CalcularTabla(
                zona,
                formato,
                marcadorService,
                tablaZonaService,
                setsOverride: setsOverride);

            var filas = tabla.Filas;
            if (excluirPromovidasExternas)
            {
                var promovidasFuera = zona.Parejas
                    .Where(p => p.EtapaCategoriaLlaveId.HasValue && p.EtapaCategoriaLlaveId != ec.Id)
                    .Select(p => p.Id)
                    .ToHashSet();

                if (promovidasFuera.Count > 0)
                {
                    filas = filas.Where(f => !promovidasFuera.Contains(f.ParejaId)).ToList();
                }
            }

            resultado.Add(new ZonaClasificados(zona.Nombre, filas, tabla.ZonaCompleta));
        }

        return resultado;
    }

    public static Dictionary<string, Guid> ConstruirExtrasPromovidas(IReadOnlyList<Pareja> promovidas)
    {
        var extras = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        if (promovidas.Count == 1)
        {
            extras[EtiquetaPromovida] = promovidas[0].Id;
            return extras;
        }

        for (var i = 0; i < promovidas.Count; i++)
        {
            extras[$"[Promovida {i + 1}]"] = promovidas[i].Id;
        }

        return extras;
    }

    public static List<NodoLlave> ConvertirANodos(IEnumerable<Partido> partidosLlave)
    {
        return partidosLlave
            .Where(p => p.InstanciaLlave.HasValue)
            .OrderBy(p => p.InstanciaLlave!.Value)
            .ThenBy(p => p.OrdenEnLlave ?? 0)
            .Select(p => new NodoLlave(
                p.Id,
                p.InstanciaLlave!.Value,
                p.OrdenEnLlave ?? 1,
                p.EtiquetaOrigen1,
                p.EtiquetaOrigen2,
                p.PartidoSiguienteId,
                p.SlotSiguiente,
                p.Pareja1Id,
                p.Pareja2Id,
                p.Estado,
                p.ParejaGanadoraId))
            .ToList();
    }

    public static List<Partido> CrearEntidadesDesdeNodos(Guid etapaCategoriaId, IReadOnlyList<NodoLlave> nodos)
    {
        var partidos = new List<Partido>(nodos.Count);
        foreach (var nodo in nodos)
        {
            var partido = new Partido(
                nodo.NodoId,
                etapaCategoriaId,
                zonaId: null,
                instanciaLlave: nodo.Instancia,
                ordenEnLlave: nodo.Orden,
                etiquetaOrigen1: nodo.Etiqueta1,
                etiquetaOrigen2: nodo.Etiqueta2,
                partidoSiguienteId: nodo.PartidoSiguienteId,
                slotSiguiente: nodo.SlotSiguiente,
                pareja1Id: nodo.Pareja1Id,
                pareja2Id: nodo.Pareja2Id);

            if (nodo.GanadorId.HasValue)
            {
                partido.RegistrarEstadoResultado(nodo.Estado, nodo.GanadorId);
            }

            partidos.Add(partido);
        }

        return partidos;
    }

    public static int CalcularTamanoCuadro(IReadOnlyList<Partido> partidosLlave)
    {
        if (partidosLlave.Count == 0)
        {
            return 0;
        }

        var primera = partidosLlave.Min(p => p.InstanciaLlave!.Value);
        return primera switch
        {
            InstanciaLlave.Dieciseisavos => 32,
            InstanciaLlave.Octavos => 16,
            InstanciaLlave.Cuartos => 8,
            InstanciaLlave.Semifinal => 4,
            InstanciaLlave.Final => 2,
            _ => 2
        };
    }

    public static LlaveDetalleDto MapearLlaveDetalle(
        EtapaCategoria ec,
        IReadOnlyList<Partido>? overridePartidos = null,
        IReadOnlyDictionary<Guid, IReadOnlyList<SetPartido>>? setsOverride = null)
    {
        var partidosLlave = (overridePartidos ?? ec.Partidos)
            .Where(p => p.InstanciaLlave.HasValue)
            .OrderBy(p => p.InstanciaLlave!.Value)
            .ThenBy(p => p.OrdenEnLlave ?? 0)
            .ToList();

        var tamano = CalcularTamanoCuadro(partidosLlave);
        var cantidadByes = partidosLlave.Count(EsBye);

        var partidosDto = partidosLlave
            .Select(p => MapearPartidoLlaveDto(p, setsOverride))
            .ToList();

        return new LlaveDetalleDto(
            ec.Id,
            ec.Categoria.Nombre,
            ec.Categoria.TipoFormato.ToString(),
            ec.Estado.ToString(),
            tamano,
            cantidadByes,
            partidosDto);
    }

    public static PartidoLlaveDto MapearPartidoLlaveDto(
        Partido p,
        IReadOnlyDictionary<Guid, IReadOnlyList<SetPartido>>? setsOverride = null)
    {
        var sets = (setsOverride is not null && setsOverride.TryGetValue(p.Id, out var reemplazo)
            ? reemplazo
            : p.Sets)
            .OrderBy(s => s.NumeroSet)
            .Select(s => new SetPartidoDto(
                s.NumeroSet,
                s.GamesPareja1,
                s.GamesPareja2,
                s.TiebreakPareja1,
                s.TiebreakPareja2,
                s.EsSuperTiebreak))
            .ToList();

        return new PartidoLlaveDto(
            p.Id,
            p.EtapaCategoriaId,
            p.InstanciaLlave!.Value.ToString(),
            p.OrdenEnLlave ?? 0,
            p.EtiquetaOrigen1,
            p.EtiquetaOrigen2,
            EsBye(p),
            p.PartidoSiguienteId,
            p.SlotSiguiente,
            p.Pareja1Id,
            p.Pareja1 is null ? null : ZonaTablaHelper.FormatearNombrePareja(p.Pareja1),
            p.Pareja1 is null ? null : ZonaTablaHelper.FormatearEscuelitasPareja(p.Pareja1),
            p.Pareja2Id,
            p.Pareja2 is null ? null : ZonaTablaHelper.FormatearNombrePareja(p.Pareja2),
            p.Pareja2 is null ? null : ZonaTablaHelper.FormatearEscuelitasPareja(p.Pareja2),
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

    public static async Task<bool> ReResolverLlaveSiExisteAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        ILlaveRepository llaveRepo,
        LlavesService llavesService,
        MarcadorService marcadorService,
        TablaZonaService tablaZonaService,
        IReadOnlyDictionary<Guid, IReadOnlyList<SetPartido>>? setsOverride,
        CancellationToken ct)
    {
        var partidosLlave = await llaveRepo.GetTrackedPartidosLlaveAsync(etapaCategoriaId, ct);
        if (partidosLlave.Count == 0)
        {
            return false;
        }

        var ecCompleta = await llaveRepo.GetEtapaCategoriaParaLlaveAsync(etapaId, etapaCategoriaId, tracking: true, ct);
        if (ecCompleta is null)
        {
            return false;
        }

        var promovidas = await llaveRepo.GetParejasPromovidasHaciaCategoriaAsync(etapaCategoriaId, tracking: false, ct);
        var zonasClasificados = ConstruirZonasClasificados(
            ecCompleta,
            marcadorService,
            tablaZonaService,
            setsOverride: setsOverride);
        var extras = ConstruirExtrasPromovidas(promovidas);

        var nodos = ConvertirANodos(partidosLlave);
        LlaveResult resuelta;
        try
        {
            resuelta = llavesService.ResolverEtiquetas(nodos, zonasClasificados, extras);
        }
        catch (DomainException ex)
        {
            throw new ConflictException(ex.Message);
        }

        var porId = partidosLlave.ToDictionary(p => p.Id);
        foreach (var nodo in resuelta.Nodos)
        {
            var partido = porId[nodo.NodoId];
            if (partido.Estado != EstadoPartido.Programado &&
                (partido.Pareja1Id != nodo.Pareja1Id || partido.Pareja2Id != nodo.Pareja2Id))
            {
                throw new ConflictException(
                    "No se puede actualizar el resultado de zona porque un partido afectado en llaves ya fue disputado.");
            }

            if (partido.Pareja1Id != nodo.Pareja1Id ||
                partido.Pareja2Id != nodo.Pareja2Id ||
                partido.ParejaGanadoraId != nodo.GanadorId)
            {
                partido.AsignarParejas(nodo.Pareja1Id, nodo.Pareja2Id);
                partido.RegistrarEstadoResultado(partido.Estado, nodo.GanadorId, partido.Observacion);
            }
        }

        return true;
    }
}
