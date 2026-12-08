using Cerveza.Domain.Common;

namespace Cerveza.Domain.Entidades;

/// <summary>Registro de acciones sensibles (accesos, usuarios, contraseñas). Solo se agrega, nunca se modifica.</summary>
public class RegistroBitacora : EntidadBase
{
    protected RegistroBitacora() { Accion = string.Empty; } // EF Core

    private RegistroBitacora(string accion, string? detalle, long? usuarioId)
    {
        Accion = Recortar(accion, 50)!;
        Detalle = Recortar(detalle, 500);
        UsuarioId = usuarioId;
    }

    public string Accion { get; private set; }
    public string? Detalle { get; private set; }

    /// <summary>Quién realizó la acción (nulo si no se identificó, por ejemplo un intento fallido).</summary>
    public long? UsuarioId { get; private set; }

    public static RegistroBitacora Crear(string accion, string? detalle = null, long? usuarioId = null)
        => new(accion, detalle, usuarioId);

    private static string? Recortar(string? texto, int maximo)
    {
        if (texto is null) return null;
        return texto.Length <= maximo ? texto : texto[..maximo];
    }
}
