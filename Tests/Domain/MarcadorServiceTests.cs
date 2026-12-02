using Domain.Enums;
using Domain.Exceptions;
using Domain.Services;
using Domain.Services.Models;

namespace CircuitoMenores.Tests.Domain;

public sealed class MarcadorServiceTests
{
    private readonly MarcadorService _service = new();
    private readonly Guid _p1 = Guid.NewGuid();
    private readonly Guid _p2 = Guid.NewGuid();

    [Fact]
    public void Escuelita_DosSetsNormalesYTiebreak33_DebeValidarYSumarGames()
    {
        var sets = new SetInput[]
        {
            new(1, 4, 2),
            new(2, 4, 3, TiebreakP1: 8, TiebreakP2: 6)
        };

        var res = _service.Validar(TipoFormatoCategoria.Escuelita4Games, EstadoPartido.Finalizado, _p1, _p2, sets);

        Assert.Equal(_p1, res.GanadorId);
        Assert.Equal(2, res.SetsP1);
        Assert.Equal(0, res.SetsP2);
        Assert.Equal(8, res.GamesP1);
        Assert.Equal(5, res.GamesP2);
    }

    [Fact]
    public void Escuelita_TercerSetSuperTiebreak_DebeNormalizarComoUnGameAlGanador()
    {
        var sets = new SetInput[]
        {
            new(1, 4, 1),
            new(2, 2, 4),
            new(3, 0, 0, TiebreakP1: 10, TiebreakP2: 12, EsSuperTiebreak: true)
        };

        var res = _service.Validar(TipoFormatoCategoria.Escuelita4Games, EstadoPartido.Finalizado, _p1, _p2, sets);

        Assert.Equal(_p2, res.GanadorId);
        Assert.Equal(1, res.SetsP1);
        Assert.Equal(2, res.SetsP2);
        Assert.Equal(6, res.GamesP1);
        Assert.Equal(6, res.GamesP2);
        Assert.Equal(0, res.SetsNormalizados[2].GamesP1);
        Assert.Equal(1, res.SetsNormalizados[2].GamesP2);
    }

    [Theory]
    [InlineData(4, 3, null, null)] // falta tiebreak en 4-3
    [InlineData(4, 3, 7, 6)]       // diferencia < 2 en TB
    [InlineData(4, 3, 9, 5)]       // superó 7 sin diferencia exacta de 2
    [InlineData(4, 3, 5, 7)]       // ganador de TB contradice games
    [InlineData(6, 2, null, null)] // games fuera de Escuelita
    public void Escuelita_MarcadoresInvalidos_DebenFallar(int g1, int g2, int? tb1, int? tb2)
    {
        var sets = new SetInput[]
        {
            new(1, g1, g2, tb1, tb2),
            new(2, 4, 0)
        };

        Assert.Throws<DomainException>(() =>
            _service.Validar(TipoFormatoCategoria.Escuelita4Games, EstadoPartido.Finalizado, _p1, _p2, sets));
    }

    [Theory]
    [InlineData(10, 9)]
    [InlineData(12, 8)]
    [InlineData(9, 7)]
    public void Escuelita_SuperTiebreakInvalido_DebeFallar(int tb1, int tb2)
    {
        var sets = new SetInput[]
        {
            new(1, 4, 1),
            new(2, 1, 4),
            new(3, 0, 0, tb1, tb2, EsSuperTiebreak: true)
        };

        Assert.Throws<DomainException>(() =>
            _service.Validar(TipoFormatoCategoria.Escuelita4Games, EstadoPartido.Finalizado, _p1, _p2, sets));
    }

    [Fact]
    public void Escuelita_TercerSetLuegoDe2a0_DebeFallar()
    {
        var sets = new SetInput[]
        {
            new(1, 4, 0),
            new(2, 4, 1),
            new(3, 1, 0, 10, 5, EsSuperTiebreak: true)
        };

        Assert.Throws<DomainException>(() =>
            _service.Validar(TipoFormatoCategoria.Escuelita4Games, EstadoPartido.Finalizado, _p1, _p2, sets));
    }

    [Fact]
    public void Competencia_TresSetsNormalesConTiebreak66_DebeValidar()
    {
        var sets = new SetInput[]
        {
            new(1, 7, 5),
            new(2, 6, 7, TiebreakP1: 4, TiebreakP2: 7),
            new(3, 6, 3)
        };

        var res = _service.Validar(TipoFormatoCategoria.Competencia6Games, EstadoPartido.Finalizado, _p1, _p2, sets);

        Assert.Equal(_p1, res.GanadorId);
        Assert.Equal(2, res.SetsP1);
        Assert.Equal(1, res.SetsP2);
        Assert.Equal(19, res.GamesP1);
        Assert.Equal(15, res.GamesP2);
    }

    [Fact]
    public void Competencia_SuperTiebreakEnTercerSet_DebeFallar()
    {
        var sets = new SetInput[]
        {
            new(1, 6, 2),
            new(2, 2, 6),
            new(3, 1, 0, 10, 6, EsSuperTiebreak: true)
        };

        Assert.Throws<DomainException>(() =>
            _service.Validar(TipoFormatoCategoria.Competencia6Games, EstadoPartido.Finalizado, _p1, _p2, sets));
    }

    [Fact]
    public void Walkover_DebeGenerarMarcadorAdministrativoUniforme2a0()
    {
        var esc = _service.Validar(TipoFormatoCategoria.Escuelita4Games, EstadoPartido.Walkover, _p1, _p2, ganadorDeclaradoId: _p2);
        var comp = _service.Validar(TipoFormatoCategoria.Competencia6Games, EstadoPartido.Walkover, _p1, _p2, ganadorDeclaradoId: _p1);

        Assert.Equal(_p2, esc.GanadorId);
        Assert.Equal((0, 2), (esc.SetsP1, esc.SetsP2));
        Assert.Equal((0, 8), (esc.GamesP1, esc.GamesP2));

        Assert.Equal(_p1, comp.GanadorId);
        Assert.Equal((2, 0), (comp.SetsP1, comp.SetsP2));
        Assert.Equal((12, 0), (comp.GamesP1, comp.GamesP2));
    }

    [Fact]
    public void Retiro_GanandoDespuesDePerderPrimerSet_DebeDar2a1YConservarGames()
    {
        var sets = new SetInput[]
        {
            new(1, 2, 4),
            new(2, 1, 2)
        };

        var res = _service.Validar(
            TipoFormatoCategoria.Escuelita4Games,
            EstadoPartido.Retiro,
            _p1,
            _p2,
            sets,
            ganadorDeclaradoId: _p1);

        Assert.Equal(_p1, res.GanadorId);
        Assert.Equal(2, res.SetsP1);
        Assert.Equal(1, res.SetsP2);
        Assert.Equal(3, res.GamesP1);
        Assert.Equal(6, res.GamesP2);
    }

    [Fact]
    public void Retiro_EnCalentamientoSinSets_DebeAdjudicar2a0ConCeroGames()
    {
        var res = _service.Validar(
            TipoFormatoCategoria.Competencia6Games,
            EstadoPartido.Retiro,
            _p1,
            _p2,
            sets: null,
            ganadorDeclaradoId: _p2);

        Assert.Equal(_p2, res.GanadorId);
        Assert.Equal((0, 2), (res.SetsP1, res.SetsP2));
        Assert.Equal((0, 0), (res.GamesP1, res.GamesP2));
    }
}
