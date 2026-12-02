using API.Security;
using Application.DTOs.Escuelitas;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/escuelitas")]
public sealed class EscuelitasController(EscuelitaService escuelitaService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    public async Task<ActionResult<IReadOnlyList<EscuelitaDto>>> Listar(CancellationToken ct)
    {
        return Ok(await escuelitaService.ListarAsync(ct));
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.SuperAdminOnly)]
    public async Task<ActionResult<EscuelitaDto>> Crear(
        [FromBody] GuardarEscuelitaDto dto,
        CancellationToken ct)
    {
        var creada = await escuelitaService.CrearAsync(dto, ct);
        return Created($"/api/escuelitas/{creada.Id}", creada);
    }

    [HttpPut("{escuelitaId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.SuperAdminOnly)]
    public async Task<ActionResult<EscuelitaDto>> Actualizar(
        Guid escuelitaId,
        [FromBody] GuardarEscuelitaDto dto,
        CancellationToken ct)
    {
        return Ok(await escuelitaService.ActualizarAsync(escuelitaId, dto, ct));
    }
}
