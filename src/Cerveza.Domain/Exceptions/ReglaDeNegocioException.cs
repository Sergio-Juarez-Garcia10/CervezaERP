namespace Cerveza.Domain.Exceptions;

/// <summary>Se lanza cuando se viola una regla de negocio (la API la traducirá a un 400/422).</summary>
public class ReglaDeNegocioException : Exception
{
    public ReglaDeNegocioException(string mensaje) : base(mensaje) { }
}
