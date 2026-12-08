namespace Cerveza.Domain.Exceptions;

/// <summary>
/// Falló el inicio de sesión o no hay sesión válida (la API responde 401).
/// El mensaje es deliberadamente genérico: no revela si el usuario existe.
/// </summary>
public class CredencialesInvalidasException : Exception
{
    public CredencialesInvalidasException()
        : base("Usuario o contraseña incorrectos, o la cuenta está bloqueada temporalmente.") { }
}
