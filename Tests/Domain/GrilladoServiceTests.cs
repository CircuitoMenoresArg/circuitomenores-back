using Domain.Services;
using Domain.Services.Models;

namespace CircuitoMenores.Tests.Domain;

public sealed class GrilladoServiceTests
{
    private readonly GrilladoService _service = new();
    private readonly Guid _jornadaId = Guid.NewGuid();
    private readonly DateOnly _sabado = new(2026, 8, 15);

    [Fact]
    public void Generar_DebeRespetarCanchasYBreakAlmuerzoCuandoTurnoLoPisa()
    {
        // Inicio 09:00, turnos de 40 min -> 09:00, 09:40, 10:20, 11:00, 11:40, (12:20-13:00 pisa break 12:30-13:10 -> salta a 13:10)
        var jornada = new JornadaInput(
            _jornadaId,
            _sabado,
            Canchas: 1,
            HoraInicio: new TimeOnly(9, 0),
            InicioBreak: new TimeOnly(12, 30),
            FinBreak: new TimeOnly(13, 10),
            DuracionMin: 40);

        var partidos = Enumerable.Range(1, 6)
            .Select(_ => new PartidoGrillaInput(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()))
            .ToList();

        var res = _service.Generar([jornada], partidos);

        Assert.Empty(res.SinAsignar);
        Assert.Equal(6, res.Turnos.Count);
        Assert.Equal(new TimeOnly(11, 40), TimeOnly.FromDateTime(res.Turnos[4].Inicio.DateTime));
        Assert.Equal(new TimeOnly(13, 10), TimeOnly.FromDateTime(res.Turnos[5].Inicio.DateTime));
        Assert.Equal(TimeSpan.FromHours(-3), res.Turnos[0].Inicio.Offset);
    }

    [Fact]
    public void Generar_MismaParejaDebeTenerAlMenosUnTurnoDeDescansoPorDefecto()
    {
        var parejaA = Guid.NewGuid();
        var parejaB = Guid.NewGuid();
        var parejaC = Guid.NewGuid();

        var jornada = new JornadaInput(_jornadaId, _sabado, Canchas: 2, HoraInicio: new TimeOnly(9, 0));

        var partidos = new PartidoGrillaInput[]
        {
            new(Guid.NewGuid(), parejaA, parejaB),
            new(Guid.NewGuid(), parejaA, parejaC)
        };

        var res = _service.Generar([jornada], partidos);

        Assert.Equal(2, res.Turnos.Count);
        // Partido 1: 09:00-09:40 -> descanso de 1 turno (09:40-10:20 libre) -> Partido 2: 10:20-11:00.
        Assert.Equal(new TimeOnly(9, 0), TimeOnly.FromDateTime(res.Turnos[0].Inicio.DateTime));
        Assert.Equal(new TimeOnly(10, 20), TimeOnly.FromDateTime(res.Turnos[1].Inicio.DateTime));
        Assert.All(res.Turnos, t => Assert.False(t.SinDescanso));
    }

    [Fact]
    public void Generar_PermitirSeguidosTrue_DebeComprimirHorarioMarcandoSinDescanso()
    {
        var parejaA = Guid.NewGuid();
        var jornada = new JornadaInput(_jornadaId, _sabado, Canchas: 1, HoraInicio: new TimeOnly(9, 0));

        var partidos = new PartidoGrillaInput[]
        {
            new(Guid.NewGuid(), parejaA, Guid.NewGuid()),
            new(Guid.NewGuid(), parejaA, Guid.NewGuid())
        };

        var res = _service.Generar([jornada], partidos, opciones: new OpcionesGrilla(DescansoTurnos: 1, PermitirSeguidos: true));

        Assert.Equal(new TimeOnly(9, 0), TimeOnly.FromDateTime(res.Turnos[0].Inicio.DateTime));
        Assert.Equal(new TimeOnly(9, 40), TimeOnly.FromDateTime(res.Turnos[1].Inicio.DateTime));
        Assert.False(res.Turnos[0].SinDescanso);
        Assert.True(res.Turnos[1].SinDescanso);
    }

    [Fact]
    public void Generar_DebeRespetarTurnosFijosSinSuperponerCanchaNiPareja()
    {
        var parejaFija = Guid.NewGuid();
        var partidoFijoId = Guid.NewGuid();
        var partidoNuevoId = Guid.NewGuid();

        var jornada = new JornadaInput(_jornadaId, _sabado, Canchas: 2, HoraInicio: new TimeOnly(9, 0));
        var offset = TimeSpan.FromHours(-3);
        var fijo = new TurnoAsignado(
            partidoFijoId,
            _jornadaId,
            Cancha: 1,
            new DateTimeOffset(_sabado.ToDateTime(new TimeOnly(9, 0)), offset),
            new DateTimeOffset(_sabado.ToDateTime(new TimeOnly(9, 40)), offset));

        var partidos = new PartidoGrillaInput[]
        {
            new(partidoFijoId, parejaFija, Guid.NewGuid()),
            new(partidoNuevoId, parejaFija, Guid.NewGuid())
        };

        var res = _service.Generar([jornada], partidos, fijos: [fijo]);

        var turnoNuevo = Assert.Single(res.Turnos);
        Assert.Equal(partidoNuevoId, turnoNuevo.PartidoId);
        Assert.Equal(new TimeOnly(10, 20), TimeOnly.FromDateTime(turnoNuevo.Inicio.DateTime));
    }
}
