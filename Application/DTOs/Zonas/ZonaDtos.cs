using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Zonas;

public sealed record GenerarZonasDto(
    [Range(1, 64)] int? CantidadZonas = null,
    bool RegenerarSiExisten = false);

public sealed record AsignacionZonaDto(
    [Required] Guid ZonaId,
    [Required] IReadOnlyList<Guid> ParejasIds);

public sealed record ReubicarParejasZonasDto(
    [Required] IReadOnlyList<AsignacionZonaDto> Zonas);

public sealed record CerrarZonaDto(
    IReadOnlyList<Guid>? OrdenManualParejas = null,
    [MaxLength(300)] string? MotivoDesempateManual = null,
    Guid? ConcurrencyToken = null);

public sealed record SetPartidoDto(
    int NumeroSet,
    int GamesPareja1,
    int GamesPareja2,
    int? TiebreakPareja1,
    int? TiebreakPareja2,
    bool EsSuperTiebreak);

public sealed record ParejaResumenZonaDto(
    Guid Id,
    string Jugador1Nombre,
    string Escuelita1Nombre,
    string Jugador2Nombre,
    string Escuelita2Nombre,
    int? PosicionEnZona);

public sealed record PartidoZonaDto(
    Guid Id,
    Guid EtapaCategoriaId,
    Guid? ZonaId,
    Guid? Pareja1Id,
    string? Pareja1Nombre,
    Guid? Pareja2Id,
    string? Pareja2Nombre,
    Guid? EtapaSedeJornadaId,
    string? SedeNombre,
    int? NumeroCancha,
    DateTimeOffset? FechaHoraProgramada,
    string Estado,
    Guid? ParejaGanadoraId,
    string? Observacion,
    Guid ConcurrencyToken,
    IReadOnlyList<SetPartidoDto> Sets);

public sealed record FilaTablaZonaDto(
    int Posicion,
    Guid ParejaId,
    string ParejaNombre,
    int PJ,
    int PG,
    int PP,
    int SF,
    int SC,
    int DifSets,
    int GF,
    int GC,
    int DifGames,
    bool EmpatePendiente);

public sealed record TablaZonaDto(
    IReadOnlyList<FilaTablaZonaDto> Filas,
    bool ZonaCompleta,
    bool RequiereDesempate,
    IReadOnlyList<IReadOnlyList<Guid>> GruposEmpatados);

public sealed record ZonaDetalleDto(
    Guid Id,
    Guid EtapaCategoriaId,
    string Nombre,
    bool Cerrada,
    bool DesempateManualAplicado,
    string? MotivoDesempateManual,
    Guid ConcurrencyToken,
    IReadOnlyList<ParejaResumenZonaDto> Parejas,
    IReadOnlyList<PartidoZonaDto> Partidos,
    TablaZonaDto Tabla);
