using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Usuarios;

public sealed record CrearUsuarioComando(
    string NombreUsuario,
    string NombreCompleto,
    string Contrasena,
    RolUsuario Rol);

public interface ICrearUsuarioHandler
{
    Task<UsuarioResumen> EjecutarAsync(CrearUsuarioComando comando, CancellationToken ct = default);
}

public sealed class CrearUsuarioHandler : ICrearUsuarioHandler
{
    private readonly IUsuarioActual _actual;
    private readonly IUsuarioRepository _usuarios;
    private readonly IHasheadorContrasena _hasheador;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public CrearUsuarioHandler(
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

    public async Task<UsuarioResumen> EjecutarAsync(CrearUsuarioComando comando, CancellationToken ct = default)
    {
        var nombre = Usuario.NormalizarNombreUsuario(comando.NombreUsuario);

        PoliticaContrasena.Validar(comando.Contrasena, nombre);

        if (await _usuarios.ObtenerPorNombreUsuarioAsync(nombre, ct) is not null)
            throw new ReglaDeNegocioException($"Ya existe el usuario '{nombre}'.");

        // El constructor valida el formato del usuario, el nombre y el rol.
        var usuario = new Usuario(nombre, comando.NombreCompleto, _hasheador.Hash(comando.Contrasena), comando.Rol);

        await _usuarios.AgregarAsync(usuario, ct);
        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.UsuarioCreado, $"usuario={usuario.NombreUsuario}; rol={usuario.Rol}", _actual.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return UsuarioResumen.De(usuario);
    }
}
