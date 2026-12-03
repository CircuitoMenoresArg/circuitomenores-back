using System.Security.Claims;
using Application.Exceptions;
using Domain.Enums;

namespace API.Security;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(raw, out var userId) || userId == Guid.Empty)
        {
            throw new UnauthorizedException("Token inválido.");
        }

        return userId;
    }

    public static bool IsSuperAdmin(this ClaimsPrincipal principal)
    {
        return principal.IsInRole(RolUsuario.SuperAdmin.ToString());
    }

    public static bool IsPlanillero(this ClaimsPrincipal principal)
    {
        return principal.IsInRole(AuthorizationPolicies.PlanilleroRole);
    }

    public static Guid GetPlanilleroSedeId(this ClaimsPrincipal principal)
    {
        return ObtenerGuidClaim(principal, "etapa_sede_id");
    }

    public static Guid GetPlanilleroEtapaId(this ClaimsPrincipal principal)
    {
        return ObtenerGuidClaim(principal, "etapa_id");
    }

    private static Guid ObtenerGuidClaim(ClaimsPrincipal principal, string claimType)
    {
        var raw = principal.FindFirstValue(claimType);
        if (!Guid.TryParse(raw, out var value) || value == Guid.Empty)
        {
            throw new UnauthorizedException("Token de planillero inválido.");
        }

        return value;
    }
}
