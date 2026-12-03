using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.Interfaces.Security;
using Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Security;

public sealed class JwtTokenService(IOptions<JwtOptions> optionsAccessor) : IJwtTokenService
{
    private readonly JwtOptions _options = optionsAccessor.Value;

    public JwtTokenResult GenerateToken(Usuario usuario)
    {
        _options.Validate();

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new(ClaimTypes.Name, usuario.Nombre),
            new(ClaimTypes.Role, usuario.Rol.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        return CrearToken(claims, _options.ExpirationMinutes);
    }

    public JwtTokenResult GeneratePlanilleroToken(EtapaSede sede)
    {
        _options.Validate();

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, sede.Id.ToString()),
            new(ClaimTypes.Role, "Planillero"),
            new("etapa_sede_id", sede.Id.ToString()),
            new("etapa_id", sede.EtapaId.ToString()),
            new("sede_nombre", sede.NombreComplejo),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        return CrearToken(claims, _options.PlanilleroExpirationMinutes);
    }

    private JwtTokenResult CrearToken(IReadOnlyList<Claim> claims, int expirationMinutes)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.AddMinutes(expirationMinutes);

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: credentials);

        var serialized = new JwtSecurityTokenHandler().WriteToken(token);
        return new JwtTokenResult(serialized, expires);
    }
}
