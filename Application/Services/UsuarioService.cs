using Application.DTOs.Usuarios;
using Application.Exceptions;
using Application.Interfaces.Persistence;
using Application.Interfaces.Security;
using Domain.Entities;
using Domain.Exceptions;

namespace Application.Services;

/// <summary>
/// Gestión administrativa de cuentas de usuario.
/// </summary>
public sealed class UsuarioService(
    IUsuarioRepository usuarioRepo,
    IPasswordHasherService passwordHasher)
{
    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync(CancellationToken ct = default)
    {
        var usuarios = await usuarioRepo.GetAllAsync(ct);
        return usuarios
            .OrderBy(u => u.Nombre, StringComparer.OrdinalIgnoreCase)
            .Select(MapearDto)
            .ToList();
    }

    public async Task<UsuarioDto> CrearAsync(CrearUsuarioDto dto, CancellationToken ct = default)
    {
        var emailNormalizado = Usuario.NormalizarEmail(dto.Email);
        if (await usuarioRepo.ExistsByEmailAsync(emailNormalizado, ct))
        {
            throw new ConflictException($"Ya existe un usuario registrado con el email '{emailNormalizado}'.");
        }

        var hash = passwordHasher.Hash(dto.Password);
        var usuario = new Usuario(Guid.NewGuid(), dto.Nombre, emailNormalizado, hash, dto.Rol);
        await usuarioRepo.AddAsync(usuario, ct);

        return MapearDto(usuario);
    }

    public async Task<UsuarioDto> CambiarEstadoAsync(
        Guid usuarioId,
        CambiarEstadoUsuarioDto dto,
        CancellationToken ct = default)
    {
        var usuario = await usuarioRepo.GetTrackedByIdAsync(usuarioId, ct)
            ?? throw new NotFoundException($"No se encontró el usuario '{usuarioId}'.");

        if (dto.Activo)
        {
            usuario.Activar();
        }
        else
        {
            usuario.Desactivar();
        }

        await usuarioRepo.SaveChangesAsync(ct);
        return MapearDto(usuario);
    }

    public async Task ResetearPasswordAsync(
        Guid usuarioId,
        ResetearPasswordUsuarioDto dto,
        CancellationToken ct = default)
    {
        var usuario = await usuarioRepo.GetTrackedByIdAsync(usuarioId, ct)
            ?? throw new NotFoundException($"No se encontró el usuario '{usuarioId}'.");

        usuario.ActualizarPasswordHash(passwordHasher.Hash(dto.NuevoPassword));
        await usuarioRepo.SaveChangesAsync(ct);
    }

    public async Task CambiarMiPasswordAsync(
        Guid usuarioId,
        CambiarMiPasswordDto dto,
        CancellationToken ct = default)
    {
        var usuario = await usuarioRepo.GetTrackedByIdAsync(usuarioId, ct)
            ?? throw new NotFoundException($"No se encontró el usuario '{usuarioId}'.");

        if (!passwordHasher.Verify(usuario.PasswordHash, dto.PasswordActual))
        {
            throw new DomainException("La contraseña actual es incorrecta.");
        }

        usuario.ActualizarPasswordHash(passwordHasher.Hash(dto.NuevoPassword));
        await usuarioRepo.SaveChangesAsync(ct);
    }

    private static UsuarioDto MapearDto(Usuario u) =>
        new(u.Id, u.Nombre, u.Email, u.Rol.ToString(), u.Activo, u.CreatedAtUtc);
}
