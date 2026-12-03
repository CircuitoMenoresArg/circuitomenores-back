namespace Domain.Services.Models;

/// <summary>
/// Pareja candidata para ser distribuida en zonas de una categoría.
/// </summary>
public sealed record ParejaZonaInput(
    Guid ParejaId,
    Guid Escuelita1Id,
    Guid Escuelita2Id);

/// <summary>
/// Cruce round-robin generado dentro de una zona con su número de ronda.
/// </summary>
public sealed record CruceZona(
    Guid Pareja1Id,
    Guid Pareja2Id,
    int Ronda);

/// <summary>
/// Zona armada con sus parejas asignadas y cruces todos contra todos.
/// </summary>
public sealed record ZonaArmada(
    string Nombre,
    IReadOnlyList<Guid> ParejasIds,
    IReadOnlyList<CruceZona> Cruces);
