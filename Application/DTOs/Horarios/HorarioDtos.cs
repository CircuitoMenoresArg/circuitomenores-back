using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Application.DTOs.Horarios;

public sealed record GenerarGrilladoDto(
    [Required] IReadOnlyList<Guid> JornadaIds,
    IReadOnlyList<Guid>? EtapaCategoriaIds = null,
    [Range(0, 10)] int DescansoTurnos = 1,
    bool PermitirSeguidos = false,
    bool ReprogramarExistentes = false,
    TipoJornada TipoJornada = TipoJornada.SabadoZonas);

public sealed record TurnoGeneradoDto(
    Guid PartidoId,
    Guid JornadaId,
    string SedeNombre,
    int NumeroCancha,
    DateTimeOffset Inicio,
    DateTimeOffset Fin,
    bool SinDescanso);

public sealed record GrilladoGeneradoDto(
    int TotalAsignados,
    int TotalSinDescanso,
    IReadOnlyList<TurnoGeneradoDto> Turnos,
    IReadOnlyList<Guid> SinAsignar);

public sealed record AsignarHorarioPartidoDto(
    [Required] Guid EtapaSedeJornadaId,
    [Range(1, 50)] int NumeroCancha,
    DateTimeOffset FechaHoraProgramada,
    Guid? ConcurrencyToken = null);

public sealed record PartidoHorarioDto(
    Guid PartidoId,
    Guid EtapaCategoriaId,
    string CategoriaNombre,
    string TipoFormato,
    Guid? ZonaId,
    string? ZonaNombre,
    Guid? Pareja1Id,
    string? Pareja1Nombre,
    Guid? Pareja2Id,
    string? Pareja2Nombre,
    Guid? EtapaSedeId,
    string? SedeNombre,
    Guid? EtapaSedeJornadaId,
    DateOnly? FechaJornada,
    int? NumeroCancha,
    DateTimeOffset? FechaHoraProgramada,
    string Estado,
    Guid? ParejaGanadoraId,
    Guid ConcurrencyToken,
    string? InstanciaLlave = null,
    int? OrdenEnLlave = null);
