using Domain.Common;
using Domain.Enums;
using Domain.Exceptions;

namespace Domain.Entities;

/// <summary>
/// Representa una categoría oficial del Circuito de Menores de Pádel.
/// </summary>
public class Categoria : BaseEntity
{
    private Categoria()
    {
    }

    public Categoria(Guid id, string nombre, TipoFormatoCategoria tipoFormato, int orden)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("El identificador de la categoría no puede ser vacío.");
        }

        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new DomainException("El nombre de la categoría es obligatorio.");
        }

        if (!Enum.IsDefined(tipoFormato))
        {
            throw new DomainException("El formato de categoría no es válido.");
        }

        if (orden <= 0)
        {
            throw new DomainException("El orden de la categoría debe ser mayor a cero.");
        }

        Id = id;
        Nombre = nombre.Trim();
        TipoFormato = tipoFormato;
        Orden = orden;
    }

    public string Nombre { get; private set; } = string.Empty;
    public TipoFormatoCategoria TipoFormato { get; private set; }
    public int Orden { get; private set; }
}
