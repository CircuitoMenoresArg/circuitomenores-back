using API.Security;
using Application.DTOs.Partidos;
using Application.DTOs.Planillero;
using Application.Services;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/planillero/partidos")]
[Authorize(Policy = AuthorizationPolicies.PlanilleroOnly)]
public sealed class PlanilleroController(ResultadoPartidoService resultadoService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PartidoPlanilleroDto>>> Listar(
        [FromQuery] Guid? jornadaId,
        [FromQuery] int? numeroCancha,
        [FromQuery] EstadoPartido? estado,
        CancellationToken ct)
    {
        var etapaId = User.GetPlanilleroEtapaId();
        var etapaSedeId = User.GetPlanilleroSedeId();
        return Ok(await resultadoService.ListarPartidosPlanilleroAsync(
            etapaId,
            etapaSedeId,
            jornadaId,
            numeroCancha,
            estado,
            ct));
    }

    [HttpPut("{partidoId:guid}/resultado")]
    public async Task<ActionResult<ResultadoPlanilleroCargadoDto>> CargarResultado(
        Guid partidoId,
        [FromBody] CargarResultadoPartidoDto dto,
        CancellationToken ct)
    {
        var etapaId = User.GetPlanilleroEtapaId();
        var etapaSedeId = User.GetPlanilleroSedeId();
        return Ok(await resultadoService.CargarResultadoPlanilleroAsync(
            etapaId,
            etapaSedeId,
            partidoId,
            dto,
            ct));
    }
}
