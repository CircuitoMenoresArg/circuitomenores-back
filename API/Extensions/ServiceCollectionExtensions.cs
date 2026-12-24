using System.IO.Compression;
using API.Realtime;
using API.Security;
using Application.Interfaces.Realtime;
using Domain.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.OpenApi.Models;

namespace API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddSignalR();
        services.AddScoped<ITorneoNotifier, SignalRTorneoNotifier>();

        services.AddSwaggerGen(options =>
        {
            var scheme = new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Description = "Ingresá el token JWT con el esquema Bearer.",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = JwtBearerDefaults.AuthenticationScheme
                }
            };

            options.AddSecurityDefinition(JwtBearerDefaults.AuthenticationScheme, scheme);
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [scheme] = []
            });
        });

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        services.ConfigureOptions<ConfigureJwtBearerOptions>();

        services.AddScoped<IAuthorizationHandler, OrganizadorDeEtapaHandler>();
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.SuperAdminOnly, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole(RolUsuario.SuperAdmin.ToString()));

            options.AddPolicy(AuthorizationPolicies.ProfesorOrSuperAdmin, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole(RolUsuario.Profesor.ToString(), RolUsuario.SuperAdmin.ToString()));

            options.AddPolicy(AuthorizationPolicies.OrganizadorDeEtapa, policy =>
                policy.RequireAuthenticatedUser()
                    .AddRequirements(new OrganizadorDeEtapaRequirement()));

            options.AddPolicy(AuthorizationPolicies.PlanilleroOnly, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireRole(AuthorizationPolicies.PlanilleroRole));
        });

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            var knownProxy = configuration["FORWARDING_KNOWN_PROXY"];
            var knownNetwork = configuration["FORWARDING_KNOWN_NETWORK"];

            if (string.IsNullOrWhiteSpace(knownProxy) &&
                string.IsNullOrWhiteSpace(knownNetwork))
            {
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
            }
            else
            {
                if (System.Net.IPAddress.TryParse(knownProxy, out var proxyAddress))
                {
                    options.KnownNetworks.Clear();
                    options.KnownProxies.Add(proxyAddress);
                }

                if (!string.IsNullOrWhiteSpace(knownNetwork))
                {
                    var parts = knownNetwork.Split('/', StringSplitOptions.TrimEntries);
                    if (parts.Length == 2 &&
                        System.Net.IPAddress.TryParse(parts[0], out var networkAddress) &&
                        int.TryParse(parts[1], out var prefixLength))
                    {
                        options.KnownNetworks.Add(new Microsoft.AspNetCore.HttpOverrides.IPNetwork(networkAddress, prefixLength));
                    }
                }
            }
        });

        services.AddRateLimiter(_ => { });
        services.ConfigureOptions<ConfigurePlanilleroRateLimiterOptions>();

        services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.Providers.Add<BrotliCompressionProvider>();
            options.Providers.Add<GzipCompressionProvider>();
            options.MimeTypes = ResponseCompressionDefaults.MimeTypes
                .Concat(["application/problem+json"]);
        });

        services.Configure<BrotliCompressionProviderOptions>(options =>
        {
            options.Level = CompressionLevel.Fastest;
        });

        services.Configure<GzipCompressionProviderOptions>(options =>
        {
            options.Level = CompressionLevel.Fastest;
        });

        var corsOriginsFromArray = configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? [];

        var corsOriginsFromEnv = (configuration["CORS_ALLOWED_ORIGINS"] ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var allowedOrigins = (corsOriginsFromEnv.Length > 0
                ? corsOriginsFromEnv
                : corsOriginsFromArray)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                if (allowedOrigins.Length > 0)
                {
                    policy.WithOrigins(allowedOrigins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                }
            });
        });

        return services;
    }
}
