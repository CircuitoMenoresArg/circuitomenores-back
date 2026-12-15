using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;

namespace CircuitoMenores.Tests.Domain;

public sealed class EntitiesInvariantsTests
{
    [Fact]
    public void Usuario_DebeNormalizarEmailYPermitirActivarDesactivar()
    {
        var usuario = new Usuario(
            Guid.NewGuid(),
            "  Profe Marcos ",
            "  MARCOS@Escuelita.COM ",
            "hashed-secret",
            RolUsuario.Profesor);

        Assert.Equal("Profe Marcos", usuario.Nombre);
        Assert.Equal("marcos@escuelita.com", usuario.Email);
        Assert.True(usuario.Activo);

        usuario.Desactivar();
        Assert.False(usuario.Activo);

        usuario.Activar();
        Assert.True(usuario.Activo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sin-arroba.com")]
    [InlineData("@dominio.com")]
    [InlineData("usuario@")]
    public void Usuario_DebeFallar_CuandoEmailEsInvalido(string emailInvalido)
    {
        Assert.Throws<DomainException>(() => new Usuario(
            Guid.NewGuid(),
            "Profe",
            emailInvalido,
            "hash",
            RolUsuario.Profesor));
    }

    [Fact]
    public void Etapa_DebeValidarPreciosYAnio()
    {
        Assert.Throws<DomainException>(() => new Etapa(
            Guid.NewGuid(),
            "Etapa 1",
            2019,
            1,
            Guid.NewGuid(),
            10000m,
            15000m));

        Assert.Throws<DomainException>(() => new Etapa(
            Guid.NewGuid(),
            "Etapa 1",
            2026,
            1,
            Guid.NewGuid(),
            -1m,
            15000m));
    }

    [Fact]
    public void EtapaSedeJornada_DebeValidarCoherenciaDeBreak()
    {
        var sedeId = Guid.NewGuid();
        var fecha = new DateOnly(2026, 6, 13);

        Assert.Throws<DomainException>(() => new EtapaSedeJornada(
            Guid.NewGuid(),
            sedeId,
            fecha,
            TipoJornada.SabadoZonas,
            4,
            new TimeOnly(9, 0),
            new TimeOnly(13, 0),
            null));

        Assert.Throws<DomainException>(() => new EtapaSedeJornada(
            Guid.NewGuid(),
            sedeId,
            fecha,
            TipoJornada.SabadoZonas,
            4,
            new TimeOnly(9, 0),
            new TimeOnly(13, 0),
            new TimeOnly(12, 30)));

        Assert.Throws<DomainException>(() => new EtapaSedeJornada(
            Guid.NewGuid(),
            sedeId,
            fecha,
            TipoJornada.SabadoZonas,
            4,
            new TimeOnly(9, 0),
            new TimeOnly(8, 30),
            new TimeOnly(9, 30)));
    }

    [Fact]
    public void Jugador_DebeNormalizarDniYPermitirNull()
    {
        var conDni = new Jugador(
            Guid.NewGuid(),
            "Juan",
            "Pérez",
            Guid.NewGuid(),
            " 45.123.456 ");

        var sinDni = new Jugador(
            Guid.NewGuid(),
            "Lucas",
            "Gómez",
            Guid.NewGuid(),
            "   ");

        Assert.Equal("45123456", conDni.Dni);
        Assert.Null(sinDni.Dni);
    }

    [Fact]
    public void Jugador_CategoriaHabitual_DebePermitirAltaActualizacionYRechazarGuidVacio()
    {
        var escuelitaId = Guid.NewGuid();
        var catInicial = Guid.NewGuid();
        var catAscenso = Guid.NewGuid();

        var jugador = new Jugador(
            Guid.NewGuid(),
            "Mateo",
            "Rojas",
            escuelitaId,
            "46111222",
            new DateOnly(2014, 3, 10),
            catInicial);

        Assert.Equal(catInicial, jugador.CategoriaHabitualId);

        jugador.Actualizar("Mateo", "Rojas", "46111222", new DateOnly(2014, 3, 10), escuelitaId, catAscenso);
        Assert.Equal(catAscenso, jugador.CategoriaHabitualId);

        jugador.Actualizar("Mateo", "Rojas", "46111222", new DateOnly(2014, 3, 10), escuelitaId, null);
        Assert.Null(jugador.CategoriaHabitualId);

        Assert.Throws<DomainException>(() => new Jugador(
            Guid.NewGuid(),
            "Otro",
            "Jugador",
            escuelitaId,
            categoriaHabitualId: Guid.Empty));

        Assert.Throws<DomainException>(() => jugador.Actualizar(
            "Mateo",
            "Rojas",
            "46111222",
            new DateOnly(2014, 3, 10),
            escuelitaId,
            Guid.Empty));
    }

    [Fact]
    public void Pareja_NoDebePermitirMismoJugadorEnAmbosSlots()
    {
        var jugadorId = Guid.NewGuid();
        var escuelitaId = Guid.NewGuid();

        Assert.Throws<DomainException>(() => new Pareja(
            Guid.NewGuid(),
            Guid.NewGuid(),
            jugadorId,
            jugadorId,
            escuelitaId,
            escuelitaId,
            10000m,
            10000m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void PagoEscuelita_DebeExigirMontoPositivo(decimal montoInvalido)
    {
        Assert.Throws<DomainException>(() => new PagoEscuelita(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            montoInvalido,
            MetodoPago.Efectivo,
            DateTimeOffset.UtcNow,
            Guid.NewGuid()));
    }

    [Fact]
    public void Zona_DesempateManualDebeExigirMotivoYActualizarToken()
    {
        var zona = new Zona(Guid.NewGuid(), Guid.NewGuid(), "Zona A");
        var tokenInicial = zona.ConcurrencyToken;

        Assert.Throws<DomainException>(() => zona.AplicarDesempateManual("   "));

        zona.AplicarDesempateManual("Sorteo en presencia de ambos profes");
        Assert.True(zona.DesempateManualAplicado);
        Assert.Equal("Sorteo en presencia de ambos profes", zona.MotivoDesempateManual);
        Assert.NotEqual(tokenInicial, zona.ConcurrencyToken);
    }

    [Fact]
    public void Partido_DebeValidarSlotSiguienteYGanadorPertenecienteAlPartido()
    {
        var etapaCategoriaId = Guid.NewGuid();
        var pareja1 = Guid.NewGuid();
        var pareja2 = Guid.NewGuid();
        var parejaAjena = Guid.NewGuid();

        Assert.Throws<DomainException>(() => new Partido(
            Guid.NewGuid(),
            etapaCategoriaId,
            slotSiguiente: 3));

        var partido = new Partido(
            Guid.NewGuid(),
            etapaCategoriaId,
            pareja1Id: pareja1,
            pareja2Id: pareja2);

        Assert.Throws<DomainException>(() =>
            partido.RegistrarEstadoResultado(EstadoPartido.Finalizado, null));

        Assert.Throws<DomainException>(() =>
            partido.RegistrarEstadoResultado(EstadoPartido.Finalizado, parejaAjena));
    }

    [Fact]
    public void SetPartido_DebePermitirSuperTiebreakSoloEnTercerSet()
    {
        var partidoId = Guid.NewGuid();

        Assert.Throws<DomainException>(() => new SetPartido(
            Guid.NewGuid(),
            partidoId,
            numeroSet: 1,
            gamesPareja1: 10,
            gamesPareja2: 8,
            esSuperTiebreak: true));

        Assert.Throws<DomainException>(() => new SetPartido(
            Guid.NewGuid(),
            partidoId,
            numeroSet: 1,
            gamesPareja1: 4,
            gamesPareja2: 3,
            tiebreakPareja1: 7,
            tiebreakPareja2: null));

        var tercerSet = new SetPartido(
            Guid.NewGuid(),
            partidoId,
            numeroSet: 3,
            gamesPareja1: 1,
            gamesPareja2: 0,
            tiebreakPareja1: 10,
            tiebreakPareja2: 7,
            esSuperTiebreak: true);

        Assert.True(tercerSet.EsSuperTiebreak);
    }
}
