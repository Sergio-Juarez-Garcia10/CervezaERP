using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Application.Compras.RegistrarCompra;

/// <summary>
/// Caso de uso: registrar una compra. En una sola transacción:
/// 1) crea la compra y sus detalles, 2) recalcula el costo promedio ponderado,
/// 3) sube la existencia, 4) registra los movimientos de inventario (kardex).
/// </summary>
public sealed class RegistrarCompraHandler : IRegistrarCompraHandler
{
    private readonly IProductoRepository _productos;
    private readonly IExistenciaRepository _existencias;
    private readonly ICompraRepository _compras;
    private readonly IMovimientoInventarioRepository _movimientos;
    private readonly IUnitOfWork _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public RegistrarCompraHandler(
        IProductoRepository productos,
        IExistenciaRepository existencias,
        ICompraRepository compras,
        IMovimientoInventarioRepository movimientos,
        IUnitOfWork unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _usuario = usuario;
        _productos = productos;
        _existencias = existencias;
        _compras = compras;
        _movimientos = movimientos;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<RegistrarCompraResultado> EjecutarAsync(
        RegistrarCompraComando comando, CancellationToken ct = default)
    {
        Validar(comando);

        RegistrarCompraResultado? resultado = null;

        await _unidadDeTrabajo.EjecutarEnTransaccionAsync(async token =>
        {
            resultado = await ProcesarAsync(comando, token);
        }, ct);

        return resultado!;
    }

    private async Task<RegistrarCompraResultado> ProcesarAsync(RegistrarCompraComando comando, CancellationToken ct)
    {
        var compra = new Compra(comando.Fecha, comando.Notas, _usuario.Id);
        var existencias = new Dictionary<long, Existencia>();
        var entradas = new List<(long ProductoId, int Piezas, decimal CostoPorPieza)>();
        var lineas = new List<DetalleCompraResultado>();

        // Las líneas se procesan en orden: si una compra trae el mismo producto dos veces,
        // el costo promedio se va acumulando correctamente.
        foreach (var linea in comando.Detalles)
        {
            var presentacion = await _productos.ObtenerPresentacionAsync(linea.PresentacionId, ct)
                ?? throw new RecursoNoEncontradoException($"No existe la presentación {linea.PresentacionId}.");

            var producto = presentacion.Producto
                ?? throw new InvalidOperationException("La presentación no tiene producto asociado.");

            if (!producto.Activo)
                throw new ReglaDeNegocioException($"El producto '{producto.Nombre}' está inactivo.");

            var detalle = compra.AgregarDetalle(presentacion, linea.Cantidad, linea.CostoUnitario);
            var existencia = await ObtenerOCrearExistenciaAsync(producto.Id, existencias, ct);

            // Primero el costo promedio (con la existencia ANTERIOR), luego se suman las piezas.
            producto.ActualizarCostoPromedio(existencia.Piezas, detalle.PiezasTotales, detalle.CostoPorPieza);
            existencia.Entrar(detalle.PiezasTotales);

            entradas.Add((producto.Id, detalle.PiezasTotales, detalle.CostoPorPieza));
            lineas.Add(new DetalleCompraResultado(
                producto.Id, producto.Nombre, presentacion.Nombre,
                detalle.Cantidad, detalle.CostoUnitario, detalle.PiezasTotales,
                detalle.CostoPorPieza, producto.CostoPromedioPieza, existencia.Piezas));
        }

        await _compras.AgregarAsync(compra, ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct); // aquí la BD asigna compra.Id

        foreach (var entrada in entradas)
        {
            await _movimientos.AgregarAsync(
                MovimientoInventario.PorCompra(
                    entrada.ProductoId, entrada.Piezas, entrada.CostoPorPieza, compra.Id, compra.Fecha, _usuario.Id), ct);
        }
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return new RegistrarCompraResultado(compra.Id, compra.Fecha, compra.Total, lineas);
    }

    private async Task<Existencia> ObtenerOCrearExistenciaAsync(
        long productoId, Dictionary<long, Existencia> cache, CancellationToken ct)
    {
        if (cache.TryGetValue(productoId, out var enCache))
            return enCache;

        var existencia = await _existencias.ObtenerAsync(productoId, ct);
        if (existencia is null)
        {
            existencia = new Existencia(productoId);
            await _existencias.AgregarAsync(existencia, ct);
        }

        cache[productoId] = existencia;
        return existencia;
    }

    private static void Validar(RegistrarCompraComando comando)
    {
        if (comando.Detalles is null || comando.Detalles.Count == 0)
            throw new ReglaDeNegocioException("La compra debe tener al menos un producto.");

        if (comando.Notas is { Length: > 500 })
            throw new ReglaDeNegocioException("Las notas no pueden pasar de 500 caracteres.");

        foreach (var d in comando.Detalles)
        {
            if (d.Cantidad <= 0)
                throw new ReglaDeNegocioException("La cantidad debe ser mayor a cero.");
            if (d.CostoUnitario < 0)
                throw new ReglaDeNegocioException("El costo no puede ser negativo.");
        }
    }
}
