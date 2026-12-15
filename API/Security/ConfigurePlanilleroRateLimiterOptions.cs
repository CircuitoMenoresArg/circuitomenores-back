using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace API.Security;

/// <summary>
/// Configura el Rate Limiting de los endpoints de autenticación leyendo la configuración final resuelta.
/// </summary>
public sealed class ConfigurePlanilleroRateLimiterOptions(
    IConfiguration configuration,
    ILogger<ConfigurePlanilleroRateLimiterOptions> logger)
    : IConfigureOptions<RateLimiterOptions>
{
    public void Configure(RateLimiterOptions options)
    {
        var pinPermitLimit = configuration.GetValue<int?>("RateLimiting:PlanilleroPin:PermitLimit") ?? 5;
        var pinWindowSeconds = configuration.GetValue<int?>("RateLimiting:PlanilleroPin:WindowSeconds") ?? 60;

        var loginPermitLimit = configuration.GetValue<int?>("RateLimiting:AuthLogin:PermitLimit") ?? 10;
        var loginWindowSeconds = configuration.GetValue<int?>("RateLimiting:AuthLogin:WindowSeconds") ?? 60;

        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.OnRejected = async (context, cancellationToken) =>
        {
            var ip = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "local";
            logger.LogWarning(
                "Rate limit excedido en {Path} desde IP {RemoteIp}",
                context.HttpContext.Request.Path.Value,
                ip);

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status429TooManyRequests,
                Title = "Demasiados intentos",
                Detail = "Superaste el límite de intentos permitidos. Esperá un momento antes de volver a intentar.",
                Instance = context.HttpContext.Request.Path
            };

            context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.HttpContext.Response.ContentType = "application/problem+json";
            await context.HttpContext.Response.WriteAsync(JsonSerializer.Serialize(problem), cancellationToken);
        };

        options.AddPolicy(AuthorizationPolicies.PlanilleroPinRateLimit, httpContext =>
            CrearFixedWindowPorIp(httpContext, pinPermitLimit, pinWindowSeconds));

        options.AddPolicy(AuthorizationPolicies.AuthLoginRateLimit, httpContext =>
            CrearFixedWindowPorIp(httpContext, loginPermitLimit, loginWindowSeconds));
    }

    private static RateLimitPartition<string> CrearFixedWindowPorIp(
        HttpContext httpContext,
        int permitLimit,
        int windowSeconds)
    {
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "local";
        return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = Math.Max(1, permitLimit),
            Window = TimeSpan.FromSeconds(Math.Max(1, windowSeconds)),
            QueueLimit = 0,
            AutoReplenishment = true
        });
    }
}
