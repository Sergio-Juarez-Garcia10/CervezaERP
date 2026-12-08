using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;

namespace Cerveza.Application.Usuarios;

/// <summary>Datos de un usuario para mostrar. Nunca incluye el hash de la contraseña.</summary>
public sealed record UsuarioResumen(
    long Id,
    string NombreUsuario,
    string NombreCompleto,
    RolUsuario Rol,
    bool Activo,
    DateTimeOffset? UltimoAccesoEn,
    DateTimeOffset CreadoEn)
{
    public static UsuarioResumen De(Usuario u)
        => new(u.Id, u.NombreUsuario, u.NombreCompleto, u.Rol, u.Activo, u.UltimoAccesoEn, u.CreadoEn);
}
