namespace Domain.Services.Models;

/// <summary>
/// Datos de un set individual para validar un marcador.
/// </summary>
public sealed record SetInput(
    int NumeroSet,
    int GamesP1,
    int GamesP2,
    int? TiebreakP1 = null,
    int? TiebreakP2 = null,
    bool EsSuperTiebreak = false);

/// <summary>
/// Resultado normalizado de un partido tras validar sus sets y estado.
/// </summary>
public sealed record ResultadoMarcador(
    Guid GanadorId,
    int SetsP1,
    int SetsP2,
    int GamesP1,
    int GamesP2,
    IReadOnlyList<SetInput> SetsNormalizados);
