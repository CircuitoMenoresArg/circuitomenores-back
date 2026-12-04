using System.ComponentModel.DataAnnotations;
using Application.DTOs.Llaves;
using Application.DTOs.Zonas;
using Domain.Enums;

namespace Application.DTOs.Partidos;

public sealed record SetPartidoInputDto(
    [Range(1, 3)] int NumeroSet,
    [Range(0, 20)] int GamesPareja1,
    [Range(0, 20)] int GamesPareja2,
    [Range(0, 50)] int? TiebreakPareja1 = null,
    [Range(0, 50)] int? TiebreakPareja2 = null,
    bool EsSuperTiebreak = false);

public sealed record CargarResultadoPartidoDto(
    EstadoPartido Estado,
    Guid? GanadorDeclaradoId = null,
    IReadOnlyList<SetPartidoInputDto>? Sets = null,
    [MaxLength(500)] string? Observacion = null,
    Guid? ConcurrencyToken = null,
    bool ForzarResetLlave = false);

public sealed record ResultadoPartidoCargadoDto(
    PartidoZonaDto Partido,
    TablaZonaDto? TablaZona,
    LlaveDetalleDto? LlaveActualizada = null,
    IReadOnlyList<Guid>? PartidosReseteados = null);
