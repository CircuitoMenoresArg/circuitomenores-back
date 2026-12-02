namespace Domain.Services.Models;

/// <summary>
/// Configuración operativa de una jornada en sede para asignar turnos.
/// </summary>
public sealed record JornadaInput(
    Guid JornadaId,
    DateOnly Fecha,
    int Canchas,
    TimeOnly HoraInicio,
    TimeOnly? InicioBreak = null,
    TimeOnly? FinBreak = null,
    int DuracionMin = 40);

/// <summary>
/// Partido pendiente de programación horaria.
/// </summary>
public sealed record PartidoGrillaInput(
    Guid PartidoId,
    Guid? Pareja1Id,
    Guid? Pareja2Id,
    int Prioridad = 0);

/// <summary>
/// Turno horario y cancha asignados a un partido.
/// </summary>
public sealed record TurnoAsignado(
    Guid PartidoId,
    Guid JornadaId,
    int Cancha,
    DateTimeOffset Inicio,
    DateTimeOffset Fin,
    bool SinDescanso = false);

/// <summary>
/// Parámetros del algoritmo de grillado horario.
/// </summary>
public sealed record OpcionesGrilla(
    int DescansoTurnos = 1,
    bool PermitirSeguidos = false,
    TimeSpan? OffsetHorario = null);

/// <summary>
/// Resultado de la generación de grillado horario.
/// </summary>
public sealed record GrilladoResult(
    IReadOnlyList<TurnoAsignado> Turnos,
    IReadOnlyList<Guid> SinAsignar);
