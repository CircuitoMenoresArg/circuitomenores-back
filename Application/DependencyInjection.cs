using Application.Services;
using Application.UseCases.Auth;
using Application.UseCases.Categorias;
using Domain.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<MarcadorService>();
        services.AddSingleton<TablaZonaService>();
        services.AddSingleton<GrilladoService>();
        services.AddSingleton<LlavesService>();
        services.AddSingleton<ArmadoZonasService>();

        services.AddScoped<GetCategoriasUseCase>();
        services.AddScoped<LoginUseCase>();
        services.AddScoped<PlanilleroLoginUseCase>();
        services.AddScoped<GetCurrentUserUseCase>();

        services.AddScoped<UsuarioService>();
        services.AddScoped<EtapaService>();
        services.AddScoped<SedeService>();
        services.AddScoped<EscuelitaService>();
        services.AddScoped<JugadorService>();
        services.AddScoped<ParejaService>();
        services.AddScoped<FinanzasService>();
        services.AddScoped<ZonaService>();
        services.AddScoped<HorarioService>();
        services.AddScoped<ResultadoPartidoService>();
        services.AddScoped<LlaveService>();
        services.AddScoped<PublicQueryService>();

        return services;
    }
}
