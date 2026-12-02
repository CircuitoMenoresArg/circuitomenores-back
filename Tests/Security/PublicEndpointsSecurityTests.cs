using System.Net;
using CircuitoMenores.Tests.Infrastructure;

namespace CircuitoMenores.Tests.Security;

public sealed class PublicEndpointsSecurityTests(CustomWebApplicationFactory factory)
    : IClassFixture<CustomWebApplicationFactory>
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
}
