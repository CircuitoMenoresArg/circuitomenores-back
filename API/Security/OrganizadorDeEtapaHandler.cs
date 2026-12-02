using System.Security.Claims;
using Application.Interfaces.Persistence;
using Application.Interfaces.Security;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace API.Security;

/// <summary>
/// Valida en base de datos que el usuario autenticado sea el organizador asignado a la etapa
/// de la ruta (o un SuperAdmin activo como soporte de emergencia).
/// </summary>
public sealed class OrganizadorDeEtapaHandler(
    IHttpContextAccessor httpContextAccessor,
    IEtapaOwnershipChecker etapaOwnershipChecker,
    IUsuarioRepository usuarioRepository)
    : AuthorizationHandler<OrganizadorDeEtapaRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OrganizadorDeEtapaRequirement requirement)
    {
        var userIdRaw = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdRaw, out var userId) || userId == Guid.Empty)
        {
            return;
        }

        if (context.User.IsInRole(RolUsuario.SuperAdmin.ToString()))
        {
            var superAdmin = await usuarioRepository.GetByIdAsync(userId);
            if (superAdmin is not null && superAdmin.Activo && superAdmin.Rol == RolUsuario.SuperAdmin)
            {
                context.Succeed(requirement);
            }

            return;
        }

        var etapaIdRaw = httpContextAccessor.HttpContext?.GetRouteValue("etapaId")?.ToString();
        if (!Guid.TryParse(etapaIdRaw, out var etapaId) || etapaId == Guid.Empty)
        {
            return;
        }

        var esOrganizador = await etapaOwnershipChecker.EsOrganizadorDeEtapaAsync(etapaId, userId);
        if (esOrganizador)
        {
            context.Succeed(requirement);
        }
    }
}
