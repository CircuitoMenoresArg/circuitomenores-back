using API.Security;
using Application.DTOs.Etapas;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/etapas")]
public sealed class EtapasController(EtapaService etapaService) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    public async Task<ActionResult<IReadOnlyList<EtapaResumenDto>>> Listar(CancellationToken ct)
    {
        var res = await etapaService.ListarAsync(User.GetUserId(), User.IsSuperAdmin(), ct);
        return Ok(res);
    }

    [HttpGet("{etapaId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    public async Task<ActionResult<EtapaDetalleDto>> ObtenerDetalle(Guid etapaId, CancellationToken ct)
    {
        var res = await etapaService.ObtenerDetalleAsync(etapaId, User.GetUserId(), User.IsSuperAdmin(), ct);
        return Ok(res);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.SuperAdminOnly)]
    public async Task<ActionResult<EtapaDetalleDto>> Crear(
        [FromBody] CrearEtapaDto dto,
        CancellationToken ct)
    {
        var creada = await etapaService.CrearAsync(dto, ct);
        return Created($"/api/etapas/{creada.Id}", creada);
    }

    [HttpPatch("{etapaId:guid}/organizador")]
    [Authorize(Policy = AuthorizationPolicies.SuperAdminOnly)]
    public async Task<ActionResult<EtapaResumenDto>> CambiarOrganizador(
        Guid etapaId,
        [FromBody] CambiarOrganizadorDto dto,
        CancellationToken ct)
    {
        return Ok(await etapaService.CambiarOrganizadorAsync(etapaId, dto, ct));
    }

    [HttpPatch("{etapaId:guid}/publicacion")]
    [Authorize(Policy = AuthorizationPolicies.SuperAdminOnly)]
    public async Task<ActionResult<EtapaResumenDto>> CambiarPublicacion(
        Guid etapaId,
        [FromBody] CambiarPublicacionDto dto,
        CancellationToken ct)
    {
        return Ok(await etapaService.CambiarPublicacionAsync(etapaId, dto, ct));
    }

    [HttpPut("{etapaId:guid}/precios")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<EtapaResumenDto>> ActualizarPrecios(
        Guid etapaId,
        [FromBody] ActualizarPreciosDto dto,
        CancellationToken ct)
    {
        return Ok(await etapaService.ActualizarPreciosAsync(etapaId, dto, ct));
    }

    [HttpPatch("{etapaId:guid}/estado")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<EtapaResumenDto>> CambiarEstado(
        Guid etapaId,
        [FromBody] CambiarEstadoEtapaDto dto,
        CancellationToken ct)
    {
        return Ok(await etapaService.CambiarEstadoAsync(etapaId, dto, ct));
    }
}
