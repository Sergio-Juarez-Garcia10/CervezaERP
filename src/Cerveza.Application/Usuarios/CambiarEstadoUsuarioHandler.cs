using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Usuarios;

public sealed record CambiarEstadoUsuarioComando(long UsuarioId, bool Activo);

public interface ICambiarEstadoUsuarioHandler
{
    Task<UsuarioResumen> EjecutarAsync(CambiarEstadoUsuarioComando comando, CancellationToken ct = default);
}

/// <summary>Activa o desactiva una cuenta. Desactivar cierra sus sesiones abiertas.</summary>
public sealed class CambiarEstadoUsuarioHandler : ICambiarEstadoUsuarioHandler
{
    private readonly IUsuarioActual _actual;
    private readonly IUsuarioRepository _usuarios;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public CambiarEstadoUsuarioHandler(
        IUsuarioActual actual,
        IUsuarioRepository usuarios,
        IBitacoraRepository bitacora,
        IUnitOfWork unidadDeTrabajo)
    {
        _actual = actual;
        _usuarios = usuarios;
        _bitacora = bitacora;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<UsuarioResumen> EjecutarAsync(CambiarEstadoUsuarioComando comando, CancellationToken ct = default)
    {
        var actorId = _actual.Id ?? throw new CredencialesInvalidasException();
        var usuario = await _usuarios.ObtenerPorIdAsync(comando.UsuarioId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe el usuario {comando.UsuarioId}.");

        if (comando.Activo)
        {
            usuario.Activar();
        }
        else
        {
            if (usuario.Id == actorId)
                throw new ReglaDeNegocioException("No puedes desactivar tu propia cuenta.");

            if (usuario.Rol == RolUsuario.Dueno && usuario.Activo && await _usuarios.ContarDuenosActivosAsync(ct) <= 1)
                throw new ReglaDeNegocioException("Debe quedar al menos un dueño activo.");

            usuario.Desactivar();
        }

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            comando.Activo ? AccionesBitacora.UsuarioActivado : AccionesBitacora.UsuarioDesactivado,
            $"usuario={usuario.NombreUsuario}", actorId), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return UsuarioResumen.De(usuario);
    }
}
