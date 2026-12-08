using Cerveza.Application.Autenticacion;
using Cerveza.Application.Compras.RegistrarCompra;
using Cerveza.Application.Reportes.UtilidadDiaria;
using Cerveza.Application.Usuarios;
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

        // Autenticación y usuarios
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IIniciarSesionHandler, IniciarSesionHandler>();
        services.AddScoped<ICambiarContrasenaHandler, CambiarContrasenaHandler>();
        services.AddScoped<ICrearUsuarioHandler, CrearUsuarioHandler>();
        services.AddScoped<IListarUsuariosHandler, ListarUsuariosHandler>();
        services.AddScoped<ICambiarEstadoUsuarioHandler, CambiarEstadoUsuarioHandler>();
        services.AddScoped<IRestablecerContrasenaHandler, RestablecerContrasenaHandler>();
        services.AddScoped<ICrearDuenoInicialHandler, CrearDuenoInicialHandler>();

        return services;
    }
}
