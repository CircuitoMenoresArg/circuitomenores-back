using API.Security;
using Application.DTOs.Partidos;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/etapas/{etapaId:guid}/partidos")]
public sealed class PartidosController(ResultadoPartidoService resultadoService) : ControllerBase
{
    [HttpPut("{partidoId:guid}/resultado")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<ResultadoPartidoCargadoDto>> CargarResultado(
        Guid etapaId,
        Guid partidoId,
        [FromBody] CargarResultadoPartidoDto dto,
        CancellationToken ct)
    {
        return Ok(await resultadoService.CargarResultadoOrganizadorAsync(etapaId, partidoId, dto, ct));
    }
}
