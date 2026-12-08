using Cerveza.Domain.Enums;

namespace Cerveza.Api.Seguridad;

/// <summary>Nombres de rol para [Authorize(Roles = ...)]. Coinciden con el valor del enum RolUsuario.</summary>
public static class Roles
{
    public const string Dueno = nameof(RolUsuario.Dueno);
    public const string Empleado = nameof(RolUsuario.Empleado);
}
