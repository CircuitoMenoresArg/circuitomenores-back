using API.Security;
using Application.DTOs.Finanzas;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/etapas/{etapaId:guid}")]
public sealed class FinanzasController(FinanzasService finanzasService) : ControllerBase
{
    [HttpGet("finanzas/resumen")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<ResumenFinanzasEtapaDto>> ObtenerResumen(Guid etapaId, CancellationToken ct)
    {
        return Ok(await finanzasService.ObtenerResumenEtapaAsync(etapaId, ct));
    }

    [HttpGet("finanzas/mi-escuelita")]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    public async Task<ActionResult<IReadOnlyList<EstadoCuentaEscuelitaDto>>> ObtenerMiEstadoCuenta(
        Guid etapaId,
        CancellationToken ct)
    {
        return Ok(await finanzasService.ObtenerEstadoMiEscuelitaAsync(etapaId, User.GetUserId(), ct));
    }

    [HttpGet("pagos")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<IReadOnlyList<PagoDto>>> ListarPagos(
        Guid etapaId,
        [FromQuery] Guid? escuelitaId,
        CancellationToken ct)
    {
        return Ok(await finanzasService.ListarPagosAsync(etapaId, escuelitaId, ct));
    }

    [HttpPost("pagos")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<PagoDto>> RegistrarPago(
        Guid etapaId,
        [FromBody] RegistrarPagoDto dto,
        CancellationToken ct)
    {
        var creado = await finanzasService.RegistrarPagoAsync(etapaId, User.GetUserId(), dto, ct);
        return Created($"/api/etapas/{etapaId}/pagos/{creado.Id}", creado);
    }

    [HttpDelete("pagos/{pagoId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<IActionResult> EliminarPago(Guid etapaId, Guid pagoId, CancellationToken ct)
    {
        await finanzasService.EliminarPagoAsync(etapaId, pagoId, ct);
        return NoContent();
    }
}
