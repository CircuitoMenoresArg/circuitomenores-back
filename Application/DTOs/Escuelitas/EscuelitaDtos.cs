using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Escuelitas;

public sealed record EscuelitaDto(
    Guid Id,
    string Nombre,
    string Localidad,
    Guid ProfesorId,
    string ProfesorNombre);

public sealed record GuardarEscuelitaDto(
    [Required] [MaxLength(120)] string Nombre,
    [Required] [MaxLength(100)] string Localidad,
    [Required] Guid ProfesorId);
