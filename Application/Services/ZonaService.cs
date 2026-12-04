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
/// Generación, edición, cierre y consulta de zonas clasificatorias con tabla de posiciones en vivo.
/// </summary>
public sealed class ZonaService(
    IZonaRepository zonaRepo,
    ILlaveRepository llaveRepo,
    ArmadoZonasService armadoZonasService,
    MarcadorService marcadorService,
    TablaZonaService tablaZonaService,
    LlavesService llavesService,
    IPublicCacheService publicCache,
    ITorneoNotifier torneoNotifier)
{
    public async Task<IReadOnlyList<ZonaDetalleDto>> ListarPorCategoriaAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        var ec = await zonaRepo.GetEtapaCategoriaConZonasAsync(etapaId, etapaCategoriaId, tracking: false, ct)
            ?? throw new NotFoundException($"No se encontró la categoría '{etapaCategoriaId}' en la etapa '{etapaId}'.");

        return ec.Zonas
            .OrderBy(z => z.Nombre, StringComparer.OrdinalIgnoreCase)
            .Select(z => ZonaTablaHelper.MapearZonaDetalle(z, ec.Categoria.TipoFormato, marcadorService, tablaZonaService))
            .ToList();
    }

    public async Task<IReadOnlyList<ZonaDetalleDto>> GenerarAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        GenerarZonasDto dto,
        CancellationToken ct = default)
    {
        var ec = await zonaRepo.GetEtapaCategoriaConZonasAsync(etapaId, etapaCategoriaId, tracking: true, ct)
            ?? throw new NotFoundException($"No se encontró la categoría '{etapaCategoriaId}' en la etapa '{etapaId}'.");

        if (ec.Etapa.Estado is not (EstadoEtapa.InscripcionCerrada or EstadoEtapa.EnCurso))
        {
            throw new ConflictException("Cerrá las inscripciones de la etapa antes de generar zonas.");
        }

        if (ec.Estado is EstadoEtapaCategoria.LlavesGeneradas or EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se pueden generar zonas cuando la categoría ya tiene llaves generadas o está finalizada.");
        }

        if (ec.Zonas.Count > 0)
        {
            if (!dto.RegenerarSiExisten)
            {
                throw new ConflictException("La categoría ya tiene zonas generadas.");
            }

            if (ec.Zonas.Any(z => z.Cerrada))
            {
                throw new ConflictException("No se pueden regenerar zonas cuando alguna zona ya está cerrada.");
            }

            if (ec.Zonas.SelectMany(z => z.Partidos).Any(p => p.Estado != EstadoPartido.Programado))
            {
                throw new ConflictException("No se pueden regenerar zonas porque ya existen partidos con resultado cargado.");
            }
        }

        if (ec.Parejas.Count < 2)
        {
            throw new DomainException("Se requieren al menos 2 parejas inscriptas para generar zonas.");
        }

        var parejasInput = ec.Parejas
            .OrderBy(p => p.CreatedAtUtc)
            .ThenBy(p => p.Id)
            .Select(p => new ParejaZonaInput(p.Id, p.EscuelitaJugador1Id, p.EscuelitaJugador2Id))
            .ToList();

        var zonasArmadas = armadoZonasService.Armar(parejasInput, dto.CantidadZonas);
        var parejasPorId = ec.Parejas.ToDictionary(p => p.Id);

        var zonasAnteriores = ec.Zonas.ToList();
        var partidosAnteriores = zonasAnteriores.SelectMany(z => z.Partidos).ToList();

        foreach (var pareja in ec.Parejas)
        {
            pareja.AsignarZona(null);
        }

        var zonasNuevas = new List<Zona>(zonasArmadas.Count);
        var partidosNuevos = new List<Partido>();
        var asignacionesParejas = new Dictionary<Pareja, Guid>(ec.Parejas.Count);

        foreach (var armada in zonasArmadas)
        {
            var zona = new Zona(Guid.NewGuid(), ec.Id, armada.Nombre);
            zonasNuevas.Add(zona);

            foreach (var parejaId in armada.ParejasIds)
            {
                asignacionesParejas[parejasPorId[parejaId]] = zona.Id;
            }

            foreach (var cruce in armada.Cruces)
            {
                partidosNuevos.Add(new Partido(
                    Guid.NewGuid(),
                    ec.Id,
                    zonaId: zona.Id,
                    pareja1Id: cruce.Pareja1Id,
                    pareja2Id: cruce.Pareja2Id));
            }
        }

        ec.MarcarZonasGeneradas(zonasNuevas.Count);

        await zonaRepo.ReemplazarZonasAsync(
            ec,
            zonasAnteriores,
            partidosAnteriores,
            zonasNuevas,
            partidosNuevos,
            asignacionesParejas,
            ct);

        publicCache.InvalidarCategoria(etapaId, etapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, etapaCategoriaId, "ZonaActualizada", ct);

        return await ListarPorCategoriaAsync(etapaId, etapaCategoriaId, ct);
    }

    public async Task<IReadOnlyList<ZonaDetalleDto>> ReubicarParejasAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        ReubicarParejasZonasDto dto,
        CancellationToken ct = default)
    {
        var ec = await zonaRepo.GetEtapaCategoriaConZonasAsync(etapaId, etapaCategoriaId, tracking: true, ct)
            ?? throw new NotFoundException($"No se encontró la categoría '{etapaCategoriaId}' en la etapa '{etapaId}'.");

        if (ec.Zonas.Count == 0 || ec.Estado != EstadoEtapaCategoria.ZonasGeneradas)
        {
            throw new ConflictException("Solo se pueden reubicar parejas cuando las zonas están generadas y abiertas.");
        }

        if (ec.Zonas.Any(z => z.Cerrada))
        {
            throw new ConflictException("No se pueden reubicar parejas cuando alguna zona ya fue cerrada.");
        }

        if (ec.Zonas.SelectMany(z => z.Partidos).Any(p => p.Estado != EstadoPartido.Programado))
        {
            throw new ConflictException("No se pueden reubicar parejas porque ya existen partidos con resultado cargado.");
        }

        if (dto.Zonas.Count != ec.Zonas.Count)
        {
            throw new DomainException("Debés enviar la asignación completa de todas las zonas de la categoría.");
        }

        var zonasPorId = ec.Zonas.ToDictionary(z => z.Id);
        var parejasPorId = ec.Parejas.ToDictionary(p => p.Id);
        var zonasVistas = new HashSet<Guid>();
        var parejasVistas = new HashSet<Guid>();

        foreach (var item in dto.Zonas)
        {
            if (!zonasPorId.ContainsKey(item.ZonaId) || !zonasVistas.Add(item.ZonaId))
            {
                throw new DomainException("Las zonas enviadas son inválidas o están duplicadas.");
            }

            if (item.ParejasIds.Count < 2)
            {
                throw new DomainException("Cada zona debe conservar al menos 2 parejas.");
            }

            foreach (var parejaId in item.ParejasIds)
            {
                if (!parejasPorId.ContainsKey(parejaId) || !parejasVistas.Add(parejaId))
                {
                    throw new DomainException("La distribución contiene parejas inválidas o duplicadas.");
                }
            }
        }

        if (parejasVistas.Count != parejasPorId.Count)
        {
            throw new DomainException("Debés incluir exactamente todas las parejas inscriptas en la categoría.");
        }

        var partidosAnteriores = new List<Partido>();
        var partidosNuevos = new List<Partido>();

        foreach (var item in dto.Zonas)
        {
            var zona = zonasPorId[item.ZonaId];
            var actuales = zona.Parejas.Select(p => p.Id).ToHashSet();
            var nuevas = item.ParejasIds.ToHashSet();

            if (actuales.SetEquals(nuevas))
            {
                continue;
            }

            partidosAnteriores.AddRange(zona.Partidos);

            foreach (var parejaId in item.ParejasIds)
            {
                parejasPorId[parejaId].AsignarZona(zona.Id);
            }

            var cruces = armadoZonasService.GenerarCruces(item.ParejasIds);
            foreach (var cruce in cruces)
            {
                partidosNuevos.Add(new Partido(
                    Guid.NewGuid(),
                    ec.Id,
                    zonaId: zona.Id,
                    pareja1Id: cruce.Pareja1Id,
                    pareja2Id: cruce.Pareja2Id));
            }

            zona.TouchConcurrencyToken();
        }

        await zonaRepo.ReubicarParejasYRegenerarPartidosAsync(partidosAnteriores, partidosNuevos, ct);

        publicCache.InvalidarCategoria(etapaId, etapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, etapaCategoriaId, "ZonaActualizada", ct);

        return await ListarPorCategoriaAsync(etapaId, etapaCategoriaId, ct);
    }

    public async Task<ZonaDetalleDto> CerrarZonaAsync(
        Guid etapaId,
        Guid zonaId,
        CerrarZonaDto dto,
        CancellationToken ct = default)
    {
        var zona = await zonaRepo.GetTrackedZonaDetalleAsync(etapaId, zonaId, ct)
            ?? throw new NotFoundException($"No se encontró la zona '{zonaId}' en la etapa '{etapaId}'.");

        if (zona.Cerrada)
        {
            throw new ConflictException("La zona ya se encuentra cerrada.");
        }

        if (dto.ConcurrencyToken.HasValue && dto.ConcurrencyToken.Value != zona.ConcurrencyToken)
        {
            throw new ConflictException("La zona fue modificada por otro usuario. Recargá e intentá nuevamente.");
        }

        if (zona.Partidos.Count == 0 || zona.Partidos.Any(p => p.Estado == EstadoPartido.Programado))
        {
            throw new ConflictException("Todos los partidos de la zona deben tener un resultado cargado antes de cerrarla.");
        }

        var formato = zona.EtapaCategoria.Categoria.TipoFormato;
        var (tablaSinManual, _) = ZonaTablaHelper.CalcularTabla(
            zona,
            formato,
            marcadorService,
            tablaZonaService);

        var parejasZona = zona.Parejas.ToDictionary(p => p.Id);
        var tablaDefinitiva = tablaSinManual;

        if (dto.OrdenManualParejas is { Count: > 0 })
        {
            foreach (var parejaId in dto.OrdenManualParejas)
            {
                if (!parejasZona.ContainsKey(parejaId))
                {
                    throw new DomainException("El orden manual incluye parejas que no pertenecen a la zona.");
                }
            }
        }

        if (tablaSinManual.RequiereDesempate)
        {
            if (dto.OrdenManualParejas is null || dto.OrdenManualParejas.Count == 0)
            {
                var grupos = string.Join(" | ", tablaSinManual.GruposEmpatados.Select(g => string.Join(",", g)));
                throw new ConflictException(
                    $"Persiste un empate absoluto que requiere desempate manual del organizador ({grupos}).");
            }

            if (string.IsNullOrWhiteSpace(dto.MotivoDesempateManual))
            {
                throw new DomainException("Debés indicar el motivo del desempate manual.");
            }

            var (tablaConManual, _) = ZonaTablaHelper.CalcularTabla(
                zona,
                formato,
                marcadorService,
                tablaZonaService,
                dto.OrdenManualParejas);

            if (tablaConManual.RequiereDesempate)
            {
                throw new DomainException("El orden manual debe incluir a todas las parejas empatadas.");
            }

            zona.AplicarDesempateManual(dto.MotivoDesempateManual);
            tablaDefinitiva = tablaConManual;
        }
        else if (zona.DesempateManualAplicado)
        {
            zona.LimpiarDesempateManual();
        }

        foreach (var fila in tablaDefinitiva.Filas)
        {
            if (parejasZona.TryGetValue(fila.ParejaId, out var pareja))
            {
                pareja.ActualizarPosicionEnZona(fila.Posicion);
            }
        }

        zona.Cerrar();

        if (zona.EtapaCategoria.Zonas.All(z => z.Cerrada))
        {
            zona.EtapaCategoria.MarcarZonasCerradas();
        }

        await zonaRepo.SaveChangesConConcurrenciaAsync(ct);

        var reResolvioLlave = await LlaveHelper.ReResolverLlaveSiExisteAsync(
            etapaId,
            zona.EtapaCategoriaId,
            llaveRepo,
            llavesService,
            marcadorService,
            tablaZonaService,
            setsOverride: null,
            ct);

        if (reResolvioLlave)
        {
            await llaveRepo.SaveChangesConConcurrenciaAsync(ct);
        }

        publicCache.InvalidarCategoria(etapaId, zona.EtapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(
            etapaId,
            zona.EtapaCategoriaId,
            reResolvioLlave ? "LlaveActualizada" : "ZonaActualizada",
            ct);

        var actualizada = await zonaRepo.GetTrackedZonaDetalleAsync(etapaId, zonaId, ct)
            ?? throw new NotFoundException($"No se encontró la zona '{zonaId}'.");

        return ZonaTablaHelper.MapearZonaDetalle(actualizada, formato, marcadorService, tablaZonaService);
    }

    public async Task<ZonaDetalleDto> ReabrirZonaAsync(
        Guid etapaId,
        Guid zonaId,
        CancellationToken ct = default)
    {
        var zona = await zonaRepo.GetTrackedZonaDetalleAsync(etapaId, zonaId, ct)
            ?? throw new NotFoundException($"No se encontró la zona '{zonaId}' en la etapa '{etapaId}'.");

        if (zona.EtapaCategoria.Estado is EstadoEtapaCategoria.LlavesGeneradas or EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se puede reabrir una zona cuando la categoría ya generó llaves o finalizó.");
        }

        if (!zona.Cerrada)
        {
            throw new ConflictException("La zona ya se encuentra abierta.");
        }

        if (zona.DesempateManualAplicado)
        {
            zona.LimpiarDesempateManual();
        }

        zona.Reabrir();
        zona.EtapaCategoria.ReabrirZonas();

        await zonaRepo.SaveChangesConConcurrenciaAsync(ct);

        publicCache.InvalidarCategoria(etapaId, zona.EtapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, zona.EtapaCategoriaId, "ZonaActualizada", ct);

        return ZonaTablaHelper.MapearZonaDetalle(
            zona,
            zona.EtapaCategoria.Categoria.TipoFormato,
            marcadorService,
            tablaZonaService);
    }
}
