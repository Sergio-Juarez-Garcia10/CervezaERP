using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Usuarios;

public interface ICrearDuenoInicialHandler
{
    /// <returns>true si se creó el dueño; false si ya existían usuarios (no hace nada).</returns>
    Task<bool> EjecutarAsync(string nombreUsuario, string nombreCompleto, string contrasena, CancellationToken ct = default);
}

/// <summary>
/// Crea el primer usuario (dueño) al arrancar, con datos de la configuración (user-secrets o variables de entorno).
/// Solo actúa si la tabla de usuarios está vacía, así nadie puede "adueñarse" del sistema después.
/// </summary>
public sealed class CrearDuenoInicialHandler : ICrearDuenoInicialHandler
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IHasheadorContrasena _hasheador;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public CrearDuenoInicialHandler(
        IUsuarioRepository usuarios,
        IHasheadorContrasena hasheador,
        IBitacoraRepository bitacora,
        IUnitOfWork unidadDeTrabajo)
    {
        _usuarios = usuarios;
        _hasheador = hasheador;
        _bitacora = bitacora;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<bool> EjecutarAsync(
        string nombreUsuario, string nombreCompleto, string contrasena, CancellationToken ct = default)
    {
        if (await _usuarios.ExisteAlgunoAsync(ct))
            return false;

        var nombre = Usuario.NormalizarNombreUsuario(nombreUsuario);
        PoliticaContrasena.Validar(contrasena, nombre);

        var dueno = new Usuario(nombre, nombreCompleto, _hasheador.Hash(contrasena), RolUsuario.Dueno);

        await _usuarios.AgregarAsync(dueno, ct);
        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.UsuarioInicialCreado, $"usuario={dueno.NombreUsuario}"), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return true;
    }
}
