namespace Application.Interfaces.Security;

/// <summary>
/// Genera códigos PIN numéricos aleatorios criptográficamente seguros.
/// </summary>
public interface IPinGeneratorService
{
    string GenerarPinNumerico(int digitos = 6);
}
