using CircuitoMenores.Application.Categorias;
using Microsoft.Extensions.DependencyInjection;

namespace CircuitoMenores.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<GetCategoriasUseCase>();
        return services;
    }
}
