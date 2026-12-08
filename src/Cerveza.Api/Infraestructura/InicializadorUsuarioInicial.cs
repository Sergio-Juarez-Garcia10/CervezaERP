using Cerveza.Application.Usuarios;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Api.Infraestructura;

/// <summary>
/// Si todavía no existe ningún usuario, crea al dueño con los datos de la configuración
/// (Inicial:Usuario, Inicial:NombreCompleto, Inicial:Contrasena), idealmente en user-secrets.
/// No hay ningún endpoint público para esto: así nadie puede reclamar el sistema desde internet.
/// </summary>
internal static class InicializadorUsuarioInicial
{
    public static async Task InicializarUsuarioInicialAsync(this WebApplication app)
    {
        using var alcance = app.Services.CreateScope();
        var logger = alcance.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("UsuarioInicial");

        var seccion = app.Configuration.GetSection("Inicial");
        var usuario = seccion["Usuario"];
        var nombreCompleto = seccion["NombreCompleto"];
        var contrasena = seccion["Contrasena"];

        try
        {
            var handler = alcance.ServiceProvider.GetRequiredService<ICrearDuenoInicialHandler>();

            if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrEmpty(contrasena))
            {
                var repo = alcance.ServiceProvider.GetRequiredService<Cerveza.Application.Abstracciones.IUsuarioRepository>();
                if (!await repo.ExisteAlgunoAsync())
                    logger.LogWarning(
                        "No hay usuarios. Configura Inicial:Usuario e Inicial:Contrasena (user-secrets) y reinicia la API para crear al dueño.");
                return;
            }

            var creado = await handler.EjecutarAsync(
                usuario,
                string.IsNullOrWhiteSpace(nombreCompleto) ? usuario : nombreCompleto,
                contrasena);

            if (creado)
                logger.LogInformation("Se creó el usuario dueño '{Usuario}'. Ya puedes borrar Inicial:Contrasena de tus secretos.", usuario);
        }
        catch (ReglaDeNegocioException e)
        {
            logger.LogError("No se pudo crear el dueño inicial: {Mensaje}", e.Message);
        }
        catch (Exception e)
        {
            logger.LogError(e, "No se pudo verificar ni crear el usuario inicial (¿está disponible la base de datos y existen las tablas de usuarios?).");
        }
    }
}
