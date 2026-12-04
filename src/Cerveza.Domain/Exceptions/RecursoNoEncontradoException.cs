namespace Cerveza.Domain.Exceptions;

/// <summary>Se lanza cuando no existe el registro pedido (la API la traduce a 404).</summary>
public class RecursoNoEncontradoException : Exception
{
    public RecursoNoEncontradoException(string mensaje) : base(mensaje) { }
}
