using Application.DTOs.Llaves;
using Application.DTOs.Partidos;
using Application.DTOs.Planillero;
using Application.DTOs.Zonas;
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
/// Carga y corrección de resultados deportivos con recálculo atómico de tabla, llaves y notificaciones en vivo.
/// </summary>
public sealed class ResultadoPartidoService(
    IPartidoRepository partidoRepo,
    ILlaveRepository llaveRepo,
    MarcadorService marcadorService,
    TablaZonaService tablaZonaService,
    LlavesService llavesService,
    IPublicCacheService publicCache,
    ITorneoNotifier torneoNotifier)
{
    public async Task<IReadOnlyList<PartidoPlanilleroDto>> ListarPartidosPlanilleroAsync(
        Guid etapaId,
        Guid etapaSedeId,
        Guid? jornadaId = null,
        int? numeroCancha = null,
        EstadoPartido? estado = null,
        CancellationToken ct = default)
    {
        var partidos = await partidoRepo.GetPartidosPorSedeAsync(
            etapaId,
            etapaSedeId,
            jornadaId,
            numeroCancha,
            estado,
            ct);

        return partidos
            .OrderBy(p => p.EtapaSedeJornada!.Fecha)
            .ThenBy(p => p.FechaHoraProgramada ?? DateTimeOffset.MaxValue)
            .ThenBy(p => p.NumeroCancha ?? int.MaxValue)
            .ThenBy(p => p.EtapaCategoria.Categoria.Orden)
            .Select(p => ZonaTablaHelper.MapearPartidoPlanilleroDto(p))
            .ToList();
    }

    public async Task<ResultadoPlanilleroCargadoDto> CargarResultadoPlanilleroAsync(
        Guid etapaId,
        Guid etapaSedeId,
        Guid partidoId,
        CargarResultadoPartidoDto dto,
        CancellationToken ct = default)
    {
        var partido = await partidoRepo.GetTrackedByIdParaPlanilleroAsync(partidoId, ct)
            ?? throw new NotFoundException($"No se encontró el partido '{partidoId}'.");

        if (partido.EtapaCategoria.EtapaId != etapaId ||
            partido.EtapaSedeJornada is null ||
            partido.EtapaSedeJornada.EtapaSedeId != etapaSedeId)
        {
            throw new ForbiddenException("No tenés permiso para operar sobre partidos de otro complejo o etapa.");
        }

        if (partido.EtapaCategoria.Etapa.Estado == EstadoEtapa.Finalizada)
        {
            throw new ConflictException("No se pueden modificar resultados cuando la etapa está finalizada.");
        }

        if (partido.EtapaSedeJornada.Cerrada)
        {
            throw new ForbiddenException("La jornada del complejo ya fue cerrada por el organizador.");
        }

        if (partido.InstanciaLlave.HasValue && !partido.ZonaId.HasValue)
        {
            if (partido.EtapaSedeJornada.TipoJornada != TipoJornada.DomingoLlaves)
            {
                throw new ForbiddenException("El planillero solo puede cargar resultados de llaves en jornadas de domingo.");
            }

            if (partido.EtapaCategoria.Estado == EstadoEtapaCategoria.Finalizada)
            {
                throw new ConflictException("No se pueden modificar resultados de llaves cuando la categoría ya finalizó.");
            }

            var (resultadoLlave, nuevosSetsLlave) = await GuardarResultadoLlaveCoreAsync(
                etapaId,
                partido,
                dto with { ForzarResetLlave = false },
                ct);

            var partidoLlaveDto = ZonaTablaHelper.MapearPartidoPlanilleroDto(partido, nuevosSetsLlave);
            return new ResultadoPlanilleroCargadoDto(partidoLlaveDto, null, resultadoLlave.LlaveActualizada);
        }

        if (!partido.ZonaId.HasValue || partido.Zona is null)
        {
            throw new ForbiddenException("El planillero no puede modificar este partido.");
        }

        if (partido.Zona.Cerrada)
        {
            throw new ForbiddenException("La zona ya fue cerrada por el organizador.");
        }

        if (partido.EtapaCategoria.Estado == EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se pueden modificar resultados de zona cuando la categoría ya finalizó.");
        }

        var (resultadoZona, nuevosSets) = ValidarMarcadorYToken(partido, dto);
        var (tablaZonaDto, _) = await PersistirEstadoZonaYRecalcularAsync(
            etapaId,
            partido,
            dto.Estado,
            resultadoZona.GanadorId,
            dto.Observacion,
            nuevosSets,
            limpiarDesempateSiAplica: false,
            ct);

        var partidoDto = ZonaTablaHelper.MapearPartidoPlanilleroDto(partido, nuevosSets);
        return new ResultadoPlanilleroCargadoDto(partidoDto, tablaZonaDto!);
    }

    public async Task<ResultadoPartidoCargadoDto> CargarResultadoOrganizadorAsync(
        Guid etapaId,
        Guid partidoId,
        CargarResultadoPartidoDto dto,
        CancellationToken ct = default)
    {
        var partido = await partidoRepo.GetTrackedByIdEnEtapaAsync(etapaId, partidoId, ct)
            ?? throw new NotFoundException($"No se encontró el partido '{partidoId}' en la etapa '{etapaId}'.");

        if (partido.EtapaCategoria.Etapa.Estado == EstadoEtapa.Finalizada)
        {
            throw new ConflictException("No se pueden modificar resultados cuando la etapa está finalizada.");
        }

        if (partido.InstanciaLlave.HasValue && !partido.ZonaId.HasValue)
        {
            var (resultadoLlave, _) = await GuardarResultadoLlaveCoreAsync(etapaId, partido, dto, ct);
            return resultadoLlave;
        }

        if (partido.ZonaId.HasValue && partido.EtapaCategoria.Estado == EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se pueden modificar resultados de zona cuando la categoría ya finalizó.");
        }

        var (resultadoZona, nuevosSets) = ValidarMarcadorYToken(partido, dto);
        var (tablaZonaDto, reResolvioLlave) = await PersistirEstadoZonaYRecalcularAsync(
            etapaId,
            partido,
            dto.Estado,
            resultadoZona.GanadorId,
            dto.Observacion,
            nuevosSets,
            limpiarDesempateSiAplica: true,
            ct);

        return await ConstruirResultadoZonaDtoAsync(etapaId, partido, nuevosSets, tablaZonaDto, reResolvioLlave, ct);
    }

    public async Task<ResultadoPartidoCargadoDto> DeshacerResultadoOrganizadorAsync(
        Guid etapaId,
        Guid partidoId,
        Guid? concurrencyToken = null,
        bool forzarResetLlave = false,
        CancellationToken ct = default)
    {
        var partido = await partidoRepo.GetTrackedByIdEnEtapaAsync(etapaId, partidoId, ct)
            ?? throw new NotFoundException($"No se encontró el partido '{partidoId}' en la etapa '{etapaId}'.");

        if (partido.EtapaCategoria.Etapa.Estado == EstadoEtapa.Finalizada)
        {
            throw new ConflictException("No se pueden modificar resultados cuando la etapa está finalizada.");
        }

        if (concurrencyToken.HasValue && concurrencyToken.Value != partido.ConcurrencyToken)
        {
            throw new ConflictException("El partido fue modificado por otro usuario. Recargá e intentá nuevamente.");
        }

        if (partido.InstanciaLlave.HasValue && !partido.ZonaId.HasValue)
        {
            return await DeshacerResultadoLlaveAsync(etapaId, partido, forzarResetLlave, ct);
        }

        if (partido.EtapaCategoria.Estado == EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se pueden modificar resultados de zona cuando la categoría ya finalizó.");
        }

        if (partido.Estado == EstadoPartido.Programado)
        {
            throw new ConflictException("El partido no tiene ningún resultado cargado para deshacer.");
        }

        List<SetPartido> setsVacios = [];
        var (tablaZonaDto, reResolvioLlave) = await PersistirEstadoZonaYRecalcularAsync(
            etapaId,
            partido,
            EstadoPartido.Programado,
            ganadorId: null,
            observacion: null,
            setsVacios,
            limpiarDesempateSiAplica: true,
            ct);

        return await ConstruirResultadoZonaDtoAsync(etapaId, partido, setsVacios, tablaZonaDto, reResolvioLlave, ct);
    }

    private async Task<ResultadoPartidoCargadoDto> ConstruirResultadoZonaDtoAsync(
        Guid etapaId,
        Partido partido,
        IReadOnlyList<SetPartido> setsActuales,
        TablaZonaDto? tablaZonaDto,
        bool reResolvioLlave,
        CancellationToken ct)
    {
        var partidoDto = ZonaTablaHelper.MapearPartidoZonaDto(partido, setsActuales);
        LlaveDetalleDto? llaveActualizada = reResolvioLlave
            ? LlaveHelper.MapearLlaveDetalle(
                await llaveRepo.GetEtapaCategoriaParaLlaveAsync(etapaId, partido.EtapaCategoriaId, tracking: false, ct)
                ?? partido.EtapaCategoria)
            : null;

        return new ResultadoPartidoCargadoDto(partidoDto, tablaZonaDto, llaveActualizada);
    }

    private async Task<(TablaZonaDto? TablaZona, bool ReResolvioLlave)> PersistirEstadoZonaYRecalcularAsync(
        Guid etapaId,
        Partido partido,
        EstadoPartido estado,
        Guid? ganadorId,
        string? observacion,
        IReadOnlyList<SetPartido> nuevosSets,
        bool limpiarDesempateSiAplica,
        CancellationToken ct)
    {
        TablaZonaDto? tablaDto = null;
        var reResolvioLlave = false;

        await partidoRepo.EjecutarEnTransaccionAsync(async token =>
        {
            await partidoRepo.ReemplazarSetsAsync(partido, nuevosSets, token);
            partido.RegistrarEstadoResultado(estado, ganadorId, observacion);

            var overrideSets = new Dictionary<Guid, IReadOnlyList<SetPartido>>
            {
                [partido.Id] = nuevosSets
            };

            if (partido.Zona is not null)
            {
                if (limpiarDesempateSiAplica && partido.Zona.DesempateManualAplicado)
                {
                    partido.Zona.LimpiarDesempateManual();
                }

                var formato = partido.EtapaCategoria.Categoria.TipoFormato;
                var (tablaResult, dtoCalculado) = ZonaTablaHelper.CalcularTabla(
                    partido.Zona,
                    formato,
                    marcadorService,
                    tablaZonaService,
                    setsOverride: overrideSets);

                tablaDto = dtoCalculado;

                var parejasZona = partido.Zona.Parejas.ToDictionary(p => p.Id);
                foreach (var fila in tablaResult.Filas)
                {
                    if (parejasZona.TryGetValue(fila.ParejaId, out var pareja))
                    {
                        pareja.ActualizarPosicionEnZona(fila.Posicion);
                    }
                }

                partido.Zona.TouchConcurrencyToken();
            }

            reResolvioLlave = await LlaveHelper.ReResolverLlaveSiExisteAsync(
                etapaId,
                partido.EtapaCategoriaId,
                llaveRepo,
                llavesService,
                marcadorService,
                tablaZonaService,
                overrideSets,
                token);

            await partidoRepo.SaveChangesConConcurrenciaAsync(token);
        }, ct);

        publicCache.InvalidarCategoria(etapaId, partido.EtapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(
            etapaId,
            partido.EtapaCategoriaId,
            reResolvioLlave ? "LlaveActualizada" : "ResultadoActualizado",
            ct);

        return (tablaDto, reResolvioLlave);
    }

    private async Task<(ResultadoPartidoCargadoDto Dto, List<SetPartido> NuevosSets)> GuardarResultadoLlaveCoreAsync(
        Guid etapaId,
        Partido partido,
        CargarResultadoPartidoDto dto,
        CancellationToken ct)
    {
        if (LlaveHelper.EsBye(partido))
        {
            throw new DomainException("No se puede cargar resultado manual en un partido BYE.");
        }

        var (resultado, nuevosSets) = ValidarMarcadorYToken(partido, dto);

        var partidosLlave = await llaveRepo.GetTrackedPartidosLlaveAsync(partido.EtapaCategoriaId, ct);
        var nodos = LlaveHelper.ConvertirANodos(partidosLlave);

        CorreccionResult correccion;
        try
        {
            correccion = llavesService.PropagarGanador(
                nodos,
                partido.Id,
                resultado.GanadorId,
                dto.Estado,
                dto.ForzarResetLlave);
        }
        catch (DomainException ex) when (ex.Message.Contains("ya tiene resultado cargado", StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException(ex.Message);
        }

        var partidosPorId = partidosLlave.ToDictionary(p => p.Id);
        var nodosPorId = correccion.Nodos.ToDictionary(n => n.NodoId);
        var reseteadosSet = correccion.NodosReseteados.ToHashSet();

        await partidoRepo.EjecutarEnTransaccionAsync(async token =>
        {
            await partidoRepo.ReemplazarSetsAsync(partido, nuevosSets, token);
            partido.RegistrarEstadoResultado(dto.Estado, resultado.GanadorId, dto.Observacion);

            foreach (var afectadoId in correccion.NodosAfectados)
            {
                if (afectadoId == partido.Id)
                {
                    continue;
                }

                var afectado = partidosPorId[afectadoId];
                var nodoActualizado = nodosPorId[afectadoId];

                afectado.AsignarParejas(nodoActualizado.Pareja1Id, nodoActualizado.Pareja2Id);

                if (reseteadosSet.Contains(afectadoId))
                {
                    await partidoRepo.ReemplazarSetsAsync(afectado, [], token);
                    afectado.RegistrarEstadoResultado(EstadoPartido.Programado, null, null);
                }
            }

            var finalPartido = partidosLlave.FirstOrDefault(p => p.InstanciaLlave == InstanciaLlave.Final);
            if (finalPartido is not null &&
                finalPartido.Estado != EstadoPartido.Programado &&
                finalPartido.ParejaGanadoraId.HasValue)
            {
                partido.EtapaCategoria.MarcarFinalizada();
            }
            else
            {
                partido.EtapaCategoria.ReabrirLlaves();
            }

            await partidoRepo.SaveChangesConConcurrenciaAsync(token);
        }, ct);

        publicCache.InvalidarCategoria(etapaId, partido.EtapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, partido.EtapaCategoriaId, "LlaveActualizada", ct);

        var overrideSets = new Dictionary<Guid, IReadOnlyList<SetPartido>>
        {
            [partido.Id] = nuevosSets
        };
        foreach (var resetId in correccion.NodosReseteados)
        {
            overrideSets[resetId] = [];
        }

        var partidoDto = ZonaTablaHelper.MapearPartidoZonaDto(partido, nuevosSets);
        var llaveDto = LlaveHelper.MapearLlaveDetalle(partido.EtapaCategoria, partidosLlave, overrideSets);

        var resultadoDto = new ResultadoPartidoCargadoDto(
            partidoDto,
            null,
            llaveDto,
            correccion.NodosReseteados);

        return (resultadoDto, nuevosSets);
    }

    private async Task<ResultadoPartidoCargadoDto> DeshacerResultadoLlaveAsync(
        Guid etapaId,
        Partido partido,
        bool forzarResetLlave,
        CancellationToken ct)
    {
        if (LlaveHelper.EsBye(partido))
        {
            throw new DomainException("No se puede deshacer el resultado de un partido BYE.");
        }

        if (partido.Estado == EstadoPartido.Programado)
        {
            throw new ConflictException("El partido no tiene ningún resultado cargado para deshacer.");
        }

        var partidosLlave = await llaveRepo.GetTrackedPartidosLlaveAsync(partido.EtapaCategoriaId, ct);
        var partidosPorId = partidosLlave.ToDictionary(p => p.Id);

        if (partido.PartidoSiguienteId.HasValue &&
            partidosPorId.TryGetValue(partido.PartidoSiguienteId.Value, out var siguienteInmediato) &&
            siguienteInmediato.Estado != EstadoPartido.Programado &&
            !forzarResetLlave)
        {
            throw new ConflictException(
                "El partido siguiente en la llave ya tiene resultado cargado. Confirmá el recálculo forzado para resetear la ronda.");
        }

        var reseteados = new List<Guid>();
        var overrideSets = new Dictionary<Guid, IReadOnlyList<SetPartido>>
        {
            [partido.Id] = []
        };

        await partidoRepo.EjecutarEnTransaccionAsync(async token =>
        {
            await partidoRepo.ReemplazarSetsAsync(partido, [], token);
            partido.RegistrarEstadoResultado(EstadoPartido.Programado, null, null);

            var siguienteId = partido.PartidoSiguienteId;
            var slotSiguiente = partido.SlotSiguiente;

            while (siguienteId.HasValue && slotSiguiente.HasValue &&
                   partidosPorId.TryGetValue(siguienteId.Value, out var siguiente))
            {
                var pareja1 = slotSiguiente.Value == 1 ? null : siguiente.Pareja1Id;
                var pareja2 = slotSiguiente.Value == 2 ? null : siguiente.Pareja2Id;
                siguiente.AsignarParejas(pareja1, pareja2);

                if (siguiente.Estado == EstadoPartido.Programado)
                {
                    break;
                }

                await partidoRepo.ReemplazarSetsAsync(siguiente, [], token);
                siguiente.RegistrarEstadoResultado(EstadoPartido.Programado, null, null);
                reseteados.Add(siguiente.Id);
                overrideSets[siguiente.Id] = [];

                siguienteId = siguiente.PartidoSiguienteId;
                slotSiguiente = siguiente.SlotSiguiente;
            }

            partido.EtapaCategoria.ReabrirLlaves();
            await partidoRepo.SaveChangesConConcurrenciaAsync(token);
        }, ct);

        publicCache.InvalidarCategoria(etapaId, partido.EtapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, partido.EtapaCategoriaId, "LlaveActualizada", ct);

        var partidoDto = ZonaTablaHelper.MapearPartidoZonaDto(partido, []);
        var llaveDto = LlaveHelper.MapearLlaveDetalle(partido.EtapaCategoria, partidosLlave, overrideSets);

        return new ResultadoPartidoCargadoDto(partidoDto, null, llaveDto, reseteados);
    }

    private (ResultadoMarcador Resultado, List<SetPartido> NuevosSets) ValidarMarcadorYToken(
        Partido partido,
        CargarResultadoPartidoDto dto)
    {
        if (!partido.Pareja1Id.HasValue || !partido.Pareja2Id.HasValue)
        {
            throw new DomainException("El partido debe tener ambas parejas asignadas para registrar un resultado.");
        }

        if (dto.ConcurrencyToken.HasValue && dto.ConcurrencyToken.Value != partido.ConcurrencyToken)
        {
            throw new ConflictException("El partido fue modificado por otro usuario. Recargá e intentá nuevamente.");
        }

        var formato = partido.EtapaCategoria.Categoria.TipoFormato;
        var setsInput = dto.Sets?
            .Select(s => new SetInput(
                s.NumeroSet,
                s.GamesPareja1,
                s.GamesPareja2,
                s.TiebreakPareja1,
                s.TiebreakPareja2,
                s.EsSuperTiebreak))
            .ToList();

        var resultado = marcadorService.Validar(
            formato,
            dto.Estado,
            partido.Pareja1Id.Value,
            partido.Pareja2Id.Value,
            setsInput,
            dto.GanadorDeclaradoId);

        var nuevosSets = resultado.SetsNormalizados
            .Select(s => new SetPartido(
                Guid.NewGuid(),
                partido.Id,
                s.NumeroSet,
                s.GamesP1,
                s.GamesP2,
                s.TiebreakP1,
                s.TiebreakP2,
                s.EsSuperTiebreak))
            .ToList();

        return (resultado, nuevosSets);
    }
}
