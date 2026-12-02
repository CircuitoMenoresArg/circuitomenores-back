using System.Text.RegularExpressions;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Services.Models;

namespace Domain.Services;

/// <summary>
/// Genera plantillas de llaves híbridas, resuelve etiquetas, propaga ganadores y gestiona promociones.
/// </summary>
public sealed partial class LlavesService
{
    private const string EtiquetaBye = "BYE";
    private const string EtiquetaPromovida = "[Promovida]";

    public LlaveResult GenerarPlantilla(
        IReadOnlyList<string> nombresZonas,
        IReadOnlyList<int> parejasPorZona,
        OpcionesLlave opciones)
    {
        if (nombresZonas is null || parejasPorZona is null || nombresZonas.Count == 0 || nombresZonas.Count != parejasPorZona.Count)
        {
            throw new DomainException("Las zonas y cantidades de parejas deben coincidir y no estar vacías.");
        }

        var cupos = ObtenerCuposPorZona(opciones);
        var clasificados = ConstruirClasificadosDesdePlantilla(nombresZonas, parejasPorZona, cupos);
        return ConstruirCuadro(clasificados);
    }

    public LlaveResult ResolverEtiquetas(
        IReadOnlyList<NodoLlave> nodos,
        IReadOnlyList<ZonaClasificados> zonas,
        IReadOnlyDictionary<string, Guid>? extras = null)
    {
        if (nodos is null || nodos.Count == 0)
        {
            throw new DomainException("La llave no contiene partidos.");
        }

        var mapaZonas = zonas.ToDictionary(z => z.NombreZona.Trim(), StringComparer.OrdinalIgnoreCase);
        var mejoresPrimeros = RankingMejoresPrimeros(zonas);

        var actualizados = nodos.ToDictionary(n => n.NodoId);
        var ordenados = nodos.OrderBy(n => n.Instancia).ThenBy(n => n.Orden).ToList();

        foreach (var nodo in ordenados)
        {
            var actual = actualizados[nodo.NodoId];
            var p1 = ResolverEtiqueta(actual.Etiqueta1, mapaZonas, mejoresPrimeros, extras) ?? actual.Pareja1Id;
            var p2 = ResolverEtiqueta(actual.Etiqueta2, mapaZonas, mejoresPrimeros, extras) ?? actual.Pareja2Id;

            if (actual.Etiqueta1 == EtiquetaBye) p1 = null;
            if (actual.Etiqueta2 == EtiquetaBye) p2 = null;

            actual = actual with { Pareja1Id = p1, Pareja2Id = p2 };

            if (EsMatchBye(actual))
            {
                var ganadorBye = actual.Pareja1Id ?? actual.Pareja2Id;
                actual = actual with { GanadorId = ganadorBye };
                actualizados[actual.NodoId] = actual;

                if (ganadorBye.HasValue && actual.PartidoSiguienteId.HasValue && actual.SlotSiguiente.HasValue)
                {
                    var sig = actualizados[actual.PartidoSiguienteId.Value];
                    var prev = actual.SlotSiguiente.Value == 1 ? sig.Pareja1Id : sig.Pareja2Id;
                    if (sig.Estado != EstadoPartido.Programado && prev.HasValue && prev != ganadorBye)
                    {
                        throw new DomainException(
                            "El partido siguiente en la llave ya tiene resultado cargado y no puede sobrescribirse automáticamente.");
                    }

                    actualizados[actual.PartidoSiguienteId.Value] = AsignarSlot(
                        sig,
                        actual.SlotSiguiente.Value,
                        ganadorBye.Value);
                }
            }
            else
            {
                actualizados[actual.NodoId] = actual;
            }
        }

        var resultadoNodos = ordenados.Select(n => actualizados[n.NodoId]).ToList();
        var tamano = CalcularTamanoDesdeNodos(resultadoNodos);
        var byes = resultadoNodos.Count(EsMatchBye);
        return new LlaveResult(tamano, byes, resultadoNodos);
    }

    public CorreccionResult PropagarGanador(
        IReadOnlyList<NodoLlave> nodos,
        Guid nodoId,
        Guid ganadorId,
        EstadoPartido estado = EstadoPartido.Finalizado,
        bool forzarReset = false)
    {
        if (nodos is null || nodos.Count == 0)
        {
            throw new DomainException("La llave no contiene partidos.");
        }

        if (estado == EstadoPartido.Programado)
        {
            throw new DomainException("Para propagar un ganador el estado no puede ser Programado.");
        }

        var mapa = nodos.ToDictionary(n => n.NodoId);
        if (!mapa.TryGetValue(nodoId, out var origen))
        {
            throw new DomainException("No existe el partido indicado dentro de la llave.");
        }

        if (!origen.Pareja1Id.HasValue || !origen.Pareja2Id.HasValue)
        {
            throw new DomainException("El partido debe tener ambas parejas definidas para cargar resultado.");
        }

        if (ganadorId != origen.Pareja1Id && ganadorId != origen.Pareja2Id)
        {
            throw new DomainException("La pareja ganadora no participa en el partido.");
        }

        var afectados = new List<Guid> { nodoId };
        var reseteados = new List<Guid>();

        mapa[nodoId] = origen with { Estado = estado, GanadorId = ganadorId };

        Guid? siguienteId = origen.PartidoSiguienteId;
        int? slotSiguiente = origen.SlotSiguiente;
        Guid? parejaAvanza = ganadorId;

        while (siguienteId.HasValue && slotSiguiente.HasValue)
        {
            var next = mapa[siguienteId.Value];
            var parejaAnterior = slotSiguiente.Value == 1 ? next.Pareja1Id : next.Pareja2Id;

            if (parejaAnterior == parejaAvanza)
            {
                break;
            }

            if (next.Estado != EstadoPartido.Programado)
            {
                if (!forzarReset)
                {
                    throw new DomainException(
                        "El partido siguiente en la llave ya tiene resultado cargado. Confirmá el recálculo forzado para resetear la ronda.");
                }

                next = AsignarSlot(next, slotSiguiente.Value, parejaAvanza) with
                {
                    Estado = EstadoPartido.Programado,
                    GanadorId = null
                };
                mapa[next.NodoId] = next;
                afectados.Add(next.NodoId);
                reseteados.Add(next.NodoId);

                siguienteId = next.PartidoSiguienteId;
                slotSiguiente = next.SlotSiguiente;
                parejaAvanza = null;
                continue;
            }

            next = AsignarSlot(next, slotSiguiente.Value, parejaAvanza);
            mapa[next.NodoId] = next;
            afectados.Add(next.NodoId);
            break;
        }

        var ordenados = nodos.Select(n => mapa[n.NodoId]).ToList();
        return new CorreccionResult(ordenados, afectados, reseteados);
    }

    public PromocionResult PromoverPareja(
        Guid parejaId,
        TipoFormatoCategoria formatoOrigen,
        IReadOnlyList<ZonaClasificados> zonasOrigen,
        OpcionesLlave opcionesOrigen,
        IReadOnlyList<ZonaClasificados> zonasDestino,
        OpcionesLlave opcionesDestino,
        IReadOnlyList<NodoLlave>? llaveOrigenActual = null,
        IReadOnlyList<NodoLlave>? llaveDestinoActual = null)
    {
        if (parejaId == Guid.Empty)
        {
            throw new DomainException("El identificador de la pareja promovida es obligatorio.");
        }

        if (formatoOrigen == TipoFormatoCategoria.Competencia6Games)
        {
            throw new DomainException("En categorías Competencia no se permiten promociones; el cuadro queda fijo.");
        }

        ValidarLlaveSinResultadosReales(llaveOrigenActual, "origen");
        ValidarLlaveSinResultadosReales(llaveDestinoActual, "destino");

        var existeEnOrigen = zonasOrigen.Any(z => z.Filas.Any(f => f.ParejaId == parejaId));
        if (!existeEnOrigen)
        {
            throw new DomainException("La pareja a promover no pertenece a las zonas de origen.");
        }

        var llaveOrigen = ConstruirYResolverConAjuste(
            zonasOrigen,
            opcionesOrigen,
            excluirParejaId: parejaId,
            parejaAgregada: null);

        var llaveDestino = ConstruirYResolverConAjuste(
            zonasDestino,
            opcionesDestino,
            excluirParejaId: null,
            parejaAgregada: (EtiquetaPromovida, parejaId));

        return new PromocionResult(llaveOrigen, llaveDestino);
    }

    private LlaveResult ConstruirYResolverConAjuste(
        IReadOnlyList<ZonaClasificados> zonas,
        OpcionesLlave opciones,
        Guid? excluirParejaId,
        (string Etiqueta, Guid ParejaId)? parejaAgregada)
    {
        var cupos = ObtenerCuposPorZona(opciones);
        var items = new List<ClasificadoItem>();
        var extras = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);

        var filasPorZona = zonas.Select(z =>
        {
            var filtradas = excluirParejaId.HasValue
                ? z.Filas.Where(f => f.ParejaId != excluirParejaId.Value).ToList()
                : z.Filas.ToList();

            var limite = cupos ?? filtradas.Count;
            if (!opciones.SubirSiguiente && cupos.HasValue && excluirParejaId.HasValue &&
                z.Filas.Take(cupos.Value).Any(f => f.ParejaId == excluirParejaId.Value))
            {
                limite = Math.Max(0, cupos.Value - 1);
            }

            return (z.NombreZona, z.ZonaCompleta, Tomadas: filtradas.Take(limite).ToList());
        }).ToList();

        var maxPos = filasPorZona.Count == 0 ? 0 : filasPorZona.Max(x => x.Tomadas.Count);
        for (var pos = 1; pos <= maxPos; pos++)
        {
            foreach (var z in filasPorZona)
            {
                if (pos <= z.Tomadas.Count)
                {
                    var fila = z.Tomadas[pos - 1];
                    var etiqueta = $"[{pos}° {z.NombreZona}]";
                    items.Add(new ClasificadoItem(pos, z.NombreZona, etiqueta));
                    if (z.ZonaCompleta)
                    {
                        extras[etiqueta] = fila.ParejaId;
                    }
                }
            }
        }

        if (parejaAgregada.HasValue)
        {
            items.Add(new ClasificadoItem(maxPos + 1, "__PROM__", parejaAgregada.Value.Etiqueta));
            extras[parejaAgregada.Value.Etiqueta] = parejaAgregada.Value.ParejaId;
        }

        var plantilla = ConstruirCuadro(items);
        return ResolverEtiquetas(plantilla.Nodos, zonas, extras);
    }

    private static int? ObtenerCuposPorZona(OpcionesLlave opciones)
    {
        if (opciones.CuposPorZona.HasValue)
        {
            if (opciones.CuposPorZona.Value <= 0)
            {
                throw new DomainException("Los cupos por zona deben ser mayores a cero.");
            }

            return opciones.CuposPorZona.Value;
        }

        return opciones.Formato == TipoFormatoCategoria.Competencia6Games ? 2 : null;
    }

    private static List<ClasificadoItem> ConstruirClasificadosDesdePlantilla(
        IReadOnlyList<string> nombresZonas,
        IReadOnlyList<int> parejasPorZona,
        int? cupos)
    {
        var items = new List<ClasificadoItem>();
        var maxPos = 0;
        var cuposPorZona = new List<int>(nombresZonas.Count);

        for (var i = 0; i < nombresZonas.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(nombresZonas[i]) || parejasPorZona[i] <= 0)
            {
                throw new DomainException("Cada zona debe tener nombre válido y al menos una pareja.");
            }

            var cantidad = cupos.HasValue ? Math.Min(cupos.Value, parejasPorZona[i]) : parejasPorZona[i];
            cuposPorZona.Add(cantidad);
            if (cantidad > maxPos)
            {
                maxPos = cantidad;
            }
        }

        for (var pos = 1; pos <= maxPos; pos++)
        {
            for (var z = 0; z < nombresZonas.Count; z++)
            {
                if (pos <= cuposPorZona[z])
                {
                    var zona = nombresZonas[z].Trim();
                    items.Add(new ClasificadoItem(pos, zona, $"[{pos}° {zona}]"));
                }
            }
        }

        return items;
    }

    private static LlaveResult ConstruirCuadro(List<ClasificadoItem> clasificados)
    {
        var total = clasificados.Count;
        if (total is < 2 or > 32)
        {
            throw new DomainException("El cuadro de llaves soporta entre 2 y 32 parejas.");
        }

        var tamano = 2;
        while (tamano < total)
        {
            tamano *= 2;
        }

        var ordenSemillas = GenerarOrdenSemillas(tamano);
        var paresRonda1 = new List<(ClasificadoItem? A, ClasificadoItem? B)>(tamano / 2);

        for (var i = 0; i < ordenSemillas.Count; i += 2)
        {
            var s1 = ordenSemillas[i];
            var s2 = ordenSemillas[i + 1];
            var a = s1 <= total ? clasificados[s1 - 1] : null;
            var b = s2 <= total ? clasificados[s2 - 1] : null;
            paresRonda1.Add((a, b));
        }

        EvitarCrucesMismaZona(paresRonda1);

        var rondas = CrearArbolRondas(tamano, paresRonda1);
        var byes = tamano - total;
        return new LlaveResult(tamano, byes, rondas);
    }

    private static List<int> GenerarOrdenSemillas(int tamano)
    {
        var orden = new List<int> { 1, 2 };
        while (orden.Count < tamano)
        {
            var siguiente = orden.Count * 2 + 1;
            var expandido = new List<int>(orden.Count * 2);
            for (var i = 0; i < orden.Count; i++)
            {
                if (i % 2 == 0)
                {
                    expandido.Add(orden[i]);
                    expandido.Add(siguiente - orden[i]);
                }
                else
                {
                    expandido.Add(siguiente - orden[i]);
                    expandido.Add(orden[i]);
                }
            }

            orden = expandido;
        }

        return orden;
    }

    private static void EvitarCrucesMismaZona(List<(ClasificadoItem? A, ClasificadoItem? B)> pares)
    {
        for (var i = 0; i < pares.Count; i++)
        {
            var (a, b) = pares[i];
            if (a is null || b is null || !string.Equals(a.Zona, b.Zona, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            for (var j = 0; j < pares.Count; j++)
            {
                if (i == j) continue;
                var (c, d) = pares[j];
                if (c is null || d is null) continue;

                // Intentar intercambiar B con D si resuelve ambos cruces sin juntar misma zona.
                if (!string.Equals(a.Zona, d.Zona, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(c.Zona, b.Zona, StringComparison.OrdinalIgnoreCase))
                {
                    pares[i] = (a, d);
                    pares[j] = (c, b);
                    break;
                }
            }
        }
    }

    private static List<NodoLlave> CrearArbolRondas(
        int tamano,
        List<(ClasificadoItem? A, ClasificadoItem? B)> paresRonda1)
    {
        var instanciaInicial = InstanciaPorTamano(tamano);
        var rondas = new List<List<NodoLlave>>();

        // Primero instanciamos IDs por ronda de atrás hacia adelante para enlazar PartidoSiguienteId.
        var capasIds = new List<(InstanciaLlave Instancia, List<Guid> Ids)>();
        var conteo = 1;
        for (var inst = InstanciaLlave.Final; inst >= instanciaInicial; inst--)
        {
            var ids = Enumerable.Range(0, conteo).Select(_ => Guid.NewGuid()).ToList();
            capasIds.Add((inst, ids));
            conteo *= 2;
        }

        capasIds.Reverse(); // Ahora va desde primera ronda hasta Final.

        for (var c = 0; c < capasIds.Count; c++)
        {
            var (inst, ids) = capasIds[c];
            var siguienteCapa = c + 1 < capasIds.Count ? capasIds[c + 1].Ids : null;
            var nodosCapa = new List<NodoLlave>(ids.Count);

            for (var i = 0; i < ids.Count; i++)
            {
                Guid? sigId = siguienteCapa is not null ? siguienteCapa[i / 2] : null;
                int? slotSig = siguienteCapa is not null ? (i % 2) + 1 : null;

                string? etq1 = c == 0 ? (paresRonda1[i].A?.Etiqueta ?? EtiquetaBye) : null;
                string? etq2 = c == 0 ? (paresRonda1[i].B?.Etiqueta ?? EtiquetaBye) : null;

                nodosCapa.Add(new NodoLlave(
                    ids[i],
                    inst,
                    i + 1,
                    etq1,
                    etq2,
                    sigId,
                    slotSig,
                    null,
                    null));
            }

            rondas.Add(nodosCapa);
        }

        return rondas.SelectMany(r => r).ToList();
    }

    private static InstanciaLlave InstanciaPorTamano(int tamano) => tamano switch
    {
        32 => InstanciaLlave.Dieciseisavos,
        16 => InstanciaLlave.Octavos,
        8 => InstanciaLlave.Cuartos,
        4 => InstanciaLlave.Semifinal,
        2 => InstanciaLlave.Final,
        _ => throw new DomainException("Tamaño de cuadro no soportado.")
    };

    private static int CalcularTamanoDesdeNodos(IReadOnlyList<NodoLlave> nodos)
    {
        var primera = nodos.Min(n => n.Instancia);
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

    private static List<Guid> RankingMejoresPrimeros(IReadOnlyList<ZonaClasificados> zonas)
    {
        if (zonas.Count == 0 || zonas.Any(z => !z.ZonaCompleta || z.Filas.Count == 0))
        {
            return [];
        }

        // Normalizamos por partidos jugados para comparar de forma justa zonas de 3 vs 4 parejas.
        return zonas
            .Select(z => z.Filas[0])
            .OrderByDescending(f => f.PJ > 0 ? (double)f.PG / f.PJ : 0)
            .ThenByDescending(f => f.PJ > 0 ? (double)f.DifSets / f.PJ : 0)
            .ThenByDescending(f => f.PJ > 0 ? (double)f.DifGames / f.PJ : 0)
            .ThenByDescending(f => f.PJ > 0 ? (double)f.GF / f.PJ : 0)
            .ThenBy(f => f.ParejaId)
            .Select(f => f.ParejaId)
            .ToList();
    }

    private static Guid? ResolverEtiqueta(
        string? etiqueta,
        Dictionary<string, ZonaClasificados> mapaZonas,
        List<Guid> mejoresPrimeros,
        IReadOnlyDictionary<string, Guid>? extras)
    {
        if (string.IsNullOrWhiteSpace(etiqueta) || etiqueta == EtiquetaBye)
        {
            return null;
        }

        if (extras is not null && extras.TryGetValue(etiqueta, out var parejaExtra))
        {
            return parejaExtra;
        }

        var matchMejor = RegexMejorPrimero().Match(etiqueta);
        if (matchMejor.Success)
        {
            var indice = matchMejor.Groups[1].Success ? int.Parse(matchMejor.Groups[1].Value) - 1 : 0;
            return indice >= 0 && indice < mejoresPrimeros.Count ? mejoresPrimeros[indice] : null;
        }

        var matchZona = RegexPosicionZona().Match(etiqueta);
        if (matchZona.Success)
        {
            var pos = int.Parse(matchZona.Groups[1].Value);
            var nombreZona = matchZona.Groups[2].Value.Trim();

            if (mapaZonas.TryGetValue(nombreZona, out var zona) && zona.ZonaCompleta && pos >= 1 && pos <= zona.Filas.Count)
            {
                return zona.Filas[pos - 1].ParejaId;
            }
        }

        return null;
    }

    private static bool EsMatchBye(NodoLlave nodo)
    {
        return string.Equals(nodo.Etiqueta1, EtiquetaBye, StringComparison.OrdinalIgnoreCase)
            || string.Equals(nodo.Etiqueta2, EtiquetaBye, StringComparison.OrdinalIgnoreCase);
    }

    private static NodoLlave AsignarSlot(NodoLlave nodo, int slot, Guid? parejaId)
    {
        return slot == 1
            ? nodo with { Pareja1Id = parejaId }
            : nodo with { Pareja2Id = parejaId };
    }

    private static void ValidarLlaveSinResultadosReales(IReadOnlyList<NodoLlave>? nodos, string nombre)
    {
        if (nodos is null)
        {
            return;
        }

        if (nodos.Any(n => n.Estado != EstadoPartido.Programado && !EsMatchBye(n)))
        {
            throw new DomainException($"La llave de {nombre} ya tiene partidos disputados y no admite promoción.");
        }
    }

    private sealed record ClasificadoItem(int Posicion, string Zona, string Etiqueta);

    [GeneratedRegex(@"^\[(\d+)°\s+(.+)\]$")]
    private static partial Regex RegexPosicionZona();

    [GeneratedRegex(@"^\[(?:(\d+)°\s+)?Mejor\s+1°\]$", RegexOptions.IgnoreCase)]
    private static partial Regex RegexMejorPrimero();
}
