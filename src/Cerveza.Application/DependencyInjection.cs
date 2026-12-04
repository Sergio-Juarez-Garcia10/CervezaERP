using Cerveza.Application.Compras.RegistrarCompra;
using Microsoft.Extensions.DependencyInjection;

namespace Cerveza.Application;

public static class DependencyInjection
{
    /// <summary>Registra los casos de uso.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IRegistrarCompraHandler, RegistrarCompraHandler>();
        return services;
    }
}
