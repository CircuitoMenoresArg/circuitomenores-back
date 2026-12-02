using Application.DTOs.Auth;
using Application.Exceptions;
using Application.Interfaces.Persistence;
using Application.Interfaces.Security;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.UseCases.Auth;

/// <summary>
/// Autentica un usuario por email y contraseña emitiendo un token JWT.
/// </summary>
public sealed class LoginUseCase(
    IUsuarioRepository usuarioRepository,
    IPasswordHasherService passwordHasher,
    IJwtTokenService jwtTokenService)
{
    private const string CredencialesInvalidasMensaje = "Credenciales inválidas.";

    public async Task<LoginResponseDto> ExecuteAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new UnauthorizedException(CredencialesInvalidasMensaje);
        }

        string emailNormalizado;
        try
        {
            emailNormalizado = Usuario.NormalizarEmail(request.Email);
        }
        catch (DomainException)
        {
            throw new UnauthorizedException(CredencialesInvalidasMensaje);
        }

        var usuario = await usuarioRepository.GetByEmailAsync(emailNormalizado, ct);
        if (usuario is null || !usuario.Activo || !passwordHasher.Verify(usuario.PasswordHash, request.Password))
        {
            throw new UnauthorizedException(CredencialesInvalidasMensaje);
        }

        var tokenResult = jwtTokenService.GenerateToken(usuario);
        var usuarioDto = new UsuarioAutenticadoDto(
            usuario.Id,
            usuario.Nombre,
            usuario.Email,
            usuario.Rol.ToString());

        return new LoginResponseDto(tokenResult.AccessToken, tokenResult.ExpiresAtUtc, usuarioDto);
    }
}
