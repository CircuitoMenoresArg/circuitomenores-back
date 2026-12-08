using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using Application.DTOs.Escuelitas;
using Application.DTOs.Etapas;
using Application.DTOs.Horarios;
using Application.DTOs.Jugadores;
using Application.DTOs.Llaves;
using Application.DTOs.Parejas;
using Application.DTOs.Partidos;
using Application.DTOs.Planillero;
using Application.DTOs.Sedes;
using Application.DTOs.Usuarios;
using Application.DTOs.Zonas;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CircuitoMenores.Tests.Security;

[Collection(ApiTestCollection.Name)]
public sealed class PlanilleroSecurityTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task LoginPlanillero_DebeValidarPinEstadoDeEtapaYNoExponerDatosSensibles()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var org = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org Sec", $"orgsec-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa Sec {sufijo}", anio, numEtapa, org.Id, 10000m, 15000m));
        var tokenOrg = await LoginAsync($"orgsec-{sufijo}@test.local", pass);

        var sedeA = await PostAsync<SedeConPinDto>($"/api/etapas/{etapa.Id}/sedes", tokenOrg, new CrearSedeDto(
            $"Sede A {sufijo}", "Calle 1"));

        // Etapa en Borrador -> info devuelve 404 y login devuelve 403 con PIN válido (o 401 con PIN inválido)
        var infoBorrador = await _client.GetAsync($"/api/auth/planillero/{sedeA.Sede.Id}");
        Assert.Equal(HttpStatusCode.NotFound, infoBorrador.StatusCode);

        var pinMalo = await _client.PostAsJsonAsync("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeA.Sede.Id, "000000"));
        Assert.Equal(HttpStatusCode.Unauthorized, pinMalo.StatusCode);

        var sedeInexistente = await _client.PostAsJsonAsync("/api/auth/planillero",
            new PlanilleroLoginRequestDto(Guid.NewGuid(), sedeA.PinPlanillero));
        Assert.Equal(HttpStatusCode.Unauthorized, sedeInexistente.StatusCode);

        // Etapa en InscripcionAbierta -> info devuelve 200 con Habilitado=false; login con PIN válido devuelve 403
        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);
        var infoAbierta = await _client.GetFromJsonAsync<PlanilleroSedeInfoDto>($"/api/auth/planillero/{sedeA.Sede.Id}");
        Assert.NotNull(infoAbierta);
        Assert.False(infoAbierta.Habilitado);

        var loginAbierta = await _client.PostAsJsonAsync("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeA.Sede.Id, sedeA.PinPlanillero));
        Assert.Equal(HttpStatusCode.Forbidden, loginAbierta.StatusCode);

        // Etapa en InscripcionCerrada -> info Habilitado=true y login 200
        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);
        var infoCerrada = await _client.GetFromJsonAsync<PlanilleroSedeInfoDto>($"/api/auth/planillero/{sedeA.Sede.Id}");
        Assert.NotNull(infoCerrada);
        Assert.True(infoCerrada.Habilitado);

        var loginCerrada = await _client.PostAsJsonAsync("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeA.Sede.Id, sedeA.PinPlanillero));
        Assert.Equal(HttpStatusCode.OK, loginCerrada.StatusCode);

        // Etapa en EnCurso -> login 200
        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.EnCurso), HttpStatusCode.OK);
        var loginEnCurso = await _client.PostAsJsonAsync("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeA.Sede.Id, sedeA.PinPlanillero));
        Assert.Equal(HttpStatusCode.OK, loginEnCurso.StatusCode);

        // Etapa en Finalizada -> login 403
        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.Finalizada), HttpStatusCode.OK);
        var loginFinalizada = await _client.PostAsJsonAsync("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeA.Sede.Id, sedeA.PinPlanillero));
        Assert.Equal(HttpStatusCode.Forbidden, loginFinalizada.StatusCode);
    }

    [Fact]
    public async Task LoginPlanillero_DebeBloquearFuerzaBrutaCon429()
    {
        await using var isolatedFactory = new CustomWebApplicationFactory();
        using var limitedFactory = isolatedFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:PlanilleroPin:PermitLimit"] = "3",
                    ["RateLimiting:PlanilleroPin:WindowSeconds"] = "60"
                });
            });
        });

        using (var scope = limitedFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (db.Database.IsSqlite())
            {
                await db.Database.EnsureCreatedAsync();
            }
        }

        using var client = limitedFactory.CreateClient();
        var sedeId = Guid.NewGuid();

        for (var i = 0; i < 3; i++)
        {
            var resp = await client.PostAsJsonAsync("/api/auth/planillero",
                new PlanilleroLoginRequestDto(sedeId, "123456"));
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        }

        var bloqueado = await client.PostAsJsonAsync("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeId, "123456"));
        var body = await bloqueado.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.TooManyRequests, bloqueado.StatusCode);
        Assert.Contains("429", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Planillero_DebeAislarsePorRolSedeCierresYLlavesYNoExponerDatosSensibles()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var org = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org Aislamiento", $"orgais-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var esc = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Esc Aislamiento {sufijo}", "Wilde", org.Id));
        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa Aislamiento {sufijo}", anio, numEtapa, org.Id, 10000m, 15000m));
        var tokenOrg = await LoginAsync($"orgais-{sufijo}@test.local", pass);

        var sedeA = await PostAsync<SedeConPinDto>($"/api/etapas/{etapa.Id}/sedes", tokenOrg, new CrearSedeDto("Sede A", "Dir A"));
        var sedeB = await PostAsync<SedeConPinDto>($"/api/etapas/{etapa.Id}/sedes", tokenOrg, new CrearSedeDto("Sede B", "Dir B"));

        var fecha = new DateOnly(2026, 12, 13);
        var jornadaA = await PostAsync<JornadaDto>($"/api/etapas/{etapa.Id}/sedes/{sedeA.Sede.Id}/jornadas", tokenOrg,
            new GuardarJornadaDto(fecha, TipoJornada.SabadoZonas, 2, new TimeOnly(9, 0), null, null));
        var jornadaB = await PostAsync<JornadaDto>($"/api/etapas/{etapa.Id}/sedes/{sedeB.Sede.Id}/jornadas", tokenOrg,
            new GuardarJornadaDto(fecha, TipoJornada.SabadoZonas, 2, new TimeOnly(9, 0), null, null));

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);

        var cat = etapa.Categorias.First(c => c.TipoFormato == "Escuelita4Games");
        var j1 = await PostAsync<JugadorDto>("/api/jugadores", tokenOrg, new GuardarJugadorDto(
            "Santi", "Diaz", $"7111{sufijo[..4]}", new DateOnly(2013, 2, 1), esc.Id));
        var j2 = await PostAsync<JugadorDto>("/api/jugadores", tokenOrg, new GuardarJugadorDto(
            "Fede", "Rojas", $"7222{sufijo[..4]}", new DateOnly(2013, 3, 2), esc.Id));
        var j3 = await PostAsync<JugadorDto>("/api/jugadores", tokenOrg, new GuardarJugadorDto(
            "Nico", "Sosa", $"7333{sufijo[..4]}", new DateOnly(2013, 4, 3), esc.Id));
        var j4 = await PostAsync<JugadorDto>("/api/jugadores", tokenOrg, new GuardarJugadorDto(
            "Tomi", "Vera", $"7444{sufijo[..4]}", new DateOnly(2013, 5, 4), esc.Id));

        var par1 = await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenOrg, new InscribirParejaDto(cat.Id, j1.Id, j2.Id));
        var par2 = await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenOrg, new InscribirParejaDto(cat.Id, j3.Id, j4.Id));

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);

        var zonas = await PostAsync<List<ZonaDetalleDto>>(
            $"/api/etapas/{etapa.Id}/categorias/{cat.Id}/zonas/generar",
            tokenOrg,
            new GenerarZonasDto());
        var partidoZonaId = zonas[0].Partidos[0].Id;

        await PutAsync<PartidoHorarioDto>(
            $"/api/etapas/{etapa.Id}/partidos/{partidoZonaId}/horario",
            tokenOrg,
            new AsignarHorarioPartidoDto(jornadaA.Id, 1, new DateTimeOffset(fecha.ToDateTime(new TimeOnly(9, 0)), TimeSpan.FromHours(-3))));

        // Insertar un partido de llave asignado a Sede A para verificar que el planillero no pueda tocar llaves
        var partidoLlaveId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var partidoLlave = new Partido(
                partidoLlaveId,
                cat.Id,
                instanciaLlave: InstanciaLlave.Final,
                ordenEnLlave: 1,
                pareja1Id: par1.Id,
                pareja2Id: par2.Id);
            partidoLlave.AsignarHorario(jornadaA.Id, 2, new DateTimeOffset(fecha.ToDateTime(new TimeOnly(10, 0)), TimeSpan.FromHours(-3)));
            db.Partidos.Add(partidoLlave);
            await db.SaveChangesAsync();
        }

        // Login Planillero Sede A y Sede B
        var tokenSedeA = (await PostAnonimoAsync<PlanilleroLoginResponseDto>("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeA.Sede.Id, sedeA.PinPlanillero))).AccessToken;
        var tokenSedeB = (await PostAnonimoAsync<PlanilleroLoginResponseDto>("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeB.Sede.Id, sedeB.PinPlanillero))).AccessToken;

        // 1. Aislamiento de rol: planillero no entra a gestión/finanzas/me -> 403 Forbidden
        foreach (var ruta in new[]
        {
            "/api/auth/me",
            "/api/etapas",
            "/api/jugadores",
            $"/api/etapas/{etapa.Id}/sedes",
            $"/api/etapas/{etapa.Id}/finanzas/resumen"
        })
        {
            using var resp = await SendConTokenAsync(HttpMethod.Get, ruta, tokenSedeA);
            Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        }

        // 2. Privacidad: GET /api/planillero/partidos no expone DNI, fechas de nacimiento, email, precios ni pinHash
        using (var respLista = await SendConTokenAsync(HttpMethod.Get, "/api/planillero/partidos", tokenSedeA))
        {
            Assert.Equal(HttpStatusCode.OK, respLista.StatusCode);
            var rawJson = await respLista.Content.ReadAsStringAsync();
            Assert.DoesNotContain("dni", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain($"7111{sufijo[..4]}", rawJson, StringComparison.Ordinal);
            Assert.DoesNotContain("fechaNacimiento", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("email", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("precioJugador", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("pinPlanillero", rawJson, StringComparison.OrdinalIgnoreCase);
        }

        // 3. Planillero de Sede B intenta cargar partido de Sede A -> 403 Forbidden
        using (var respOtraSede = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{partidoZonaId}/resultado",
            tokenSedeB,
            new CargarResultadoPartidoDto(EstadoPartido.Walkover, GanadorDeclaradoId: par1.Id)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respOtraSede.StatusCode);
        }

        // 4. Planillero de Sede A intenta cargar partido de llave -> 403 Forbidden
        using (var respLlave = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{partidoLlaveId}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(EstadoPartido.Walkover, GanadorDeclaradoId: par1.Id)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respLlave.StatusCode);
        }

        // 5. Planillero carga resultado en partido abierto de Sede A -> 200 OK
        using (var respOk = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{partidoZonaId}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(
                EstadoPartido.Finalizado,
                Sets: [new SetPartidoInputDto(1, 4, 1), new SetPartidoInputDto(2, 4, 2)])))
        {
            Assert.Equal(HttpStatusCode.OK, respOk.StatusCode);
        }

        // 6. Al cerrar la jornada, el planillero recibe 403 Forbidden
        await PostAsync<JornadaDto>($"/api/etapas/{etapa.Id}/sedes/{sedeA.Sede.Id}/jornadas/{jornadaA.Id}/cerrar", tokenOrg, new { });
        using (var respJornadaCerrada = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{partidoZonaId}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(EstadoPartido.Walkover, GanadorDeclaradoId: par2.Id)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respJornadaCerrada.StatusCode);
        }

        // Reabrir jornada y cerrar zona -> planillero sigue recibiendo 403 Forbidden por zona cerrada
        await PostAsync<JornadaDto>($"/api/etapas/{etapa.Id}/sedes/{sedeA.Sede.Id}/jornadas/{jornadaA.Id}/reabrir", tokenOrg, new { });
        await PostAsync<ZonaDetalleDto>($"/api/etapas/{etapa.Id}/zonas/{zonas[0].Id}/cerrar", tokenOrg, new CerrarZonaDto());
        using (var respZonaCerrada = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{partidoZonaId}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(EstadoPartido.Walkover, GanadorDeclaradoId: par2.Id)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respZonaCerrada.StatusCode);
        }
    }

    [Fact]
    public async Task Planillero_DomingoLlaves_DebePermitirCargarResultadosYPropagarSinForzarReset()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var org = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org DomingoLlaves", $"orgdomll-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var esc = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Esc DomLlaves {sufijo}", "Avellaneda", org.Id));
        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa DomLlaves {sufijo}", anio, numEtapa, org.Id, 10000m, 15000m));
        var tokenOrg = await LoginAsync($"orgdomll-{sufijo}@test.local", pass);

        var sedeA = await PostAsync<SedeConPinDto>($"/api/etapas/{etapa.Id}/sedes", tokenOrg, new CrearSedeDto("Sede Dom A", "Dir A"));
        var sedeB = await PostAsync<SedeConPinDto>($"/api/etapas/{etapa.Id}/sedes", tokenOrg, new CrearSedeDto("Sede Dom B", "Dir B"));

        var fechaDomingo = new DateOnly(2026, 12, 14);
        var jornadaDomingoA = await PostAsync<JornadaDto>($"/api/etapas/{etapa.Id}/sedes/{sedeA.Sede.Id}/jornadas", tokenOrg,
            new GuardarJornadaDto(fechaDomingo, TipoJornada.DomingoLlaves, 4, new TimeOnly(9, 0), null, null));

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);

        var cat = etapa.Categorias.First(c => c.TipoFormato == "Competencia6Games");
        var parejas = new List<ParejaDto>();
        for (var i = 0; i < 4; i++)
        {
            var jA = await PostAsync<JugadorDto>("/api/jugadores", tokenOrg, new GuardarJugadorDto(
                $"J{i}A", "Dom", $"81{i}{sufijo[..5]}", new DateOnly(2012, 1, 1 + i), esc.Id));
            var jB = await PostAsync<JugadorDto>("/api/jugadores", tokenOrg, new GuardarJugadorDto(
                $"J{i}B", "Dom", $"82{i}{sufijo[..5]}", new DateOnly(2012, 2, 1 + i), esc.Id));
            parejas.Add(await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenOrg, new InscribirParejaDto(cat.Id, jA.Id, jB.Id)));
        }

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);
        var zonas = await PostAsync<List<ZonaDetalleDto>>(
            $"/api/etapas/{etapa.Id}/categorias/{cat.Id}/zonas/generar",
            tokenOrg,
            new GenerarZonasDto());

        // Completar los partidos de zona para resolver clasificados en Semifinales
        foreach (var p in zonas.SelectMany(z => z.Partidos))
        {
            await PutAsync<ResultadoPartidoCargadoDto>(
                $"/api/etapas/{etapa.Id}/partidos/{p.Id}/resultado",
                tokenOrg,
                new CargarResultadoPartidoDto(
                    EstadoPartido.Finalizado,
                    Sets: [new SetPartidoInputDto(1, 6, 2), new SetPartidoInputDto(2, 6, 3)]));
        }

        var llave = await PostAsync<LlaveDetalleDto>(
            $"/api/etapas/{etapa.Id}/categorias/{cat.Id}/llaves/generar",
            tokenOrg,
            new GenerarLlaveDto(CuposPorZona: 4));

        var semi1 = llave.Partidos.First(p => p.InstanciaLlave == "Semifinal" && p.OrdenEnLlave == 1);
        var semi2 = llave.Partidos.First(p => p.InstanciaLlave == "Semifinal" && p.OrdenEnLlave == 2);
        var final = llave.Partidos.First(p => p.InstanciaLlave == "Final");

        await PutAsync<PartidoHorarioDto>(
            $"/api/etapas/{etapa.Id}/partidos/{semi1.Id}/horario",
            tokenOrg,
            new AsignarHorarioPartidoDto(jornadaDomingoA.Id, 1, new DateTimeOffset(fechaDomingo.ToDateTime(new TimeOnly(9, 0)), TimeSpan.FromHours(-3))));
        await PutAsync<PartidoHorarioDto>(
            $"/api/etapas/{etapa.Id}/partidos/{semi2.Id}/horario",
            tokenOrg,
            new AsignarHorarioPartidoDto(jornadaDomingoA.Id, 2, new DateTimeOffset(fechaDomingo.ToDateTime(new TimeOnly(9, 0)), TimeSpan.FromHours(-3))));
        await PutAsync<PartidoHorarioDto>(
            $"/api/etapas/{etapa.Id}/partidos/{final.Id}/horario",
            tokenOrg,
            new AsignarHorarioPartidoDto(jornadaDomingoA.Id, 1, new DateTimeOffset(fechaDomingo.ToDateTime(new TimeOnly(11, 0)), TimeSpan.FromHours(-3))));

        var tokenSedeA = (await PostAnonimoAsync<PlanilleroLoginResponseDto>("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeA.Sede.Id, sedeA.PinPlanillero))).AccessToken;
        var tokenSedeB = (await PostAnonimoAsync<PlanilleroLoginResponseDto>("/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeB.Sede.Id, sedeB.PinPlanillero))).AccessToken;

        // 1. El planillero Sede A ve las semifinales de domingo editables con InstanciaLlave
        using (var respLista = await SendConTokenAsync(HttpMethod.Get, "/api/planillero/partidos", tokenSedeA))
        {
            Assert.Equal(HttpStatusCode.OK, respLista.StatusCode);
            var lista = await respLista.Content.ReadFromJsonAsync<List<PartidoPlanilleroDto>>();
            Assert.NotNull(lista);
            var semi1Dto = Assert.Single(lista!, p => p.Id == semi1.Id);
            Assert.True(semi1Dto.PuedeEditar);
            Assert.Equal("Semifinal", semi1Dto.InstanciaLlave);
        }

        // 2. Planillero Sede B no puede tocar partidos de Sede A -> 403
        using (var respSedeB = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{semi1.Id}/resultado",
            tokenSedeB,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 6, 1), new SetPartidoInputDto(2, 6, 2)])))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respSedeB.StatusCode);
        }

        // 3. Planillero Sede A carga Semifinal 1 y propaga ganador a la Final -> 200 OK
        using (var respSemi1 = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{semi1.Id}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 6, 1), new SetPartidoInputDto(2, 6, 2)])))
        {
            Assert.Equal(HttpStatusCode.OK, respSemi1.StatusCode);
            var payload = await respSemi1.Content.ReadFromJsonAsync<ResultadoPlanilleroCargadoDto>();
            Assert.NotNull(payload);
            Assert.Null(payload!.TablaZona);
            Assert.NotNull(payload.LlaveActualizada);
            var finalActualizada = payload.LlaveActualizada!.Partidos.First(p => p.Id == final.Id);
            Assert.Equal(semi1.Pareja1Id, finalActualizada.Pareja1Id);
        }

        // 4. Al cerrar la jornada de domingo, Planillero recibe 403 Forbidden
        await PostAsync<JornadaDto>($"/api/etapas/{etapa.Id}/sedes/{sedeA.Sede.Id}/jornadas/{jornadaDomingoA.Id}/cerrar", tokenOrg, new { });
        using (var respCerrada = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{semi2.Id}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 6, 3), new SetPartidoInputDto(2, 6, 4)])))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respCerrada.StatusCode);
        }

        // Reabrir jornada, completar Semifinal 2 y Final -> categoría Finalizada -> Planillero recibe 409
        await PostAsync<JornadaDto>($"/api/etapas/{etapa.Id}/sedes/{sedeA.Sede.Id}/jornadas/{jornadaDomingoA.Id}/reabrir", tokenOrg, new { });
        using (var respSemi2 = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{semi2.Id}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 6, 3), new SetPartidoInputDto(2, 6, 4)])))
        {
            Assert.Equal(HttpStatusCode.OK, respSemi2.StatusCode);
        }

        using (var respFinal = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{final.Id}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 6, 2), new SetPartidoInputDto(2, 6, 2)])))
        {
            Assert.Equal(HttpStatusCode.OK, respFinal.StatusCode);
        }

        using (var respFinalizada = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{semi1.Id}/resultado",
            tokenSedeA,
            new CargarResultadoPartidoDto(
                EstadoPartido.Finalizado,
                Sets: [new SetPartidoInputDto(1, 1, 6), new SetPartidoInputDto(2, 2, 6)],
                ForzarResetLlave: true)))
        {
            Assert.Equal(HttpStatusCode.Conflict, respFinalizada.StatusCode);
        }
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        var payload = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        return payload!.AccessToken;
    }

    private async Task<T> PostAnonimoAsync<T>(string url, object body)
    {
        var resp = await _client.PostAsJsonAsync(url, body);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<T> PostAsync<T>(string url, string token, object body)
    {
        using var resp = await SendConTokenAsync(HttpMethod.Post, url, token, body);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"POST {url} devolvió {(int)resp.StatusCode}: {raw}");
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<T> PutAsync<T>(string url, string token, object body)
    {
        using var resp = await SendConTokenAsync(HttpMethod.Put, url, token, body);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"PUT {url} devolvió {(int)resp.StatusCode}: {raw}");
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task PatchStatusAsync(string url, string token, object body, HttpStatusCode esperado)
    {
        using var resp = await SendConTokenAsync(HttpMethod.Patch, url, token, body);
        Assert.Equal(esperado, resp.StatusCode);
    }

    private async Task<HttpResponseMessage> SendConTokenAsync(
        HttpMethod method,
        string url,
        string token,
        object? body = null)
    {
        using var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            req.Content = JsonContent.Create(body);
        }

        return await _client.SendAsync(req);
    }
}
