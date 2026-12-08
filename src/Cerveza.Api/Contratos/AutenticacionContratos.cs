using Cerveza.Application.Autenticacion;
using Cerveza.Application.Usuarios;
using Cerveza.Domain.Enums;

namespace Cerveza.Api.Contratos;

public sealed record LoginRequest(string? Usuario, string? Contrasena);

public sealed record CambiarContrasenaRequest(string? ContrasenaActual, string? ContrasenaNueva);

/// <summary>Quién es el usuario con sesión abierta.</summary>
public sealed record SesionRespuesta(long Id, string NombreUsuario, string NombreCompleto, RolUsuario Rol)
{
    public static SesionRespuesta De(UsuarioSesion s) => new(s.Id, s.NombreUsuario, s.NombreCompleto, s.Rol);
}

public sealed record CrearUsuarioRequest(
    string? NombreUsuario,
    string? NombreCompleto,
    string? Contrasena,
    RolUsuario? Rol)
{
    // Si no se indica el rol, se crea como empleado (el de menos permisos).
    public CrearUsuarioComando ToComando() => new(
        NombreUsuario ?? string.Empty,
        NombreCompleto ?? string.Empty,
        Contrasena ?? string.Empty,
        Rol ?? RolUsuario.Empleado);
}

public sealed record CambiarEstadoRequest(bool Activo);

public sealed record RestablecerContrasenaRequest(string? ContrasenaNueva);
