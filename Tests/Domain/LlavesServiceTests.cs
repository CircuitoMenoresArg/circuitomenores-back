using Domain.Enums;
using Domain.Exceptions;
using Domain.Services;
using Domain.Services.Models;

namespace CircuitoMenores.Tests.Domain;

public sealed class LlavesServiceTests
{
    private readonly LlavesService _service = new();

    [Fact]
    public void Escuelita_ClasificanTodos_SoportaDieciseisavosConByes()
    {
        // 6 zonas de 3 parejas = 18 clasificadas -> cuadro de 32 (Dieciseisavos) con 14 Byes.
        var zonas = new[] { "Zona A", "Zona B", "Zona C", "Zona D", "Zona E", "Zona F" };
        var cantidades = new[] { 3, 3, 3, 3, 3, 3 };

        var llave = _service.GenerarPlantilla(zonas, cantidades, new OpcionesLlave(TipoFormatoCategoria.Escuelita4Games));

        Assert.Equal(32, llave.TamanoCuadro);
        Assert.Equal(14, llave.CantidadByes);
        Assert.Equal(31, llave.Nodos.Count);
        Assert.Equal(InstanciaLlave.Dieciseisavos, llave.Nodos.First().Instancia);
        Assert.Equal(InstanciaLlave.Final, llave.Nodos.Last().Instancia);
    }

    [Fact]
    public void Competencia_ClasificanTop2YEvitaCrucesMismaZonaEnPrimeraRonda()
    {
        var zonas = new[] { "Zona A", "Zona B", "Zona C" };
        var cantidades = new[] { 4, 4, 4 }; // Top 2 => 6 clasificadas -> Cuartos (8) con 2 Byes.

        var llave = _service.GenerarPlantilla(zonas, cantidades, new OpcionesLlave(TipoFormatoCategoria.Competencia6Games));

        Assert.Equal(8, llave.TamanoCuadro);
        Assert.Equal(2, llave.CantidadByes);

        var cuartos = llave.Nodos.Where(n => n.Instancia == InstanciaLlave.Cuartos).ToList();
        Assert.Equal(4, cuartos.Count);
        foreach (var partido in cuartos)
        {
            if (partido.Etiqueta1 != "BYE" && partido.Etiqueta2 != "BYE")
            {
                Assert.NotEqual(partido.Etiqueta1![^2], partido.Etiqueta2![^2]);
            }
        }
    }

    [Fact]
    public void ResolverEtiquetas_DebeAvanzarByesYPropagarGanadorConCorreccionRetroactiva()
    {
        var p1A = Guid.NewGuid();
        var p2A = Guid.NewGuid();
        var p1B = Guid.NewGuid();
        var p2B = Guid.NewGuid();
        var p1C = Guid.NewGuid();
        var p2C = Guid.NewGuid();

        var zonas = new ZonaClasificados[]
        {
            CrearZona("Zona A", p1A, p2A),
            CrearZona("Zona B", p1B, p2B),
            CrearZona("Zona C", p1C, p2C)
        };

        var plantilla = _service.GenerarPlantilla(
            ["Zona A", "Zona B", "Zona C"],
            [3, 3, 3],
            new OpcionesLlave(TipoFormatoCategoria.Competencia6Games));

        var resuelta = _service.ResolverEtiquetas(plantilla.Nodos, zonas);
        var semis = resuelta.Nodos.Where(n => n.Instancia == InstanciaLlave.Semifinal).ToList();

        // 1A y 1B tuvieron BYE en Cuartos y deben estar pre-ubicados en Semifinal.
        Assert.Contains(semis, s => s.Pareja1Id == p1A || s.Pareja2Id == p1A);
        Assert.Contains(semis, s => s.Pareja1Id == p1B || s.Pareja2Id == p1B);

        // Jugamos uno de los cuartos reales (no BYE), avanzamos a semis, jugamos semis y luego corregimos cuartos.
        var cuartoReal = resuelta.Nodos.First(n => n.Instancia == InstanciaLlave.Cuartos && n.Pareja1Id.HasValue && n.Pareja2Id.HasValue);
        var ganadorOriginal = cuartoReal.Pareja1Id!.Value;
        var ganadorCorregido = cuartoReal.Pareja2Id!.Value;

        var paso1 = _service.PropagarGanador(resuelta.Nodos, cuartoReal.NodoId, ganadorOriginal);
        var semiAfectada = paso1.Nodos.Single(n => n.NodoId == cuartoReal.PartidoSiguienteId);
        Assert.True(semiAfectada.Pareja1Id == ganadorOriginal || semiAfectada.Pareja2Id == ganadorOriginal);

        // Si semi ya tiene resultado, corregir cuartos sin forzarReset debe fallar.
        var paso2 = _service.PropagarGanador(paso1.Nodos, semiAfectada.NodoId, ganadorOriginal);
        Assert.Throws<DomainException>(() =>
            _service.PropagarGanador(paso2.Nodos, cuartoReal.NodoId, ganadorCorregido, forzarReset: false));

        // Con forzarReset: true resetea la semi y ubica al nuevo ganador en semis.
        var paso3 = _service.PropagarGanador(paso2.Nodos, cuartoReal.NodoId, ganadorCorregido, forzarReset: true);
        var semiReseteada = paso3.Nodos.Single(n => n.NodoId == semiAfectada.NodoId);
        Assert.Contains(semiAfectada.NodoId, paso3.NodosReseteados);
        Assert.Equal(EstadoPartido.Programado, semiReseteada.Estado);
        Assert.Null(semiReseteada.GanadorId);
        Assert.True(semiReseteada.Pareja1Id == ganadorCorregido || semiReseteada.Pareja2Id == ganadorCorregido);
    }

    [Fact]
    public void PromoverPareja_Escuelita_AjustaCuposDeAmbasLlavesSinAlterarSabado()
    {
        var prom = Guid.NewGuid();
        var origenZonas = new ZonaClasificados[]
        {
            CrearZona("Zona A", prom, Guid.NewGuid(), Guid.NewGuid()),
            CrearZona("Zona B", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())
        };
        var destinoZonas = new ZonaClasificados[]
        {
            CrearZona("Zona A", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
            CrearZona("Zona B", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid())
        };

        var promo = _service.PromoverPareja(
            prom,
            TipoFormatoCategoria.Escuelita4Games,
            origenZonas,
            new OpcionesLlave(TipoFormatoCategoria.Escuelita4Games),
            destinoZonas,
            new OpcionesLlave(TipoFormatoCategoria.Escuelita4Games));

        // Origen tenía 6 -> queda con 5 en cuadro de 8 (3 Byes) y sin prom.
        Assert.Equal(8, promo.LlaveOrigen.TamanoCuadro);
        Assert.Equal(3, promo.LlaveOrigen.CantidadByes);
        Assert.DoesNotContain(promo.LlaveOrigen.Nodos, n => n.Pareja1Id == prom || n.Pareja2Id == prom);

        // Destino tenía 6 -> sube a 7 en cuadro de 8 (1 Bye) e incluye a prom.
        Assert.Equal(8, promo.LlaveDestino.TamanoCuadro);
        Assert.Equal(1, promo.LlaveDestino.CantidadByes);
        Assert.Contains(promo.LlaveDestino.Nodos, n => n.Pareja1Id == prom || n.Pareja2Id == prom);

        // Los datos del sábado de la zona origen permanecen intactos.
        Assert.Equal(3, origenZonas[0].Filas.Count);
        Assert.Equal(prom, origenZonas[0].Filas[0].ParejaId);
    }

    [Fact]
    public void PromoverPareja_EnCompetencia_DebeFallar()
    {
        var p1 = Guid.NewGuid();
        var zonas = new[] { CrearZona("Zona A", p1, Guid.NewGuid()) };

        Assert.Throws<DomainException>(() => _service.PromoverPareja(
            p1,
            TipoFormatoCategoria.Competencia6Games,
            zonas,
            new OpcionesLlave(TipoFormatoCategoria.Competencia6Games),
            zonas,
            new OpcionesLlave(TipoFormatoCategoria.Competencia6Games)));
    }

    [Fact]
    public void PromoverPareja_ConTopeYSubirSiguiente_SubeElTercero()
    {
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        var p3 = Guid.NewGuid();

        var zonasOrigen = new[]
        {
            CrearZona("Zona A", p1, p2, p3),
            CrearZona("Zona B", Guid.NewGuid(), Guid.NewGuid())
        };
        var zonasDestino = new[]
        {
            CrearZona("Zona A", Guid.NewGuid(), Guid.NewGuid())
        };

        var promo = _service.PromoverPareja(
            p1,
            TipoFormatoCategoria.Escuelita4Games,
            zonasOrigen,
            new OpcionesLlave(TipoFormatoCategoria.Escuelita4Games, CuposPorZona: 2, SubirSiguiente: true),
            zonasDestino,
            new OpcionesLlave(TipoFormatoCategoria.Competencia6Games));

        // En Zona A (cupo 2) salió p1 y subió p3 para acompañar a p2.
        Assert.Contains(promo.LlaveOrigen.Nodos, n => n.Pareja1Id == p3 || n.Pareja2Id == p3);
    }

    [Fact]
    public void ResolverEtiquetas_MejorPrimeroDebeCompararPorPromedioEnZonasDeDistintoTamano()
    {
        var primeroZona3 = Guid.NewGuid();
        var primeroZona4 = Guid.NewGuid();

        // Zona 3 parejas: 2 PJ, 2 PG (100% eficacia, +2 sets/partido)
        var zona3 = new ZonaClasificados("Zona A", [
            new FilaTablaZona(1, primeroZona3, PJ: 2, PG: 2, PP: 0, SF: 4, SC: 0, DifSets: 4, GF: 16, GC: 4, DifGames: 12, false),
            new FilaTablaZona(2, Guid.NewGuid(), PJ: 2, PG: 1, PP: 1, SF: 2, SC: 2, DifSets: 0, GF: 10, GC: 10, DifGames: 0, false)
        ], ZonaCompleta: true);

        // Zona 4 parejas: 3 PJ, 2 PG (66% eficacia) aunque tiene mismos PG absolutos.
        var zona4 = new ZonaClasificados("Zona B", [
            new FilaTablaZona(1, primeroZona4, PJ: 3, PG: 2, PP: 1, SF: 5, SC: 2, DifSets: 3, GF: 20, GC: 12, DifGames: 8, false),
            new FilaTablaZona(2, Guid.NewGuid(), PJ: 3, PG: 2, PP: 1, SF: 4, SC: 3, DifSets: 1, GF: 18, GC: 15, DifGames: 3, false)
        ], ZonaCompleta: true);

        var final = new NodoLlave(Guid.NewGuid(), InstanciaLlave.Final, 1, "[Mejor 1°]", "[2° Mejor 1°]", null, null, null, null);
        var res = _service.ResolverEtiquetas([final], [zona4, zona3]);

        Assert.Equal(primeroZona3, res.Nodos[0].Pareja1Id);
        Assert.Equal(primeroZona4, res.Nodos[0].Pareja2Id);
    }

    private static ZonaClasificados CrearZona(string nombre, params Guid[] parejas)
    {
        var filas = parejas
            .Select((id, i) => new FilaTablaZona(
                i + 1,
                id,
                PJ: 2,
                PG: Math.Max(0, 2 - i),
                PP: i,
                SF: 4 - i,
                SC: i,
                DifSets: 4 - 2 * i,
                GF: 16 - 2 * i,
                GC: 8 + 2 * i,
                DifGames: 8 - 4 * i,
                EmpatePendiente: false))
            .ToList();

        return new ZonaClasificados(nombre, filas, ZonaCompleta: true);
    }
}
