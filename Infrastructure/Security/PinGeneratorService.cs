using System.Security.Cryptography;
using Application.Interfaces.Security;

namespace Infrastructure.Security;

public sealed class PinGeneratorService : IPinGeneratorService
{
    public string GenerarPinNumerico(int digitos = 6)
    {
        if (digitos is < 4 or > 10)
        {
            throw new ArgumentOutOfRangeException(nameof(digitos), "El PIN debe tener entre 4 y 10 dígitos.");
        }

        var chars = new char[digitos];
        for (var i = 0; i < digitos; i++)
        {
            chars[i] = (char)('0' + RandomNumberGenerator.GetInt32(0, 10));
        }

        return new string(chars);
    }
}
