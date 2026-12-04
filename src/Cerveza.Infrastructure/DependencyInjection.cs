using Cerveza.Application.Abstracciones;
using Cerveza.Infrastructure.Persistencia;
using Cerveza.Infrastructure.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Cerveza.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var cadenaConexion = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'Default'.");

        if (cadenaConexion.Contains("CONFIGURAR_EN_USER_SECRETS", StringComparison.Ordinal))
            throw new InvalidOperationException(
                "La contraseña de la base de datos no está configurada. " +
                "Usa 'dotnet user-secrets' (desarrollo) o la variable de entorno ConnectionStrings__Default (servidor). " +
                "Consulta el README.");

        services.AddDbContext<AppDbContext>(opciones =>
            opciones.UseNpgsql(cadenaConexion).UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IProductoRepository, ProductoRepository>();
        services.AddScoped<IExistenciaRepository, ExistenciaRepository>();
        services.AddScoped<ICompraRepository, CompraRepository>();
        services.AddScoped<IVentaRepository, VentaRepository>();
        services.AddScoped<IMovimientoInventarioRepository, MovimientoInventarioRepository>();

        return services;
    }
}
