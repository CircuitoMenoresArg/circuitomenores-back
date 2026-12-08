using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.DTOs.Auth;
using Application.DTOs.Escuelitas;
using Application.DTOs.Etapas;
using Application.DTOs.Finanzas;
using Application.DTOs.Jugadores;
using Application.DTOs.Llaves;
using Application.DTOs.Parejas;
using Application.DTOs.Partidos;
using Application.DTOs.Usuarios;
using Application.DTOs.Zonas;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CircuitoMenores.Tests.Integration;

[Collection(ApiTestCollection.Name)]
public sealed class HardeningPreDeployTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task PagoEscuelita_ConOffsetNoUtc_DebeNormalizarYPersistirCorrectamente()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var (tokenOrg, _, esc1, _, etapa) = await CrearEscenarioBaseAsync(sufijo);

        var fechaLocalArg = new DateTimeOffset(2026, 12, 13, 14, 30, 0, TimeSpan.FromHours(-3));
        var pago = await PostAsync<PagoDto>(
            $"/api/etapas/{etapa.Id}/pagos",
            tokenOrg,
            new RegistrarPagoDto(esc1.Id, 25000m, MetodoPago.Transferencia, fechaLocalArg, "Seña torneo"));

        Assert.Equal(25000m, pago.Monto);
        Assert.Equal(fechaLocalArg.ToUniversalTime(), pago.FechaPago.ToUniversalTime());
        Assert.Equal(TimeSpan.Zero, pago.CreatedAtUtc.Offset);

        var pagos = await GetAsync<List<PagoDto>>($"/api/etapas/{etapa.Id}/pagos", tokenOrg);
        Assert.Contains(pagos, p => p.Id == pago.Id);
    }

    [Fact]
    public async Task PromocionMultiple_DosParejasMismoDestino_DebeConservarAmbasEnLlaveDestino()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var (tokenOrg, tokenProfe, esc1, esc2, etapa) = await CrearEscenarioBaseAsync(sufijo);

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);

        var catD5 = etapa.Categorias.Single(c => c.CategoriaNombre == "D5");
        var catD3Menor = etapa.Categorias.Single(c => c.CategoriaNombre == "D3 menor");

        var parejasD5 = await InscribirParejasAsync(etapa.Id, catD5.Id, 4, esc1.Id, esc2.Id, tokenProfe, $"PM5{sufijo[..4]}");
        var parejasD3 = await InscribirParejasAsync(etapa.Id, catD3Menor.Id, 3, esc1.Id, esc2.Id, tokenProfe, $"PM3{sufijo[..4]}");

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);

        var zonasD5 = await PostAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas/generar", tokenOrg, new GenerarZonasDto());
        var zonasD3 = await PostAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catD3Menor.Id}/zonas/generar", tokenOrg, new GenerarZonasDto());

        await CompletarZonasAsync(etapa.Id, zonasD5, esEscuelita: true, tokenOrg);
        await CompletarZonasAsync(etapa.Id, zonasD3, esEscuelita: true, tokenOrg);

        var pPromo1 = parejasD5[0].Id;
        var pPromo2 = parejasD5[1].Id;

        var promo1 = await PostAsync<PromocionResultadoDto>(
            $"/api/etapas/{etapa.Id}/llaves/promover",
            tokenOrg,
            new PromoverParejaDto(pPromo1, catD3Menor.Id));

        Assert.Contains(promo1.LlaveDestino.Partidos, p => p.Pareja1Id == pPromo1 || p.Pareja2Id == pPromo1);

        var promo2 = await PostAsync<PromocionResultadoDto>(
            $"/api/etapas/{etapa.Id}/llaves/promover",
            tokenOrg,
            new PromoverParejaDto(pPromo2, catD3Menor.Id));

        // La segunda promoción debe conservar tanto a la primera promovida como a las parejas originales de D3 menor
        Assert.Contains(promo2.LlaveDestino.Partidos, p => p.Pareja1Id == pPromo1 || p.Pareja2Id == pPromo1);
        Assert.Contains(promo2.LlaveDestino.Partidos, p => p.Pareja1Id == pPromo2 || p.Pareja2Id == pPromo2);
        foreach (var orig in parejasD3)
        {
            Assert.Contains(promo2.LlaveDestino.Partidos, p => p.Pareja1Id == orig.Id || p.Pareja2Id == orig.Id);
        }

        Assert.DoesNotContain(promo2.LlaveOrigen.Partidos, p => p.Pareja1Id == pPromo1 || p.Pareja2Id == pPromo1);
        Assert.DoesNotContain(promo2.LlaveOrigen.Partidos, p => p.Pareja1Id == pPromo2 || p.Pareja2Id == pPromo2);
    }

    [Fact]
    public async Task DeshacerResultado_ZonaYLlaveConYSinForzarReset_DebeRevertirCorrectamente()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var (tokenOrg, tokenProfe, esc1, esc2, etapa) = await CrearEscenarioBaseAsync(sufijo);

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);
        var catComp = etapa.Categorias.Single(c => c.CategoriaNombre == "Competencia A");
        await InscribirParejasAsync(etapa.Id, catComp.Id, 4, esc1.Id, esc2.Id, tokenProfe, $"DR{sufijo[..5]}");
        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);

        var zonas = await PostAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catComp.Id}/zonas/generar", tokenOrg, new GenerarZonasDto());
        await CompletarZonasAsync(etapa.Id, zonas, esEscuelita: false, tokenOrg);

        // Deshacer un partido de zona revierte estado, sets y ZonaCompleta
        var partidoZona = zonas[0].Partidos[0];
        var undoZona = await DeleteAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{partidoZona.Id}/resultado",
            tokenOrg);
        Assert.Equal("Programado", undoZona.Partido.Estado);
        Assert.Empty(undoZona.Partido.Sets);
        Assert.NotNull(undoZona.TablaZona);
        Assert.False(undoZona.TablaZona!.ZonaCompleta);

        // Volver a completarlo y generar llaves de 4 parejas (Semis + Final)
        await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{partidoZona.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(
                EstadoPartido.Finalizado,
                Sets: [new SetPartidoInputDto(1, 6, 2), new SetPartidoInputDto(2, 6, 3)]));

        var llave = await PostAsync<LlaveDetalleDto>(
            $"/api/etapas/{etapa.Id}/categorias/{catComp.Id}/llaves/generar",
            tokenOrg,
            new GenerarLlaveDto(CuposPorZona: 4));

        var semi1 = llave.Partidos.Single(p => p.InstanciaLlave == "Semifinal" && p.OrdenEnLlave == 1);
        var semi2 = llave.Partidos.Single(p => p.InstanciaLlave == "Semifinal" && p.OrdenEnLlave == 2);
        var final = llave.Partidos.Single(p => p.InstanciaLlave == "Final");

        await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{semi1.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 6, 1), new SetPartidoInputDto(2, 6, 2)]));
        await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{semi2.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 6, 2), new SetPartidoInputDto(2, 6, 4)]));
        var resFinal = await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{final.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 6, 3), new SetPartidoInputDto(2, 6, 3)]));

        Assert.Equal("Finalizada", resFinal.LlaveActualizada!.EstadoCategoria);

        // Deshacer Semi 1 sin forzarResetLlave cuando la Final ya tiene resultado -> 409
        using (var respSinForzar = await SendConTokenAsync(
            HttpMethod.Delete,
            $"/api/etapas/{etapa.Id}/partidos/{semi1.Id}/resultado",
            tokenOrg))
        {
            Assert.Equal(HttpStatusCode.Conflict, respSinForzar.StatusCode);
        }

        // Con forzarResetLlave=true -> resetea Semi 1 y Final, quita ganador del slot y reabre categoría
        var undoConReset = await DeleteAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{semi1.Id}/resultado?forzarResetLlave=true",
            tokenOrg);

        Assert.Equal("Programado", undoConReset.Partido.Estado);
        Assert.NotNull(undoConReset.PartidosReseteados);
        Assert.Contains(final.Id, undoConReset.PartidosReseteados!);
        Assert.Equal("LlavesGeneradas", undoConReset.LlaveActualizada!.EstadoCategoria);

        var finalReset = undoConReset.LlaveActualizada!.Partidos.Single(p => p.Id == final.Id);
        Assert.Equal("Programado", finalReset.Estado);
        Assert.Null(finalReset.Pareja1Id);
        Assert.Empty(finalReset.Sets);
    }

    [Fact]
    public async Task Passwords_CambioPropioYResetSuperAdmin_DebeActualizarCredenciales()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        const string passInicial = "ClaveInicial2026!";
        const string passNueva = "ClaveNueva2026!";
        const string passReset = "ClaveResetAdmin2026!";
        var email = $"pwtest-{sufijo}@test.local";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var usuario = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Usuario Password", email, passInicial, RolUsuario.Profesor));
        var tokenUser = await LoginAsync(email, passInicial);

        // Contraseña actual errónea -> 400
        using (var respMal = await SendConTokenAsync(
            HttpMethod.Patch,
            "/api/auth/password",
            tokenUser,
            new CambiarMiPasswordDto("NoEsLaClave!", passNueva)))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respMal.StatusCode);
        }

        // Cambio propio válido -> 204
        using (var respOk = await SendConTokenAsync(
            HttpMethod.Patch,
            "/api/auth/password",
            tokenUser,
            new CambiarMiPasswordDto(passInicial, passNueva)))
        {
            Assert.Equal(HttpStatusCode.NoContent, respOk.StatusCode);
        }

        // Clave vieja falla, clave nueva entra
        using (var respLoginViejo = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, passInicial)))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, respLoginViejo.StatusCode);
        }
        _ = await LoginAsync(email, passNueva);

        // Profesor no puede resetear clave de otros -> 403
        using (var respForbidden = await SendConTokenAsync(
            HttpMethod.Patch,
            $"/api/usuarios/{usuario.Id}/password",
            tokenUser,
            new ResetearPasswordUsuarioDto(passReset)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respForbidden.StatusCode);
        }

        // SuperAdmin resetea clave -> 204 y funciona login
        using (var respReset = await SendConTokenAsync(
            HttpMethod.Patch,
            $"/api/usuarios/{usuario.Id}/password",
            tokenAdmin,
            new ResetearPasswordUsuarioDto(passReset)))
        {
            Assert.Equal(HttpStatusCode.NoContent, respReset.StatusCode);
        }

        _ = await LoginAsync(email, passReset);
    }

    [Fact]
    public async Task ReemplazarJugadorEnPareja_AntesYDespuesDeDisputarPartido_DebeRespetarReglas()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var (tokenOrg, tokenProfe, esc1, esc2, etapa) = await CrearEscenarioBaseAsync(sufijo);

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);
        var catD5 = etapa.Categorias.Single(c => c.CategoriaNombre == "D5");

        var j1 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto("Uno", "Uno", $"61{sufijo[..6]}", new DateOnly(2013, 1, 1), esc1.Id));
        var j2 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto("Dos", "Dos", $"62{sufijo[..6]}", new DateOnly(2013, 1, 2), esc1.Id));
        var j3 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto("Tres", "Tres", $"63{sufijo[..6]}", new DateOnly(2013, 1, 3), esc1.Id));
        var j4 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto("Cuatro", "Cuatro", $"64{sufijo[..6]}", new DateOnly(2013, 1, 4), esc2.Id));
        var jSuplente = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto("Suplente", "Nuevo", $"65{sufijo[..6]}", new DateOnly(2013, 1, 5), esc2.Id));

        var par1 = await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenProfe, new InscribirParejaDto(catD5.Id, j1.Id, j2.Id));
        _ = await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenProfe, new InscribirParejaDto(catD5.Id, j3.Id, j4.Id));

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);
        var zonas = await PostAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas/generar", tokenOrg, new GenerarZonasDto());

        // No puede reemplazar con jugador ya inscripto en la etapa -> 409
        using (var respDuplicado = await SendConTokenAsync(
            HttpMethod.Patch,
            $"/api/etapas/{etapa.Id}/parejas/{par1.Id}/reemplazar-jugador",
            tokenOrg,
            new ReemplazarJugadorParejaDto(j2.Id, j3.Id)))
        {
            Assert.Equal(HttpStatusCode.Conflict, respDuplicado.StatusCode);
        }

        // Organizador reemplaza jugador tras generar zonas mientras no jugó ningún partido -> 200 OK
        var actualizada = await PatchAsync<ParejaDto>(
            $"/api/etapas/{etapa.Id}/parejas/{par1.Id}/reemplazar-jugador",
            tokenOrg,
            new ReemplazarJugadorParejaDto(j2.Id, jSuplente.Id));

        Assert.Equal(jSuplente.Id, actualizada.Jugador2Id);
        Assert.Equal(esc2.Id, actualizada.Escuelita2Id);

        // El jugador saliente quedó libre y puede volver a entrar intercambiando de vuelta
        var revertida = await PatchAsync<ParejaDto>(
            $"/api/etapas/{etapa.Id}/parejas/{par1.Id}/reemplazar-jugador",
            tokenOrg,
            new ReemplazarJugadorParejaDto(jSuplente.Id, j2.Id));
        Assert.Equal(j2.Id, revertida.Jugador2Id);

        // Al disputarse un partido de la pareja, ya no se permite reemplazar -> 409
        var partido = zonas[0].Partidos[0];
        await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{partido.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 4, 1), new SetPartidoInputDto(2, 4, 2)]));

        using (var respYaJugo = await SendConTokenAsync(
            HttpMethod.Patch,
            $"/api/etapas/{etapa.Id}/parejas/{par1.Id}/reemplazar-jugador",
            tokenOrg,
            new ReemplazarJugadorParejaDto(j2.Id, jSuplente.Id)))
        {
            Assert.Equal(HttpStatusCode.Conflict, respYaJugo.StatusCode);
        }
    }

    [Fact]
    public async Task HealthYRateLimitConXForwardedFor_DebeReportarDbYParticionarPorIpCliente()
    {
        using var respHealth = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, respHealth.StatusCode);
        using var doc = JsonDocument.Parse(await respHealth.Content.ReadAsStringAsync());
        Assert.Equal("ok", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("ok", doc.RootElement.GetProperty("database").GetString());

        await using var baseFactory = new CustomWebApplicationFactory();
        await using var limitedFactory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:PlanilleroPin:PermitLimit"] = "5",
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

        for (var i = 0; i < 5; i++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/planillero");
            req.Headers.Add("X-Forwarded-For", "203.0.113.10");
            req.Content = JsonContent.Create(new PlanilleroLoginRequestDto(sedeId, "000000"));
            using var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        }

        // Sexto intento desde la misma IP detrás de proxy -> 429
        using (var reqBloqueada = new HttpRequestMessage(HttpMethod.Post, "/api/auth/planillero"))
        {
            reqBloqueada.Headers.Add("X-Forwarded-For", "203.0.113.10");
            reqBloqueada.Content = JsonContent.Create(new PlanilleroLoginRequestDto(sedeId, "000000"));
            using var respBloqueada = await client.SendAsync(reqBloqueada);
            Assert.Equal(HttpStatusCode.TooManyRequests, respBloqueada.StatusCode);
        }

        // Otra IP detrás del mismo proxy no queda bloqueada -> 401
        using (var reqOtraIp = new HttpRequestMessage(HttpMethod.Post, "/api/auth/planillero"))
        {
            reqOtraIp.Headers.Add("X-Forwarded-For", "203.0.113.11");
            reqOtraIp.Content = JsonContent.Create(new PlanilleroLoginRequestDto(sedeId, "000000"));
            using var respOtraIp = await client.SendAsync(reqOtraIp);
            Assert.Equal(HttpStatusCode.Unauthorized, respOtraIp.StatusCode);
        }
    }

    private async Task<(string TokenOrg, string TokenProfe, EscuelitaDto Esc1, EscuelitaDto Esc2, EtapaDetalleDto Etapa)>
        CrearEscenarioBaseAsync(string sufijo)
    {
        var anio = Random.Shared.Next(2040, 2090);
        var numEtapa = Random.Shared.Next(1, 950);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var org = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org Hardening", $"orghard-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var profe = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe Hardening", $"profhard-{sufijo}@test.local", pass, RolUsuario.Profesor));

        var esc1 = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Esc Uno {sufijo}", "Quilmes", profe.Id));
        var esc2 = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Esc Dos {sufijo}", "Wilde", profe.Id));

        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa Hard {sufijo}", anio, numEtapa, org.Id, 10000m, 15000m));

        var tokenOrg = await LoginAsync($"orghard-{sufijo}@test.local", pass);
        var tokenProfe = await LoginAsync($"profhard-{sufijo}@test.local", pass);

        return (tokenOrg, tokenProfe, esc1, esc2, etapa);
    }

    private async Task<List<ParejaDto>> InscribirParejasAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        int cantidad,
        Guid esc1Id,
        Guid esc2Id,
        string tokenProfe,
        string prefijo)
    {
        var resultado = new List<ParejaDto>(cantidad);
        for (var i = 0; i < cantidad; i++)
        {
            var j1 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
                $"{prefijo}A{i}", "Test", $"{prefijo}1{i}", new DateOnly(2013, 1, 1 + i), i % 2 == 0 ? esc1Id : esc2Id));
            var j2 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
                $"{prefijo}B{i}", "Test", $"{prefijo}2{i}", new DateOnly(2013, 2, 1 + i), i % 2 == 0 ? esc1Id : esc2Id));

            resultado.Add(await PostAsync<ParejaDto>(
                $"/api/etapas/{etapaId}/parejas",
                tokenProfe,
                new InscribirParejaDto(etapaCategoriaId, j1.Id, j2.Id)));
        }

        return resultado;
    }

    private async Task CompletarZonasAsync(Guid etapaId, List<ZonaDetalleDto> zonas, bool esEscuelita, string tokenOrg)
    {
        foreach (var zona in zonas)
        {
            var ordenParejas = zona.Parejas
                .Select((p, idx) => (p.Id, Rank: idx))
                .ToDictionary(x => x.Id, x => x.Rank);

            foreach (var partido in zona.Partidos)
            {
                var p1Rank = ordenParejas[partido.Pareja1Id!.Value];
                var p2Rank = ordenParejas[partido.Pareja2Id!.Value];
                var p1Gana = p1Rank < p2Rank;
                var winGames = esEscuelita ? 4 : 6;
                var loseGames = esEscuelita ? 1 : 2;

                await PutAsync<ResultadoPartidoCargadoDto>(
                    $"/api/etapas/{etapaId}/partidos/{partido.Id}/resultado",
                    tokenOrg,
                    new CargarResultadoPartidoDto(
                        EstadoPartido.Finalizado,
                        Sets:
                        [
                            new SetPartidoInputDto(1, p1Gana ? winGames : loseGames, p1Gana ? loseGames : winGames),
                            new SetPartidoInputDto(2, p1Gana ? winGames : loseGames, p1Gana ? loseGames : winGames)
                        ]));
            }
        }
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        var payload = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        return payload!.AccessToken;
    }

    private async Task<T> GetAsync<T>(string url, string token)
    {
        using var resp = await SendConTokenAsync(HttpMethod.Get, url, token);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"GET {url} devolvió {(int)resp.StatusCode}: {raw}");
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

    private async Task<T> PatchAsync<T>(string url, string token, object body)
    {
        using var resp = await SendConTokenAsync(HttpMethod.Patch, url, token, body);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"PATCH {url} devolvió {(int)resp.StatusCode}: {raw}");
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<T> DeleteAsync<T>(string url, string token)
    {
        using var resp = await SendConTokenAsync(HttpMethod.Delete, url, token);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"DELETE {url} devolvió {(int)resp.StatusCode}: {raw}");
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
