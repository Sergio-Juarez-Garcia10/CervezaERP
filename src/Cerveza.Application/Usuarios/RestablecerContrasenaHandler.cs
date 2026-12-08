using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Usuarios;

public sealed record RestablecerContrasenaComando(long UsuarioId, string ContrasenaNueva);

public interface IRestablecerContrasenaHandler
{
    Task EjecutarAsync(RestablecerContrasenaComando comando, CancellationToken ct = default);
}

/// <summary>El dueño asigna una contraseña nueva a otro usuario (por ejemplo, si la olvidó). Cierra sus sesiones y lo desbloquea.</summary>
public sealed class RestablecerContrasenaHandler : IRestablecerContrasenaHandler
{
    private readonly IUsuarioActual _actual;
    private readonly IUsuarioRepository _usuarios;
    private readonly IHasheadorContrasena _hasheador;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public RestablecerContrasenaHandler(
        IUsuarioActual actual,
        IUsuarioRepository usuarios,
        IHasheadorContrasena hasheador,
        IBitacoraRepository bitacora,
        IUnitOfWork unidadDeTrabajo)
    {
        _actual = actual;
        _usuarios = usuarios;
        _hasheador = hasheador;
        _bitacora = bitacora;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task EjecutarAsync(RestablecerContrasenaComando comando, CancellationToken ct = default)
    {
        var usuario = await _usuarios.ObtenerPorIdAsync(comando.UsuarioId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe el usuario {comando.UsuarioId}.");

        PoliticaContrasena.Validar(comando.ContrasenaNueva, usuario.NombreUsuario);

        usuario.CambiarHashContrasena(_hasheador.Hash(comando.ContrasenaNueva));

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.ContrasenaRestablecida, $"usuario={usuario.NombreUsuario}", _actual.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);
    }
}
