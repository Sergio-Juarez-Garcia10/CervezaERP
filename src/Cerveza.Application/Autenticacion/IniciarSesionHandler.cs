using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Autenticacion;

public sealed record IniciarSesionComando(string NombreUsuario, string Contrasena, string? Ip);

public interface IIniciarSesionHandler
{
    /// <exception cref="CredencialesInvalidasException">Usuario o contraseña incorrectos, cuenta inactiva o bloqueada.</exception>
    Task<UsuarioSesion> EjecutarAsync(IniciarSesionComando comando, CancellationToken ct = default);
}

/// <summary>
/// Valida las credenciales. Tras 5 intentos fallidos la cuenta se bloquea 15 minutos.
/// Todos los fallos responden lo mismo para no revelar qué usuarios existen.
/// </summary>
public sealed class IniciarSesionHandler : IIniciarSesionHandler
{
    private readonly IUsuarioRepository _usuarios;
    private readonly IHasheadorContrasena _hasheador;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUnitOfWork _unidadDeTrabajo;
    private readonly TimeProvider _reloj;

    public IniciarSesionHandler(
        IUsuarioRepository usuarios,
        IHasheadorContrasena hasheador,
        IBitacoraRepository bitacora,
        IUnitOfWork unidadDeTrabajo,
        TimeProvider reloj)
    {
        _usuarios = usuarios;
        _hasheador = hasheador;
        _bitacora = bitacora;
        _unidadDeTrabajo = unidadDeTrabajo;
        _reloj = reloj;
    }

    public async Task<UsuarioSesion> EjecutarAsync(IniciarSesionComando comando, CancellationToken ct = default)
    {
        var nombre = Usuario.NormalizarNombreUsuario(comando.NombreUsuario);
        var usuario = nombre.Length == 0 ? null : await _usuarios.ObtenerPorNombreUsuarioAsync(nombre, ct);
        var ahora = _reloj.GetUtcNow();

        // Se verifica SIEMPRE (aunque el usuario no exista) para que el tiempo de respuesta sea parecido.
        var contrasenaCorrecta = _hasheador.Verificar(usuario?.HashContrasena, comando.Contrasena ?? string.Empty);
        var bloqueado = usuario?.EstaBloqueado(ahora) ?? false;

        if (usuario is null || !usuario.Activo || bloqueado || !contrasenaCorrecta)
        {
            // Solo cuentan los intentos contra cuentas reales, activas y no bloqueadas.
            if (usuario is { Activo: true } && !bloqueado)
                usuario.RegistrarIntentoFallido(ahora);

            await _bitacora.AgregarAsync(RegistroBitacora.Crear(
                AccionesBitacora.InicioSesionFallido,
                $"usuario={Recortar(nombre, 50)}; ip={comando.Ip}",
                usuario?.Id), ct);
            await _unidadDeTrabajo.GuardarCambiosAsync(ct);

            throw new CredencialesInvalidasException();
        }

        usuario.RegistrarAccesoExitoso(ahora);
        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.InicioSesion, $"ip={comando.Ip}", usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return UsuarioSesion.De(usuario);
    }

    private static string Recortar(string texto, int maximo)
        => texto.Length <= maximo ? texto : texto[..maximo];
}
