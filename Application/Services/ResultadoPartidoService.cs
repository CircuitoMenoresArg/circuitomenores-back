using Application.DTOs.Partidos;
using Application.DTOs.Planillero;
using Application.DTOs.Zonas;
using Application.Exceptions;
using Application.Interfaces.Persistence;
using Application.Services.Helpers;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Domain.Services;
using Domain.Services.Models;

namespace Application.Services;

/// <summary>
/// Carga y corrección de resultados deportivos con recálculo atómico de tabla de posiciones.
/// </summary>
public sealed class ResultadoPartidoService(
    IPartidoRepository partidoRepo,
    MarcadorService marcadorService,
    TablaZonaService tablaZonaService)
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

        var (nuevosSets, tablaZonaDto) = await GuardarResultadoYRecalcularAsync(
            partido,
            dto,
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

        if (partido.ZonaId.HasValue &&
            partido.EtapaCategoria.Estado is EstadoEtapaCategoria.LlavesGeneradas or EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se pueden modificar resultados de zona cuando la categoría ya generó llaves o finalizó.");
        }

        var (nuevosSets, tablaZonaDto) = await GuardarResultadoYRecalcularAsync(
            partido,
            dto,
            limpiarDesempateSiAplica: true,
            ct);

        var partidoDto = ZonaTablaHelper.MapearPartidoZonaDto(partido, nuevosSets);
        return new ResultadoPartidoCargadoDto(partidoDto, tablaZonaDto);
    }

    private async Task<(IReadOnlyList<SetPartido> NuevosSets, TablaZonaDto? TablaZona)> GuardarResultadoYRecalcularAsync(
        Partido partido,
        CargarResultadoPartidoDto dto,
        bool limpiarDesempateSiAplica,
        CancellationToken ct)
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

        TablaZonaDto? tablaDto = null;

        await partidoRepo.EjecutarEnTransaccionAsync(async token =>
        {
            await partidoRepo.ReemplazarSetsAsync(partido, nuevosSets, token);
            partido.RegistrarEstadoResultado(dto.Estado, resultado.GanadorId, dto.Observacion);

            if (partido.Zona is not null)
            {
                if (limpiarDesempateSiAplica && partido.Zona.DesempateManualAplicado)
                {
                    partido.Zona.LimpiarDesempateManual();
                }

                var overrideSets = new Dictionary<Guid, IReadOnlyList<SetPartido>>
                {
                    [partido.Id] = nuevosSets
                };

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

            await partidoRepo.SaveChangesConConcurrenciaAsync(token);
        }, ct);

        return (nuevosSets, tablaDto);
    }
}
