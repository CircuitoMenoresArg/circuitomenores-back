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
using Application.DTOs.Sedes;
using Application.DTOs.Usuarios;
using Application.DTOs.Zonas;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Enums;

namespace CircuitoMenores.Tests.Integration;

[Collection(ApiTestCollection.Name)]
public sealed class LlavesYPromocionTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task FlujoDomingo_LlavesPromocionHorariosPropagacionYRecalculo_DebeFuncionarDePuntaAPunta()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var organizador = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org Domingo", $"orgdom-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var profe = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe Domingo", $"profdom-{sufijo}@test.local", pass, RolUsuario.Profesor));

        var esc1 = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Club Norte {sufijo}", "Quilmes", profe.Id));
        var esc2 = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Club Sur {sufijo}", "Wilde", profe.Id));

        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa Domingo {sufijo}", anio, numEtapa, organizador.Id, 12000m, 16000m));
        var tokenOrg = await LoginAsync($"orgdom-{sufijo}@test.local", pass);
        var tokenProfe = await LoginAsync($"profdom-{sufijo}@test.local", pass);

        var sede = await PostAsync<SedeConPinDto>($"/api/etapas/{etapa.Id}/sedes", tokenOrg, new CrearSedeDto(
            $"Complejo Central {sufijo}", "Av. Calchaquí 500"));

        var fechaDomingo = new DateOnly(2026, 12, 13);
        var jornadaDomingo = await PostAsync<JornadaDto>(
            $"/api/etapas/{etapa.Id}/sedes/{sede.Sede.Id}/jornadas",
            tokenOrg,
            new GuardarJornadaDto(
                fechaDomingo,
                TipoJornada.DomingoLlaves,
                CantidadCanchas: 3,
                HoraInicio: new TimeOnly(9, 0),
                HoraInicioBreak: new TimeOnly(13, 0),
                HoraFinBreak: new TimeOnly(13, 40),
                DuracionTurnoMinutos: 40));

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);

        var catD5 = etapa.Categorias.Single(c => c.CategoriaNombre == "D5");
        var catD3Menor = etapa.Categorias.Single(c => c.CategoriaNombre == "D3 menor");
        var catCompA = etapa.Categorias.Single(c => c.CategoriaNombre == "Competencia A");

        var parejasD5 = await InscribirParejasAsync(etapa.Id, catD5.Id, 4, esc1.Id, esc2.Id, tokenProfe, $"D5{sufijo[..4]}");
        var parejasD3 = await InscribirParejasAsync(etapa.Id, catD3Menor.Id, 3, esc1.Id, esc2.Id, tokenProfe, $"D3{sufijo[..4]}");
        var parejasComp = await InscribirParejasAsync(etapa.Id, catCompA.Id, 6, esc1.Id, esc2.Id, tokenProfe, $"CA{sufijo[..4]}");

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);

        // Generar zonas del sábado
        var zonasD5 = await PostAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas/generar", tokenOrg, new GenerarZonasDto());
        var zonasD3 = await PostAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catD3Menor.Id}/zonas/generar", tokenOrg, new GenerarZonasDto());
        var zonasComp = await PostAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catCompA.Id}/zonas/generar", tokenOrg, new GenerarZonasDto());

        // Cargar todos los partidos del sábado (orden claro sin empates)
        await CargarResultadosOrdenadosZonaAsync(etapa.Id, zonasD5, esEscuelita: true, tokenOrg);
        await CargarResultadosOrdenadosZonaAsync(etapa.Id, zonasD3, esEscuelita: true, tokenOrg);
        await CargarResultadosOrdenadosZonaAsync(etapa.Id, zonasComp, esEscuelita: false, tokenOrg);

        // 1. Generar llaves iniciales: D5 (4 -> Semis+Final sin BYEs), D3 menor (3 -> 1 BYE), Comp A (top 2 de 2 zonas = 4 -> Semis+Final)
        var llaveD5 = await PostAsync<LlaveDetalleDto>($"/api/etapas/{etapa.Id}/categorias/{catD5.Id}/llaves/generar", tokenOrg, new GenerarLlaveDto());
        var llaveD3 = await PostAsync<LlaveDetalleDto>($"/api/etapas/{etapa.Id}/categorias/{catD3Menor.Id}/llaves/generar", tokenOrg, new GenerarLlaveDto());
        var llaveComp = await PostAsync<LlaveDetalleDto>($"/api/etapas/{etapa.Id}/categorias/{catCompA.Id}/llaves/generar", tokenOrg, new GenerarLlaveDto());

        Assert.Equal(4, llaveD5.TamanoCuadro);
        Assert.Equal(0, llaveD5.CantidadByes);
        Assert.Equal(4, llaveD3.TamanoCuadro);
        Assert.Equal(1, llaveD3.CantidadByes);
        Assert.Equal(4, llaveComp.TamanoCuadro);
        Assert.Equal(0, llaveComp.CantidadByes);

        // 2. Editar etiquetas manualmente en primera ronda de Competencia A
        var semisComp = llaveComp.Partidos.Where(p => p.InstanciaLlave == nameof(InstanciaLlave.Semifinal)).ToList();
        var s0 = semisComp[0];
        var s1 = semisComp[1];
        var editadaComp = await PutAsync<LlaveDetalleDto>(
            $"/api/etapas/{etapa.Id}/categorias/{catCompA.Id}/llaves/etiquetas",
            tokenOrg,
            new EditarEtiquetasLlaveDto([
                new AsignacionEtiquetaLlaveDto(s0.Id, s0.EtiquetaOrigen1, s1.EtiquetaOrigen2),
                new AsignacionEtiquetaLlaveDto(s1.Id, s1.EtiquetaOrigen1, s0.EtiquetaOrigen2)
            ]));
        var s0Editada = editadaComp.Partidos.Single(p => p.Id == s0.Id);
        Assert.Equal(s1.EtiquetaOrigen2, s0Editada.EtiquetaOrigen2);
        Assert.Equal(s1.Pareja2Id, s0Editada.Pareja2Id);

        // 3. Promover pareja campeona de D5 hacia D3 menor
        // En Competencia o hacia categoría inferior debe fallar con 400
        using (var respCompPromo = await SendConTokenAsync(
            HttpMethod.Post,
            $"/api/etapas/{etapa.Id}/llaves/promover",
            tokenOrg,
            new PromoverParejaDto(parejasComp[0].Id, catD3Menor.Id)))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respCompPromo.StatusCode);
        }

        using (var respBajar = await SendConTokenAsync(
            HttpMethod.Post,
            $"/api/etapas/{etapa.Id}/llaves/promover",
            tokenOrg,
            new PromoverParejaDto(parejasD3[0].Id, catD5.Id)))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respBajar.StatusCode);
        }

        var parejaPromovidaId = zonasD5[0].Tabla.Filas[0].ParejaId;
        var promo = await PostAsync<PromocionResultadoDto>(
            $"/api/etapas/{etapa.Id}/llaves/promover",
            tokenOrg,
            new PromoverParejaDto(parejaPromovidaId, catD3Menor.Id));

        // D5 baja a 3 parejas en llave (1 BYE) y NO contiene a la promovida; D3 sube a 4 parejas (0 BYEs) y la incluye
        Assert.Equal(1, promo.LlaveOrigen.CantidadByes);
        Assert.DoesNotContain(promo.LlaveOrigen.Partidos, p => p.Pareja1Id == parejaPromovidaId || p.Pareja2Id == parejaPromovidaId);
        Assert.Equal(0, promo.LlaveDestino.CantidadByes);
        Assert.Contains(promo.LlaveDestino.Partidos, p => p.Pareja1Id == parejaPromovidaId || p.Pareja2Id == parejaPromovidaId);

        // Integridad del sábado: las zonas y partidos de D5 siguen intactos con la pareja promovida
        var zonasD5PostPromo = await GetAsync<List<ZonaDetalleDto>>($"/api/etapas/{etapa.Id}/categorias/{catD5.Id}/zonas", tokenOrg);
        Assert.Equal(4, zonasD5PostPromo[0].Parejas.Count);
        Assert.Equal(parejaPromovidaId, zonasD5PostPromo[0].Tabla.Filas[0].ParejaId);

        // 4. Grillado automático del domingo (solo partidos reales, sin BYEs)
        var grilladoDom = await PostAsync<GrilladoGeneradoDto>(
            $"/api/etapas/{etapa.Id}/horarios/generar",
            tokenOrg,
            new GenerarGrilladoDto([jornadaDomingo.Id], [catD3Menor.Id], TipoJornada: TipoJornada.DomingoLlaves));
        Assert.Equal(3, grilladoDom.TotalAsignados); // 2 semis + 1 final

        // 5. Propagación y corrección retroactiva en llaves de D3 menor
        var semisD3 = promo.LlaveDestino.Partidos.Where(p => p.InstanciaLlave == nameof(InstanciaLlave.Semifinal)).ToList();
        var semi1 = semisD3[0];
        var semi2 = semisD3[1];

        var resSemi1 = await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{semi1.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 4, 1), new SetPartidoInputDto(2, 4, 1)]));
        var resSemi2 = await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{semi2.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 4, 2), new SetPartidoInputDto(2, 4, 2)]));

        var finalD3 = resSemi2.LlaveActualizada!.Partidos.Single(p => p.InstanciaLlave == nameof(InstanciaLlave.Final));
        Assert.Equal(semi1.Pareja1Id, finalD3.Pareja1Id);
        Assert.Equal(semi2.Pareja1Id, finalD3.Pareja2Id);

        // Jugar la Final -> categoría queda Finalizada
        var resFinal = await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{finalD3.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, 4, 3, 7, 5), new SetPartidoInputDto(2, 4, 2)]));
        Assert.Equal(nameof(EstadoEtapaCategoria.Finalizada), resFinal.LlaveActualizada!.EstadoCategoria);

        // Intentar corregir semi1 sin ForzarResetLlave -> 409 Conflict
        using (var respSinReset = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/etapas/{etapa.Id}/partidos/{semi1.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(
                EstadoPartido.Finalizado,
                Sets: [new SetPartidoInputDto(1, 1, 4), new SetPartidoInputDto(2, 1, 4)],
                ForzarResetLlave: false)))
        {
            Assert.Equal(HttpStatusCode.Conflict, respSinReset.StatusCode);
        }

        // Corregir semi1 con ForzarResetLlave = true -> resetea la Final y reubica nuevo ganador
        var resReset = await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{semi1.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(
                EstadoPartido.Finalizado,
                Sets: [new SetPartidoInputDto(1, 1, 4), new SetPartidoInputDto(2, 1, 4)],
                ForzarResetLlave: true));

        Assert.Contains(finalD3.Id, resReset.PartidosReseteados!);
        var finalReseteada = resReset.LlaveActualizada!.Partidos.Single(p => p.Id == finalD3.Id);
        Assert.Equal(nameof(EstadoPartido.Programado), finalReseteada.Estado);
        Assert.Equal(semi1.Pareja2Id, finalReseteada.Pareja1Id);
        Assert.Equal(nameof(EstadoEtapaCategoria.LlavesGeneradas), resReset.LlaveActualizada.EstadoCategoria);

        // 6. Corrección de resultado de zona en Competencia A (con llave generada sin resultados) reubica llave automáticamente
        var zonaAComp = zonasComp[0];
        var partidoCambio = zonaAComp.Partidos[0];
        var ganadorActualId = partidoCambio.Pareja1Id!.Value;
        var nuevoGanadorId = partidoCambio.Pareja2Id!.Value;

        // Volvemos a dar vuelta partidos de Zona A para que cambie el 1° y 2° de Zona A
        foreach (var p in zonaAComp.Partidos)
        {
            var g1 = p.Pareja2Id == nuevoGanadorId ? 4 : 6;
            var g2 = p.Pareja2Id == nuevoGanadorId ? 6 : 4;
            if (p.Pareja1Id == nuevoGanadorId)
            {
                g1 = 6;
                g2 = 0;
            }
            else if (p.Pareja2Id == nuevoGanadorId)
            {
                g1 = 0;
                g2 = 6;
            }
            else
            {
                continue;
            }

            await PutAsync<ResultadoPartidoCargadoDto>(
                $"/api/etapas/{etapa.Id}/partidos/{p.Id}/resultado",
                tokenOrg,
                new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: [new SetPartidoInputDto(1, g1, g2), new SetPartidoInputDto(2, g1, g2)]));
        }

        var llaveCompPost = await GetAsync<LlaveDetalleDto>($"/api/etapas/{etapa.Id}/categorias/{catCompA.Id}/llaves", tokenOrg);
        var partidoCon1A = llaveCompPost.Partidos.First(p => p.EtiquetaOrigen1 == "[1° Zona A]" || p.EtiquetaOrigen2 == "[1° Zona A]");
        var idUbicadoEn1A = partidoCon1A.EtiquetaOrigen1 == "[1° Zona A]" ? partidoCon1A.Pareja1Id : partidoCon1A.Pareja2Id;
        Assert.Equal(nuevoGanadorId, idUbicadoEn1A);
        Assert.NotEqual(ganadorActualId, idUbicadoEn1A);
    }

    private async Task<List<ParejaDto>> InscribirParejasAsync(
        Guid etapaId,
        Guid etapaCategoriaId,
        int cantidad,
        Guid esc1Id,
        Guid esc2Id,
        string tokenProfe,
        string prefijoDni)
    {
        var lista = new List<ParejaDto>(cantidad);
        for (var i = 0; i < cantidad; i++)
        {
            var j1 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
                $"Nom1{prefijoDni}{i}", $"Ap1{i}", $"{prefijoDni}1{i}", new DateOnly(2013, 3, 10), esc1Id));
            var j2 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
                $"Nom2{prefijoDni}{i}", $"Ap2{i}", $"{prefijoDni}2{i}", new DateOnly(2013, 4, 10), esc2Id));
            lista.Add(await PostAsync<ParejaDto>($"/api/etapas/{etapaId}/parejas", tokenProfe,
                new InscribirParejaDto(etapaCategoriaId, j1.Id, j2.Id)));
        }

        return lista;
    }

    private async Task CargarResultadosOrdenadosZonaAsync(
        Guid etapaId,
        List<ZonaDetalleDto> zonas,
        bool esEscuelita,
        string tokenOrg)
    {
        var meta = esEscuelita ? 4 : 6;
        foreach (var zona in zonas)
        {
            var ordenParejas = zona.Parejas
                .Select((p, idx) => (p.Id, Rank: idx))
                .ToDictionary(x => x.Id, x => x.Rank);

            foreach (var partido in zona.Partidos)
            {
                var r1 = ordenParejas[partido.Pareja1Id!.Value];
                var r2 = ordenParejas[partido.Pareja2Id!.Value];
                var g1 = r1 < r2 ? meta : 1;
                var g2 = r1 < r2 ? 1 : meta;

                await PutAsync<ResultadoPartidoCargadoDto>(
                    $"/api/etapas/{etapaId}/partidos/{partido.Id}/resultado",
                    tokenOrg,
                    new CargarResultadoPartidoDto(
                        EstadoPartido.Finalizado,
                        Sets: [new SetPartidoInputDto(1, g1, g2), new SetPartidoInputDto(2, g1, g2)]));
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
