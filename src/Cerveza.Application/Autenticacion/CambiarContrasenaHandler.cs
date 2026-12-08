using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Autenticacion;

public sealed record CambiarContrasenaComando(string ContrasenaActual, string ContrasenaNueva);

public interface ICambiarContrasenaHandler
{
    /// <summary>Devuelve la sesión renovada (el sello cambia, así que hay que volver a emitir la cookie).</summary>
    Task<UsuarioSesion> EjecutarAsync(CambiarContrasenaComando comando, CancellationToken ct = default);
}

/// <summary>Cada usuario cambia su propia contraseña, confirmando la actual.</summary>
public sealed class CambiarContrasenaHandler : ICambiarContrasenaHandler
{
    private readonly IUsuarioActual _actual;
    private readonly IUsuarioRepository _usuarios;
    private readonly IHasheadorContrasena _hasheador;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public CambiarContrasenaHandler(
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

    public async Task<UsuarioSesion> EjecutarAsync(CambiarContrasenaComando comando, CancellationToken ct = default)
    {
        var id = _actual.Id ?? throw new CredencialesInvalidasException();
        var usuario = await _usuarios.ObtenerPorIdAsync(id, ct) ?? throw new CredencialesInvalidasException();

        var actual = comando.ContrasenaActual ?? string.Empty;
        var nueva = comando.ContrasenaNueva ?? string.Empty;

        if (!_hasheador.Verificar(usuario.HashContrasena, actual))
            throw new ReglaDeNegocioException("La contraseña actual no es correcta.");

        PoliticaContrasena.Validar(nueva, usuario.NombreUsuario);

        if (nueva == actual)
            throw new ReglaDeNegocioException("La contraseña nueva debe ser distinta a la actual.");

        usuario.CambiarHashContrasena(_hasheador.Hash(nueva));

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(AccionesBitacora.ContrasenaCambiada, null, usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return UsuarioSesion.De(usuario);
    }
}
