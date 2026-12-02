using Domain.Enums;

namespace Domain.Services.Models;

/// <summary>
/// Resumen deportivo de un partido perteneciente a una zona.
/// </summary>
public sealed record PartidoZonaInput(
    Guid Pareja1Id,
    Guid Pareja2Id,
    EstadoPartido Estado,
    Guid? GanadorId,
    int SetsP1,
    int SetsP2,
    int GamesP1,
    int GamesP2);

/// <summary>
/// Fila calculada de la tabla de posiciones de una zona.
/// </summary>
public sealed record FilaTablaZona(
    int Posicion,
    Guid ParejaId,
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

/// <summary>
/// Resultado completo del cálculo de posiciones y desempates de una zona.
/// </summary>
public sealed record TablaZonaResult(
    IReadOnlyList<FilaTablaZona> Filas,
    bool ZonaCompleta,
    bool RequiereDesempate,
    IReadOnlyList<IReadOnlyList<Guid>> GruposEmpatados);
