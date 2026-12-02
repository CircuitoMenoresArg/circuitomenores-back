using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using Application.DTOs.Escuelitas;
using Application.DTOs.Etapas;
using Application.DTOs.Sedes;
using Application.DTOs.Usuarios;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Enums;

namespace CircuitoMenores.Tests.Integration;

[Collection(ApiTestCollection.Name)]
public sealed class EtapasYSedesTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task FlujoEtapasSedesYPermisosOrganizador_DebeValidarOwnershipYProtegerPins()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        // 1. SuperAdmin crea dos profesores (organizadores de etapas distintas)
        var orgA = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Organizador A", $"orga-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var orgB = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Organizador B", $"orgb-{sufijo}@test.local", pass, RolUsuario.Profesor));

        // 2. SuperAdmin crea Etapa A (con 11 categorías) y Etapa B
        var etapaA = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa A {sufijo}", anio, numEtapa, orgA.Id, 12000m, 16000m));
        var etapaB = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa B {sufijo}", anio, numEtapa + 1, orgB.Id, 12000m, 16000m));

        Assert.Equal(11, etapaA.Categorias.Count);
        Assert.Equal("Borrador", etapaA.Estado);
        Assert.False(etapaA.Publicada);

        // Duplicar (Anio, NumeroEtapa) -> 409 Conflict
        using (var dupResp = await SendConTokenAsync(HttpMethod.Post, "/api/etapas", tokenAdmin, new CrearEtapaDto(
            "Duplicada", anio, numEtapa, orgA.Id, 10000m, 10000m)))
        {
            Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
        }

        // 3. Profesor intenta crear etapa o publicar -> 403 Forbidden
        var tokenOrgA = await LoginAsync($"orga-{sufijo}@test.local", pass);
        using (var respProfeCrear = await SendConTokenAsync(HttpMethod.Post, "/api/etapas", tokenOrgA, new CrearEtapaDto(
            "No autorizada", anio, numEtapa + 10, orgA.Id, 10000m, 10000m)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respProfeCrear.StatusCode);
        }

        using (var respProfePub = await SendConTokenAsync(
            HttpMethod.Patch, $"/api/etapas/{etapaA.Id}/publicacion", tokenOrgA, new CambiarPublicacionDto(true)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, respProfePub.StatusCode);
        }

        // SuperAdmin sí puede publicar
        var pubResp = await SendConTokenAsync(
            HttpMethod.Patch, $"/api/etapas/{etapaA.Id}/publicacion", tokenAdmin, new CambiarPublicacionDto(true));
        Assert.Equal(HttpStatusCode.OK, pubResp.StatusCode);
        var etapaPub = await pubResp.Content.ReadFromJsonAsync<EtapaResumenDto>();
        Assert.True(etapaPub!.Publicada);

        // 4. Organizador A gestiona SU Etapa A (precios, estado, sede con PIN, rotar PIN y jornada)
        var preciosResp = await SendConTokenAsync(
            HttpMethod.Put, $"/api/etapas/{etapaA.Id}/precios", tokenOrgA, new ActualizarPreciosDto(13500m, 17500m));
        Assert.Equal(HttpStatusCode.OK, preciosResp.StatusCode);

        var estadoResp = await SendConTokenAsync(
            HttpMethod.Patch, $"/api/etapas/{etapaA.Id}/estado", tokenOrgA, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta));
        Assert.Equal(HttpStatusCode.OK, estadoResp.StatusCode);

        var sedeCreada = await PostAsync<SedeConPinDto>($"/api/etapas/{etapaA.Id}/sedes", tokenOrgA, new CrearSedeDto(
            "Complejo Quilmes", "Av. Calchaquí 1500"));
        Assert.Equal(6, sedeCreada.PinPlanillero.Length);
        Assert.True(sedeCreada.PinPlanillero.All(char.IsDigit));

        // GET sedes nunca debe devolver el PIN ni el hash
        using (var listSedesResp = await SendConTokenAsync(HttpMethod.Get, $"/api/etapas/{etapaA.Id}/sedes", tokenOrgA))
        {
            Assert.Equal(HttpStatusCode.OK, listSedesResp.StatusCode);
            var rawJson = await listSedesResp.Content.ReadAsStringAsync();
            Assert.DoesNotContain(sedeCreada.PinPlanillero, rawJson, StringComparison.Ordinal);
            Assert.DoesNotContain("pinPlanilleroHash", rawJson, StringComparison.OrdinalIgnoreCase);
        }

        var pinRotado = await PostAsync<PinRotadoDto>(
            $"/api/etapas/{etapaA.Id}/sedes/{sedeCreada.Sede.Id}/rotar-pin", tokenOrgA, null);
        Assert.Equal(6, pinRotado.PinPlanillero.Length);

        var jornada = await PostAsync<JornadaDto>(
            $"/api/etapas/{etapaA.Id}/sedes/{sedeCreada.Sede.Id}/jornadas",
            tokenOrgA,
            new GuardarJornadaDto(
                new DateOnly(2026, 9, 12),
                TipoJornada.SabadoZonas,
                4,
                new TimeOnly(9, 0),
                new TimeOnly(12, 30),
                new TimeOnly(13, 10),
                40));
        Assert.Equal("SabadoZonas", jornada.TipoJornada);
        Assert.Equal(4, jornada.CantidadCanchas);

        // 5. Organizador A intentando tocar Etapa B -> 403 Forbidden en precios, sedes y finanzas
        using var respAjenoPrecio = await SendConTokenAsync(
            HttpMethod.Put, $"/api/etapas/{etapaB.Id}/precios", tokenOrgA, new ActualizarPreciosDto(1m, 1m));
        Assert.Equal(HttpStatusCode.Forbidden, respAjenoPrecio.StatusCode);

        using var respAjenoSede = await SendConTokenAsync(
            HttpMethod.Post, $"/api/etapas/{etapaB.Id}/sedes", tokenOrgA, new CrearSedeDto("Ajeno", "Dir"));
        Assert.Equal(HttpStatusCode.Forbidden, respAjenoSede.StatusCode);

        using var respAjenoFin = await SendConTokenAsync(
            HttpMethod.Get, $"/api/etapas/{etapaB.Id}/finanzas/resumen", tokenOrgA);
        Assert.Equal(HttpStatusCode.Forbidden, respAjenoFin.StatusCode);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        var dto = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        return dto!.AccessToken;
    }

    private async Task<T> PostAsync<T>(string url, string token, object? body)
    {
        using var resp = await SendConTokenAsync(HttpMethod.Post, url, token, body);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<HttpResponseMessage> SendConTokenAsync(HttpMethod method, string url, string token, object? body = null)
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
