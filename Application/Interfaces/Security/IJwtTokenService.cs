using Domain.Entities;

namespace Application.Interfaces.Security;

public sealed record JwtTokenResult(string AccessToken, DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Servicio de emisión de tokens JWT firmados para usuarios autenticados.
/// </summary>
public interface IJwtTokenService
{
    JwtTokenResult GenerateToken(Usuario usuario);
    JwtTokenResult GeneratePlanilleroToken(EtapaSede sede);
}
