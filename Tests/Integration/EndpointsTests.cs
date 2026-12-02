using System.Net;
using System.Net.Http.Json;
using Application.DTOs.Categorias;
using CircuitoMenores.Tests.Infrastructure;

namespace CircuitoMenores.Tests.Integration;

public sealed class EndpointsTests(CustomWebApplicationFactory factory) : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_DebeResponderOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<HealthPayload>();
        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
        Assert.Equal("circuitomenores-api", body.Service);
    }

    [Fact]
    public async Task GetCategorias_DebeDevolverLasOnceCategoriasSeedOrdenadas()
    {
        var response = await _client.GetAsync("/api/categorias");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var categorias = await response.Content.ReadFromJsonAsync<List<CategoriaDto>>();
        Assert.NotNull(categorias);
        Assert.Equal(11, categorias.Count);
        Assert.Equal("D5", categorias.First().Nombre);
        Assert.Equal("Escuelita4Games", categorias.First().TipoFormato);
        Assert.Equal("Competencia E", categorias.Last().Nombre);
        Assert.Equal("Competencia6Games", categorias.Last().TipoFormato);
    }

    private sealed record HealthPayload(string Status, string Service, DateTimeOffset Timestamp);
}
