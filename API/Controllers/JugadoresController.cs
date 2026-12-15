using API.Security;
using Application.DTOs.Jugadores;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/jugadores")]
[Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
public sealed class JugadoresController(JugadorService jugadorService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<JugadorDto>>> Listar(
        [FromQuery] Guid? escuelitaId,
        [FromQuery] string? buscar,
        [FromQuery] Guid? categoriaId,
        CancellationToken ct)
    {
        var res = await jugadorService.ListarAsync(User.GetUserId(), User.IsSuperAdmin(), escuelitaId, buscar, categoriaId, ct);
        return Ok(res);
    }

    [HttpPost]
    public async Task<ActionResult<JugadorDto>> Crear(
        [FromBody] GuardarJugadorDto dto,
        CancellationToken ct)
    {
        var creado = await jugadorService.CrearAsync(User.GetUserId(), User.IsSuperAdmin(), dto, ct);
        return Created($"/api/jugadores/{creado.Id}", creado);
    }

    [HttpPut("{jugadorId:guid}")]
    public async Task<ActionResult<JugadorDto>> Actualizar(
        Guid jugadorId,
        [FromBody] GuardarJugadorDto dto,
        CancellationToken ct)
    {
        var actualizado = await jugadorService.ActualizarAsync(jugadorId, User.GetUserId(), User.IsSuperAdmin(), dto, ct);
        return Ok(actualizado);
    }
}
