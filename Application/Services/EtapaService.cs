using Application.DTOs.Etapas;
using Application.Exceptions;
using Application.Interfaces.Caching;
using Application.Interfaces.Persistence;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace Application.Services;

/// <summary>
/// Gestión de etapas del circuito, precios, publicación y asignación de organizador.
/// </summary>
public sealed class EtapaService(
    IEtapaRepository etapaRepo,
    IUsuarioRepository usuarioRepo,
    ICategoriaRepository categoriaRepo,
    IPublicCacheService publicCache)
{
    public async Task<IReadOnlyList<EtapaResumenDto>> ListarAsync(
        Guid userId,
        bool esSuperAdmin,
        CancellationToken ct = default)
    {
        var etapas = await etapaRepo.GetAllAsync(ct);
        return etapas
            .Where(e => esSuperAdmin || e.Estado != EstadoEtapa.Borrador || e.OrganizadorId == userId)
            .OrderByDescending(e => e.Anio)
            .ThenByDescending(e => e.NumeroEtapa)
            .Select(MapearResumen)
            .ToList();
    }

    public async Task<EtapaDetalleDto> ObtenerDetalleAsync(
        Guid etapaId,
        Guid userId,
        bool esSuperAdmin,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        if (!esSuperAdmin && etapa.Estado == EstadoEtapa.Borrador && etapa.OrganizadorId != userId)
        {
            throw new ForbiddenException("No tenés permiso para consultar una etapa en borrador.");
        }

        return MapearDetalle(etapa);
    }

    public async Task<EtapaDetalleDto> CrearAsync(CrearEtapaDto dto, CancellationToken ct = default)
    {
        var organizador = await usuarioRepo.GetByIdAsync(dto.OrganizadorId, ct)
            ?? throw new NotFoundException($"No se encontró el organizador '{dto.OrganizadorId}'.");

        if (!organizador.Activo)
        {
            throw new DomainException("El usuario organizador debe estar activo.");
        }

        if (await etapaRepo.ExistsByAnioYNumeroAsync(dto.Anio, dto.NumeroEtapa, ct))
        {
            throw new ConflictException($"Ya existe la etapa N° {dto.NumeroEtapa} para el año {dto.Anio}.");
        }

        var categoriasBase = await categoriaRepo.GetAllOrderedAsync(ct);
        var etapa = new Etapa(
            Guid.NewGuid(),
            dto.Nombre,
            dto.Anio,
            dto.NumeroEtapa,
            dto.OrganizadorId,
            dto.PrecioEscuelita,
            dto.PrecioCompetencia);

        var etapaCategorias = categoriasBase
            .Select(c => new EtapaCategoria(Guid.NewGuid(), etapa.Id, c.Id))
            .ToList();

        await etapaRepo.AddConCategoriasAsync(etapa, etapaCategorias, ct);

        var creada = await etapaRepo.GetByIdDetalleAsync(etapa.Id, ct)
            ?? throw new NotFoundException("No se pudo recuperar la etapa recién creada.");

        return MapearDetalle(creada);
    }

    public async Task<EtapaResumenDto> CambiarOrganizadorAsync(
        Guid etapaId,
        CambiarOrganizadorDto dto,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetTrackedByIdAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        var organizador = await usuarioRepo.GetByIdAsync(dto.OrganizadorId, ct)
            ?? throw new NotFoundException($"No se encontró el organizador '{dto.OrganizadorId}'.");

        if (!organizador.Activo)
        {
            throw new DomainException("El usuario organizador debe estar activo.");
        }

        etapa.CambiarOrganizador(dto.OrganizadorId);
        await etapaRepo.SaveChangesAsync(ct);

        var actualizada = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)!;
        return MapearResumen(actualizada!);
    }

    public async Task<EtapaResumenDto> CambiarPublicacionAsync(
        Guid etapaId,
        CambiarPublicacionDto dto,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetTrackedByIdAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        etapa.EstablecerPublicacion(dto.Publicada);
        await etapaRepo.SaveChangesAsync(ct);

        publicCache.InvalidarEtapasPublicadas();
        publicCache.InvalidarEtapa(etapaId);

        var actualizada = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)!;
        return MapearResumen(actualizada!);
    }

    public async Task<EtapaResumenDto> ActualizarPreciosAsync(
        Guid etapaId,
        ActualizarPreciosDto dto,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetTrackedByIdAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        etapa.ActualizarPrecios(dto.PrecioEscuelita, dto.PrecioCompetencia);
        await etapaRepo.SaveChangesAsync(ct);

        var actualizada = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)!;
        return MapearResumen(actualizada!);
    }

    public async Task<EtapaResumenDto> CambiarEstadoAsync(
        Guid etapaId,
        CambiarEstadoEtapaDto dto,
        CancellationToken ct = default)
    {
        var etapa = await etapaRepo.GetTrackedByIdAsync(etapaId, ct)
            ?? throw new NotFoundException($"No se encontró la etapa '{etapaId}'.");

        etapa.CambiarEstado(dto.Estado);
        await etapaRepo.SaveChangesAsync(ct);

        publicCache.InvalidarEtapasPublicadas();
        publicCache.InvalidarEtapa(etapaId);

        var actualizada = await etapaRepo.GetByIdDetalleAsync(etapaId, ct)!;
        return MapearResumen(actualizada!);
    }

    private static EtapaResumenDto MapearResumen(Etapa e) => new(
        e.Id,
        e.Nombre,
        e.Anio,
        e.NumeroEtapa,
        e.OrganizadorId,
        e.Organizador?.Nombre ?? string.Empty,
        e.PrecioEscuelita,
        e.PrecioCompetencia,
        e.Estado.ToString(),
        e.Publicada,
        e.CreatedAtUtc);

    private static EtapaDetalleDto MapearDetalle(Etapa e)
    {
        var categorias = e.EtapaCategorias
            .OrderBy(ec => ec.Categoria.Orden)
            .Select(ec => new EtapaCategoriaDto(
                ec.Id,
                ec.CategoriaId,
                ec.Categoria.Nombre,
                ec.Categoria.TipoFormato.ToString(),
                ec.Categoria.Orden,
                ec.CantidadZonas,
                ec.Estado.ToString()))
            .ToList();

        return new EtapaDetalleDto(
            e.Id,
            e.Nombre,
            e.Anio,
            e.NumeroEtapa,
            e.OrganizadorId,
            e.Organizador?.Nombre ?? string.Empty,
            e.PrecioEscuelita,
            e.PrecioCompetencia,
            e.Estado.ToString(),
            e.Publicada,
            e.CreatedAtUtc,
            categorias);
    }
}
