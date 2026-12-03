using API.Security;
using Application.DTOs.Sedes;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/etapas/{etapaId:guid}/sedes")]
public sealed class SedesController(SedeService sedeService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    public async Task<ActionResult<IReadOnlyList<SedeDto>>> Listar(Guid etapaId, CancellationToken ct)
    {
        return Ok(await sedeService.ListarPorEtapaAsync(etapaId, ct));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<SedeConPinDto>> Crear(
        Guid etapaId,
        [FromBody] CrearSedeDto dto,
        CancellationToken ct)
    {
        var creada = await sedeService.CrearAsync(etapaId, dto, ct);
        return Created($"/api/etapas/{etapaId}/sedes/{creada.Sede.Id}", creada);
    }

    [HttpPut("{sedeId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<SedeDto>> Actualizar(
        Guid etapaId,
        Guid sedeId,
        [FromBody] ActualizarSedeDto dto,
        CancellationToken ct)
    {
        return Ok(await sedeService.ActualizarAsync(etapaId, sedeId, dto, ct));
    }

    [HttpPost("{sedeId:guid}/rotar-pin")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<PinRotadoDto>> RotarPin(
        Guid etapaId,
        Guid sedeId,
        CancellationToken ct)
    {
        return Ok(await sedeService.RotarPinAsync(etapaId, sedeId, ct));
    }

    [HttpPost("{sedeId:guid}/jornadas")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<JornadaDto>> CrearJornada(
        Guid etapaId,
        Guid sedeId,
        [FromBody] GuardarJornadaDto dto,
        CancellationToken ct)
    {
        var creada = await sedeService.CrearJornadaAsync(etapaId, sedeId, dto, ct);
        return Created($"/api/etapas/{etapaId}/sedes/{sedeId}/jornadas/{creada.Id}", creada);
    }

    [HttpPut("{sedeId:guid}/jornadas/{jornadaId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<JornadaDto>> ActualizarJornada(
        Guid etapaId,
        Guid sedeId,
        Guid jornadaId,
        [FromBody] GuardarJornadaDto dto,
        CancellationToken ct)
    {
        return Ok(await sedeService.ActualizarJornadaAsync(etapaId, sedeId, jornadaId, dto, ct));
    }

    [HttpPost("{sedeId:guid}/jornadas/{jornadaId:guid}/cerrar")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<JornadaDto>> CerrarJornada(
        Guid etapaId,
        Guid sedeId,
        Guid jornadaId,
        CancellationToken ct)
    {
        return Ok(await sedeService.CerrarJornadaAsync(etapaId, sedeId, jornadaId, ct));
    }

    [HttpPost("{sedeId:guid}/jornadas/{jornadaId:guid}/reabrir")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<JornadaDto>> ReabrirJornada(
        Guid etapaId,
        Guid sedeId,
        Guid jornadaId,
        CancellationToken ct)
    {
        return Ok(await sedeService.ReabrirJornadaAsync(etapaId, sedeId, jornadaId, ct));
    }
}
