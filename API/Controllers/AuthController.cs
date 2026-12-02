using System.Security.Claims;
using API.Security;
using Application.DTOs.Auth;
using Application.Exceptions;
using Application.Interfaces.Security;
using Application.UseCases.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    LoginUseCase loginUseCase,
    GetCurrentUserUseCase getCurrentUserUseCase,
    IEtapaOwnershipChecker etapaOwnershipChecker) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken ct)
    {
        var response = await loginUseCase.ExecuteAsync(request, ct);
        return Ok(response);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioAutenticadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UsuarioAutenticadoDto>> Me(CancellationToken ct)
    {
        var userIdRaw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdRaw, out var userId))
        {
            throw new UnauthorizedException("Token inválido.");
        }

        var usuario = await getCurrentUserUseCase.ExecuteAsync(userId, ct);
        return Ok(usuario);
    }

    [HttpGet("verificar-superadmin")]
    [Authorize(Policy = AuthorizationPolicies.SuperAdminOnly)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult VerificarSuperAdmin()
    {
        return Ok(new { acceso = "SuperAdmin" });
    }

    [HttpGet("verificar-profesor")]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult VerificarProfesor()
    {
        return Ok(new { acceso = "Profesor" });
    }

    [HttpGet("verificar-organizador/{etapaId:guid}")]
    [Authorize(Policy = AuthorizationPolicies.OrganizadorDeEtapa)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> VerificarOrganizador(Guid etapaId, CancellationToken ct)
    {
        var existe = await etapaOwnershipChecker.ExisteEtapaAsync(etapaId, ct);
        if (!existe)
        {
            throw new NotFoundException($"No existe la etapa '{etapaId}'.");
        }

        return Ok(new { acceso = "Organizador", etapaId });
    }
}
