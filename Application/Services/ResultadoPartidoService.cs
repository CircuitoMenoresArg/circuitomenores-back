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

        if (partido.InstanciaLlave.HasValue || !partido.ZonaId.HasValue || partido.Zona is null)
        {
            throw new ForbiddenException("El planillero no puede modificar partidos de llaves.");
        }

        if (partido.EtapaSedeJornada.Cerrada)
        {
            throw new ForbiddenException("La jornada del complejo ya fue cerrada por el organizador.");
        }

        if (partido.Zona.Cerrada)
        {
            throw new ForbiddenException("La zona ya fue cerrada por el organizador.");
        }

        var (nuevosSets, tablaZonaDto, reResolvioLlave) = await GuardarResultadoZonaYRecalcularAsync(
            etapaId,
            partido,
            dto,
            limpiarDesempateSiAplica: false,
            ct);

        publicCache.InvalidarCategoria(etapaId, partido.EtapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(
            etapaId,
            partido.EtapaCategoriaId,
            reResolvioLlave ? "LlaveActualizada" : "ResultadoActualizado",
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
            return await GuardarResultadoLlaveYPropagarAsync(etapaId, partido, dto, ct);
        }

        if (partido.ZonaId.HasValue && partido.EtapaCategoria.Estado == EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se pueden modificar resultados de zona cuando la categoría ya finalizó.");
        }

        var (nuevosSets, tablaZonaDto, reResolvioLlave) = await GuardarResultadoZonaYRecalcularAsync(
            etapaId,
            partido,
            dto,
            limpiarDesempateSiAplica: true,
            ct);

        publicCache.InvalidarCategoria(etapaId, partido.EtapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(
            etapaId,
            partido.EtapaCategoriaId,
            reResolvioLlave ? "LlaveActualizada" : "ResultadoActualizado",
            ct);

        var partidoDto = ZonaTablaHelper.MapearPartidoZonaDto(partido, nuevosSets);
        LlaveDetalleDto? llaveActualizada = reResolvioLlave
            ? LlaveHelper.MapearLlaveDetalle(
                await llaveRepo.GetEtapaCategoriaParaLlaveAsync(etapaId, partido.EtapaCategoriaId, tracking: false, ct)
                ?? partido.EtapaCategoria)
            : null;

        return new ResultadoPartidoCargadoDto(partidoDto, tablaZonaDto, llaveActualizada);
    }

    private async Task<(IReadOnlyList<SetPartido> NuevosSets, TablaZonaDto? TablaZona, bool ReResolvioLlave)> GuardarResultadoZonaYRecalcularAsync(
        Guid etapaId,
        Partido partido,
        CargarResultadoPartidoDto dto,
        bool limpiarDesempateSiAplica,
        CancellationToken ct)
    {
        var (resultado, nuevosSets) = ValidarMarcadorYToken(partido, dto);

        TablaZonaDto? tablaDto = null;
        var reResolvioLlave = false;

        await partidoRepo.EjecutarEnTransaccionAsync(async token =>
        {
            await partidoRepo.ReemplazarSetsAsync(partido, nuevosSets, token);
            partido.RegistrarEstadoResultado(dto.Estado, resultado.GanadorId, dto.Observacion);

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

        return (nuevosSets, tablaDto, reResolvioLlave);
    }

    private async Task<ResultadoPartidoCargadoDto> GuardarResultadoLlaveYPropagarAsync(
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

        return new ResultadoPartidoCargadoDto(
            partidoDto,
            null,
            llaveDto,
            correccion.NodosReseteados);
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
