using Application.Interfaces.Caching;
using Application.Interfaces.Persistence;
using Application.Interfaces.Security;
using Infrastructure.Caching;
using Infrastructure.Data;
using Infrastructure.Repositories;
using Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'DefaultConnection'.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(
                options => options.IsValid(),
                "La configuración 'Jwt' es inválida: 'Jwt:SecretKey' (>= 32 chars), 'Jwt:Issuer', 'Jwt:Audience' y 'Jwt:ExpirationMinutes' (> 0) son obligatorios.")
            .ValidateOnStart();
        services.Configure<SuperAdminSeedOptions>(configuration.GetSection(SuperAdminSeedOptions.SectionName));

        services.AddSingleton<IPasswordHasherService, PasswordHasherService>();
        services.AddSingleton<IPinGeneratorService, PinGeneratorService>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<IPublicCacheService, MemoryPublicCacheService>();

        services.AddScoped<ICategoriaRepository, CategoriaRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IEtapaRepository, EtapaRepository>();
        services.AddScoped<ISedeRepository, SedeRepository>();
        services.AddScoped<IEscuelitaRepository, EscuelitaRepository>();
        services.AddScoped<IJugadorRepository, JugadorRepository>();
        services.AddScoped<IParejaRepository, ParejaRepository>();
        services.AddScoped<IPagoRepository, PagoRepository>();
        services.AddScoped<IZonaRepository, ZonaRepository>();
        services.AddScoped<IPartidoRepository, PartidoRepository>();
        services.AddScoped<ILlaveRepository, LlaveRepository>();
        services.AddScoped<IPublicRepository, PublicRepository>();
        services.AddScoped<IEtapaOwnershipChecker, EtapaOwnershipChecker>();

        return services;
    }
}
