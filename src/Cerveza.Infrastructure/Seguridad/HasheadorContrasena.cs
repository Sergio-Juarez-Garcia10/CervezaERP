using Cerveza.Application.Abstracciones;
using Microsoft.AspNetCore.Identity;

namespace Cerveza.Infrastructure.Seguridad;

/// <summary>
/// Hash de contraseñas con PBKDF2 (PasswordHasher de Microsoft). Cada hash lleva su propia sal
/// y el número de iteraciones, así que se puede endurecer en el futuro sin romper los existentes.
/// </summary>
internal sealed class HasheadorContrasena : IHasheadorContrasena
{
    // La implementación por defecto no usa el objeto "usuario"; se pasa uno cualquiera.
    private static readonly object Sujeto = new();

    private readonly PasswordHasher<object> _hasher = new();
    private readonly string _hashFalso;

    public HasheadorContrasena()
    {
        _hashFalso = _hasher.HashPassword(Sujeto, Guid.NewGuid().ToString("N"));
    }

    public string Hash(string contrasena) => _hasher.HashPassword(Sujeto, contrasena);

    public bool Verificar(string? hash, string contrasena)
    {
        if (hash is null)
        {
            // Mismo costo que una verificación real; el resultado siempre es "no".
            _hasher.VerifyHashedPassword(Sujeto, _hashFalso, contrasena);
            return false;
        }

        return _hasher.VerifyHashedPassword(Sujeto, hash, contrasena) != PasswordVerificationResult.Failed;
    }
}
