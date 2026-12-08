using System.Globalization;
using System.Security.Claims;
using Cerveza.Application.Abstracciones;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Cerveza.Api.Seguridad;

/// <summary>
/// En cada petición confirma que la cuenta sigue activa y que el sello de seguridad no cambió.
/// Así, si el dueño desactiva a un empleado o se cambia una contraseña, las sesiones abiertas dejan de servir
/// de inmediato (sin esperar a que expire la cookie). También hace que la API responda 401/403 en lugar de redirigir.
/// </summary>
internal sealed class ValidadorSesion : CookieAuthenticationEvents
{
    private readonly IUsuarioRepository _usuarios;

    public ValidadorSesion(IUsuarioRepository usuarios) => _usuarios = usuarios;

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var idTexto = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var sello = context.Principal?.FindFirstValue(ClaimsSesion.Sello);

        if (!long.TryParse(idTexto, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || sello is null)
        {
            await Rechazar(context);
            return;
        }

        var usuario = await _usuarios.ObtenerPorIdAsync(id, context.HttpContext.RequestAborted);
        if (usuario is null || !usuario.Activo || usuario.SelloSeguridad != sello)
            await Rechazar(context);
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    private static async Task Rechazar(CookieValidatePrincipalContext context)
    {
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
