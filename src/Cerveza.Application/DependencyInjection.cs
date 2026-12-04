using Microsoft.Extensions.DependencyInjection;

namespace Cerveza.Application;

public static class DependencyInjection
{
    /// <summary>Aquí se registrarán los casos de uso (RegistrarCompra, RegistrarVenta...).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
