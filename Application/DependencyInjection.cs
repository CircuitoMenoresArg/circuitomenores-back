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

        services.AddScoped<GetCategoriasUseCase>();
        services.AddScoped<LoginUseCase>();
        services.AddScoped<GetCurrentUserUseCase>();
        return services;
    }
}
