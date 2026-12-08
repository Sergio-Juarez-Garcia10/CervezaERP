using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Catalogo;

public sealed record CambiarEstadoProductoComando(long ProductoId, bool Activo);

public interface ICambiarEstadoProductoHandler
{
    Task EjecutarAsync(CambiarEstadoProductoComando comando, CancellationToken ct = default);
}

/// <summary>
/// Desactivar un producto lo saca de las ventas y compras, pero conserva su historial y su existencia.
/// </summary>
public sealed class CambiarEstadoProductoHandler : ICambiarEstadoProductoHandler
{
    private readonly IProductoRepository _productos;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public CambiarEstadoProductoHandler(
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

    public async Task EjecutarAsync(CambiarEstadoProductoComando comando, CancellationToken ct = default)
    {
        var producto = await _productos.ObtenerPorIdAsync(comando.ProductoId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe el producto {comando.ProductoId}.");

        if (comando.Activo) producto.Activar();
        else producto.Desactivar();

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            comando.Activo ? AccionesBitacora.ProductoActivado : AccionesBitacora.ProductoDesactivado,
            $"producto={producto.Nombre}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);
    }
}
