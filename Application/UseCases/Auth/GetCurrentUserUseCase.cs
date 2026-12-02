using Application.DTOs.Auth;
using Application.Exceptions;
using Application.Interfaces.Persistence;

namespace Application.UseCases.Auth;

/// <summary>
/// Obtiene el perfil autenticado del usuario actual validando que siga activo en base de datos.
/// </summary>
public sealed class GetCurrentUserUseCase(IUsuarioRepository usuarioRepository)
{
    public async Task<UsuarioAutenticadoDto> ExecuteAsync(Guid userId, CancellationToken ct = default)
    {
        if (userId == Guid.Empty)
        {
            throw new UnauthorizedException("Usuario no autenticado.");
        }

        var usuario = await usuarioRepository.GetByIdAsync(userId, ct);
        if (usuario is null || !usuario.Activo)
        {
            throw new UnauthorizedException("Usuario no autenticado o inactivo.");
        }

        return new UsuarioAutenticadoDto(
            usuario.Id,
            usuario.Nombre,
            usuario.Email,
            usuario.Rol.ToString());
    }
}
