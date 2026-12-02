using CircuitoMenores.Tests.Infrastructure;
using Domain.Constants;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CircuitoMenores.Tests.Integration;

[Collection(ApiTestCollection.Name)]
public sealed class DatabaseModelConstraintsTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task ModeloCompleto_DebePersistirGrafoYValidarRestriccionesUnicasYConcurrencia()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var organizadorId = Guid.NewGuid();
        var profesorId = Guid.NewGuid();
        var escuelita1Id = Guid.NewGuid();
        var escuelita2Id = Guid.NewGuid();
        var etapa1Id = Guid.NewGuid();
        var etapa2Id = Guid.NewGuid();
        var etapaCat1Id = Guid.NewGuid();
        var etapaCat2Id = Guid.NewGuid();
        var jugador1Id = Guid.NewGuid();
        var jugador2Id = Guid.NewGuid();
        var jugador3Id = Guid.NewGuid();
        var pareja1Id = Guid.NewGuid();
        var zonaId = Guid.NewGuid();
        var partidoId = Guid.NewGuid();
        var anioUnico = Random.Shared.Next(2030, 2099);
        var numEtapaUnico = Random.Shared.Next(1, 50000);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var organizador = new Usuario(organizadorId, "Org Test", $"org-{sufijo}@test.local", "hash-org", RolUsuario.Profesor);
            var profesor = new Usuario(profesorId, "Profe Test", $"profe-{sufijo}@test.local", "hash-profe", RolUsuario.Profesor);
            var esc1 = new Escuelita(escuelita1Id, $"Escuelita 1 {sufijo}", "Quilmes", profesorId);
            var esc2 = new Escuelita(escuelita2Id, $"Escuelita 2 {sufijo}", "Berazategui", organizadorId);

            var etapa1 = new Etapa(etapa1Id, $"Etapa {sufijo}", anioUnico, numEtapaUnico, organizadorId, 12000m, 15000m);
            var etapa2 = new Etapa(etapa2Id, $"Etapa 2 {sufijo}", anioUnico, numEtapaUnico + 1, organizadorId, 12000m, 15000m);

            var categoriaId = CategoriasIniciales.Todas[0].Id;
            var categoria2Id = CategoriasIniciales.Todas[1].Id;
            var etapaCat1 = new EtapaCategoria(etapaCat1Id, etapa1Id, categoriaId, 2);
            var etapaCat2 = new EtapaCategoria(etapaCat2Id, etapa1Id, categoria2Id, 2);

            var sede = new EtapaSede(Guid.NewGuid(), etapa1Id, "Club Padel", "Av. Mitre 100", "pin-hash");
            var jornada = new EtapaSedeJornada(
                Guid.NewGuid(),
                sede.Id,
                new DateOnly(2026, 7, 18),
                TipoJornada.SabadoZonas,
                4,
                new TimeOnly(9, 0),
                new TimeOnly(13, 0),
                new TimeOnly(13, 40));

            var j1 = new Jugador(jugador1Id, "Mateo", "Ruiz", escuelita1Id, $"40{sufijo}");
            var j2 = new Jugador(jugador2Id, "Thiago", "Sosa", escuelita2Id, null);
            var j3 = new Jugador(jugador3Id, "Bautista", "Díaz", escuelita1Id, null);

            var zona = new Zona(zonaId, etapaCat1Id, "Zona A");
            var pareja = new Pareja(pareja1Id, etapaCat1Id, jugador1Id, jugador2Id, escuelita1Id, escuelita2Id, 12000m, 12000m);
            pareja.AsignarZona(zonaId);

            var insc1 = new InscripcionJugadorEtapa(Guid.NewGuid(), etapa1Id, jugador1Id, pareja1Id);
            var insc2 = new InscripcionJugadorEtapa(Guid.NewGuid(), etapa1Id, jugador2Id, pareja1Id);

            var pago = new PagoEscuelita(
                Guid.NewGuid(),
                etapa1Id,
                escuelita1Id,
                12000m,
                MetodoPago.Transferencia,
                DateTimeOffset.UtcNow,
                organizadorId,
                "Pago completo");

            var partido = new Partido(partidoId, etapaCat1Id, zonaId: zonaId, pareja1Id: pareja1Id, pareja2Id: null);
            partido.AsignarHorario(jornada.Id, 1, DateTimeOffset.UtcNow);

            var set1 = new SetPartido(Guid.NewGuid(), partidoId, 1, 4, 2);

            db.Usuarios.AddRange(organizador, profesor);
            db.Escuelitas.AddRange(esc1, esc2);
            db.Etapas.AddRange(etapa1, etapa2);
            db.EtapaCategorias.AddRange(etapaCat1, etapaCat2);
            db.EtapaSedes.Add(sede);
            db.EtapaSedeJornadas.Add(jornada);
            db.Jugadores.AddRange(j1, j2, j3);
            db.Zonas.Add(zona);
            db.Parejas.Add(pareja);
            db.InscripcionesJugadoresEtapa.AddRange(insc1, insc2);
            db.PagosEscuelita.Add(pago);
            db.Partidos.Add(partido);
            db.SetPartidos.Add(set1);

            await db.SaveChangesAsync();
        }

        // 1. Email único
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Usuarios.Add(new Usuario(Guid.NewGuid(), "Duplicado", $"org-{sufijo}@test.local", "h", RolUsuario.Profesor));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        // 2. DNI único cuando no es null (j2 y j3 ya tienen null y convivieron)
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Jugadores.Add(new Jugador(Guid.NewGuid(), "Otro", "Jugador", escuelita1Id, $"40{sufijo}"));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        // 3. Unicidad de jugador por etapa (aunque sea en otra categoría como Jugador2)
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var otraParejaId = Guid.NewGuid();
            db.Parejas.Add(new Pareja(otraParejaId, etapaCat2Id, jugador3Id, jugador1Id, escuelita1Id, escuelita1Id, 12000m, 12000m));
            db.InscripcionesJugadoresEtapa.Add(new InscripcionJugadorEtapa(Guid.NewGuid(), etapa1Id, jugador1Id, otraParejaId));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        // 4. Unicidad de Etapa (Anio, NumeroEtapa) y SetPartido (PartidoId, NumeroSet)
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Etapas.Add(new Etapa(Guid.NewGuid(), "Etapa Duplicada", anioUnico, numEtapaUnico, organizadorId, 10000m, 10000m));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.SetPartidos.Add(new SetPartido(Guid.NewGuid(), partidoId, 1, 4, 1));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        // 5. Concurrencia optimista en Partido, Zona y Pareja
        using (var scopeA = factory.Services.CreateScope())
        using (var scopeB = factory.Services.CreateScope())
        {
            var dbA = scopeA.ServiceProvider.GetRequiredService<AppDbContext>();
            var dbB = scopeB.ServiceProvider.GetRequiredService<AppDbContext>();

            var partidoA = await dbA.Partidos.SingleAsync(p => p.Id == partidoId);
            var partidoB = await dbB.Partidos.SingleAsync(p => p.Id == partidoId);

            partidoA.AsignarParejas(pareja1Id, null);
            await dbA.SaveChangesAsync();

            partidoB.RegistrarEstadoResultado(EstadoPartido.Walkover, pareja1Id, "Edición concurrente");
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dbB.SaveChangesAsync());
        }

        using (var scopeA = factory.Services.CreateScope())
        using (var scopeB = factory.Services.CreateScope())
        {
            var dbA = scopeA.ServiceProvider.GetRequiredService<AppDbContext>();
            var dbB = scopeB.ServiceProvider.GetRequiredService<AppDbContext>();

            var zonaA = await dbA.Zonas.SingleAsync(z => z.Id == zonaId);
            var zonaB = await dbB.Zonas.SingleAsync(z => z.Id == zonaId);

            zonaA.Cerrar();
            await dbA.SaveChangesAsync();

            zonaB.AplicarDesempateManual("Edición concurrente");
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dbB.SaveChangesAsync());
        }

        using (var scopeA = factory.Services.CreateScope())
        using (var scopeB = factory.Services.CreateScope())
        {
            var dbA = scopeA.ServiceProvider.GetRequiredService<AppDbContext>();
            var dbB = scopeB.ServiceProvider.GetRequiredService<AppDbContext>();

            var parejaA = await dbA.Parejas.SingleAsync(p => p.Id == pareja1Id);
            var parejaB = await dbB.Parejas.SingleAsync(p => p.Id == pareja1Id);

            parejaA.ActualizarPosicionEnZona(1);
            await dbA.SaveChangesAsync();

            parejaB.ActualizarPosicionEnZona(2);
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dbB.SaveChangesAsync());
        }
    }
}
