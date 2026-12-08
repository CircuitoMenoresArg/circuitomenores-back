using System.ComponentModel.DataAnnotations;
using Domain.Enums;

namespace Application.DTOs.Usuarios;

public sealed record UsuarioDto(
    Guid Id,
    string Nombre,
    string Email,
    string Rol,
    bool Activo,
    DateTimeOffset CreatedAtUtc);

public sealed record CrearUsuarioDto(
    [Required] [MaxLength(120)] string Nombre,
    [Required] [EmailAddress] [MaxLength(200)] string Email,
    [Required] [MinLength(8)] [MaxLength(200)] string Password,
    RolUsuario Rol = RolUsuario.Profesor);

public sealed record CambiarEstadoUsuarioDto(bool Activo);

public sealed record ResetearPasswordUsuarioDto(
    [Required] [MinLength(8)] [MaxLength(200)] string NuevoPassword);

public sealed record CambiarMiPasswordDto(
    [Required] [MinLength(1)] [MaxLength(200)] string PasswordActual,
    [Required] [MinLength(8)] [MaxLength(200)] string NuevoPassword);
