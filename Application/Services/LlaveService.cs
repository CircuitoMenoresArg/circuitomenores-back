using Application.DTOs.Llaves;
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
/// Armado, edición, resolución y promoción de llaves eliminatorias del domingo.
/// </summary>
public sealed class LlaveService(
    ILlaveRepository llaveRepo,
    LlavesService llavesService,
    MarcadorService marcadorService,
    TablaZonaService tablaZonaService,
    IPublicCacheService publicCache,
    ITorneoNotifier torneoNotifier)
{
    public async Task<LlaveDetalleDto> ObtenerLlaveAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        var ec = await llaveRepo.GetEtapaCategoriaParaLlaveAsync(etapaId, etapaCategoriaId, tracking: false, ct)
            ?? throw new NotFoundException($"No se encontró la categoría '{etapaCategoriaId}' en la etapa '{etapaId}'.");

        return LlaveHelper.MapearLlaveDetalle(ec);
    }

    public async Task<LlaveDetalleDto> GenerarAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        GenerarLlaveDto dto,
        CancellationToken ct = default)
    {
        var ec = await llaveRepo.GetEtapaCategoriaParaLlaveAsync(etapaId, etapaCategoriaId, tracking: true, ct)
            ?? throw new NotFoundException($"No se encontró la categoría '{etapaCategoriaId}' en la etapa '{etapaId}'.");

        if (ec.Etapa.Estado is not (EstadoEtapa.InscripcionCerrada or EstadoEtapa.EnCurso))
        {
            throw new ConflictException("La etapa debe estar con inscripción cerrada o en curso para generar llaves.");
        }

        if (ec.Estado == EstadoEtapaCategoria.Finalizada)
        {
            throw new ConflictException("No se pueden regenerar llaves en una categoría ya finalizada.");
        }

        if (ec.Zonas.Count == 0)
        {
            throw new ConflictException("Debés generar las zonas del sábado antes de armar las llaves.");
        }

        var anteriores = ec.Partidos.Where(p => p.InstanciaLlave.HasValue).ToList();
        if (anteriores.Count > 0)
        {
            if (!dto.RegenerarSiExisten)
            {
                throw new ConflictException("La categoría ya tiene llaves generadas.");
            }

            if (anteriores.Any(p => p.Estado != EstadoPartido.Programado))
            {
                throw new ConflictException("No se pueden regenerar llaves porque ya existen partidos disputados.");
            }
        }

        var promovidas = await llaveRepo.GetParejasPromovidasHaciaCategoriaAsync(ec.Id, tracking: false, ct);
        var resuelta = ConstruirYResolverLlave(ec, promovidas, dto.CuposPorZona, dto.SubirSiguiente);

        var nuevos = LlaveHelper.CrearEntidadesDesdeNodos(ec.Id, resuelta.Nodos);
        ec.MarcarLlavesGeneradas();

        await llaveRepo.ReemplazarLlaveAsync(anteriores, nuevos, ct);

        publicCache.InvalidarCategoria(etapaId, etapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, etapaCategoriaId, "LlaveActualizada", ct);

        return await ObtenerLlaveAsync(etapaId, etapaCategoriaId, ct);
    }

    public async Task<LlaveDetalleDto> EditarEtiquetasAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        EditarEtiquetasLlaveDto dto,
        CancellationToken ct = default)
    {
        var ec = await llaveRepo.GetEtapaCategoriaParaLlaveAsync(etapaId, etapaCategoriaId, tracking: true, ct)
            ?? throw new NotFoundException($"No se encontró la categoría '{etapaCategoriaId}' en la etapa '{etapaId}'.");

        var partidosLlave = ec.Partidos.Where(p => p.InstanciaLlave.HasValue).ToList();
        if (partidosLlave.Count == 0)
        {
            throw new ConflictException("La categoría todavía no tiene llaves generadas.");
        }

        if (partidosLlave.Any(p => p.Estado != EstadoPartido.Programado))
        {
            throw new ConflictException("No se pueden editar etiquetas cuando la llave ya tiene partidos con resultado cargado.");
        }

        var primeraInstancia = partidosLlave.Min(p => p.InstanciaLlave!.Value);
        var porId = partidosLlave.ToDictionary(p => p.Id);
        var vistos = new HashSet<Guid>();

        foreach (var item in dto.Partidos)
        {
            if (!porId.TryGetValue(item.PartidoId, out var partido) || !vistos.Add(item.PartidoId))
            {
                throw new DomainException("La lista contiene partidos inválidos o duplicados.");
            }

            if (partido.InstanciaLlave != primeraInstancia)
            {
                throw new DomainException("Solo se pueden editar etiquetas de origen en la primera ronda de la llave.");
            }

            partido.ActualizarEtiquetasOrigen(item.EtiquetaOrigen1, item.EtiquetaOrigen2);
        }

        var nodosLimpios = partidosLlave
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
                null,
                null))
            .ToList();

        var promovidas = await llaveRepo.GetParejasPromovidasHaciaCategoriaAsync(ec.Id, tracking: false, ct);
        var zonasClasificados = LlaveHelper.ConstruirZonasClasificados(ec, marcadorService, tablaZonaService);
        var extras = LlaveHelper.ConstruirExtrasPromovidas(promovidas);

        var resuelta = llavesService.ResolverEtiquetas(nodosLimpios, zonasClasificados, extras);
        foreach (var nodo in resuelta.Nodos)
        {
            var partido = porId[nodo.NodoId];
            partido.AsignarParejas(nodo.Pareja1Id, nodo.Pareja2Id);
            partido.RegistrarEstadoResultado(nodo.Estado, nodo.GanadorId, partido.Observacion);
        }

        await llaveRepo.SaveChangesConConcurrenciaAsync(ct);

        publicCache.InvalidarCategoria(etapaId, etapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, etapaCategoriaId, "LlaveActualizada", ct);

        return await ObtenerLlaveAsync(etapaId, etapaCategoriaId, ct);
    }

    public async Task<LlaveDetalleDto> ResolverEtiquetasActualesAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct = default)
    {
        var resuelto = await LlaveHelper.ReResolverLlaveSiExisteAsync(
            etapaId,
            etapaCategoriaId,
            llaveRepo,
            llavesService,
            marcadorService,
            tablaZonaService,
            setsOverride: null,
            ct);

        if (!resuelto)
        {
            throw new ConflictException("La categoría todavía no tiene llaves generadas.");
        }

        await llaveRepo.SaveChangesConConcurrenciaAsync(ct);

        publicCache.InvalidarCategoria(etapaId, etapaCategoriaId);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, etapaCategoriaId, "LlaveActualizada", ct);

        return await ObtenerLlaveAsync(etapaId, etapaCategoriaId, ct);
    }

    public async Task<PromocionResultadoDto> PromoverParejaAsync(
        Guid etapaId,
        PromoverParejaDto dto,
        CancellationToken ct = default)
    {
        var pareja = await llaveRepo.GetTrackedParejaParaPromocionAsync(etapaId, dto.ParejaId, ct)
            ?? throw new NotFoundException($"No se encontró la pareja '{dto.ParejaId}' en la etapa '{etapaId}'.");

        if (pareja.EtapaCategoriaLlaveId.HasValue)
        {
            throw new ConflictException("La pareja ya fue promovida a una categoría superior.");
        }

        if (dto.EtapaCategoriaDestinoId == pareja.EtapaCategoriaId)
        {
            throw new DomainException("La categoría destino de la promoción debe ser distinta a la categoría origen.");
        }

        var origen = await llaveRepo.GetEtapaCategoriaParaLlaveAsync(etapaId, pareja.EtapaCategoriaId, tracking: true, ct)
            ?? throw new NotFoundException($"No se encontró la categoría origen '{pareja.EtapaCategoriaId}'.");

        var destino = await llaveRepo.GetEtapaCategoriaParaLlaveAsync(etapaId, dto.EtapaCategoriaDestinoId, tracking: true, ct)
            ?? throw new NotFoundException($"No se encontró la categoría destino '{dto.EtapaCategoriaDestinoId}'.");

        if (origen.Etapa.Estado is not (EstadoEtapa.InscripcionCerrada or EstadoEtapa.EnCurso))
        {
            throw new ConflictException("La etapa debe estar con inscripción cerrada o en curso para promover parejas.");
        }

        if (origen.Categoria.TipoFormato != TipoFormatoCategoria.Escuelita4Games)
        {
            throw new DomainException("En categorías Competencia no se permiten promociones; su cuadro queda fijo.");
        }

        if (destino.Categoria.Orden <= origen.Categoria.Orden)
        {
            throw new DomainException("La pareja solo puede promoverse a una categoría superior a su categoría de origen.");
        }

        if (origen.Zonas.Count == 0 || destino.Zonas.Count == 0)
        {
            throw new ConflictException("Tanto la categoría origen como la destino deben tener zonas armadas antes de promover.");
        }

        var anterioresOrigen = origen.Partidos.Where(p => p.InstanciaLlave.HasValue).ToList();
        var anterioresDestino = destino.Partidos.Where(p => p.InstanciaLlave.HasValue).ToList();

        if (anterioresOrigen.Any(p => p.Estado != EstadoPartido.Programado) ||
            anterioresDestino.Any(p => p.Estado != EstadoPartido.Programado))
        {
            throw new ConflictException("No se puede promover una pareja cuando alguna de las llaves ya tiene resultados cargados.");
        }

        if (!origen.Zonas.Any(z => z.Parejas.Any(p => p.Id == pareja.Id)))
        {
            throw new DomainException("La pareja a promover no pertenece a las zonas de origen.");
        }

        var promovidasOrigen = await llaveRepo.GetParejasPromovidasHaciaCategoriaAsync(origen.Id, tracking: false, ct);
        var promovidasPreviasDestino = await llaveRepo.GetParejasPromovidasHaciaCategoriaAsync(destino.Id, tracking: false, ct);

        pareja.PromoverALlave(destino.Id);

        var promovidasDestino = promovidasPreviasDestino
            .Where(p => p.Id != pareja.Id)
            .Append(pareja)
            .ToList();

        var resueltaOrigen = ConstruirYResolverLlave(origen, promovidasOrigen, dto.CuposPorZonaOrigen, dto.SubirSiguiente);
        var resueltaDestino = ConstruirYResolverLlave(destino, promovidasDestino, dto.CuposPorZonaDestino, dto.SubirSiguiente);

        var nuevosOrigen = LlaveHelper.CrearEntidadesDesdeNodos(origen.Id, resueltaOrigen.Nodos);
        var nuevosDestino = LlaveHelper.CrearEntidadesDesdeNodos(destino.Id, resueltaDestino.Nodos);

        origen.MarcarLlavesGeneradas();
        destino.MarcarLlavesGeneradas();

        await llaveRepo.ReemplazarDosLlavesEnPromocionAsync(
            anterioresOrigen,
            nuevosOrigen,
            anterioresDestino,
            nuevosDestino,
            ct);

        publicCache.InvalidarCategoria(etapaId, origen.Id);
        publicCache.InvalidarCategoria(etapaId, destino.Id);

        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, origen.Id, "LlaveActualizada", ct);
        await torneoNotifier.NotificarActualizacionCategoriaAsync(etapaId, destino.Id, "LlaveActualizada", ct);

        var llaveOrigenDto = await ObtenerLlaveAsync(etapaId, origen.Id, ct);
        var llaveDestinoDto = await ObtenerLlaveAsync(etapaId, destino.Id, ct);

        return new PromocionResultadoDto(pareja.Id, origen.Id, destino.Id, llaveOrigenDto, llaveDestinoDto);
    }

    private LlaveResult ConstruirYResolverLlave(
        EtapaCategoria ec,
        IReadOnlyList<Pareja> promovidas,
        int? cuposPorZona,
        bool subirSiguiente)
    {
        var zonasClasificados = LlaveHelper.ConstruirZonasClasificados(ec, marcadorService, tablaZonaService);
        var opciones = new OpcionesLlave(ec.Categoria.TipoFormato, cuposPorZona, subirSiguiente);
        var extras = LlaveHelper.ConstruirExtrasPromovidas(promovidas);

        if (promovidas.Count == 0)
        {
            var nombres = zonasClasificados.Select(z => z.NombreZona).ToList();
            var cantidades = zonasClasificados.Select(z => z.Filas.Count).ToList();
            var plantilla = llavesService.GenerarPlantilla(nombres, cantidades, opciones);
            return llavesService.ResolverEtiquetas(plantilla.Nodos, zonasClasificados);
        }

        var nombresConProm = zonasClasificados.Select(z => z.NombreZona).Append("Promovidas").ToList();
        var cantidadesConProm = zonasClasificados.Select(z => z.Filas.Count).Append(promovidas.Count).ToList();
        var plantillaConProm = llavesService.GenerarPlantilla(nombresConProm, cantidadesConProm, opciones);
        var nodosAjustados = plantillaConProm.Nodos
            .Select(n => n with
            {
                Etiqueta1 = ReemplazarEtiquetaPromovida(n.Etiqueta1, promovidas.Count),
                Etiqueta2 = ReemplazarEtiquetaPromovida(n.Etiqueta2, promovidas.Count)
            })
            .ToList();

        return llavesService.ResolverEtiquetas(nodosAjustados, zonasClasificados, extras);
    }

    private static string? ReemplazarEtiquetaPromovida(string? etiqueta, int totalPromovidas)
    {
        if (string.IsNullOrWhiteSpace(etiqueta) ||
            !etiqueta.EndsWith(" Promovidas]", StringComparison.OrdinalIgnoreCase))
        {
            return etiqueta;
        }

        if (totalPromovidas == 1)
        {
            return LlaveHelper.EtiquetaPromovida;
        }

        var numTexto = etiqueta.TrimStart('[').Split('°')[0];
        return $"[Promovida {numTexto}]";
    }
}
