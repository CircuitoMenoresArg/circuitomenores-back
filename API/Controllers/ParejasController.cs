using API.Security;
using Application.DTOs.Parejas;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/etapas/{etapaId:guid}/parejas")]
[Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
public sealed class ParejasController(ParejaService parejaService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ParejaDto>>> Listar(
        Guid etapaId,
        [FromQuery] Guid? etapaCategoriaId,
        [FromQuery] Guid? escuelitaId,
        CancellationToken ct)
    {
        var res = await parejaService.ListarPorEtapaAsync(
            etapaId,
            User.GetUserId(),
            User.IsSuperAdmin(),
            etapaCategoriaId,
            escuelitaId,
            ct);
        return Ok(res);
    }

    [HttpPost]
    public async Task<ActionResult<ParejaDto>> Inscribir(
        Guid etapaId,
        [FromBody] InscribirParejaDto dto,
        CancellationToken ct)
    {
        var creada = await parejaService.InscribirAsync(etapaId, User.GetUserId(), User.IsSuperAdmin(), dto, ct);
        return Created($"/api/etapas/{etapaId}/parejas/{creada.Id}", creada);
    }

    [HttpDelete("{parejaId:guid}")]
    public async Task<IActionResult> Eliminar(
        Guid etapaId,
        Guid parejaId,
        CancellationToken ct)
    {
        await parejaService.EliminarAsync(etapaId, parejaId, User.GetUserId(), User.IsSuperAdmin(), ct);
        return NoContent();
    }

    [HttpPatch("{parejaId:guid}/reemplazar-jugador")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<ParejaDto>> ReemplazarJugador(
        Guid etapaId,
        Guid parejaId,
        [FromBody] ReemplazarJugadorParejaDto dto,
        CancellationToken ct)
    {
        return Ok(await parejaService.ReemplazarJugadorAsync(etapaId, parejaId, dto, ct));
    }
}
