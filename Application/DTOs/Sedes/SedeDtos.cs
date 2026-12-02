using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Application.DTOs.Sedes;

public sealed record JornadaDto(
    Guid Id,
    DateOnly Fecha,
    string TipoJornada,
    int CantidadCanchas,
    TimeOnly HoraInicio,
    TimeOnly? HoraInicioBreak,
    TimeOnly? HoraFinBreak,
    int DuracionTurnoMinutos,
    bool Cerrada);

public sealed record SedeDto(
    Guid Id,
    Guid EtapaId,
    string NombreComplejo,
    string Direccion,
    IReadOnlyList<JornadaDto> Jornadas);

public sealed record SedeConPinDto(
    SedeDto Sede,
    string PinPlanillero);

public sealed record PinRotadoDto(
    Guid SedeId,
    string PinPlanillero);

public sealed record CrearSedeDto(
    [Required] [MaxLength(120)] string NombreComplejo,
    [Required] [MaxLength(200)] string Direccion);

public sealed record ActualizarSedeDto(
    [Required] [MaxLength(120)] string NombreComplejo,
    [Required] [MaxLength(200)] string Direccion);

public sealed record GuardarJornadaDto(
    DateOnly Fecha,
    TipoJornada TipoJornada,
    [Range(1, 50)] int CantidadCanchas,
    TimeOnly HoraInicio,
    TimeOnly? HoraInicioBreak,
    TimeOnly? HoraFinBreak,
    [Range(10, 240)] int DuracionTurnoMinutos = 40);
