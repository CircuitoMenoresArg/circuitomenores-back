using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Application.DTOs.Auth;
using Application.DTOs.Escuelitas;
using Application.DTOs.Etapas;
using Application.DTOs.Horarios;
using Application.DTOs.Jugadores;
using Application.DTOs.Parejas;
using Application.DTOs.Partidos;
using Application.DTOs.Planillero;
using Application.DTOs.Sedes;
using Application.DTOs.Usuarios;
using Application.DTOs.Zonas;
using CircuitoMenores.Tests.Infrastructure;
using Domain.Enums;

namespace CircuitoMenores.Tests.Integration;

[Collection(ApiTestCollection.Name)]
public sealed class OperacionSabadoTests(CustomWebApplicationFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task FlujoCompletoSabado_ZonasGrilladoResultadosTablasYCierres_DebeFuncionarAtomicamente()
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var anio = Random.Shared.Next(2040, 2085);
        var numEtapa = Random.Shared.Next(1, 900);
        const string pass = "ProfeClave2026!";

        var tokenAdmin = await LoginAsync(
            CustomWebApplicationFactory.TestSuperAdminEmail,
            CustomWebApplicationFactory.TestSuperAdminPassword);

        var organizador = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Org Sabado", $"orgsab-{sufijo}@test.local", pass, RolUsuario.Profesor));
        var profe = await PostAsync<UsuarioDto>("/api/usuarios", tokenAdmin, new CrearUsuarioDto(
            "Profe Sabado", $"profsab-{sufijo}@test.local", pass, RolUsuario.Profesor));

        var esc1 = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Club Norte {sufijo}", "Quilmes", profe.Id));
        var esc2 = await PostAsync<EscuelitaDto>("/api/escuelitas", tokenAdmin, new GuardarEscuelitaDto(
            $"Club Sur {sufijo}", "Berazategui", profe.Id));

        var etapa = await PostAsync<EtapaDetalleDto>("/api/etapas", tokenAdmin, new CrearEtapaDto(
            $"Etapa Sabado {sufijo}", anio, numEtapa, organizador.Id, 12000m, 16000m));
        var tokenOrg = await LoginAsync($"orgsab-{sufijo}@test.local", pass);
        var tokenProfe = await LoginAsync($"profsab-{sufijo}@test.local", pass);

        // Sede con jornada de sábado y break 12:20..13:00
        var sedeCreada = await PostAsync<SedeConPinDto>($"/api/etapas/{etapa.Id}/sedes", tokenOrg, new CrearSedeDto(
            $"Complejo Sabado {sufijo}", "Av. Mitre 1000"));
        var fechaSabado = new DateOnly(2026, 12, 12);
        var jornadaSabado = await PostAsync<JornadaDto>(
            $"/api/etapas/{etapa.Id}/sedes/{sedeCreada.Sede.Id}/jornadas",
            tokenOrg,
            new GuardarJornadaDto(
                fechaSabado,
                TipoJornada.SabadoZonas,
                CantidadCanchas: 2,
                HoraInicio: new TimeOnly(9, 0),
                HoraInicioBreak: new TimeOnly(12, 20),
                HoraFinBreak: new TimeOnly(13, 0),
                DuracionTurnoMinutos: 40));

        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionAbierta), HttpStatusCode.OK);

        // 1. Inscribir 6 parejas en Escuelita (D5) y 3 parejas en Competencia (Competencia A)
        var catEscuelita = etapa.Categorias.First(c => c.TipoFormato == "Escuelita4Games");
        var catCompetencia = etapa.Categorias.First(c => c.TipoFormato == "Competencia6Games");

        var parejasEsc = new List<ParejaDto>();
        for (var i = 0; i < 6; i++)
        {
            var escId = i % 2 == 0 ? esc1.Id : esc2.Id;
            var j1 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
                $"J1E{i}", $"Ap{sufijo}", $"51{i}{sufijo[..4]}", new DateOnly(2013, 4, 10), escId));
            var j2 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
                $"J2E{i}", $"Ap{sufijo}", $"52{i}{sufijo[..4]}", new DateOnly(2013, 5, 10), escId));
            parejasEsc.Add(await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenProfe,
                new InscribirParejaDto(catEscuelita.Id, j1.Id, j2.Id)));
        }

        var parejasComp = new List<ParejaDto>();
        for (var i = 0; i < 3; i++)
        {
            var j1 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
                $"J1C{i}", $"Ap{sufijo}", $"61{i}{sufijo[..4]}", new DateOnly(2011, 4, 10), esc1.Id));
            var j2 = await PostAsync<JugadorDto>("/api/jugadores", tokenProfe, new GuardarJugadorDto(
                $"J2C{i}", $"Ap{sufijo}", $"62{i}{sufijo[..4]}", new DateOnly(2011, 5, 10), esc2.Id));
            parejasComp.Add(await PostAsync<ParejaDto>($"/api/etapas/{etapa.Id}/parejas", tokenProfe,
                new InscribirParejaDto(catCompetencia.Id, j1.Id, j2.Id)));
        }

        // Cerrar inscripciones (habilita armado de zonas, grillado y planillero)
        await PatchStatusAsync($"/api/etapas/{etapa.Id}/estado", tokenOrg, new CambiarEstadoEtapaDto(EstadoEtapa.InscripcionCerrada), HttpStatusCode.OK);

        // 2. Generar zonas: 6 parejas -> 2 zonas [3,3]; 3 parejas -> 1 zona [3]
        var zonasEsc = await PostAsync<List<ZonaDetalleDto>>(
            $"/api/etapas/{etapa.Id}/categorias/{catEscuelita.Id}/zonas/generar",
            tokenOrg,
            new GenerarZonasDto());
        Assert.Equal(2, zonasEsc.Count);
        Assert.All(zonasEsc, z =>
        {
            Assert.Equal(3, z.Parejas.Count);
            Assert.Equal(3, z.Partidos.Count);
        });

        var zonasComp = await PostAsync<List<ZonaDetalleDto>>(
            $"/api/etapas/{etapa.Id}/categorias/{catCompetencia.Id}/zonas/generar",
            tokenOrg,
            new GenerarZonasDto());
        Assert.Single(zonasComp);
        Assert.Equal(3, zonasComp[0].Parejas.Count);

        // 3. Reubicar manualmente una pareja de Zona A a Zona B (y devolver otra para mantener [3,3])
        var pZonaA = zonasEsc[0].Parejas[0].Id;
        var pZonaB = zonasEsc[1].Parejas[0].Id;
        var nuevaListaA = zonasEsc[0].Parejas.Select(p => p.Id).Where(id => id != pZonaA).Append(pZonaB).ToList();
        var nuevaListaB = zonasEsc[1].Parejas.Select(p => p.Id).Where(id => id != pZonaB).Append(pZonaA).ToList();

        var zonasReubicadas = await PutAsync<List<ZonaDetalleDto>>(
            $"/api/etapas/{etapa.Id}/categorias/{catEscuelita.Id}/zonas/reubicar",
            tokenOrg,
            new ReubicarParejasZonasDto([
                new AsignacionZonaDto(zonasEsc[0].Id, nuevaListaA),
                new AsignacionZonaDto(zonasEsc[1].Id, nuevaListaB)
            ]));
        Assert.Contains(zonasReubicadas[0].Parejas, p => p.Id == pZonaB);
        Assert.Contains(zonasReubicadas[1].Parejas, p => p.Id == pZonaA);

        // 4. Generar grillado automático (9 partidos en 2 canchas)
        var grillado = await PostAsync<GrilladoGeneradoDto>(
            $"/api/etapas/{etapa.Id}/horarios/generar",
            tokenOrg,
            new GenerarGrilladoDto([jornadaSabado.Id]));
        Assert.Equal(9, grillado.TotalAsignados);
        Assert.Empty(grillado.SinAsignar);

        var offsetArg = TimeSpan.FromHours(-3);
        var breakIni = new DateTimeOffset(fechaSabado.ToDateTime(new TimeOnly(12, 20)), offsetArg);
        var breakFin = new DateTimeOffset(fechaSabado.ToDateTime(new TimeOnly(13, 0)), offsetArg);
        Assert.DoesNotContain(grillado.Turnos, t => t.Inicio < breakFin && t.Fin > breakIni);

        // 5. Edición manual de horario: rechaza break (400), rechaza choque de cancha (409) y acepta libre (200)
        var primerTurno = grillado.Turnos[0];
        var segundoTurno = grillado.Turnos[1];

        using (var respBreak = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/etapas/{etapa.Id}/partidos/{primerTurno.PartidoId}/horario",
            tokenOrg,
            new AsignarHorarioPartidoDto(jornadaSabado.Id, 1, breakIni)))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respBreak.StatusCode);
        }

        using (var respChoque = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/etapas/{etapa.Id}/partidos/{primerTurno.PartidoId}/horario",
            tokenOrg,
            new AsignarHorarioPartidoDto(jornadaSabado.Id, segundoTurno.NumeroCancha, segundoTurno.Inicio)))
        {
            Assert.Equal(HttpStatusCode.Conflict, respChoque.StatusCode);
        }

        var turnoLibre = new DateTimeOffset(fechaSabado.ToDateTime(new TimeOnly(15, 0)), offsetArg);
        var horarioEditado = await PutAsync<PartidoHorarioDto>(
            $"/api/etapas/{etapa.Id}/partidos/{primerTurno.PartidoId}/horario",
            tokenOrg,
            new AsignarHorarioPartidoDto(jornadaSabado.Id, 2, turnoLibre));
        Assert.Equal(2, horarioEditado.NumeroCancha);
        Assert.Equal(turnoLibre, horarioEditado.FechaHoraProgramada);

        // 6. Login de Planillero en estado InscripcionCerrada y listado filtrado
        var loginPlanillero = await PostAnonimoAsync<PlanilleroLoginResponseDto>(
            "/api/auth/planillero",
            new PlanilleroLoginRequestDto(sedeCreada.Sede.Id, sedeCreada.PinPlanillero));
        Assert.False(string.IsNullOrWhiteSpace(loginPlanillero.AccessToken));

        var partidosPlanillero = await GetAsync<List<PartidoPlanilleroDto>>(
            "/api/planillero/partidos",
            loginPlanillero.AccessToken);
        Assert.Equal(9, partidosPlanillero.Count);
        Assert.All(partidosPlanillero, p => Assert.True(p.PuedeEditar));

        // 7. Cargar resultados en Zona A de Escuelita (Normal con TB+SuperTB, Walkover y Retiro)
        var zonaAEsc = zonasReubicadas[0];
        var partidosZonaA = zonaAEsc.Partidos
            .Select(p => partidosPlanillero.Single(pp => pp.Id == p.Id))
            .ToList();

        // Partido 1: Normal Escuelita 4-3(7-5), 2-4, SuperTB 10-8
        var p1 = partidosZonaA[0];
        var resP1 = await PutAsync<ResultadoPlanilleroCargadoDto>(
            $"/api/planillero/partidos/{p1.Id}/resultado",
            loginPlanillero.AccessToken,
            new CargarResultadoPartidoDto(
                EstadoPartido.Finalizado,
                Sets:
                [
                    new SetPartidoInputDto(1, 4, 3, 7, 5, false),
                    new SetPartidoInputDto(2, 2, 4),
                    new SetPartidoInputDto(3, 0, 0, 10, 8, true)
                ],
                ConcurrencyToken: p1.ConcurrencyToken));

        Assert.Equal("Finalizado", resP1.Partido.Estado);
        Assert.Equal(p1.Pareja1Id, resP1.Partido.ParejaGanadoraId);
        Assert.Equal(1, resP1.Partido.Sets[2].GamesPareja1); // SuperTiebreak normalizado 1-0
        Assert.Equal(0, resP1.Partido.Sets[2].GamesPareja2);

        // Concurrencia optimista: enviar el ConcurrencyToken viejo debe devolver 409 Conflict
        using (var respConcurrencia = await SendConTokenAsync(
            HttpMethod.Put,
            $"/api/planillero/partidos/{p1.Id}/resultado",
            loginPlanillero.AccessToken,
            new CargarResultadoPartidoDto(
                EstadoPartido.Walkover,
                GanadorDeclaradoId: p1.Pareja2Id,
                ConcurrencyToken: p1.ConcurrencyToken)))
        {
            Assert.Equal(HttpStatusCode.Conflict, respConcurrencia.StatusCode);
        }

        // Partido 2: Walkover
        var p2 = partidosZonaA[1];
        var resP2 = await PutAsync<ResultadoPlanilleroCargadoDto>(
            $"/api/planillero/partidos/{p2.Id}/resultado",
            loginPlanillero.AccessToken,
            new CargarResultadoPartidoDto(
                EstadoPartido.Walkover,
                GanadorDeclaradoId: p2.Pareja1Id,
                Observacion: "No se presentó rival"));
        Assert.Equal("Walkover", resP2.Partido.Estado);
        Assert.Equal(2, resP2.Partido.Sets.Count);

        // Partido 3: Retiro con set incompleto
        var p3 = partidosZonaA[2];
        var resP3 = await PutAsync<ResultadoPlanilleroCargadoDto>(
            $"/api/planillero/partidos/{p3.Id}/resultado",
            loginPlanillero.AccessToken,
            new CargarResultadoPartidoDto(
                EstadoPartido.Retiro,
                GanadorDeclaradoId: p3.Pareja2Id,
                Sets:
                [
                    new SetPartidoInputDto(1, 4, 2),
                    new SetPartidoInputDto(2, 1, 2)
                ],
                Observacion: "Molestia física"));
        Assert.Equal("Retiro", resP3.Partido.Estado);
        Assert.NotNull(resP3.TablaZona);
        Assert.True(resP3.TablaZona!.ZonaCompleta);

        // 8. Organizador corrige Partido 1 de 3 sets a 2 sets (verifica reemplazo seguro del índice único NumeroSet)
        var resCorreccion = await PutAsync<ResultadoPartidoCargadoDto>(
            $"/api/etapas/{etapa.Id}/partidos/{p1.Id}/resultado",
            tokenOrg,
            new CargarResultadoPartidoDto(
                EstadoPartido.Finalizado,
                Sets:
                [
                    new SetPartidoInputDto(1, 4, 1),
                    new SetPartidoInputDto(2, 4, 2)
                ]));
        Assert.Equal(2, resCorreccion.Partido.Sets.Count);
        Assert.NotNull(resCorreccion.TablaZona);

        // No se puede regenerar zonas habiendo partidos cargados -> 409 Conflict
        using (var respRegen = await SendConTokenAsync(
            HttpMethod.Post,
            $"/api/etapas/{etapa.Id}/categorias/{catEscuelita.Id}/zonas/generar",
            tokenOrg,
            new GenerarZonasDto(RegenerarSiExisten: true)))
        {
            Assert.Equal(HttpStatusCode.Conflict, respRegen.StatusCode);
        }

        // 9. Triple empate circular en Competencia A -> exige desempate manual para cerrar zona
        var zonaComp = zonasComp[0];
        var cP1 = zonaComp.Parejas[0].Id;
        var cP2 = zonaComp.Parejas[1].Id;
        var cP3 = zonaComp.Parejas[2].Id;

        foreach (var partido in zonaComp.Partidos)
        {
            var ganador = (partido.Pareja1Id == cP1 && partido.Pareja2Id == cP2) || (partido.Pareja1Id == cP2 && partido.Pareja2Id == cP1)
                ? cP1
                : (partido.Pareja1Id == cP2 && partido.Pareja2Id == cP3) || (partido.Pareja1Id == cP3 && partido.Pareja2Id == cP2)
                    ? cP2
                    : cP3;

            var sets = ganador == partido.Pareja1Id
                ? new[] { new SetPartidoInputDto(1, 6, 4), new SetPartidoInputDto(2, 6, 4) }
                : new[] { new SetPartidoInputDto(1, 4, 6), new SetPartidoInputDto(2, 4, 6) };

            await PutAsync<ResultadoPlanilleroCargadoDto>(
                $"/api/planillero/partidos/{partido.Id}/resultado",
                loginPlanillero.AccessToken,
                new CargarResultadoPartidoDto(EstadoPartido.Finalizado, Sets: sets));
        }

        // Cerrar sin orden manual -> 409 Conflict
        using (var respSinManual = await SendConTokenAsync(
            HttpMethod.Post,
            $"/api/etapas/{etapa.Id}/zonas/{zonaComp.Id}/cerrar",
            tokenOrg,
            new CerrarZonaDto()))
        {
            Assert.Equal(HttpStatusCode.Conflict, respSinManual.StatusCode);
        }

        // Cerrar con orden manual sin motivo -> 400 BadRequest
        using (var respSinMotivo = await SendConTokenAsync(
            HttpMethod.Post,
            $"/api/etapas/{etapa.Id}/zonas/{zonaComp.Id}/cerrar",
            tokenOrg,
            new CerrarZonaDto([cP2, cP3, cP1])))
        {
            Assert.Equal(HttpStatusCode.BadRequest, respSinMotivo.StatusCode);
        }

        // Cerrar con orden manual y motivo -> 200 OK y EtapaCategoria pasa a ZonasCerradas
        var zonaCerrada = await PostAsync<ZonaDetalleDto>(
            $"/api/etapas/{etapa.Id}/zonas/{zonaComp.Id}/cerrar",
            tokenOrg,
            new CerrarZonaDto([cP2, cP3, cP1], "Sorteo por moneda en mesa de control"));
        Assert.True(zonaCerrada.Cerrada);
        Assert.True(zonaCerrada.DesempateManualAplicado);
        Assert.Equal(cP2, zonaCerrada.Tabla.Filas[0].ParejaId);

        var zonasCompActualizadas = await GetAsync<List<ZonaDetalleDto>>(
            $"/api/etapas/{etapa.Id}/categorias/{catCompetencia.Id}/zonas",
            tokenOrg);
        Assert.False(zonasCompActualizadas[0].Tabla.RequiereDesempate);
        Assert.Equal(cP2, zonasCompActualizadas[0].Tabla.Filas[0].ParejaId);

        var etapaDetalle = await GetAsync<EtapaDetalleDto>($"/api/etapas/{etapa.Id}", tokenOrg);
        Assert.Equal("ZonasCerradas", etapaDetalle.Categorias.Single(c => c.Id == catCompetencia.Id).Estado);

        // 10. Cerrar y reabrir jornada de sábado
        var cerrada = await PostAsync<JornadaDto>(
            $"/api/etapas/{etapa.Id}/sedes/{sedeCreada.Sede.Id}/jornadas/{jornadaSabado.Id}/cerrar",
            tokenOrg,
            new { });
        Assert.True(cerrada.Cerrada);

        var reabierta = await PostAsync<JornadaDto>(
            $"/api/etapas/{etapa.Id}/sedes/{sedeCreada.Sede.Id}/jornadas/{jornadaSabado.Id}/reabrir",
            tokenOrg,
            new { });
        Assert.False(reabierta.Cerrada);
    }

    private async Task<string> LoginAsync(string email, string password)
    {
        var resp = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto(email, password));
        resp.EnsureSuccessStatusCode();
        var payload = await resp.Content.ReadFromJsonAsync<LoginResponseDto>();
        return payload!.AccessToken;
    }

    private async Task<T> PostAnonimoAsync<T>(string url, object body)
    {
        var resp = await _client.PostAsJsonAsync(url, body);
        var raw = await resp.Content.ReadAsStringAsync();
        Assert.True(resp.IsSuccessStatusCode, $"POST {url} devolvió {(int)resp.StatusCode}: {raw}");
        return (await resp.Content.ReadFromJsonAsync<T>())!;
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
