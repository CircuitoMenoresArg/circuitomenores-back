using Domain.Exceptions;
using Domain.Services;
using Domain.Services.Models;

namespace CircuitoMenores.Tests.Domain;

public sealed class ArmadoZonasServiceTests
{
    private readonly ArmadoZonasService _service = new();

    [Theory]
    [InlineData(2, new[] { 2 })]
    [InlineData(3, new[] { 3 })]
    [InlineData(4, new[] { 4 })]
    [InlineData(5, new[] { 5 })]
    [InlineData(6, new[] { 3, 3 })]
    [InlineData(7, new[] { 4, 3 })]
    [InlineData(8, new[] { 4, 4 })]
    [InlineData(9, new[] { 3, 3, 3 })]
    [InlineData(10, new[] { 4, 3, 3 })]
    public void Armar_DistribucionAutomatica_DebeRespetarTamaniosEsperados(int totalParejas, int[] tamaniosEsperados)
    {
        var parejas = Enumerable.Range(0, totalParejas)
            .Select(_ => new ParejaZonaInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()))
            .ToList();

        var zonas = _service.Armar(parejas);

        Assert.Equal(tamaniosEsperados.Length, zonas.Count);
        Assert.Equal(tamaniosEsperados, zonas.Select(z => z.ParejasIds.Count).ToArray());
        Assert.Equal("Zona A", zonas[0].Nombre);

        var todasAsignadas = zonas.SelectMany(z => z.ParejasIds).ToList();
        Assert.Equal(totalParejas, todasAsignadas.Distinct().Count());
    }

    [Fact]
    public void Armar_DebeSepararParejasDeLaMismaEscuelitaCuandoSeaPosible()
    {
        var esc1 = Guid.NewGuid();
        var esc2 = Guid.NewGuid();
        var esc3 = Guid.NewGuid();

        var parejas = new List<ParejaZonaInput>
        {
            new(Guid.NewGuid(), esc1, esc1),
            new(Guid.NewGuid(), esc1, esc1),
            new(Guid.NewGuid(), esc2, esc2),
            new(Guid.NewGuid(), esc2, esc2),
            new(Guid.NewGuid(), esc3, esc3),
            new(Guid.NewGuid(), esc3, esc3)
        };

        var zonas = _service.Armar(parejas, cantidadZonas: 2);

        Assert.Equal(2, zonas.Count);
        foreach (var zona in zonas)
        {
            var escuelitasEnZona = zona.ParejasIds
                .Select(id => parejas.First(p => p.ParejaId == id).Escuelita1Id)
                .ToList();
            Assert.Equal(3, escuelitasEnZona.Distinct().Count());
        }
    }

    [Fact]
    public void GenerarCruces_CantidadImparYPar_DebeGenerarTodosContraTodosSinRepetirRonda()
    {
        var cinco = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToList();
        var crucesCinco = _service.GenerarCruces(cinco);

        Assert.Equal(10, crucesCinco.Count); // 5 * 4 / 2
        var paresUnicos = crucesCinco
            .Select(c => c.Pareja1Id.CompareTo(c.Pareja2Id) < 0 ? (c.Pareja1Id, c.Pareja2Id) : (c.Pareja2Id, c.Pareja1Id))
            .ToHashSet();
        Assert.Equal(10, paresUnicos.Count);

        foreach (var ronda in crucesCinco.GroupBy(c => c.Ronda))
        {
            var participantesRonda = ronda.SelectMany(c => new[] { c.Pareja1Id, c.Pareja2Id }).ToList();
            Assert.Equal(participantesRonda.Count, participantesRonda.Distinct().Count());
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)] // 6 parejas / 4 zonas dejaría zonas de 1 pareja
    public void Armar_CantidadZonasInvalida_DebeLanzarDomainException(int cantidadZonas)
    {
        var parejas = Enumerable.Range(0, 6)
            .Select(_ => new ParejaZonaInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()))
            .ToList();

        Assert.Throws<DomainException>(() => _service.Armar(parejas, cantidadZonas));
    }
}
