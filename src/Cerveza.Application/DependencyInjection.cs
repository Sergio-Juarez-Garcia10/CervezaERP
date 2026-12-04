using Cerveza.Application.Compras.RegistrarCompra;
using Cerveza.Application.Reportes.UtilidadDiaria;
using Cerveza.Application.Ventas.RegistrarVenta;
using Microsoft.Extensions.DependencyInjection;

namespace Cerveza.Application;

public static class DependencyInjection
{
    /// <summary>Registra los casos de uso.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IRegistrarCompraHandler, RegistrarCompraHandler>();
        services.AddScoped<IRegistrarVentaHandler, RegistrarVentaHandler>();
        services.AddScoped<IObtenerReporteUtilidadDiariaHandler, ObtenerReporteUtilidadDiariaHandler>();
        return services;
    }
}
