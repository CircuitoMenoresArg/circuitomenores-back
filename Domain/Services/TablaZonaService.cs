using Domain.Enums;
using Domain.Exceptions;
using Domain.Services.Models;

namespace Domain.Services;

/// <summary>
/// Calcula la tabla de posiciones de una zona aplicando estrictamente los 6 criterios de desempate.
/// </summary>
public sealed class TablaZonaService
{
    public TablaZonaResult Calcular(
        IReadOnlyList<Guid> parejasIds,
        IReadOnlyList<PartidoZonaInput> partidos,
        IReadOnlyList<Guid>? ordenManual = null)
    {
        ValidarEntradas(parejasIds, partidos, ordenManual);

        var stats = parejasIds.ToDictionary(id => id, id => new StatsPareja(id));
        var jugados = new List<PartidoZonaInput>();

        foreach (var p in partidos)
        {
            if (p.Estado == EstadoPartido.Programado)
            {
                continue;
            }

            jugados.Add(p);
            RegistrarPartido(stats, p);
        }

        var manualIndex = ConstruirIndiceManual(ordenManual);
        var empatados = new List<IReadOnlyList<Guid>>();
        var ordenadas = ResolverPorCriterio(stats.Values.ToList(), jugados, manualIndex, empatados, 1);

        var filas = ordenadas
            .Select((s, idx) => new FilaTablaZona(
                idx + 1,
                s.ParejaId,
                s.PJ,
                s.PG,
                s.PP,
                s.SF,
                s.SC,
                s.DifSets,
                s.GF,
                s.GC,
                s.DifGames,
                s.EmpatePendiente))
            .ToList();

        var zonaCompleta = partidos.Count > 0 && partidos.All(p => p.Estado != EstadoPartido.Programado);
        return new TablaZonaResult(filas, zonaCompleta, empatados.Count > 0, empatados);
    }

    private static void ValidarEntradas(
        IReadOnlyList<Guid> parejasIds,
        IReadOnlyList<PartidoZonaInput> partidos,
        IReadOnlyList<Guid>? ordenManual)
    {
        if (parejasIds is null || parejasIds.Count < 2)
        {
            throw new DomainException("Una zona debe tener al menos 2 parejas.");
        }

        var setParejas = new HashSet<Guid>();
        foreach (var id in parejasIds)
        {
            if (id == Guid.Empty || !setParejas.Add(id))
            {
                throw new DomainException("Las parejas de la zona deben ser válidas y únicas.");
            }
        }

        if (partidos is null)
        {
            throw new DomainException("La lista de partidos es obligatoria.");
        }

        foreach (var p in partidos)
        {
            if (!setParejas.Contains(p.Pareja1Id) || !setParejas.Contains(p.Pareja2Id) || p.Pareja1Id == p.Pareja2Id)
            {
                throw new DomainException("Todo partido debe enfrentar a dos parejas distintas de la zona.");
            }

            if (p.Estado != EstadoPartido.Programado && p.GanadorId != p.Pareja1Id && p.GanadorId != p.Pareja2Id)
            {
                throw new DomainException("Todo partido jugado debe indicar una pareja ganadora válida.");
            }
        }

        if (ordenManual is not null)
        {
            var setManual = new HashSet<Guid>();
            foreach (var id in ordenManual)
            {
                if (id == Guid.Empty || !setManual.Add(id))
                {
                    throw new DomainException("El orden manual contiene identificadores inválidos o duplicados.");
                }
            }
        }
    }

    private static void RegistrarPartido(Dictionary<Guid, StatsPareja> stats, PartidoZonaInput p)
    {
        var s1 = stats[p.Pareja1Id];
        var s2 = stats[p.Pareja2Id];

        s1.PJ++;
        s2.PJ++;
        if (p.GanadorId == p.Pareja1Id)
        {
            s1.PG++;
            s2.PP++;
        }
        else
        {
            s2.PG++;
            s1.PP++;
        }

        s1.SF += p.SetsP1;
        s1.SC += p.SetsP2;
        s2.SF += p.SetsP2;
        s2.SC += p.SetsP1;

        s1.GF += p.GamesP1;
        s1.GC += p.GamesP2;
        s2.GF += p.GamesP2;
        s2.GC += p.GamesP1;
    }

    private static Dictionary<Guid, int>? ConstruirIndiceManual(IReadOnlyList<Guid>? ordenManual)
    {
        if (ordenManual is null || ordenManual.Count == 0)
        {
            return null;
        }

        var dict = new Dictionary<Guid, int>(ordenManual.Count);
        for (var i = 0; i < ordenManual.Count; i++)
        {
            dict[ordenManual[i]] = i;
        }

        return dict;
    }

    private static List<StatsPareja> ResolverPorCriterio(
        List<StatsPareja> grupo,
        IReadOnlyList<PartidoZonaInput> jugados,
        Dictionary<Guid, int>? manualIndex,
        List<IReadOnlyList<Guid>> empatados,
        int nivel)
    {
        if (grupo.Count <= 1)
        {
            return grupo;
        }

        return nivel switch
        {
            1 => ParticionarPorClave(grupo, s => s.PG, jugados, manualIndex, empatados, 2),
            2 => ParticionarPorClave(grupo, s => s.DifSets, jugados, manualIndex, empatados, 3),
            3 => ParticionarPorClave(grupo, s => s.DifGames, jugados, manualIndex, empatados, 4),
            4 => ResolverEnfrentamientoDirecto(grupo, jugados, manualIndex, empatados),
            5 => ParticionarPorClave(grupo, s => s.GF, jugados, manualIndex, empatados, 6),
            _ => ResolverManual(grupo, manualIndex, empatados)
        };
    }

    private static List<StatsPareja> ParticionarPorClave(
        List<StatsPareja> grupo,
        Func<StatsPareja, int> selector,
        IReadOnlyList<PartidoZonaInput> jugados,
        Dictionary<Guid, int>? manualIndex,
        List<IReadOnlyList<Guid>> empatados,
        int siguienteNivel)
    {
        var resultado = new List<StatsPareja>(grupo.Count);
        foreach (var bucket in grupo.GroupBy(selector).OrderByDescending(g => g.Key))
        {
            var subgrupo = bucket.ToList();
            resultado.AddRange(ResolverPorCriterio(subgrupo, jugados, manualIndex, empatados, siguienteNivel));
        }

        return resultado;
    }

    private static List<StatsPareja> ResolverEnfrentamientoDirecto(
        List<StatsPareja> grupo,
        IReadOnlyList<PartidoZonaInput> jugados,
        Dictionary<Guid, int>? manualIndex,
        List<IReadOnlyList<Guid>> empatados)
    {
        var idsGrupo = grupo.Select(s => s.ParejaId).ToHashSet();
        var cruces = jugados
            .Where(p => idsGrupo.Contains(p.Pareja1Id) && idsGrupo.Contains(p.Pareja2Id))
            .ToList();

        if (!SeCruzaronTodas(idsGrupo, cruces))
        {
            return ResolverPorCriterio(grupo, jugados, manualIndex, empatados, 5);
        }

        var mini = idsGrupo.ToDictionary(id => id, id => new StatsPareja(id));
        foreach (var p in cruces)
        {
            RegistrarPartido(mini, p);
        }

        // Ordena la minitabla por PG -> DifSets -> DifGames dentro de los cruces directos.
        var gruposMini = grupo
            .GroupBy(s => (mini[s.ParejaId].PG, mini[s.ParejaId].DifSets, mini[s.ParejaId].DifGames))
            .OrderByDescending(g => g.Key.PG)
            .ThenByDescending(g => g.Key.DifSets)
            .ThenByDescending(g => g.Key.DifGames)
            .ToList();

        if (gruposMini.Count == 1)
        {
            // Empate absoluto en minitabla (ej. triple empate circular): pasa a GF total en zona.
            return ResolverPorCriterio(grupo, jugados, manualIndex, empatados, 5);
        }

        var resultado = new List<StatsPareja>(grupo.Count);
        foreach (var bucket in gruposMini)
        {
            var subgrupo = bucket.ToList();
            var siguiente = subgrupo.Count >= 2 ? 4 : 5;
            resultado.AddRange(ResolverPorCriterio(subgrupo, jugados, manualIndex, empatados, siguiente));
        }

        return resultado;
    }

    private static bool SeCruzaronTodas(HashSet<Guid> idsGrupo, List<PartidoZonaInput> cruces)
    {
        var pares = new HashSet<(Guid, Guid)>();
        foreach (var p in cruces)
        {
            var par = p.Pareja1Id.CompareTo(p.Pareja2Id) < 0
                ? (p.Pareja1Id, p.Pareja2Id)
                : (p.Pareja2Id, p.Pareja1Id);
            pares.Add(par);
        }

        var n = idsGrupo.Count;
        var necesarios = n * (n - 1) / 2;
        return pares.Count >= necesarios;
    }

    private static List<StatsPareja> ResolverManual(
        List<StatsPareja> grupo,
        Dictionary<Guid, int>? manualIndex,
        List<IReadOnlyList<Guid>> empatados)
    {
        if (manualIndex is not null && grupo.All(s => manualIndex.ContainsKey(s.ParejaId)))
        {
            return grupo.OrderBy(s => manualIndex[s.ParejaId]).ToList();
        }

        var ordenDeterministico = grupo.OrderBy(s => s.ParejaId).ToList();
        foreach (var s in ordenDeterministico)
        {
            s.EmpatePendiente = true;
        }

        empatados.Add(ordenDeterministico.Select(s => s.ParejaId).ToList());
        return ordenDeterministico;
    }

    private sealed class StatsPareja(Guid parejaId)
    {
        public Guid ParejaId { get; } = parejaId;
        public int PJ { get; set; }
        public int PG { get; set; }
        public int PP { get; set; }
        public int SF { get; set; }
        public int SC { get; set; }
        public int DifSets => SF - SC;
        public int GF { get; set; }
        public int GC { get; set; }
        public int DifGames => GF - GC;
        public bool EmpatePendiente { get; set; }
    }
}
