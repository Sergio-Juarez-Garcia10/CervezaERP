namespace Cerveza.Application.Abstracciones;

/// <summary>El usuario que está haciendo la petición actual (viene de la sesión).</summary>
public interface IUsuarioActual
{
    long? Id { get; }
    string? NombreUsuario { get; }
    bool EsDueno { get; }
}
