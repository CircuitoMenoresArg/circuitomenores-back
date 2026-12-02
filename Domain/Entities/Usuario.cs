using Domain.Common;
using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Cuenta de usuario del sistema (SuperAdmin o Profesor/Organizador).
/// </summary>
public class Usuario : BaseEntity
{
    private readonly List<Escuelita> _escuelitas = [];
    private readonly List<Etapa> _etapasOrganizadas = [];

    private Usuario()
    {
    }

    public Usuario(
        Guid id,
        string nombre,
        string email,
        string passwordHash,
        RolUsuario rol,
        bool activo = true,
        DateTimeOffset? createdAtUtc = null)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador del usuario no puede ser vacío.");
        Nombre = DomainGuard.RequiredText(nombre, 120, "nombre");
        Email = NormalizarEmail(email);
        PasswordHash = DomainGuard.RequiredText(passwordHash, 512, "hash de contraseña");

        if (!Enum.IsDefined(rol))
        {
            throw new DomainException("El rol de usuario no es válido.");
        }

        Rol = rol;
        Activo = activo;
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
    }

    public string Nombre { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public RolUsuario Rol { get; private set; }
    public bool Activo { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<Escuelita> Escuelitas => _escuelitas;
    public IReadOnlyCollection<Etapa> EtapasOrganizadas => _etapasOrganizadas;

    public void ActualizarPasswordHash(string nuevoPasswordHash)
    {
        PasswordHash = DomainGuard.RequiredText(nuevoPasswordHash, 512, "hash de contraseña");
    }

    public void Activar() => Activo = true;

    public void Desactivar() => Activo = false;

    public static string NormalizarEmail(string email)
    {
        var normalized = DomainGuard.RequiredText(email, 200, "email").ToLowerInvariant();
        if (!normalized.Contains('@', StringComparison.Ordinal) || normalized.StartsWith('@') || normalized.EndsWith('@'))
        {
            throw new DomainException("El formato del email no es válido.");
        }

        return normalized;
    }
}
