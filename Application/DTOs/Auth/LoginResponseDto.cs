namespace Application.DTOs.Auth;

public sealed record LoginResponseDto(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    UsuarioAutenticadoDto Usuario);
