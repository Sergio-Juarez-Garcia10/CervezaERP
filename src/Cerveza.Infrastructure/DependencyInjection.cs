using Cerveza.Application.Abstracciones;
using Cerveza.Application.Tiempo;
using Cerveza.Infrastructure.Consultas;
using Cerveza.Infrastructure.Persistencia;
using Cerveza.Infrastructure.Repositorios;
using Cerveza.Infrastructure.Seguridad;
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

        // Usuarios y seguridad
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IBitacoraRepository, BitacoraRepository>();
        services.AddScoped<ICorteCajaRepository, CorteCajaRepository>();
        services.AddScoped<IGastoRepository, GastoRepository>();
        services.AddSingleton<IHasheadorContrasena, HasheadorContrasena>();

        // Lado de lectura (consultas y reportes)
        services.AddScoped<IConsultaProductos, ConsultaProductos>();
        services.AddScoped<IReporteQueries, ReporteQueries>();
        services.AddScoped<IMovimientosQueries, MovimientosQueries>();
        services.AddScoped<IGastosQueries, GastosQueries>();

        // Zona horaria del negocio: los reportes se piden por día local, las fechas se guardan en UTC.
        var zonaId = configuration["Negocio:ZonaHoraria"] ?? "America/Mexico_City";
        services.AddSingleton<IRelojNegocio>(_ =>
        {
            try
            {
                return new RelojNegocio(TimeZoneInfo.FindSystemTimeZoneById(zonaId));
            }
            catch (TimeZoneNotFoundException)
            {
                throw new InvalidOperationException(
                    $"La zona horaria '{zonaId}' no existe en este equipo. Revisa 'Negocio:ZonaHoraria' en appsettings.json.");
            }
        });

        return services;
    }
}
