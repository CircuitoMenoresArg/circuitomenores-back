using Domain.Common;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Jugador del padrón histórico del circuito asociado a una escuelita actual.
/// </summary>
public class Jugador : BaseEntity
{
    private Jugador()
    {
    }

    public Jugador(
        Guid id,
        string nombre,
        string apellido,
        Guid escuelitaId,
        string? dni = null,
        DateOnly? fechaNacimiento = null,
        Guid? categoriaHabitualId = null)
    {
        Id = DomainGuard.NotEmpty(id, "El identificador del jugador no puede ser vacío.");
        Nombre = DomainGuard.RequiredText(nombre, 80, "nombre del jugador");
        Apellido = DomainGuard.RequiredText(apellido, 80, "apellido del jugador");
        EscuelitaId = DomainGuard.NotEmpty(escuelitaId, "La escuelita del jugador es obligatoria.");
        Dni = NormalizarDni(dni);
        FechaNacimiento = fechaNacimiento;
        CategoriaHabitualId = ValidarCategoriaHabitual(categoriaHabitualId);
    }

    public string Nombre { get; private set; } = string.Empty;
    public string Apellido { get; private set; } = string.Empty;
    public string? Dni { get; private set; }
    public DateOnly? FechaNacimiento { get; private set; }
    public Guid EscuelitaId { get; private set; }
    public Guid? CategoriaHabitualId { get; private set; }

    public Escuelita Escuelita { get; private set; } = null!;
    public Categoria? CategoriaHabitual { get; private set; }

    public void Actualizar(
        string nombre,
        string apellido,
        string? dni,
        DateOnly? fechaNacimiento,
        Guid escuelitaId,
        Guid? categoriaHabitualId = null)
    {
        Nombre = DomainGuard.RequiredText(nombre, 80, "nombre del jugador");
        Apellido = DomainGuard.RequiredText(apellido, 80, "apellido del jugador");
        Dni = NormalizarDni(dni);
        FechaNacimiento = fechaNacimiento;
        EscuelitaId = DomainGuard.NotEmpty(escuelitaId, "La escuelita del jugador es obligatoria.");
        CategoriaHabitualId = ValidarCategoriaHabitual(categoriaHabitualId);
    }

    private static Guid? ValidarCategoriaHabitual(Guid? categoriaHabitualId)
    {
        if (categoriaHabitualId.HasValue && categoriaHabitualId.Value == Guid.Empty)
        {
            throw new DomainException("La categoría habitual indicada no es válida.");
        }

        return categoriaHabitualId;
    }

    public void CambiarEscuelita(Guid nuevaEscuelitaId)
    {
        EscuelitaId = DomainGuard.NotEmpty(nuevaEscuelitaId, "La escuelita del jugador es obligatoria.");
    }

    public static string? NormalizarDni(string? dni)
    {
        if (string.IsNullOrWhiteSpace(dni))
        {
            return null;
        }

        var limpio = dni.Replace(".", string.Empty, StringComparison.Ordinal)
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Trim();

        if (limpio.Length == 0)
        {
            return null;
        }

        if (limpio.Length > 20)
        {
            throw new DomainException("El DNI no puede superar los 20 caracteres.");
        }

        return limpio;
    }
}
