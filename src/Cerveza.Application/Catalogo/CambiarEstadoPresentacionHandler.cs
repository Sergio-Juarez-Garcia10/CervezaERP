using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Catalogo;

public sealed record CambiarEstadoPresentacionComando(long PresentacionId, bool Activa);

public interface ICambiarEstadoPresentacionHandler
{
    Task EjecutarAsync(CambiarEstadoPresentacionComando comando, CancellationToken ct = default);
}

/// <summary>Una presentación desactivada deja de aparecer para comprar y vender; su historial se conserva.</summary>
public sealed class CambiarEstadoPresentacionHandler : ICambiarEstadoPresentacionHandler
{
    private readonly IProductoRepository _productos;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public CambiarEstadoPresentacionHandler(
        IProductoRepository productos,
        IBitacoraRepository bitacora,
        IUsuarioActual usuario,
        IUnitOfWork unidadDeTrabajo)
    {
        _productos = productos;
        _bitacora = bitacora;
        _usuario = usuario;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task EjecutarAsync(CambiarEstadoPresentacionComando comando, CancellationToken ct = default)
    {
        var producto = await _productos.ObtenerPorPresentacionIdAsync(comando.PresentacionId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe la presentación {comando.PresentacionId}.");

        var presentacion = producto.CambiarEstadoPresentacion(comando.PresentacionId, comando.Activa);

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            comando.Activa ? AccionesBitacora.PresentacionActivada : AccionesBitacora.PresentacionDesactivada,
            $"producto={producto.Nombre}; presentacion={presentacion.Nombre}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);
    }
}
