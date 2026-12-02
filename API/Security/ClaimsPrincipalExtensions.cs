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
}
