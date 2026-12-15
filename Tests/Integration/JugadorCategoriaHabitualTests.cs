using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using Application.DTOs.Categorias;
using Application.DTOs.Escuelitas;
using Application.DTOs.Jugadores;
using Application.DTOs.Usuarios;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Enums;

namespace CircuitoMenores.Tests.Integration;

[Collection(ApiTestCollection.Name)]
public sealed class JugadorCategoriaHabitualTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Jugadores_CategoriaHabitual_AltaEdicionAscensoFiltroYPrivacidadMixtas_DebeFuncionar()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var categorias = await GetAsync<List<CategoriaDto>>("/api/categorias", tokenAdmin);
        var catD5 = categorias.Single(c => c.Nombre == "D5");
        var catD3Menor = categorias.Single(c => c.Nombre == "D3 menor");

        var profeA = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe Cat A", $"profcat-a-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var profeB = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe Cat B", $"profcat-b-{sufijo}@test.local", pass, RolUsuario.Profesor));

        var escA = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Esc Cat A {sufijo}", "Quilmes", profeA.Id));
        var escB = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Esc Cat B {sufijo}", "Bernal", profeB.Id));

        var tokenProfeA = await LoginAsync($"profcat-a-{sufijo}@test.local", pass);
        var tokenProfeB = await LoginAsync($"profcat-b-{sufijo}@test.local", pass);

        // 1. Validación de categoría habitual al crear (Guid.Empty -> 400, inexistente -> 404)
        using (var respVacio = await SendConTokenAsync(
            HttpMethod.Post,
            "/api/jugadores",
            tokenProfeA,
            new GuardarJugadorDto("Test", "Vacio", null, null, escA.Id, Guid.Empty)))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respVacio.StatusCode);
        }

        using (var respInexistente = await SendConTokenAsync(
            HttpMethod.Post,
            "/api/jugadores",
            tokenProfeA,
            new GuardarJugadorDto("Test", "NoExiste", null, null, escA.Id, Guid.NewGuid())))
        {
            Assert.Equal(HttpStatusCode.NotFound, respInexistente.StatusCode);
        }

        // 2. Alta con y sin categoría habitual
        var alumnoA1 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeA, new GuardarJugadorDto(
            "Mateo", $"Uno{sufijo}", $"91{sufijo[..6]}", new DateOnly(2014, 4, 10), escA.Id, catD5.Id));

        Assert.Equal(catD5.Id, alumnoA1.CategoriaHabitualId);
        Assert.Equal(catD5.Nombre, alumnoA1.CategoriaHabitualNombre);
        Assert.Equal($"91{sufijo[..6]}", alumnoA1.Dni);

        var alumnoASinCat = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeA, new GuardarJugadorDto(
            "Lucas", $"Dos{sufijo}", $"92{sufijo[..6]}", new DateOnly(2014, 5, 11), escA.Id));

        Assert.Null(alumnoASinCat.CategoriaHabitualId);
        Assert.Null(alumnoASinCat.CategoriaHabitualNombre);

        var alumnoB = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeB, new GuardarJugadorDto(
            "Santino", $"Tres{sufijo}", $"93{sufijo[..6]}", new DateOnly(2013, 8, 20), escB.Id, catD5.Id));

        Assert.Equal(catD5.Id, alumnoB.CategoriaHabitualId);
        Assert.Equal(catD5.Nombre, alumnoB.CategoriaHabitualNombre);

        // 3. Edición por ascenso (D5 -> D3 menor) y posterior limpieza a null
        var ascendido = await PutAsync<JugadorDto>(
            $"/api/jugadores/{alumnoA1.Id}",
            tokenProfeA,
            new GuardarJugadorDto("Mateo", $"Uno{sufijo}", $"91{sufijo[..6]}", new DateOnly(2014, 4, 10), escA.Id, catD3Menor.Id));

        Assert.Equal(catD3Menor.Id, ascendido.CategoriaHabitualId);
        Assert.Equal(catD3Menor.Nombre, ascendido.CategoriaHabitualNombre);

        var sinCatEditado = await PutAsync<JugadorDto>(
            $"/api/jugadores/{alumnoASinCat.Id}",
            tokenProfeA,
            new GuardarJugadorDto("Lucas", $"Dos{sufijo}", $"92{sufijo[..6]}", new DateOnly(2014, 5, 11), escA.Id, catD5.Id));
        Assert.Equal(catD5.Id, sinCatEditado.CategoriaHabitualId);

        var limpiado = await PutAsync<JugadorDto>(
            $"/api/jugadores/{alumnoASinCat.Id}",
            tokenProfeA,
            new GuardarJugadorDto("Lucas", $"Dos{sufijo}", $"92{sufijo[..6]}", new DateOnly(2014, 5, 11), escA.Id, null));
        Assert.Null(limpiado.CategoriaHabitualId);
        Assert.Null(limpiado.CategoriaHabitualNombre);

        // 4. Filtro GET /api/jugadores?categoriaId=...&buscar=...
        var filtradosD3 = await GetAsync<List<JugadorDto>>(
            $"/api/jugadores?categoriaId={catD3Menor.Id}&buscar={sufijo}",
            tokenProfeA);
        var dtoA1 = Assert.Single(filtradosD3);
        Assert.Equal(alumnoA1.Id, dtoA1.Id);
        Assert.Equal(catD3Menor.Nombre, dtoA1.CategoriaHabitualNombre);
        Assert.NotNull(dtoA1.Dni);
        Assert.NotNull(dtoA1.FechaNacimiento);

        // 5. Privacidad en parejas mixtas: Profe A ve la CategoriaHabitual del alumno de Esc B,
        // pero Dni y FechaNacimiento vienen enmascarados en null
        var filtradosD5 = await GetAsync<List<JugadorDto>>(
            $"/api/jugadores?categoriaId={catD5.Id}&buscar={sufijo}",
            tokenProfeA);

        var ajeno = Assert.Single(filtradosD5);
        Assert.Equal(alumnoB.Id, ajeno.Id);
        Assert.Equal(catD5.Id, ajeno.CategoriaHabitualId);
        Assert.Equal(catD5.Nombre, ajeno.CategoriaHabitualNombre);
        Assert.Equal(escB.Nombre, ajeno.EscuelitaNombre);
        Assert.Null(ajeno.Dni);
        Assert.Null(ajeno.FechaNacimiento);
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
