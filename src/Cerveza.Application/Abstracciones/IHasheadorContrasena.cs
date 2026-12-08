namespace Cerveza.Application.Abstracciones;

public interface IHasheadorContrasena
{
    string Hash(string contrasena);

    /// <summary>
    /// Compara la contraseña con el hash. Si el hash es nulo (usuario inexistente) hace el mismo trabajo
    /// contra un hash falso y devuelve false, para que no se pueda adivinar qué usuarios existen por el tiempo de respuesta.
    /// </summary>
    bool Verificar(string? hash, string contrasena);
}
