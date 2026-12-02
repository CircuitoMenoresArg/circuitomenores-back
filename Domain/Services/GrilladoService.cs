using Domain.Exceptions;
using Domain.Services.Models;

namespace Domain.Services;

/// <summary>
/// Asigna canchas y horarios por jornada respetando turnos, break de almuerzo y descanso entre partidos.
/// </summary>
public sealed class GrilladoService
{
    private static readonly TimeSpan OffsetArgentina = TimeSpan.FromHours(-3);

    public GrilladoResult Generar(
        IReadOnlyList<JornadaInput> jornadas,
        IReadOnlyList<PartidoGrillaInput> partidos,
        IReadOnlyList<TurnoAsignado>? fijos = null,
        OpcionesGrilla? opciones = null)
    {
        var opts = opciones ?? new OpcionesGrilla();
        ValidarEntradas(jornadas, partidos, opts);

        var offset = opts.OffsetHorario ?? OffsetArgentina;
        var canchasOcupadas = new Dictionary<(Guid JornadaId, int Cancha), List<(DateTimeOffset Inicio, DateTimeOffset Fin)>>();
        var parejasOcupadas = new Dictionary<Guid, List<(DateTimeOffset Inicio, DateTimeOffset Fin)>>();
        var partidosFijos = new HashSet<Guid>();

        if (fijos is not null)
        {
            foreach (var f in fijos)
            {
                partidosFijos.Add(f.PartidoId);
                RegistrarBloque(canchasOcupadas, (f.JornadaId, f.Cancha), f.Inicio, f.Fin);
                var origen = partidos.FirstOrDefault(p => p.PartidoId == f.PartidoId);
                if (origen is not null)
                {
                    RegistrarParejas(parejasOcupadas, origen, f.Inicio, f.Fin);
                }
            }
        }

        var pendientes = partidos
            .Where(p => !partidosFijos.Contains(p.PartidoId))
            .Select((p, idx) => (Partido: p, Indice: idx))
            .OrderBy(x => x.Partido.Prioridad)
            .ThenBy(x => x.Indice)
            .Select(x => x.Partido)
            .ToList();

        var asignados = new List<TurnoAsignado>(pendientes.Count);
        var jornadasOrdenadas = jornadas
            .OrderBy(j => j.Fecha)
            .ThenBy(j => j.HoraInicio)
            .ToList();

        foreach (var jornada in jornadasOrdenadas)
        {
            if (pendientes.Count == 0)
            {
                break;
            }

            AsignarEnJornada(jornada, offset, opts, pendientes, canchasOcupadas, parejasOcupadas, asignados);
        }

        var sinAsignar = pendientes.Select(p => p.PartidoId).ToList();
        return new GrilladoResult(asignados, sinAsignar);
    }

    private static void ValidarEntradas(
        IReadOnlyList<JornadaInput> jornadas,
        IReadOnlyList<PartidoGrillaInput> partidos,
        OpcionesGrilla opts)
    {
        if (jornadas is null || jornadas.Count == 0)
        {
            throw new DomainException("Debe existir al menos una jornada para generar horarios.");
        }

        if (opts.DescansoTurnos < 0)
        {
            throw new DomainException("Los turnos de descanso no pueden ser negativos.");
        }

        var idsJornadas = new HashSet<Guid>();
        foreach (var j in jornadas)
        {
            if (j.JornadaId == Guid.Empty || !idsJornadas.Add(j.JornadaId))
            {
                throw new DomainException("Cada jornada debe tener un identificador válido y único.");
            }

            if (j.Canchas <= 0 || j.DuracionMin <= 0)
            {
                throw new DomainException("La cantidad de canchas y la duración de turno deben ser mayores a cero.");
            }

            if (j.InicioBreak.HasValue != j.FinBreak.HasValue)
            {
                throw new DomainException("El break debe indicar tanto hora de inicio como hora de fin.");
            }

            if (j.InicioBreak.HasValue && j.FinBreak.HasValue)
            {
                if (j.FinBreak.Value <= j.InicioBreak.Value || j.InicioBreak.Value < j.HoraInicio)
                {
                    throw new DomainException("La ventana del break no es coherente con la jornada.");
                }
            }
        }

        if (partidos is null)
        {
            throw new DomainException("La lista de partidos es obligatoria.");
        }

        var idsPartidos = new HashSet<Guid>();
        foreach (var p in partidos)
        {
            if (p.PartidoId == Guid.Empty || !idsPartidos.Add(p.PartidoId))
            {
                throw new DomainException("Cada partido debe tener un identificador válido y único.");
            }

            if (p.Pareja1Id.HasValue && p.Pareja2Id.HasValue && p.Pareja1Id == p.Pareja2Id)
            {
                throw new DomainException("Una pareja no puede jugar contra sí misma.");
            }
        }
    }

    private static void AsignarEnJornada(
        JornadaInput jornada,
        TimeSpan offset,
        OpcionesGrilla opts,
        List<PartidoGrillaInput> pendientes,
        Dictionary<(Guid JornadaId, int Cancha), List<(DateTimeOffset Inicio, DateTimeOffset Fin)>> canchasOcupadas,
        Dictionary<Guid, List<(DateTimeOffset Inicio, DateTimeOffset Fin)>> parejasOcupadas,
        List<TurnoAsignado> asignados)
    {
        var duracion = TimeSpan.FromMinutes(jornada.DuracionMin);
        var descanso = TimeSpan.FromMinutes(jornada.DuracionMin * opts.DescansoTurnos);

        var slotInicio = new DateTimeOffset(jornada.Fecha.ToDateTime(jornada.HoraInicio), offset);
        var finDia = new DateTimeOffset(jornada.Fecha.AddDays(1).ToDateTime(TimeOnly.MinValue), offset);

        DateTimeOffset? breakInicio = jornada.InicioBreak.HasValue
            ? new DateTimeOffset(jornada.Fecha.ToDateTime(jornada.InicioBreak.Value), offset)
            : null;
        DateTimeOffset? breakFin = jornada.FinBreak.HasValue
            ? new DateTimeOffset(jornada.Fecha.ToDateTime(jornada.FinBreak.Value), offset)
            : null;

        while (pendientes.Count > 0)
        {
            var slotFin = slotInicio.Add(duracion);

            if (breakInicio.HasValue && breakFin.HasValue && slotInicio < breakFin.Value && slotFin > breakInicio.Value)
            {
                slotInicio = breakFin.Value;
                slotFin = slotInicio.Add(duracion);
            }

            if (slotFin > finDia)
            {
                break;
            }

            for (var cancha = 1; cancha <= jornada.Canchas && pendientes.Count > 0; cancha++)
            {
                if (TieneSuperposicion(canchasOcupadas, (jornada.JornadaId, cancha), slotInicio, slotFin))
                {
                    continue;
                }

                var idx = BuscarPartidoElegible(pendientes, parejasOcupadas, slotInicio, slotFin, descanso);
                var sinDescanso = false;

                if (idx < 0 && opts.PermitirSeguidos)
                {
                    idx = BuscarPartidoElegible(pendientes, parejasOcupadas, slotInicio, slotFin, TimeSpan.Zero);
                    sinDescanso = idx >= 0;
                }

                if (idx < 0)
                {
                    continue;
                }

                var partido = pendientes[idx];
                pendientes.RemoveAt(idx);

                RegistrarBloque(canchasOcupadas, (jornada.JornadaId, cancha), slotInicio, slotFin);
                RegistrarParejas(parejasOcupadas, partido, slotInicio, slotFin);

                asignados.Add(new TurnoAsignado(
                    partido.PartidoId,
                    jornada.JornadaId,
                    cancha,
                    slotInicio,
                    slotFin,
                    sinDescanso));
            }

            slotInicio = slotFin;
        }
    }

    private static int BuscarPartidoElegible(
        List<PartidoGrillaInput> pendientes,
        Dictionary<Guid, List<(DateTimeOffset Inicio, DateTimeOffset Fin)>> parejasOcupadas,
        DateTimeOffset inicio,
        DateTimeOffset fin,
        TimeSpan descanso)
    {
        for (var i = 0; i < pendientes.Count; i++)
        {
            var p = pendientes[i];
            if (ParejaDisponible(parejasOcupadas, p.Pareja1Id, inicio, fin, descanso) &&
                ParejaDisponible(parejasOcupadas, p.Pareja2Id, inicio, fin, descanso))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool ParejaDisponible(
        Dictionary<Guid, List<(DateTimeOffset Inicio, DateTimeOffset Fin)>> parejasOcupadas,
        Guid? parejaId,
        DateTimeOffset inicio,
        DateTimeOffset fin,
        TimeSpan descanso)
    {
        if (!parejaId.HasValue || !parejasOcupadas.TryGetValue(parejaId.Value, out var bloques))
        {
            return true;
        }

        foreach (var (bIni, bFin) in bloques)
        {
            if (inicio < bFin.Add(descanso) && fin.Add(descanso) > bIni)
            {
                return false;
            }
        }

        return true;
    }

    private static bool TieneSuperposicion<TKey>(
        Dictionary<TKey, List<(DateTimeOffset Inicio, DateTimeOffset Fin)>> mapa,
        TKey key,
        DateTimeOffset inicio,
        DateTimeOffset fin) where TKey : notnull
    {
        if (!mapa.TryGetValue(key, out var bloques))
        {
            return false;
        }

        return bloques.Any(b => inicio < b.Fin && fin > b.Inicio);
    }

    private static void RegistrarParejas(
        Dictionary<Guid, List<(DateTimeOffset Inicio, DateTimeOffset Fin)>> parejasOcupadas,
        PartidoGrillaInput partido,
        DateTimeOffset inicio,
        DateTimeOffset fin)
    {
        if (partido.Pareja1Id.HasValue)
        {
            RegistrarBloque(parejasOcupadas, partido.Pareja1Id.Value, inicio, fin);
        }

        if (partido.Pareja2Id.HasValue)
        {
            RegistrarBloque(parejasOcupadas, partido.Pareja2Id.Value, inicio, fin);
        }
    }

    private static void RegistrarBloque<TKey>(
        Dictionary<TKey, List<(DateTimeOffset Inicio, DateTimeOffset Fin)>> mapa,
        TKey key,
        DateTimeOffset inicio,
        DateTimeOffset fin) where TKey : notnull
    {
        if (!mapa.TryGetValue(key, out var lista))
        {
            lista = [];
            mapa[key] = lista;
        }

        lista.Add((inicio, fin));
    }
}
