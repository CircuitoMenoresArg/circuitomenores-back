using CircuitoMenores.Domain.Entities;
using CircuitoMenores.Domain.Enums;

namespace CircuitoMenores.Domain.Constants;

/// <summary>
/// Catálogo oficial inicial de las 11 categorías del Circuito de Menores.
/// </summary>
public static class CategoriasIniciales
{
    public static readonly IReadOnlyList<Categoria> Todas = new List<Categoria>
    {
        new(Guid.Parse("11111111-1111-1111-1111-111111111101"), "D5", TipoFormatoCategoria.Escuelita4Games, 1),
        new(Guid.Parse("11111111-1111-1111-1111-111111111102"), "D3 menor", TipoFormatoCategoria.Escuelita4Games, 2),
        new(Guid.Parse("11111111-1111-1111-1111-111111111103"), "D3 mayor", TipoFormatoCategoria.Escuelita4Games, 3),
        new(Guid.Parse("11111111-1111-1111-1111-111111111104"), "D2 menor", TipoFormatoCategoria.Escuelita4Games, 4),
        new(Guid.Parse("11111111-1111-1111-1111-111111111105"), "D2 mayor", TipoFormatoCategoria.Escuelita4Games, 5),
        new(Guid.Parse("11111111-1111-1111-1111-111111111106"), "D1", TipoFormatoCategoria.Escuelita4Games, 6),
        new(Guid.Parse("11111111-1111-1111-1111-111111111107"), "Competencia A", TipoFormatoCategoria.Competencia6Games, 7),
        new(Guid.Parse("11111111-1111-1111-1111-111111111108"), "Competencia B", TipoFormatoCategoria.Competencia6Games, 8),
        new(Guid.Parse("11111111-1111-1111-1111-111111111109"), "Competencia C", TipoFormatoCategoria.Competencia6Games, 9),
        new(Guid.Parse("11111111-1111-1111-1111-111111111110"), "Competencia D", TipoFormatoCategoria.Competencia6Games, 10),
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Competencia E", TipoFormatoCategoria.Competencia6Games, 11)
    }.AsReadOnly();
}
