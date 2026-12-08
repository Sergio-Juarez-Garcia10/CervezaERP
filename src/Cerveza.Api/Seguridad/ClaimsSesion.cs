using System.Globalization;
using System.Security.Claims;
using Cerveza.Application.Autenticacion;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Cerveza.Api.Seguridad;

internal static class ClaimsSesion
{
    public const string NombreCompleto = "nombre_completo";
    public const string Sello = "sello_seguridad";

    public static ClaimsPrincipal Crear(UsuarioSesion sesion)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, sesion.Id.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, sesion.NombreUsuario),
            new(NombreCompleto, sesion.NombreCompleto),
            new(ClaimTypes.Role, sesion.Rol.ToString()),
            new(Sello, sesion.SelloSeguridad)
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }
}
