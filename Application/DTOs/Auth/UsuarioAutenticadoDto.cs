namespace Application.DTOs.Auth;

public sealed record UsuarioAutenticadoDto(
    Guid Id,
    string Nombre,
    string Email,
    string Rol);
