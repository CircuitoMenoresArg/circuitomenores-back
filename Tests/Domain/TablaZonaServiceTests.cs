using Domain.Enums;
using Domain.Services;
using Domain.Services.Models;

namespace CircuitoMenores.Tests.Domain;

public sealed class TablaZonaServiceTests
{
    private readonly TablaZonaService _service = new();
    private static readonly Guid A = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid B = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid C = Guid.Parse("00000000-0000-0000-0000-000000000003");
    private static readonly Guid D = Guid.Parse("00000000-0000-0000-0000-000000000004");

    [Fact]
    public void Criterio1y2_MayorPGYMenorDiferenciaSets_DebeOrdenarCorrectamente()
    {
        var partidos = new PartidoZonaInput[]
        {
            new(A, B, EstadoPartido.Finalizado, A, 2, 0, 8, 3),
            new(B, C, EstadoPartido.Finalizado, B, 2, 1, 9, 8),
            new(A, C, EstadoPartido.Finalizado, C, 1, 2, 7, 8)
        };

        // Todos 1 PG, 1 PP: A tiene DifSets +1 (3-2), C tiene 0 (3-3), B tiene -1 (2-3).
        var res = _service.Calcular([A, B, C], partidos);

        Assert.True(res.ZonaCompleta);
        Assert.False(res.RequiereDesempate);
        Assert.Equal([A, C, B], res.Filas.Select(f => f.ParejaId));
    }

    [Fact]
    public void Criterio3y4_EmpateDobleResueltoPorPartidoDirecto()
    {
        // A y B empatan con 2 PG, DifSets +2 y DifGames +4, pero B le ganó directo a A.
        var partidos = new PartidoZonaInput[]
        {
            new(A, B, EstadoPartido.Finalizado, B, 0, 2, 4, 8),
            new(A, C, EstadoPartido.Finalizado, A, 2, 0, 8, 2),
            new(A, D, EstadoPartido.Finalizado, A, 2, 0, 8, 6),
            new(B, C, EstadoPartido.Finalizado, B, 2, 0, 8, 4),
            new(B, D, EstadoPartido.Finalizado, D, 0, 2, 4, 8),
            new(C, D, EstadoPartido.Finalizado, C, 2, 0, 8, 2)
        };

        var res = _service.Calcular([A, B, C, D], partidos);

        Assert.Equal(B, res.Filas[0].ParejaId);
        Assert.Equal(A, res.Filas[1].ParejaId);
    }

    [Fact]
    public void Criterio4MinitablaY5_EmpateTripleCircularCaeAMayorGamesAFavor()
    {
        // A > B (2-1), B > C (2-1), C > A (2-1) -> todos con 1 PG, DifSets 0 y misma DifGames 0 en minitabla.
        // C tiene más Games a Favor totales (18 vs 16 vs 15) -> debe quedar 1° C, 2° A, 3° B.
        var partidos = new PartidoZonaInput[]
        {
            new(A, B, EstadoPartido.Finalizado, A, 2, 1, 7, 6),
            new(B, C, EstadoPartido.Finalizado, B, 2, 1, 7, 8),
            new(C, A, EstadoPartido.Finalizado, C, 2, 1, 10, 9)
        };

        var res = _service.Calcular([A, B, C], partidos);

        Assert.False(res.RequiereDesempate);
        Assert.Equal([C, A, B], res.Filas.Select(f => f.ParejaId));
    }

    [Fact]
    public void Criterio6_EmpateAbsolutoMarcaRequiereDesempateYOrdenManualLoResuelve()
    {
        // A > B 4-2/4-2, B > C 4-2/4-2, C > A 4-2/4-2 -> empate matemático absoluto en los 5 primeros criterios.
        var partidos = new PartidoZonaInput[]
        {
            new(A, B, EstadoPartido.Finalizado, A, 2, 0, 8, 4),
            new(B, C, EstadoPartido.Finalizado, B, 2, 0, 8, 4),
            new(C, A, EstadoPartido.Finalizado, C, 2, 0, 8, 4)
        };

        var sinManual = _service.Calcular([A, B, C], partidos);
        Assert.True(sinManual.RequiereDesempate);
        Assert.Single(sinManual.GruposEmpatados);
        Assert.All(sinManual.Filas, f => Assert.True(f.EmpatePendiente));

        var conManual = _service.Calcular([A, B, C], partidos, ordenManual: [B, C, A]);
        Assert.False(conManual.RequiereDesempate);
        Assert.Equal([B, C, A], conManual.Filas.Select(f => f.ParejaId));
        Assert.All(conManual.Filas, f => Assert.False(f.EmpatePendiente));
    }

    [Fact]
    public void ZonaEnCurso_DebeIgnorarPartidosProgramadosYMarcarZonaIncompleta()
    {
        var partidos = new PartidoZonaInput[]
        {
            new(A, B, EstadoPartido.Finalizado, A, 2, 0, 8, 2),
            new(A, C, EstadoPartido.Programado, null, 0, 0, 0, 0),
            new(B, C, EstadoPartido.Programado, null, 0, 0, 0, 0)
        };

        var res = _service.Calcular([A, B, C], partidos);

        Assert.False(res.ZonaCompleta);
        Assert.Equal(1, res.Filas[0].PJ);
        Assert.Equal(A, res.Filas[0].ParejaId);
    }

    [Fact]
    public void Criterio4_MinitablaSeparaPrimeroYSubgrupoResuelvePorPartidoDirecto()
    {
        // En la zona: A, B y C tienen 2 PG, DifSets +2 (4-2), DifGames +5.
        // En la minitabla (A, B, C): B +4 (1°), A -2 (GF 12), C -2 (GF 12) -> C > A directo define 2° C y 3° A.
        var partidos = new PartidoZonaInput[]
        {
            new(A, B, EstadoPartido.Finalizado, A, 2, 0, 8, 6),
            new(B, C, EstadoPartido.Finalizado, B, 2, 0, 8, 2),
            new(C, A, EstadoPartido.Finalizado, C, 2, 0, 8, 4),
            new(B, D, EstadoPartido.Finalizado, B, 2, 0, 8, 7),
            new(A, D, EstadoPartido.Finalizado, A, 2, 0, 8, 1),
            new(C, D, EstadoPartido.Finalizado, C, 2, 0, 8, 1)
        };

        // En la zona: A, B y C tienen 2 PG, DifSets +2 (4-2), DifGames +5.
        // En minitabla (A, B, C): B +4 (1°), A -2 (GF 12), C -2 (GF 12) -> A y C empatan en minitabla y C > A directo define 2° C y 3° A.
        var res = _service.Calcular([A, B, C, D], partidos);

        Assert.Equal([B, C, A, D], res.Filas.Select(f => f.ParejaId));
    }
}
