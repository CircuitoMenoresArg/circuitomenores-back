using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Application.DTOs.Etapas;

public sealed record EtapaResumenDto(
    Guid Id,
    string Nombre,
    int Anio,
    int NumeroEtapa,
    Guid OrganizadorId,
    string OrganizadorNombre,
    decimal PrecioEscuelita,
    decimal PrecioCompetencia,
    string Estado,
    bool Publicada,
    DateTimeOffset CreatedAtUtc);

public sealed record EtapaCategoriaDto(
    Guid Id,
    Guid CategoriaId,
    string CategoriaNombre,
    string TipoFormato,
    int Orden,
    int CantidadZonas,
    string Estado);

public sealed record EtapaDetalleDto(
    Guid Id,
    string Nombre,
    int Anio,
    int NumeroEtapa,
    Guid OrganizadorId,
    string OrganizadorNombre,
    decimal PrecioEscuelita,
    decimal PrecioCompetencia,
    string Estado,
    bool Publicada,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<EtapaCategoriaDto> Categorias);

public sealed record CrearEtapaDto(
    [Required] [MaxLength(120)] string Nombre,
    [Range(2020, 2100)] int Anio,
    [Range(1, 1000)] int NumeroEtapa,
    [Required] Guid OrganizadorId,
    [Range(0, 10000000)] decimal PrecioEscuelita,
    [Range(0, 10000000)] decimal PrecioCompetencia);

public sealed record CambiarOrganizadorDto([Required] Guid OrganizadorId);

public sealed record CambiarPublicacionDto(bool Publicada);

public sealed record ActualizarPreciosDto(
    [Range(0, 10000000)] decimal PrecioEscuelita,
    [Range(0, 10000000)] decimal PrecioCompetencia);

public sealed record CambiarEstadoEtapaDto(EstadoEtapa Estado);
