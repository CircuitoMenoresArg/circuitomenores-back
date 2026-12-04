using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using API.Hubs;
using Application.DTOs.Auth;
using Application.DTOs.Escuelitas;
using Application.DTOs.Etapas;
using Application.DTOs.Horarios;
using Application.DTOs.Jugadores;
using Application.DTOs.Llaves;
using Application.DTOs.Parejas;
using Application.DTOs.Partidos;
using Application.DTOs.Public;
using Application.DTOs.Sedes;
using Application.DTOs.Usuarios;
using Application.DTOs.Zonas;
using Application.Interfaces.Persistence;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace CircuitoMenores.Tests.Security;

[Collection(ApiTestCollection.Name)]
public sealed class PublicEndpointsSecurityTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task RutaInexistente_NoDebeExponerStackTraceNiDetallesInternos()
    {
        var response = await _client.GetAsync("/api/ruta-inexistente");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("System.", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CategoriasPublicas_SoloExponenCamposPublicosEsperados()
    {
        var response = await _client.GetAsync("/api/categorias");
        var rawJson = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("password", rawJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("dni", rawJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pin", rawJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PublicEndpoints_EtapaNoPublicada_DebeOcultarseYAlPublicarNoExponerDatosSensiblesYRefrescarCache()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";
        var emailProfe = $"profpub-{sufijo}@test.local";
        var dniJugador1 = $"9911{sufijo[..4]}";
        var dniJugador2 = $"9922{sufijo[..4]}";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var org = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org Pub", $"orgpub-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var profe = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe Pub", emailProfe, pass, RolUsuario.Profesor));
        var esc = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Academia Pub {sufijo}", "Quilmes", profe.Id));

        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa Publica {sufijo}", anio, numEtapa, org.Id, 13750m, 24890m));
        var tokenOrg = await LoginAsync($"orgpub-{sufijo}@test.local", pass);
        var tokenProfe = await LoginAsync(emailProfe, pass);

        var sede = await PostAsync<SedeConPinDto>($"/api/etapas/{etapa.Id}/sedes", tokenOrg, new CrearSedeDto(
            $"Complejo Pub {sufijo}", "Av. Rivadavia 123"));
        var fecha = new DateOnly(2026, 12, 19);
        var jornada = await PostAsync<JornadaDto>($"/api/etapas/{etapa.Id}/sedes/{sede.Sede.Id}/jornadas", tokenOrg,
            new GuardarJornadaDto(fecha, TipoJornada.SabadoZonas, 2, new TimeOnly(9, 0), null, null));

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);
        var catD5 = etapa.Categorias.Single(c => c.CategoriaNombre == "D5");

        var j1 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
            "Benja", $"GomezPub{sufijo}", dniJugador1, new DateOnly(2014, 6, 15), esc.Id));
        var j2 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
            "Tomi", $"LopezPub{sufijo}", dniJugador2, new DateOnly(2014, 7, 20), esc.Id));
        var j3 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
            "Lauti", $"DiazPub{sufijo}", $"9933{sufijo[..4]}", new DateOnly(2014, 8, 10), esc.Id));
        var j4 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
            "Mateo", $"SosaPub{sufijo}", $"9944{sufijo[..4]}", new DateOnly(2014, 9, 5), esc.Id));

        await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenProfe, new InscribirParejaDto(catD5.Id, j1.Id, j2.Id));
        await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenProfe, new InscribirParejaDto(catD5.Id, j3.Id, j4.Id));

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);
        var zonas = await PostAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas/generar", tokenOrg, new GenerarZonasDto());
        await PostAsync<GrilladoGeneradoDto>($"/api/etapas/{etapa.Id}/horarios/generar", tokenOrg, new GenerarGrilladoDto([jornada.Id]));

        var partidoId = zonas[0].Partidos[0].Id;
        await PutAsync<ResultadoPartidoCargadoDto>($"/api/etapas/{etapa.Id}/partidos/{partidoId}/resultado", tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 4, 1), new SetPartidoInputDto(2, 4, 2)]));
        await PostAsync<LlaveDetalleDto>($"/api/etapas/{etapa.Id}/categorias/{catD5.Id}/llaves/generar", tokenOrg, new GenerarLlaveDto());

        // 1. Etapa NO publicada (Publicada == false) -> invisible en /api/public/*
        var etapasOcultas = await _client.GetFromJsonAsync<List<PublicEtapaResumenDto>>("/api/public/etapas");
        Assert.DoesNotContain(etapasOcultas!, e => e.Id == etapa.Id);

        foreach (var ruta in new[]
        {
            $"/api/public/etapas/{etapa.Id}",
            $"/api/public/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas",
            $"/api/public/etapas/{etapa.Id}/categorias/{catD5.Id}/llaves",
            $"/api/public/etapas/{etapa.Id}/horarios",
            $"/api/public/etapas/{etapa.Id}/buscar?q=GomezPub"
        })
        {
            var resp = await _client.GetAsync(ruta);
            Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
        }

        // 2. SuperAdmin publica la etapa -> todos los endpoints públicos responden 200 SIN datos sensibles
        await PatchStatusAsync($"/api/etapas/{etapa.Id}/publicacion", tokenAdmin, new CambiarPublicacionDto(true), HttpStatusCode.OK);

        var etapasVisibles = await _client.GetFromJsonAsync<List<PublicEtapaResumenDto>>("/api/public/etapas");
        Assert.Contains(etapasVisibles!, e => e.Id == etapa.Id);

        foreach (var ruta in new[]
        {
            "/api/public/etapas",
            $"/api/public/etapas/{etapa.Id}",
            $"/api/public/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas",
            $"/api/public/etapas/{etapa.Id}/categorias/{catD5.Id}/llaves",
            $"/api/public/etapas/{etapa.Id}/horarios",
            $"/api/public/etapas/{etapa.Id}/buscar?q=GomezPub{sufijo}"
        })
        {
            var resp = await _client.GetAsync(ruta);
            var rawJson = await resp.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

            Assert.DoesNotContain("dni", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("fechaNacimiento", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("email", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("telefono", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("monto", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("precioJugador", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("pinPlanillero", rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("passwordHash", rawJson, StringComparison.OrdinalIgnoreCase);

            Assert.DoesNotContain(dniJugador1, rawJson, StringComparison.Ordinal);
            Assert.DoesNotContain(dniJugador2, rawJson, StringComparison.Ordinal);
            Assert.DoesNotContain(emailProfe, rawJson, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(sede.PinPlanillero, rawJson, StringComparison.Ordinal);
            Assert.DoesNotContain("13750", rawJson, StringComparison.Ordinal);
            Assert.DoesNotContain("24890", rawJson, StringComparison.Ordinal);
        }

        // Buscador encuentra la pareja y sus partidos
        var busqueda = await _client.GetFromJsonAsync<PublicBusquedaResultadoDto>($"/api/public/etapas/{etapa.Id}/buscar?q=GomezPub{sufijo}");
        Assert.NotNull(busqueda);
        Assert.Equal(1, busqueda.TotalParejas);
        Assert.NotEmpty(busqueda.Parejas[0].Partidos);

        // 3. Invalidación de caché al corregir un resultado y al despublicar
        var zonasAntes = await _client.GetFromJsonAsync<List<PublicZonaDto>>($"/api/public/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas");
        Assert.Equal(1, zonasAntes![0].Partidos[0].Sets[0].GamesPareja2);

        await PutAsync<ResultadoPartidoCargadoDto>($"/api/etapas/{etapa.Id}/partidos/{partidoId}/resultado", tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 4, 0), new SetPartidoInputDto(2, 4, 0)]));

        var zonasDespues = await _client.GetFromJsonAsync<List<PublicZonaDto>>($"/api/public/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas");
        Assert.Equal(0, zonasDespues![0].Partidos[0].Sets[0].GamesPareja2);

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/publicacion", tokenAdmin, new CambiarPublicacionDto(false), HttpStatusCode.OK);
        var etapaDespublicada = await _client.GetAsync($"/api/public/etapas/{etapa.Id}");
        Assert.Equal(HttpStatusCode.NotFound, etapaDespublicada.StatusCode);
    }

    [Fact]
    public async Task SignalR_TorneoHub_DebePermitirNegotiatePublicoYValidarPublicacionEnSuscripcion()
    {
        using var negotiateResp = await _client.PostAsync("/hubs/torneo/negotiate?negotiateVersion=1", null);
        var negotiateJson = await negotiateResp.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, negotiateResp.StatusCode);
        Assert.Contains("connectionId", negotiateJson, StringComparison.Ordinal);

        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);
        var org = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org Hub", $"orghub-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa Hub {sufijo}", anio, numEtapa, org.Id, 10000m, 15000m));
        var catId = etapa.Categorias[0].Id;

        using var scope = factory.Services.CreateScope();
        var publicRepo = scope.ServiceProvider.GetRequiredService<IPublicRepository>();
        var groupManager = new FakeGroupManager();
        var hub = new TorneoHub(publicRepo)
        {
            Context = new FakeHubCallerContext("conn-1"),
            Groups = groupManager
        };

        // Etapa no publicada -> rechaza suscripción
        await Assert.ThrowsAsync<HubException>(() => hub.SuscribirCategoria(catId));
        Assert.Empty(groupManager.Added);

        // Publicar -> permite suscripción al grupo exacto de la categoría
        await PatchStatusAsync($"/api/etapas/{etapa.Id}/publicacion", tokenAdmin, new CambiarPublicacionDto(true), HttpStatusCode.OK);
        await hub.SuscribirCategoria(catId);
        Assert.Single(groupManager.Added);
        Assert.Equal(TorneoHub.GrupoCategoria(catId), groupManager.Added[0].GroupName);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        var payload = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        return payload!.AccessToken;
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

    private sealed class FakeGroupManager : IGroupManager
    {
        public List<(string ConnectionId, string GroupName)> Added { get; } = [];

        public Task AddToGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
        {
            Added.Add((connectionId, groupName));
            return Task.CompletedTask;
        }

        public Task RemoveFromGroupAsync(string connectionId, string groupName, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class FakeHubCallerContext(string connectionId) : HubCallerContext
    {
        public override string ConnectionId => connectionId;
        public override string? UserIdentifier => null;
        public override System.Security.Claims.ClaimsPrincipal? User => null;
        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
        public override Microsoft.AspNetCore.Http.Features.IFeatureCollection Features { get; } = new Microsoft.AspNetCore.Http.Features.FeatureCollection();
        public override CancellationToken ConnectionAborted => CancellationToken.None;
        public override void Abort() { }
    }
}
