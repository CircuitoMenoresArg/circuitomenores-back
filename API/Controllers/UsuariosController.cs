using API.Security;
using Application.DTOs.Usuarios;
using Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Policy = AuthorizationPolicies.SuperAdminOnly)]
public sealed class UsuariosController(UsuarioService usuarioService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UsuarioDto>>> Listar(CancellationToken ct)
    {
        return Ok(await usuarioService.ListarAsync(ct));
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioDto>> Crear(
        [FromBody] CrearUsuarioDto dto,
        CancellationToken ct)
    {
        var creado = await usuarioService.CrearAsync(dto, ct);
        return Created($"/api/usuarios/{creado.Id}", creado);
    }

    [HttpPatch("{usuarioId:guid}/estado")]
    public async Task<ActionResult<UsuarioDto>> CambiarEstado(
        Guid usuarioId,
        [FromBody] CambiarEstadoUsuarioDto dto,
        CancellationToken ct)
    {
        return Ok(await usuarioService.CambiarEstadoAsync(usuarioId, dto, ct));
    }
}
