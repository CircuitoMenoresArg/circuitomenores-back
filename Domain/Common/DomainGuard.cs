using Domain.Exceptions;

namespace Domain.Common;

internal static class DomainGuard
{
    public static Guid NotEmpty(Guid value, string message)
    {
        if (value == Guid.Empty)
        {
            throw new DomainException(message);
        }

        return value;
    }

    public static string RequiredText(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"El campo {fieldName} es obligatorio.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"El campo {fieldName} no puede superar los {maxLength} caracteres.");
        }

        return trimmed;
    }

    public static string? OptionalText(string? value, int maxLength, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"El campo {fieldName} no puede superar los {maxLength} caracteres.");
        }

        return trimmed;
    }

    public static decimal NonNegative(decimal value, string fieldName)
    {
        if (value < 0)
        {
            throw new DomainException($"El campo {fieldName} no puede ser negativo.");
        }

        return value;
    }

    public static int Positive(int value, string fieldName)
    {
        if (value <= 0)
        {
            throw new DomainException($"El campo {fieldName} debe ser mayor a cero.");
        }

        return value;
    }
}
