using Application.DTOs.Public;
using Application.Services;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/public")]
[AllowAnonymous]
public sealed class PublicController(PublicQueryService publicService) : ControllerBase
{
    [HttpGet("etapas")]
    public async Task<ActionResult<IReadOnlyList<PublicEtapaResumenDto>>> ListarEtapas(CancellationToken ct)
    {
        return Ok(await publicService.ListarEtapasPublicadasAsync(ct));
    }

    [HttpGet("etapas/{etapaId:guid}")]
    public async Task<ActionResult<PublicEtapaDetalleDto>> ObtenerEtapa(Guid etapaId, CancellationToken ct)
    {
        return Ok(await publicService.ObtenerEtapaDetalleAsync(etapaId, ct));
    }

    [HttpGet("etapas/{etapaId:guid}/categorias/{etapaCategoriaId:guid}/zonas")]
    public async Task<ActionResult<IReadOnlyList<PublicZonaDto>>> ObtenerZonas(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct)
    {
        return Ok(await publicService.ObtenerZonasCategoriaAsync(etapaId, etapaCategoriaId, ct));
    }

    [HttpGet("etapas/{etapaId:guid}/categorias/{etapaCategoriaId:guid}/llaves")]
    public async Task<ActionResult<PublicLlaveDto>> ObtenerLlaves(
        Guid etapaId,
        Guid etapaCategoriaId,
        CancellationToken ct)
    {
        return Ok(await publicService.ObtenerLlaveCategoriaAsync(etapaId, etapaCategoriaId, ct));
    }

    [HttpGet("etapas/{etapaId:guid}/horarios")]
    public async Task<ActionResult<IReadOnlyList<PublicPartidoDto>>> ObtenerHorarios(
        Guid etapaId,
        [FromQuery] Guid? sedeId,
        [FromQuery] Guid? jornadaId,
        [FromQuery] Guid? etapaCategoriaId,
        [FromQuery] TipoJornada? tipoJornada,
        CancellationToken ct)
    {
        return Ok(await publicService.ObtenerHorariosEtapaAsync(
            etapaId,
            sedeId,
            jornadaId,
            etapaCategoriaId,
            tipoJornada,
            ct));
    }

    [HttpGet("etapas/{etapaId:guid}/buscar")]
    public async Task<ActionResult<PublicBusquedaResultadoDto>> Buscar(
        Guid etapaId,
        [FromQuery] string? q,
        [FromQuery] Guid? escuelitaId,
        [FromQuery] Guid? etapaCategoriaId,
        CancellationToken ct)
    {
        return Ok(await publicService.BuscarEnEtapaAsync(etapaId, q, escuelitaId, etapaCategoriaId, ct));
    }
}
