using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;

namespace Cerveza.Application.Autenticacion;

/// <summary>Lo necesario para abrir (o renovar) la sesión de un usuario.</summary>
public sealed record UsuarioSesion(
    long Id,
    string NombreUsuario,
    string NombreCompleto,
    RolUsuario Rol,
    string SelloSeguridad)
{
    public static UsuarioSesion De(Usuario u)
        => new(u.Id, u.NombreUsuario, u.NombreCompleto, u.Rol, u.SelloSeguridad);
}
