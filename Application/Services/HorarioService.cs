using Application.DTOs.Horarios;
using Application.Exceptions;
using Application.Interfaces.Caching;
using Application.Interfaces.Persistence;
using Application.Interfaces.Realtime;
using Application.Services.Helpers;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Services;
using Domain.Services.Models;

namespace Application.Services;

/// <summary>
/// Generación automática y edición manual de canchas y horarios por jornada.
/// </summary>
public sealed class HorarioService(
    IPartidoRepository partidoRepo,
    IEtapaRepository etapaRepo,
    GrilladoService grilladoService,
    IPublicCacheService publicCache,
    ITorneoNotifier torneoNotifier)
{
    private static readonly TimeSpan OffsetArgentina = TimeSpan.FromHours(-3);

    public async Task<IReadOnlyList<PartidoHorarioDto>> ListarAsync(
        Guid etapaId,
        Guid? sedeId = null,
        Guid? jornadaId = null,
        Guid? etapaCategoriaId = null,
        CancellationToken ct = default)
    {
        _ = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var partidos = await partidoRepo.GetPartidosEtapaParaHorariosAsync(etapaId, sedeId, jornadaId, etapaCategoriaId, ct);
        return partidos
            .OrderBy(p => p.FechaHoraProgramada ?? DateTimeOffset.MaxValue)
            .ThenBy(p => p.NumeroCancha ?? int.MaxValue)
            .ThenBy(p => p.EtapaCategoria.Categoria.Orden)
            .ThenBy(p => p.Zona?.Nombre ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.InstanciaLlave ?? InstanciaLlave.Dieciseisavos)
            .ThenBy(p => p.OrdenEnLlave ?? 0)
            .Select(MapearHorarioDto)
            .ToList();
    }

    public async Task<GrilladoGeneradoDto> GenerarGrilladoAsync(
        Guid etapaId,
        GenerarGrilladoDto dto,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        if (etapa.Estado is not (EstadoEtapa.InscripcionCerrada or EstadoEtapa.EnCurso))
        {
            throw new ConflictException("La etapa debe estar con inscripción cerrada o en curso para generar horarios.");
        }

        var jornadaIds = dto.JornadaIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (jornadaIds.Count == 0)
        {
            throw new DomainException("Debés indicar al menos una jornada válida.");
        }

        var jornadas = await partidoRepo.GetJornadasByIdsAsync(etapaId, jornadaIds, ct);
        if (jornadas.Count != jornadaIds.Count)
        {
            throw new NotFoundException("Alguna de las jornadas indicadas no pertenece a la etapa.");
        }

        foreach (var j in jornadas)
        {
            if (j.TipoJornada != dto.TipoJornada)
            {
                var esperado = dto.TipoJornada == TipoJornada.SabadoZonas ? "sábado" : "domingo";
                throw new DomainException($"El grillado solicitado solo puede ejecutarse sobre jornadas de {esperado}.");
            }

            if (j.Cerrada)
            {
                throw new ConflictException($"La jornada del {j.Fecha:dd/MM/yyyy} en '{j.EtapaSede.NombreComplejo}' ya fue cerrada.");
            }
        }

        var categoriasFiltro = dto.EtapaCategoriaIds?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToHashSet();

        var todosPartidos = await partidoRepo.GetTrackedPartidosParaGrilladoAsync(
            etapaId,
            dto.TipoJornada,
            categoriasFiltro?.ToList(),
            jornadaIds,
            ct);

        var partidosAProgramar = new List<Partido>();
        var partidosFijos = new List<Partido>();
        var turnosFijos = new List<TurnoAsignado>();

        foreach (var p in todosPartidos)
        {
            var enCategoriaObjetivo = categoriasFiltro is null || categoriasFiltro.Count == 0 ||
                categoriasFiltro.Contains(p.EtapaCategoriaId);

            var editable = dto.TipoJornada == TipoJornada.SabadoZonas
                ? enCategoriaObjetivo
                    && p.Estado == EstadoPartido.Programado
                    && p.Zona is not null
                    && !p.Zona.Cerrada
                    && p.EtapaCategoria.Estado == EstadoEtapaCategoria.ZonasGeneradas
                : enCategoriaObjetivo
                    && p.Estado == EstadoPartido.Programado
                    && p.InstanciaLlave.HasValue
                    && !LlaveHelper.EsBye(p)
                    && p.EtapaCategoria.Estado == EstadoEtapaCategoria.LlavesGeneradas;

            var yaTieneHorario = p.EtapaSedeJornadaId.HasValue
                && p.NumeroCancha.HasValue
                && p.FechaHoraProgramada.HasValue;

            if (editable && (!yaTieneHorario || dto.ReprogramarExistentes))
            {
                partidosAProgramar.Add(p);
                continue;
            }

            if (yaTieneHorario && jornadaIds.Contains(p.EtapaSedeJornadaId!.Value))
            {
                partidosFijos.Add(p);
                var duracion = p.EtapaSedeJornada?.DuracionTurnoMinutos ?? 40;
                var ini = p.FechaHoraProgramada!.Value;
                turnosFijos.Add(new TurnoAsignado(
                    p.Id,
                    p.EtapaSedeJornadaId.Value,
                    p.NumeroCancha!.Value,
                    ini,
                    ini.AddMinutes(duracion)));
            }
        }

        if (partidosAProgramar.Count == 0)
        {
            throw new ConflictException("No hay partidos pendientes de programación para los filtros indicados.");
        }

        var jornadasInput = jornadas
            .Select(j => new JornadaInput(
                j.Id,
                j.Fecha,
                j.CantidadCanchas,
                j.HoraInicio,
                j.HoraInicioBreak,
                j.HoraFinBreak,
                j.DuracionTurnoMinutos))
            .ToList();

        var partidosGrilla = ConstruirInputsConPrioridad(partidosAProgramar, partidosFijos);
        var opciones = new OpcionesGrilla(dto.DescansoTurnos, dto.PermitirSeguidos, OffsetArgentina);

        var resultado = grilladoService.Generar(jornadasInput, partidosGrilla, turnosFijos, opciones);

        var partidosPorId = partidosAProgramar.ToDictionary(p => p.Id);
        var sedesPorJornada = jornadas.ToDictionary(j => j.Id, j => j.EtapaSede.NombreComplejo);

        await partidoRepo.EjecutarEnTransaccionAsync(async token =>
        {
            if (dto.ReprogramarExistentes)
            {
                foreach (var p in partidosAProgramar)
                {
                    if (p.EtapaSedeJornadaId.HasValue)
                    {
                        p.LimpiarHorario();
                    }
                }
            }

            foreach (var turno in resultado.Turnos)
            {
                partidosPorId[turno.PartidoId].AsignarHorario(turno.JornadaId, turno.Cancha, turno.Inicio);
            }

            await partidoRepo.SaveChangesConConcurrenciaAsync(token);
        }, ct);

        var turnosDto = resultado.Turnos
            .Select(t => new TurnoGeneradoDto(
                t.PartidoId,
                t.JornadaId,
                sedesPorJornada[t.JornadaId],
                t.Cancha,
                t.Inicio,
                t.Fin,
                t.SinDescanso))
            .ToList();

        publicCache.InvalidarEtapa(etapaId);
        foreach (var catId in resultado.Turnos.Select(t => partidosPorId[t.PartidoId].EtapaCategoriaId).Distinct())
        {
            await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, catId, "HorarioActualizado", ct);
        }

        return new GrilladoGeneradoDto(
            turnosDto.Count,
            turnosDto.Count(t => t.SinDescanso),
            turnosDto,
            resultado.SinAsignar);
    }

    public async Task<PartidoHorarioDto> AsignarHorarioManualAsync(
        Guid etapaId,
        Guid partidoId,
        AsignarHorarioPartidoDto dto,
        CancellationToken ct = default)
    {
        var partido = await partidoRepo.GetTrackedByIdEnEtapaAsync(etapaId, partidoId, ct)
            ?? throw new NotFoundException($"No se encontró el partido '{partidoId}' en la etapa '{etapaId}'.");

        if (partido.EtapaCategoria.Etapa.Estado == EstadoEtapa.Finalizada)
        {
            throw new ConflictException("No se pueden modificar horarios de una etapa finalizada.");
        }

        if (partido.Zona is not null && partido.Zona.Cerrada)
        {
            throw new ConflictException("No se puede modificar el horario de un partido perteneciente a una zona cerrada.");
        }

        if (dto.ConcurrencyToken.HasValue && dto.ConcurrencyToken.Value != partido.ConcurrencyToken)
        {
            throw new ConflictException("El partido fue modificado por otro usuario. Recargá e intentá nuevamente.");
        }

        var jornadas = await partidoRepo.GetJornadasByIdsAsync(etapaId, [dto.EtapaSedeJornadaId], ct);
        var jornada = jornadas.FirstOrDefault()
            ?? throw new NotFoundException($"No se encontró la jornada '{dto.EtapaSedeJornadaId}' en la etapa.");

        if (jornada.Cerrada)
        {
            throw new ConflictException("No se puede programar un partido en una jornada que ya fue cerrada.");
        }

        if (partido.ZonaId.HasValue && jornada.TipoJornada != TipoJornada.SabadoZonas)
        {
            throw new DomainException("Un partido de zona debe programarse en una jornada de sábado.");
        }

        if (partido.InstanciaLlave.HasValue && jornada.TipoJornada != TipoJornada.DomingoLlaves)
        {
            throw new DomainException("Un partido de llave debe programarse en una jornada de domingo.");
        }

        if (partido.InstanciaLlave.HasValue && LlaveHelper.EsBye(partido))
        {
            throw new DomainException("Un partido BYE no requiere asignación horaria.");
        }

        if (dto.NumeroCancha > jornada.CantidadCanchas)
        {
            throw new DomainException($"La jornada solo dispone de {jornada.CantidadCanchas} canchas.");
        }

        var inicio = dto.FechaHoraProgramada.ToOffset(OffsetArgentina);
        var fin = inicio.AddMinutes(jornada.DuracionTurnoMinutos);

        if (DateOnly.FromDateTime(inicio.DateTime) != jornada.Fecha)
        {
            throw new DomainException($"La fecha del turno debe coincidir con la fecha de la jornada ({jornada.Fecha:yyyy-MM-dd}).");
        }

        if (TimeOnly.FromDateTime(inicio.DateTime) < jornada.HoraInicio)
        {
            throw new DomainException($"El turno no puede comenzar antes de la hora de inicio de la jornada ({jornada.HoraInicio:HH:mm}).");
        }

        if (jornada.HoraInicioBreak.HasValue && jornada.HoraFinBreak.HasValue)
        {
            var breakInicio = new DateTimeOffset(jornada.Fecha.ToDateTime(jornada.HoraInicioBreak.Value), OffsetArgentina);
            var breakFin = new DateTimeOffset(jornada.Fecha.ToDateTime(jornada.HoraFinBreak.Value), OffsetArgentina);
            if (inicio < breakFin && fin > breakInicio)
            {
                throw new DomainException("El horario elegido se superpone con el break de almuerzo de la jornada.");
            }
        }

        var enJornada = await partidoRepo.GetPartidosEnJornadaAsync(etapaId, jornada.Id, partido.Id, ct);
        foreach (var otro in enJornada)
        {
            if (otro.NumeroCancha != dto.NumeroCancha || !otro.FechaHoraProgramada.HasValue)
            {
                continue;
            }

            var otroIni = otro.FechaHoraProgramada.Value;
            var otroFin = otroIni.AddMinutes(jornada.DuracionTurnoMinutos);
            if (inicio < otroFin && fin > otroIni)
            {
                throw new ConflictException($"La cancha {dto.NumeroCancha} ya tiene otro partido asignado en esa franja horaria.");
            }
        }

        var deParejas = await partidoRepo.GetPartidosDeParejasEnEtapaAsync(
            etapaId,
            partido.Pareja1Id,
            partido.Pareja2Id,
            partido.Id,
            ct);

        foreach (var otro in deParejas)
        {
            if (!otro.FechaHoraProgramada.HasValue || otro.EtapaSedeJornada is null)
            {
                continue;
            }

            var otroIni = otro.FechaHoraProgramada.Value;
            var otroFin = otroIni.AddMinutes(otro.EtapaSedeJornada.DuracionTurnoMinutos);
            if (inicio < otroFin && fin > otroIni)
            {
                throw new ConflictException("Una de las parejas ya tiene otro partido asignado en esa franja horaria.");
            }
        }

        partido.AsignarHorario(jornada.Id, dto.NumeroCancha, inicio);
        await partidoRepo.SaveChangesConConcurrenciaAsync(ct);

        publicCache.InvalidarCategoria(etapaId, partido.EtapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, partido.EtapaCategoriaId, "HorarioActualizado", ct);

        var actualizado = await partidoRepo.GetPartidosEtapaParaHorariosAsync(etapaId, etapaCategoriaId: partido.EtapaCategoriaId, ct: ct);
        var encontrado = actualizado.First(p => p.Id == partido.Id);
        return MapearHorarioDto(encontrado);
    }

    private static List<PartidoGrillaInput> ConstruirInputsConPrioridad(
        List<Partido> aProgramar,
        List<Partido> fijos)
    {
        var inputs = new List<PartidoGrillaInput>(aProgramar.Count + fijos.Count);

        foreach (var grupoZona in aProgramar.Where(p => p.ZonaId.HasValue).GroupBy(p => p.ZonaId))
        {
            var ordenados = grupoZona.OrderBy(p => p.Id).ToList();
            for (var idx = 0; idx < ordenados.Count; idx++)
            {
                var p = ordenados[idx];
                inputs.Add(new PartidoGrillaInput(p.Id, p.Pareja1Id, p.Pareja2Id, Prioridad: idx));
            }
        }

        foreach (var p in aProgramar.Where(p => p.InstanciaLlave.HasValue)
                     .OrderBy(p => p.InstanciaLlave!.Value)
                     .ThenBy(p => p.OrdenEnLlave ?? 0))
        {
            var prioridad = ((int)p.InstanciaLlave!.Value * 100) + (p.OrdenEnLlave ?? 0);
            inputs.Add(new PartidoGrillaInput(p.Id, p.Pareja1Id, p.Pareja2Id, Prioridad: prioridad));
        }

        foreach (var f in fijos)
        {
            inputs.Add(new PartidoGrillaInput(f.Id, f.Pareja1Id, f.Pareja2Id, Prioridad: -1));
        }

        return inputs;
    }

    private static PartidoHorarioDto MapearHorarioDto(Partido p) => new(
        p.Id,
        p.EtapaCategoriaId,
        p.EtapaCategoria.Categoria.Nombre,
        p.EtapaCategoria.Categoria.TipoFormato.ToString(),
        p.ZonaId,
        p.Zona?.Nombre,
        p.Pareja1Id,
        p.Pareja1 is null ? null : ZonaTablaHelper.FormatearNombrePareja(p.Pareja1),
        p.Pareja2Id,
        p.Pareja2 is null ? null : ZonaTablaHelper.FormatearNombrePareja(p.Pareja2),
        p.EtapaSedeJornada?.EtapaSedeId,
        p.EtapaSedeJornada?.EtapaSede.NombreComplejo,
        p.EtapaSedeJornadaId,
        p.EtapaSedeJornada?.Fecha,
        p.NumeroCancha,
        p.FechaHoraProgramada,
        p.Estado.ToString(),
        p.ParejaGanadoraId,
        p.ConcurrencyToken,
        p.InstanciaLlave?.ToString(),
        p.OrdenEnLlave);
}
