using System.Security.Claims;
using API.Security;
using Application.DTOs.Auth;
using Application.DTOs.Usuarios;
using Application.Exceptions;
using Application.Interfaces.Security;
using Application.Services;
using Application.UseCases.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    LoginUseCase loginUseCase,
    PlanilleroLoginUseCase planilleroLoginUseCase,
    GetCurrentUserUseCase getCurrentUserUseCase,
    IEtapaOwnershipChecker etapaOwnershipChecker,
    UsuarioService usuarioService,
    ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthorizationPolicies.AuthLoginRateLimit)]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<LoginResponseDto>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken ct)
    {
        try
        {
            var response = await loginUseCase.ExecuteAsync(request, ct);
            return Ok(response);
        }
        catch (UnauthorizedException)
        {
            var remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "local";
            logger.LogWarning(
                "Intento fallido de login para Email={Email} desde RemoteIp={RemoteIp}",
                request.Email,
                remoteIp);
            throw;
        }
    }

    [HttpGet("planillero/{etapaSedeId:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PlanilleroSedeInfoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlanilleroSedeInfoDto>> ObtenerInfoSedePlanillero(
        Guid etapaSedeId,
        CancellationToken ct)
    {
        var info = await planilleroLoginUseCase.ObtenerInfoSedeAsync(etapaSedeId, ct);
        return Ok(info);
    }

    [HttpPost("planillero")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthorizationPolicies.PlanilleroPinRateLimit)]
    [ProducesResponseType(typeof(PlanilleroLoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<PlanilleroLoginResponseDto>> LoginPlanillero(
        [FromBody] PlanilleroLoginRequestDto request,
        CancellationToken ct)
    {
        try
        {
            var response = await planilleroLoginUseCase.ExecuteAsync(request, ct);
            return Ok(response);
        }
        catch (UnauthorizedException)
        {
            var remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "local";
            logger.LogWarning(
                "Intento fallido de login de planillero para EtapaSedeId={EtapaSedeId} desde RemoteIp={RemoteIp}",
                request.EtapaSedeId,
                remoteIp);
            throw;
        }
    }

    [HttpGet("me")]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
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

    [HttpPatch("password")]
    [Authorize(Policy = AuthorizationPolicies.ProfesorOrSuperAdmin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CambiarMiPassword(
        [FromBody] CambiarMiPasswordDto dto,
        CancellationToken ct)
    {
        await usuarioService.CambiarMiPasswordAsync(User.GetUserId(), dto, ct);
        return NoContent();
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
