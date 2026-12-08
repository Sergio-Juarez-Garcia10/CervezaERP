using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Seguridad;

/// <summary>Reglas mínimas para contraseñas: longitud antes que complicaciones.</summary>
public static class PoliticaContrasena
{
    public const int LongitudMinima = 8;
    public const int LongitudMaxima = 100;

    private static readonly HashSet<string> Comunes = new(StringComparer.OrdinalIgnoreCase)
    {
        "12345678", "123456789", "1234567890", "password", "contrasena", "contraseña",
        "qwertyui", "11111111", "00000000", "abcd1234", "cerveza123"
    };

    public static void Validar(string? contrasena, string nombreUsuario)
    {
        if (string.IsNullOrEmpty(contrasena) || contrasena.Length < LongitudMinima)
            throw new ReglaDeNegocioException($"La contraseña debe tener al menos {LongitudMinima} caracteres.");

        if (contrasena.Length > LongitudMaxima)
            throw new ReglaDeNegocioException($"La contraseña no puede pasar de {LongitudMaxima} caracteres.");

        if (string.Equals(contrasena, nombreUsuario, StringComparison.OrdinalIgnoreCase))
            throw new ReglaDeNegocioException("La contraseña no puede ser igual al nombre de usuario.");

        if (Comunes.Contains(contrasena))
            throw new ReglaDeNegocioException("Esa contraseña es demasiado común. Elige otra.");
    }
}
