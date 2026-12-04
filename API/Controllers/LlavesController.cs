using API.Security;
using Application.DTOs.Llaves;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/etapas/{etapaId:guid}")]
public sealed class LlavesController(LlaveService llaveService) : ControllerBase
{
    [HttpGet("categorias/{etapaCategoriaId:guid}/llaves")]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    public async Task<ActionResult<LlaveDetalleDto>> Obtener(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct)
    {
        return Ok(await llaveService.ObtenerLlaveAsync(etapaId, etapaCategoriaId, ct));
    }

    [HttpPost("categorias/{etapaCategoriaId:guid}/llaves/generar")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<LlaveDetalleDto>> Generar(
        Guid etapaId,
        Guid etapaCategoriaId,
        [FromBody] GenerarLlaveDto? dto,
        CancellationToken ct)
    {
        return Ok(await llaveService.GenerarAsync(etapaId, etapaCategoriaId, dto ?? new GenerarLlaveDto(), ct));
    }

    [HttpPut("categorias/{etapaCategoriaId:guid}/llaves/etiquetas")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<LlaveDetalleDto>> EditarEtiquetas(
        Guid etapaId,
        Guid etapaCategoriaId,
        [FromBody] EditarEtiquetasLlaveDto dto,
        CancellationToken ct)
    {
        return Ok(await llaveService.EditarEtiquetasAsync(etapaId, etapaCategoriaId, dto, ct));
    }

    [HttpPost("categorias/{etapaCategoriaId:guid}/llaves/resolver")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<LlaveDetalleDto>> ResolverEtiquetas(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct)
    {
        return Ok(await llaveService.ResolverEtiquetasActualesAsync(etapaId, etapaCategoriaId, ct));
    }

    [HttpPost("llaves/promover")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<PromocionResultadoDto>> PromoverPareja(
        Guid etapaId,
        [FromBody] PromoverParejaDto dto,
        CancellationToken ct)
    {
        return Ok(await llaveService.PromoverParejaAsync(etapaId, dto, ct));
    }
}
