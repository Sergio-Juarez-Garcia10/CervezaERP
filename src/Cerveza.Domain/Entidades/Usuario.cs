using System.Text.RegularExpressions;
using Cerveza.Domain.Common;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

public class Usuario : EntidadBase
{
    public const int MaxIntentosFallidos = 5;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    private static readonly Regex PatronNombreUsuario = new("^[a-z0-9._-]{3,30}$", RegexOptions.Compiled);

    protected Usuario() // EF Core
    {
        NombreUsuario = string.Empty;
        NombreCompleto = string.Empty;
        HashContrasena = string.Empty;
        SelloSeguridad = string.Empty;
    }

    public Usuario(string nombreUsuario, string nombreCompleto, string hashContrasena, RolUsuario rol)
    {
        var nombre = NormalizarNombreUsuario(nombreUsuario);
        if (!PatronNombreUsuario.IsMatch(nombre))
            throw new ReglaDeNegocioException(
                "El usuario debe tener de 3 a 30 caracteres: letras, números, punto, guion o guion bajo (sin espacios).");

        if (string.IsNullOrWhiteSpace(nombreCompleto))
            throw new ReglaDeNegocioException("El nombre completo es obligatorio.");
        if (nombreCompleto.Trim().Length > 100)
            throw new ReglaDeNegocioException("El nombre completo no puede pasar de 100 caracteres.");
        if (!Enum.IsDefined(rol))
            throw new ReglaDeNegocioException("El rol no es válido.");
        if (string.IsNullOrWhiteSpace(hashContrasena))
            throw new ArgumentException("Falta el hash de la contraseña.", nameof(hashContrasena));

        NombreUsuario = nombre;
        NombreCompleto = nombreCompleto.Trim();
        HashContrasena = hashContrasena;
        Rol = rol;
        SelloSeguridad = NuevoSello();
    }

    public string NombreUsuario { get; private set; }
    public string NombreCompleto { get; private set; }
    public string HashContrasena { get; private set; }
    public RolUsuario Rol { get; private set; }
    public bool Activo { get; private set; } = true;

    /// <summary>Cambia cuando se modifica la contraseña o se desactiva la cuenta; invalida las sesiones abiertas.</summary>
    public string SelloSeguridad { get; private set; }

    public int IntentosFallidos { get; private set; }
    public DateTimeOffset? BloqueadoHasta { get; private set; }
    public DateTimeOffset? UltimoAccesoEn { get; private set; }

    public static string NormalizarNombreUsuario(string? nombreUsuario)
        => (nombreUsuario ?? string.Empty).Trim().ToLowerInvariant();

    public bool EstaBloqueado(DateTimeOffset ahora) => BloqueadoHasta is not null && BloqueadoHasta > ahora;

    public void RegistrarIntentoFallido(DateTimeOffset ahora)
    {
        IntentosFallidos++;
        if (IntentosFallidos >= MaxIntentosFallidos)
        {
            BloqueadoHasta = (ahora + DuracionBloqueo).ToUniversalTime();
            IntentosFallidos = 0;
        }
    }

    public void RegistrarAccesoExitoso(DateTimeOffset ahora)
    {
        IntentosFallidos = 0;
        BloqueadoHasta = null;
        UltimoAccesoEn = ahora.ToUniversalTime();
    }

    public void CambiarHashContrasena(string nuevoHash)
    {
        if (string.IsNullOrWhiteSpace(nuevoHash))
            throw new ArgumentException("Falta el hash de la contraseña.", nameof(nuevoHash));

        HashContrasena = nuevoHash;
        SelloSeguridad = NuevoSello();
        IntentosFallidos = 0;
        BloqueadoHasta = null;
    }

    public void Desactivar()
    {
        Activo = false;
        SelloSeguridad = NuevoSello(); // cierra las sesiones abiertas
    }

    public void Activar()
    {
        Activo = true;
        IntentosFallidos = 0;
        BloqueadoHasta = null;
    }

    private static string NuevoSello() => Guid.NewGuid().ToString();
}
