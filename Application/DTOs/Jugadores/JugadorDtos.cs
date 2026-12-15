using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Jugadores;

public sealed record JugadorDto(
    Guid Id,
    string Nombre,
    string Apellido,
    string? Dni,
    DateOnly? FechaNacimiento,
    Guid EscuelitaId,
    string EscuelitaNombre,
    Guid? CategoriaHabitualId = null,
    string? CategoriaHabitualNombre = null);

public sealed record GuardarJugadorDto(
    [Required] [MaxLength(80)] string Nombre,
    [Required] [MaxLength(80)] string Apellido,
    [MaxLength(20)] string? Dni,
    DateOnly? FechaNacimiento,
    [Required] Guid EscuelitaId,
    Guid? CategoriaHabitualId = null);
