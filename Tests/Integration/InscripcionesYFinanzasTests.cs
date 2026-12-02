using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using Application.DTOs.Escuelitas;
using Application.DTOs.Etapas;
using Application.DTOs.Finanzas;
using Application.DTOs.Jugadores;
using Application.DTOs.Parejas;
using Application.DTOs.Usuarios;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Enums;

namespace CircuitoMenores.Tests.Integration;

[Collection(ApiTestCollection.Name)]
public sealed class InscripcionesYFinanzasTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ParejasMixtasUnicidadPrivacidadYSnapshotPagosMixtos_DebeFuncionarDePuntaAPunta()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        // Setup: 2 profes + 1 organizador + 2 escuelitas + etapa abierta
        var profeA = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe A", $"pa-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var profeB = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe B", $"pb-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var organizador = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org Etapa", $"org-{sufijo}@test.local", pass, RolUsuario.Profesor));

        var escA = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Academia Quilmes {sufijo}", "Quilmes", profeA.Id));
        var escB = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Academia Wilde {sufijo}", "Wilde", profeB.Id));

        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa Mixta {sufijo}", anio, numEtapa, organizador.Id, 10000m, 15000m));

        var tokenOrg = await LoginAsync($"org-{sufijo}@test.local", pass);
        var tokenProfeA = await LoginAsync($"pa-{sufijo}@test.local", pass);
        var tokenProfeB = await LoginAsync($"pb-{sufijo}@test.local", pass);

        using (var abrirResp = await SendConTokenAsync(
            HttpMethod.Patch, $"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta)))
        {
            Assert.Equal(HttpStatusCode.OK, abrirResp.StatusCode);
        }

        // 1. Cada profe carga sus alumnos (y no puede cargar en escuelita ajena -> 403)
        using (var ajenoResp = await SendConTokenAsync(HttpMethod.Post, "/api/jugadores", tokenProfeA, new GuardarJugadorDto(
            "Intruso", "Ajeno", "99999999", new DateOnly(2012, 1, 1), escB.Id)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, ajenoResp.StatusCode);
        }

        var alumnoA = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeA, new GuardarJugadorDto(
            "Lucas", "Gómez", $"41{sufijo}", new DateOnly(2013, 5, 10), escA.Id));
        var alumnoB = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeB, new GuardarJugadorDto(
            "Mateo", "Ruiz", $"42{sufijo}", new DateOnly(2013, 8, 20), escB.Id));
        var alumnoB2 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeB, new GuardarJugadorDto(
            "Thiago", "Pérez", $"43{sufijo}", new DateOnly(2012, 3, 15), escB.Id));

        // 2. Privacidad: Profe A ve su DNI, pero NO ve DNI ni fecha de nacimiento de alumnos de Escuelita B
        var listaEscA = await GetAsync<List<JugadorDto>>($"/api/jugadores?escuelitaId={escA.Id}", tokenProfeA);
        var listaEscB = await GetAsync<List<JugadorDto>>($"/api/jugadores?escuelitaId={escB.Id}", tokenProfeA);
        var vistaA = listaEscA.Single(j => j.Id == alumnoA.Id);
        var vistaB = listaEscB.Single(j => j.Id == alumnoB.Id);

        Assert.Equal($"41{sufijo}", vistaA.Dni);
        Assert.NotNull(vistaA.FechaNacimiento);
        Assert.Null(vistaB.Dni);
        Assert.Null(vistaB.FechaNacimiento);

        // 3. Pareja mixta (Alumno A + Alumno B) en D5 (Escuelita -> $10.000 c/u)
        var catEscuelita = etapa.Categorias.First(c => c.TipoFormato == "Escuelita4Games");
        var catCompetencia = etapa.Categorias.First(c => c.TipoFormato == "Competencia6Games");

        var parejaMixta = await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenProfeA, new InscribirParejaDto(
            catEscuelita.Id, alumnoA.Id, alumnoB.Id));

        Assert.Equal(10000m, parejaMixta.PrecioJugador1);
        Assert.Equal(10000m, parejaMixta.PrecioJugador2);

        // Ambos profesores ven la pareja completa
        var parejasDeA = await GetAsync<List<ParejaDto>>($"/api/etapas/{etapa.Id}/parejas", tokenProfeA);
        var parejasDeB = await GetAsync<List<ParejaDto>>($"/api/etapas/{etapa.Id}/parejas", tokenProfeB);
        Assert.Single(parejasDeA);
        Assert.Single(parejasDeB);
        Assert.Equal(parejaMixta.Id, parejasDeB[0].Id);

        // 4. Unicidad: Profe B intenta duplicar pareja o anotar a Alumno A en otra categoría -> 409 Conflict
        using (var dupParejaResp = await SendConTokenAsync(HttpMethod.Post, $"/api/etapas/{etapa.Id}/parejas", tokenProfeB,
            new InscribirParejaDto(catEscuelita.Id, alumnoB.Id, alumnoA.Id)))
        {
            Assert.Equal(HttpStatusCode.Conflict, dupParejaResp.StatusCode);
        }

        using (var dupCatResp = await SendConTokenAsync(HttpMethod.Post, $"/api/etapas/{etapa.Id}/parejas", tokenProfeB,
            new InscribirParejaDto(catCompetencia.Id, alumnoB2.Id, alumnoA.Id)))
        {
            Assert.Equal(HttpStatusCode.Conflict, dupCatResp.StatusCode);
        }

        // Profe A intenta anotar dos alumnos de Escuelita B -> 403 Forbidden
        using (var ajenaParejaResp = await SendConTokenAsync(HttpMethod.Post, $"/api/etapas/{etapa.Id}/parejas", tokenProfeA,
            new InscribirParejaDto(catEscuelita.Id, alumnoB.Id, alumnoB2.Id)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, ajenaParejaResp.StatusCode);
        }

        // 5. Snapshot financiero inmune: SuperAdmin cambia a Alumno A hacia Escuelita B después de inscripto
        using (var moverResp = await SendConTokenAsync(HttpMethod.Put, $"/api/jugadores/{alumnoA.Id}", tokenAdmin,
            new GuardarJugadorDto("Lucas", "Gómez", $"41{sufijo}", new DateOnly(2013, 5, 10), escB.Id)))
        {
            Assert.Equal(HttpStatusCode.OK, moverResp.StatusCode);
        }

        // 6. Pagos mixtos (Efectivo + Transferencia) y verificación de saldos
        using (var pagoEfec = await SendConTokenAsync(HttpMethod.Post, $"/api/etapas/{etapa.Id}/pagos", tokenOrg,
            new RegistrarPagoDto(escA.Id, 4000m, MetodoPago.Efectivo, Observacion: "Seña en mano")))
        {
            Assert.Equal(HttpStatusCode.Created, pagoEfec.StatusCode);
        }

        using (var pagoTransf = await SendConTokenAsync(HttpMethod.Post, $"/api/etapas/{etapa.Id}/pagos", tokenOrg,
            new RegistrarPagoDto(escA.Id, 3500m, MetodoPago.Transferencia, Observacion: "Saldo parcial MP")))
        {
            Assert.Equal(HttpStatusCode.Created, pagoTransf.StatusCode);
        }

        // Profesor no puede registrar pagos -> 403
        using (var pagoProfe = await SendConTokenAsync(HttpMethod.Post, $"/api/etapas/{etapa.Id}/pagos", tokenProfeA,
            new RegistrarPagoDto(escA.Id, 1000m, MetodoPago.Efectivo)))
        {
            Assert.Equal(HttpStatusCode.Forbidden, pagoProfe.StatusCode);
        }

        var resumen = await GetAsync<ResumenFinanzasEtapaDto>($"/api/etapas/{etapa.Id}/finanzas/resumen", tokenOrg);
        Assert.Equal(20000m, resumen.TotalACobrar);
        Assert.Equal(4000m, resumen.PagadoEfectivo);
        Assert.Equal(3500m, resumen.PagadoTransferencia);
        Assert.Equal(7500m, resumen.TotalPagado);
        Assert.Equal(12500m, resumen.SaldoPendiente);

        var filaEscA = resumen.Escuelitas.Single(e => e.EscuelitaId == escA.Id);
        var filaEscB = resumen.Escuelitas.Single(e => e.EscuelitaId == escB.Id);
        Assert.Equal((1, 10000m, 7500m, 2500m), (filaEscA.CantidadAlumnos, filaEscA.TotalACobrar, filaEscA.TotalPagado, filaEscA.SaldoPendiente));
        Assert.Equal((1, 10000m, 0m, 10000m), (filaEscB.CantidadAlumnos, filaEscB.TotalACobrar, filaEscB.TotalPagado, filaEscB.SaldoPendiente));

        var miCuentaA = await GetAsync<List<EstadoCuentaEscuelitaDto>>($"/api/etapas/{etapa.Id}/finanzas/mi-escuelita", tokenProfeA);
        var cuentaA = Assert.Single(miCuentaA);
        Assert.Equal(10000m, cuentaA.TotalACobrar);
        Assert.Equal(7500m, cuentaA.TotalPagado);
        Assert.Equal(2500m, cuentaA.SaldoPendiente);
        Assert.Equal(2, cuentaA.Pagos.Count);

        // 7. Inscripción cerrada bloquea al profesor (409) pero permite al organizador antes de generar zonas
        var alumnoA2 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfeA, new GuardarJugadorDto(
            "Valentín", "Castro", $"44{sufijo}", new DateOnly(2013, 2, 10), escA.Id));

        using (var cerrarResp = await SendConTokenAsync(
            HttpMethod.Patch, $"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada)))
        {
            Assert.Equal(HttpStatusCode.OK, cerrarResp.StatusCode);
        }

        using (var profeCerradoResp = await SendConTokenAsync(HttpMethod.Post, $"/api/etapas/{etapa.Id}/parejas", tokenProfeA,
            new InscribirParejaDto(catEscuelita.Id, alumnoA2.Id, alumnoB2.Id)))
        {
            Assert.Equal(HttpStatusCode.Conflict, profeCerradoResp.StatusCode);
        }

        var parejaOrg = await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenOrg,
            new InscribirParejaDto(catEscuelita.Id, alumnoA2.Id, alumnoB2.Id));
        Assert.Equal(10000m, parejaOrg.PrecioJugador1);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        var dto = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        return dto!.AccessToken;
    }

    private async Task<T> GetAsync<T>(string url, string token)
    {
        using var resp = await SendConTokenAsync(HttpMethod.Get, url, token);
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<T>())!;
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
