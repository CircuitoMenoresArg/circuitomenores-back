namespace CircuitoMenores.Application.Categorias;

/// <summary>
/// Representación pública de una categoría para la API.
/// </summary>
public sealed record CategoriaDto(
    Guid Id,
    string Nombre,
    string TipoFormato,
    int Orden);
