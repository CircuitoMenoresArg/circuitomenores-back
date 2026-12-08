using Application.DTOs.Llaves;
using Application.DTOs.Zonas;

namespace Application.DTOs.Planillero;

public sealed record PartidoPlanilleroDto(
    Guid Id,
    Guid EtapaCategoriaId,
    string CategoriaNombre,
    string TipoFormato,
    Guid? ZonaId,
    string? ZonaNombre,
    Guid? Pareja1Id,
    string? Pareja1Nombre,
    string? Escuelita1Nombre,
    Guid? Pareja2Id,
    string? Pareja2Nombre,
    string? Escuelita2Nombre,
    Guid EtapaSedeJornadaId,
    DateOnly FechaJornada,
    int? NumeroCancha,
    DateTimeOffset? FechaHoraProgramada,
    string Estado,
    Guid? ParejaGanadoraId,
    string? Observacion,
    bool PuedeEditar,
    Guid ConcurrencyToken,
    IReadOnlyList<SetPartidoDto> Sets,
    string? InstanciaLlave = null);

public sealed record ResultadoPlanilleroCargadoDto(
    PartidoPlanilleroDto Partido,
    TablaZonaDto? TablaZona,
    LlaveDetalleDto? LlaveActualizada = null);
