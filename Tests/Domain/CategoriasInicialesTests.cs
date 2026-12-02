using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace CircuitoMenores.Tests.Domain;

public sealed class CategoriasInicialesTests
{
    [Fact]
    public void Todas_DebeContenerLasOnceCategoriasOficialesEnOrden()
    {
        var categorias = CategoriasIniciales.Todas;

        Assert.Equal(11, categorias.Count);
        Assert.Equal(6, categorias.Count(c => c.TipoFormato == TipoFormatoCategoria.Escuelita4Games));
        Assert.Equal(5, categorias.Count(c => c.TipoFormato == TipoFormatoCategoria.Competencia6Games));

        var nombresEsperados = new[]
        {
            "D5",
            "D3 menor",
            "D3 mayor",
            "D2 menor",
            "D2 mayor",
            "D1",
            "Competencia A",
            "Competencia B",
            "Competencia C",
            "Competencia D",
            "Competencia E"
        };

        Assert.Equal(nombresEsperados, categorias.Select(c => c.Nombre));
        Assert.Equal(Enumerable.Range(1, 11), categorias.Select(c => c.Orden));
        Assert.Equal(11, categorias.Select(c => c.Id).Distinct().Count());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_DebeFallar_CuandoNombreEsVacio(string nombreInvalido)
    {
        Assert.Throws<DomainException>(() =>
            new Categoria(Guid.NewGuid(), nombreInvalido, TipoFormatoCategoria.Escuelita4Games, 1));
    }

    [Fact]
    public void Constructor_DebeFallar_CuandoIdEsVacio()
    {
        Assert.Throws<DomainException>(() =>
            new Categoria(Guid.Empty, "D5", TipoFormatoCategoria.Escuelita4Games, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_DebeFallar_CuandoOrdenNoEsPositivo(int ordenInvalido)
    {
        Assert.Throws<DomainException>(() =>
            new Categoria(Guid.NewGuid(), "D5", TipoFormatoCategoria.Escuelita4Games, ordenInvalido));
    }
}
