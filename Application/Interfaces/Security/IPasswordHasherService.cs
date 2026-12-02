namespace Application.Interfaces.Security;

/// <summary>
/// Servicio de hash criptográfico seguro para contraseñas y PINs.
/// </summary>
public interface IPasswordHasherService
{
    string Hash(string secret);
    bool Verify(string hash, string secret);
}
