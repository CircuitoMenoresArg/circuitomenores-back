namespace Infrastructure.Security;

/// <summary>
/// Credenciales iniciales del SuperAdmin leídas desde variables de entorno para el seed idempotente.
/// </summary>
public sealed class SuperAdminSeedOptions
{
    public const string SectionName = "Seed:SuperAdmin";

    public string Nombre { get; set; } = "SuperAdmin";
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
