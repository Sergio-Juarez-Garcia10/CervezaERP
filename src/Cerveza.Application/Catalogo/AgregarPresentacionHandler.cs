using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Catalogo;

public sealed record AgregarPresentacionComando(long ProductoId, PresentacionNueva Presentacion);

public interface IAgregarPresentacionHandler
{
    /// <returns>El Id de la presentación creada.</returns>
    Task<long> EjecutarAsync(AgregarPresentacionComando comando, CancellationToken ct = default);
}

public sealed class AgregarPresentacionHandler : IAgregarPresentacionHandler
{
    private readonly IProductoRepository _productos;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public AgregarPresentacionHandler(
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

    public async Task<long> EjecutarAsync(AgregarPresentacionComando comando, CancellationToken ct = default)
    {
        var producto = await _productos.ObtenerPorIdAsync(comando.ProductoId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe el producto {comando.ProductoId}.");

        var p = comando.Presentacion ?? throw new ReglaDeNegocioException("Faltan los datos de la presentación.");
        var presentacion = producto.AgregarPresentacion(p.Nombre, p.Piezas, p.PrecioVenta, p.SeCompra, p.SeVende);

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.PresentacionCreada,
            $"producto={producto.Nombre}; presentacion={presentacion.Nombre} ({presentacion.Piezas} pzas); precio={presentacion.PrecioVenta}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return presentacion.Id;
    }
}
