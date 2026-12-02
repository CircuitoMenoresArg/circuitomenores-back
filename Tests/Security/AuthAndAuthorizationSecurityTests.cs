using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Application.DTOs.Auth;
using Application.Interfaces.Security;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace CircuitoMenores.Tests.Security;

[Collection(ApiTestCollection.Name)]
public sealed class AuthAndAuthorizationSecurityTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Login_SuperAdminSeeded_DebeDevolverJwtValidoSinExponerPasswordHash()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword));

        var rawJson = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("passwordHash", rawJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(CustomWebApplicationFactory.TestSuperAdminPassword, rawJson, StringComparison.Ordinal);

        var payload = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(payload);
        Assert.False(string.IsNullOrWhiteSpace(payload.AccessToken));
        Assert.Equal(CustomWebApplicationFactory.TestSuperAdminEmail, payload.Usuario.Email);
        Assert.Equal(nameof(RolUsuario.SuperAdmin), payload.Usuario.Rol);
    }

    [Fact]
    public async Task Login_ConCredencialesInvalidasOUsuarioInactivo_DebeDevolver401Generico()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var inactiveEmail = $"inactivo-{sufijo}@test.local";

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();

            db.Usuarios.Add(new Usuario(
                Guid.NewGuid(),
                "Profe Inactivo",
                inactiveEmail,
                hasher.Hash("PasswordValida123!"),
                RolUsuario.Profesor,
                activo: false));
            await db.SaveChangesAsync();
        }

        var wrongPass = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            "ClaveIncorrecta!"));
        var unknownEmail = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(
            $"noexiste-{sufijo}@test.local",
            "Cualquiera123!"));
        var inactiveUser = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(
            inactiveEmail,
            "PasswordValida123!"));

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPass.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inactiveUser.StatusCode);
    }

    [Fact]
    public async Task RutasProtegidas_SinTokenOConTokenManipuladoOExpirado_DebenDevolver401()
    {
        var sinToken = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, sinToken.StatusCode);

        using var clientManipulado = factory.CreateClient();
        clientManipulado.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxMjMifQ.firma-invalida");
        var manipulado = await clientManipulado.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, manipulado.StatusCode);

        var expiredToken = GenerarTokenExpirado(Guid.NewGuid(), "expirado@test.local", RolUsuario.Profesor);
        using var clientExpirado = factory.CreateClient();
        clientExpirado.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", expiredToken);
        var expirado = await clientExpirado.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, expirado.StatusCode);
    }

    [Fact]
    public async Task AutorizacionPorRolYOrganizadorDinamicoDeEtapa_DebeAplicarOwnershipEnServidor()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var orgAId = Guid.NewGuid();
        var orgBId = Guid.NewGuid();
        var otroProfeId = Guid.NewGuid();
        var etapaAId = Guid.NewGuid();
        var etapaBId = Guid.NewGuid();
        var anioBase = Random.Shared.Next(2030, 2099);
        var numBase = Random.Shared.Next(1, 50000);

        const string passComun = "ProfePass2026!";

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasherService>();
            var hash = hasher.Hash(passComun);

            db.Usuarios.AddRange(
                new Usuario(orgAId, "Organizador A", $"orga-{sufijo}@test.local", hash, RolUsuario.Profesor),
                new Usuario(orgBId, "Organizador B", $"orgb-{sufijo}@test.local", hash, RolUsuario.Profesor),
                new Usuario(otroProfeId, "Otro Profe", $"profe-{sufijo}@test.local", hash, RolUsuario.Profesor));

            db.Etapas.AddRange(
                new Etapa(etapaAId, $"Etapa A {sufijo}", anioBase, numBase, orgAId, 10000m, 14000m),
                new Etapa(etapaBId, $"Etapa B {sufijo}", anioBase, numBase + 1, orgBId, 10000m, 14000m));

            await db.SaveChangesAsync();
        }

        var tokenSuperAdmin = await LoginYObtenerTokenAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);
        var tokenOrgA = await LoginYObtenerTokenAsync($"orga-{sufijo}@test.local", passComun);
        var tokenOtroProfe = await LoginYObtenerTokenAsync($"profe-{sufijo}@test.local", passComun);

        // Profesor intentando ruta SuperAdminOnly -> 403; ruta ProfesorOrSuperAdmin -> 200
        Assert.Equal(HttpStatusCode.Forbidden, await GetStatusConTokenAsync("/api/auth/verificar-superadmin", tokenOrgA));
        Assert.Equal(HttpStatusCode.OK, await GetStatusConTokenAsync("/api/auth/verificar-profesor", tokenOrgA));
        Assert.Equal(HttpStatusCode.OK, await GetStatusConTokenAsync("/api/auth/verificar-superadmin", tokenSuperAdmin));
        Assert.Equal(HttpStatusCode.OK, await GetStatusConTokenAsync("/api/auth/me", tokenOrgA));

        // Organizador A en Etapa A -> 200; Organizador A en Etapa B -> 403
        Assert.Equal(HttpStatusCode.OK, await GetStatusConTokenAsync($"/api/auth/verificar-organizador/{etapaAId}", tokenOrgA));
        Assert.Equal(HttpStatusCode.Forbidden, await GetStatusConTokenAsync($"/api/auth/verificar-organizador/{etapaBId}", tokenOrgA));

        // Otro Profesor sin asignación -> 403 en ambas etapas
        Assert.Equal(HttpStatusCode.Forbidden, await GetStatusConTokenAsync($"/api/auth/verificar-organizador/{etapaAId}", tokenOtroProfe));

        // SuperAdmin -> 200 en ambas etapas (soporte) y 404 si la etapa no existe
        Assert.Equal(HttpStatusCode.OK, await GetStatusConTokenAsync($"/api/auth/verificar-organizador/{etapaAId}", tokenSuperAdmin));
        Assert.Equal(HttpStatusCode.OK, await GetStatusConTokenAsync($"/api/auth/verificar-organizador/{etapaBId}", tokenSuperAdmin));
        Assert.Equal(HttpStatusCode.NotFound, await GetStatusConTokenAsync($"/api/auth/verificar-organizador/{Guid.NewGuid()}", tokenSuperAdmin));

        // Si desactivan al Organizador A, su token previo deja de pasar el guard dinámico en servidor
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var orgA = await db.Usuarios.SingleAsync(u => u.Id == orgAId);
            orgA.Desactivar();
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Forbidden, await GetStatusConTokenAsync($"/api/auth/verificar-organizador/{etapaAId}", tokenOrgA));
        Assert.Equal(HttpStatusCode.Unauthorized, await GetStatusConTokenAsync("/api/auth/me", tokenOrgA));
    }

    private async Task<string> LoginYObtenerTokenAsync(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(payload);
        return payload.AccessToken;
    }

    private async Task<HttpStatusCode> GetStatusConTokenAsync(string url, string token)
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.GetAsync(url);
        return response.StatusCode;
    }

    private static string GenerarTokenExpirado(Guid userId, string email, RolUsuario rol)
    {
        var now = DateTime.UtcNow;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(CustomWebApplicationFactory.TestJwtSecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: CustomWebApplicationFactory.TestJwtIssuer,
            audience: CustomWebApplicationFactory.TestJwtAudience,
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim(ClaimTypes.Role, rol.ToString())
            ],
            notBefore: now.AddMinutes(-10),
            expires: now.AddMinutes(-5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
