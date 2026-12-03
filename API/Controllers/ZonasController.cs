using API.Security;
using Application.DTOs.Zonas;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/etapas/{etapaId:guid}")]
public sealed class ZonasController(ZonaService zonaService) : ControllerBase
{
    [HttpGet("categorias/{etapaCategoriaId:guid}/zonas")]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    public async Task<ActionResult<IReadOnlyList<ZonaDetalleDto>>> ListarPorCategoria(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct)
    {
        return Ok(await zonaService.ListarPorCategoriaAsync(etapaId, etapaCategoriaId, ct));
    }

    [HttpPost("categorias/{etapaCategoriaId:guid}/zonas/generar")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<IReadOnlyList<ZonaDetalleDto>>> Generar(
        Guid etapaId,
        Guid etapaCategoriaId,
        [FromBody] GenerarZonasDto dto,
        CancellationToken ct)
    {
        return Ok(await zonaService.GenerarAsync(etapaId, etapaCategoriaId, dto, ct));
    }

    [HttpPut("categorias/{etapaCategoriaId:guid}/zonas/reubicar")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<IReadOnlyList<ZonaDetalleDto>>> ReubicarParejas(
        Guid etapaId,
        Guid etapaCategoriaId,
        [FromBody] ReubicarParejasZonasDto dto,
        CancellationToken ct)
    {
        return Ok(await zonaService.ReubicarParejasAsync(etapaId, etapaCategoriaId, dto, ct));
    }

    [HttpPost("zonas/{zonaId:guid}/cerrar")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<ZonaDetalleDto>> Cerrar(
        Guid etapaId,
        Guid zonaId,
        [FromBody] CerrarZonaDto? dto,
        CancellationToken ct)
    {
        return Ok(await zonaService.CerrarZonaAsync(etapaId, zonaId, dto ?? new CerrarZonaDto(), ct));
    }

    [HttpPost("zonas/{zonaId:guid}/reabrir")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<ZonaDetalleDto>> Reabrir(
        Guid etapaId,
        Guid zonaId,
        CancellationToken ct)
    {
        return Ok(await zonaService.ReabrirZonaAsync(etapaId, zonaId, ct));
    }
}
