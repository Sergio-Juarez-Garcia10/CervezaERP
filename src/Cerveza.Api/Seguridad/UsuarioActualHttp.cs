using System.Globalization;
using System.Security.Claims;
using Cerveza.Application.Abstracciones;

namespace Cerveza.Api.Seguridad;

/// <summary>Obtiene el usuario de la petición actual a partir de la cookie de sesión.</summary>
internal sealed class UsuarioActualHttp : IUsuarioActual
{
    private readonly IHttpContextAccessor _http;

    public UsuarioActualHttp(IHttpContextAccessor http) => _http = http;

    private ClaimsPrincipal? Principal => _http.HttpContext?.User;

    public long? Id
        => long.TryParse(Principal?.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.None,
            CultureInfo.InvariantCulture, out var id)
            ? id
            : null;

    public string? NombreUsuario => Principal?.FindFirstValue(ClaimTypes.Name);

    public bool EsDueno => Principal?.IsInRole(Roles.Dueno) ?? false;
}
