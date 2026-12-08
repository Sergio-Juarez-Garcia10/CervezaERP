using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Catalogo;

public sealed record CrearProductoComando(
    string Nombre,
    string? Marca,
    IReadOnlyList<PresentacionNueva> Presentaciones);

public interface ICrearProductoHandler
{
    /// <returns>El Id del producto creado.</returns>
    Task<long> EjecutarAsync(CrearProductoComando comando, CancellationToken ct = default);
}

public sealed class CrearProductoHandler : ICrearProductoHandler
{
    private readonly IProductoRepository _productos;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public CrearProductoHandler(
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

    public async Task<long> EjecutarAsync(CrearProductoComando comando, CancellationToken ct = default)
    {
        if (comando.Presentaciones is null || comando.Presentaciones.Count == 0)
            throw new ReglaDeNegocioException("El producto necesita al menos una presentación (por ejemplo, Charola o Pieza).");

        // El constructor valida nombre y marca.
        var producto = new Producto(comando.Nombre, comando.Marca);

        if (await _productos.ExisteNombreAsync(producto.Nombre, null, ct))
            throw new ReglaDeNegocioException($"Ya existe un producto llamado '{producto.Nombre}'.");

        foreach (var p in comando.Presentaciones)
            producto.AgregarPresentacion(p.Nombre, p.Piezas, p.PrecioVenta, p.SeCompra, p.SeVende);

        await _productos.AgregarAsync(producto, ct);
        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.ProductoCreado,
            $"producto={producto.Nombre}; presentaciones={string.Join(", ", producto.Presentaciones.Select(x => $"{x.Nombre} ({x.Piezas})"))}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return producto.Id;
    }
}
