using Cerveza.Application.Autenticacion;
using Cerveza.Application.Caja;
using Cerveza.Application.Catalogo;
using Cerveza.Application.Compras.RegistrarCompra;
using Cerveza.Application.Gastos;
using Cerveza.Application.Inventario;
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

        // Gastos
        services.AddScoped<IRegistrarGastoHandler, RegistrarGastoHandler>();
        services.AddScoped<IAnularGastoHandler, AnularGastoHandler>();
        services.AddScoped<IListarGastosHandler, ListarGastosHandler>();

        // Corte de caja
        services.AddScoped<IObtenerCortePreliminarHandler, ObtenerCortePreliminarHandler>();
        services.AddScoped<IRegistrarCorteHandler, RegistrarCorteHandler>();
        services.AddScoped<IListarCortesHandler, ListarCortesHandler>();

        // Inventario: mermas, ajustes y kardex
        services.AddScoped<IRegistrarMermaHandler, RegistrarMermaHandler>();
        services.AddScoped<IRegistrarAjusteConteoHandler, RegistrarAjusteConteoHandler>();
        services.AddScoped<IListarMovimientosHandler, ListarMovimientosHandler>();

        // Catálogo
        services.AddScoped<ICrearProductoHandler, CrearProductoHandler>();
        services.AddScoped<IActualizarProductoHandler, ActualizarProductoHandler>();
        services.AddScoped<ICambiarEstadoProductoHandler, CambiarEstadoProductoHandler>();
        services.AddScoped<IAgregarPresentacionHandler, AgregarPresentacionHandler>();
        services.AddScoped<IActualizarPresentacionHandler, ActualizarPresentacionHandler>();
        services.AddScoped<ICambiarEstadoPresentacionHandler, CambiarEstadoPresentacionHandler>();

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
