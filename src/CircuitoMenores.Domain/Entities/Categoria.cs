using CircuitoMenores.Domain.Enums;

namespace CircuitoMenores.Domain.Entities;

/// <summary>
/// Representa una categoría oficial del Circuito de Menores de Pádel.
/// </summary>
public class Categoria
{
    private Categoria()
    {
    }

    public Categoria(Guid id, string nombre, TipoFormatoCategoria tipoFormato, int orden)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("El identificador de la categoría no puede ser vacío.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ArgumentException("El nombre de la categoría es obligatorio.", nameof(nombre));
        }

        if (!Enum.IsDefined(tipoFormato))
        {
            throw new ArgumentOutOfRangeException(nameof(tipoFormato), "El formato de categoría no es válido.");
        }

        if (orden <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(orden), "El orden de la categoría debe ser mayor a cero.");
        }

        Id = id;
        Nombre = nombre.Trim();
        TipoFormato = tipoFormato;
        Orden = orden;
    }

    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public TipoFormatoCategoria TipoFormato { get; private set; }
    public int Orden { get; private set; }
}
