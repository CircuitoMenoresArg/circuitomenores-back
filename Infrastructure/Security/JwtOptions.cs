namespace Infrastructure.Security;

/// <summary>
/// Configuración de emisión y validación de JWT obtenida por entorno/configuración.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 480;
    public int PlanilleroExpirationMinutes { get; set; } = 720;

    public bool IsValid()
    {
        return TryValidate(out _);
    }

    public void Validate()
    {
        if (!TryValidate(out var errorMessage))
        {
            throw new InvalidOperationException(errorMessage);
        }
    }

    private bool TryValidate(out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(SecretKey) || SecretKey.Trim().Length < 32)
        {
            errorMessage = "La configuración 'Jwt:SecretKey' es obligatoria y debe tener al menos 32 caracteres.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Issuer))
        {
            errorMessage = "La configuración 'Jwt:Issuer' es obligatoria.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Audience))
        {
            errorMessage = "La configuración 'Jwt:Audience' es obligatoria.";
            return false;
        }

        if (ExpirationMinutes <= 0)
        {
            errorMessage = "La configuración 'Jwt:ExpirationMinutes' debe ser mayor a cero.";
            return false;
        }

        if (PlanilleroExpirationMinutes <= 0)
        {
            errorMessage = "La configuración 'Jwt:PlanilleroExpirationMinutes' debe ser mayor a cero.";
            return false;
        }

        errorMessage = null;
        return true;
    }
}
