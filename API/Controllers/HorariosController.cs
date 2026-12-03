using API.Security;
using Application.DTOs.Horarios;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/etapas/{etapaId:guid}")]
public sealed class HorariosController(HorarioService horarioService) : ControllerBase
{
    [HttpGet("horarios")]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    public async Task<ActionResult<IReadOnlyList<PartidoHorarioDto>>> Listar(
        Guid etapaId,
        [FromQuery] Guid? sedeId,
        [FromQuery] Guid? jornadaId,
        [FromQuery] Guid? etapaCategoriaId,
        CancellationToken ct)
    {
        return Ok(await horarioService.ListarAsync(etapaId, sedeId, jornadaId, etapaCategoriaId, ct));
    }

    [HttpPost("horarios/generar")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<GrilladoGeneradoDto>> Generar(
        Guid etapaId,
        [FromBody] GenerarGrilladoDto dto,
        CancellationToken ct)
    {
        return Ok(await horarioService.GenerarGrilladoAsync(etapaId, dto, ct));
    }

    [HttpPut("partidos/{partidoId:guid}/horario")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    public async Task<ActionResult<PartidoHorarioDto>> AsignarHorarioManual(
        Guid etapaId,
        Guid partidoId,
        [FromBody] AsignarHorarioPartidoDto dto,
        CancellationToken ct)
    {
        return Ok(await horarioService.AsignarHorarioManualAsync(etapaId, partidoId, dto, ct));
    }
}
