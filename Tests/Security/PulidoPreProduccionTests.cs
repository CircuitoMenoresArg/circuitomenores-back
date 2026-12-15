using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Application.DTOs.Auth;
using Application.DTOs.Categorias;
using Application.DTOs.Escuelitas;
using Application.DTOs.Jugadores;
using Application.DTOs.Usuarios;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CircuitoMenores.Tests.Security;

[Collection(ApiTestCollection.Name)]
public sealed class PulidoPreProduccionTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task AuthLogin_DebeAplicarRateLimitPorIpCon429YProblemJson()
    {
        await using var baseFactory = new CustomWebApplicationFactory();
        await using var limitedFactory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RateLimiting:AuthLogin:PermitLimit"] = "5",
                    ["RateLimiting:AuthLogin:WindowSeconds"] = "60"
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

        for (var i = 0; i < 5; i++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login");
            req.Headers.Add("X-Forwarded-For", "198.51.100.20");
            req.Content = JsonContent.Create(new LoginRequestDto("inexistente@test.local", "ClaveErronea123!"));
            using var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        }

        using (var reqBloqueado = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login"))
        {
            reqBloqueado.Headers.Add("X-Forwarded-For", "198.51.100.20");
            reqBloqueado.Content = JsonContent.Create(new LoginRequestDto("inexistente@test.local", "ClaveErronea123!"));
            using var respBloqueado = await client.SendAsync(reqBloqueado);

            Assert.Equal(HttpStatusCode.TooManyRequests, respBloqueado.StatusCode);
            Assert.Equal("application/problem+json", respBloqueado.Content.Headers.ContentType?.MediaType);
            var body = await respBloqueado.Content.ReadAsStringAsync();
            Assert.Contains("429", body, StringComparison.Ordinal);
        }

        // Otra IP distinta no debe quedar bloqueada
        using (var reqOtraIp = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login"))
        {
            reqOtraIp.Headers.Add("X-Forwarded-For", "198.51.100.21");
            reqOtraIp.Content = JsonContent.Create(new LoginRequestDto("inexistente@test.local", "ClaveErronea123!"));
            using var respOtraIp = await client.SendAsync(reqOtraIp);
            Assert.Equal(HttpStatusCode.Unauthorized, respOtraIp.StatusCode);
        }
    }

    [Fact]
    public async Task RespuestasHttp_DebenIncluirHeadersDeSeguridadEn200Y401()
    {
        using var respHealth = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, respHealth.StatusCode);
        AssertSecurityHeaders(respHealth);

        using var respCategorias = await _client.GetAsync("/api/categorias");
        Assert.Equal(HttpStatusCode.OK, respCategorias.StatusCode);
        AssertSecurityHeaders(respCategorias);

        using var respLoginInvalido = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequestDto("invalido@test.local", "WrongPassword123!"));
        Assert.Equal(HttpStatusCode.Unauthorized, respLoginInvalido.StatusCode);
        AssertSecurityHeaders(respLoginInvalido);
    }

    [Theory]
    [InlineData("br")]
    [InlineData("gzip")]
    public async Task RespuestasJson_DebenSoportarCompresionBrotliYGzip(string encoding)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/categorias");
        req.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue(encoding));

        using var resp = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Contains(encoding, resp.Content.Headers.ContentEncoding, StringComparer.OrdinalIgnoreCase);

        await using var compressedStream = await resp.Content.ReadAsStreamAsync();
        await using Stream decompressed = encoding == "br"
            ? new BrotliStream(compressedStream, CompressionMode.Decompress)
            : new GZipStream(compressedStream, CompressionMode.Decompress);

        var categorias = await JsonSerializer.DeserializeAsync<List<CategoriaDto>>(
            decompressed,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        Assert.NotNull(categorias);
        Assert.NotEmpty(categorias!);
    }

    [Fact]
    public async Task JugadoresBuscar_DebeMatchearNombreApellidoSinTildesYMantenerPrivacidadMixta()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var profeA = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe Busq A", $"profbusq-a-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var profeB = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe Busq B", $"profbusq-b-{sufijo}@test.local", pass, RolUsuario.Profesor));

        var escA = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Club Halcones {sufijo}", "Quilmes", profeA.Id));
        var escB = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Club Águilas {sufijo}", "Bernal", profeB.Id));

        var tokenProfeA = await LoginAsync($"profbusq-a-{sufijo}@test.local", pass);
        var tokenProfeB = await LoginAsync($"profbusq-b-{sufijo}@test.local", pass);

        var alumnoB = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeB, new GuardarJugadorDto(
            "José Ángel",
            $"Peña {sufijo}",
            $"95{sufijo[..6]}",
            new DateOnly(2014, 7, 15),
            escB.Id));

        _ = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeA, new GuardarJugadorDto(
            "Tomás",
            $"Gómez {sufijo}",
            $"96{sufijo[..6]}",
            new DateOnly(2014, 9, 20),
            escA.Id));

        // Búsqueda concatenada "Nombre Apellido" sin tildes ni ñ
        var porNombreApellido = await GetAsync<List<JugadorDto>>(
            $"/api/jugadores?buscar={Uri.EscapeDataString($"Jose Pena {sufijo}")}",
            tokenProfeA);
        var encontrado = Assert.Single(porNombreApellido);
        Assert.Equal(alumnoB.Id, encontrado.Id);
        Assert.Null(encontrado.Dni);
        Assert.Null(encontrado.FechaNacimiento);

        // Orden invertido "Apellido Nombre" sin tildes
        var porApellidoNombre = await GetAsync<List<JugadorDto>>(
            $"/api/jugadores?buscar={Uri.EscapeDataString($"pena {sufijo} jose")}",
            tokenProfeA);
        Assert.Single(porApellidoNombre, j => j.Id == alumnoB.Id);

        // Coincidencia parcial múltiple incluyendo segundo nombre
        var porSegundoNombre = await GetAsync<List<JugadorDto>>(
            $"/api/jugadores?buscar={Uri.EscapeDataString($"jose angel pena {sufijo}")}",
            tokenProfeA);
        Assert.Single(porSegundoNombre, j => j.Id == alumnoB.Id);

        // Búsqueda por nombre de escuelita sin tildes
        var porEscuelita = await GetAsync<List<JugadorDto>>(
            $"/api/jugadores?buscar={Uri.EscapeDataString($"aguilas {sufijo}")}",
            tokenProfeA);
        var deEscuelitaB = Assert.Single(porEscuelita);
        Assert.Equal(alumnoB.Id, deEscuelitaB.Id);
        Assert.Null(deEscuelitaB.Dni);
        Assert.Null(deEscuelitaB.FechaNacimiento);
    }

    private static void AssertSecurityHeaders(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues("X-Content-Type-Options", out var xContentType));
        Assert.Contains("nosniff", xContentType);

        Assert.True(response.Headers.TryGetValues("X-Frame-Options", out var xFrame));
        Assert.Contains("DENY", xFrame);

        Assert.True(response.Headers.TryGetValues("Referrer-Policy", out var referrer));
        Assert.Contains("strict-origin-when-cross-origin", referrer);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        var payload = await resp.Content.ReadAsStringAsync();
        var login = JsonSerializer.Deserialize<LoginResponseDto>(
            payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        return login!.AccessToken;
    }

    private async Task<T> GetAsync<T>(string url, string token)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var resp = await _client.SendAsync(req);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"GET {url} devolvió {(int)resp.StatusCode}: {raw}");
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<T> PostAsync<T>(string url, string token, object body)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Content = JsonContent.Create(body);
        using var resp = await _client.SendAsync(req);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"POST {url} devolvió {(int)resp.StatusCode}: {raw}");
        return (await resp.Content.ReadFromJsonAsync<T>())!;
    }
}
