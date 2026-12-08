using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Application.Ventas.RegistrarVenta;

/// <summary>
/// Caso de uso: registrar una venta. En una sola transacción:
/// 1) valida que haya inventario suficiente (sumando las piezas de todas las líneas del mismo producto),
/// 2) crea la venta con el costo promedio vigente (para calcular la utilidad real),
/// 3) descuenta la existencia, 4) registra los movimientos de inventario (kardex).
/// </summary>
public sealed class RegistrarVentaHandler : IRegistrarVentaHandler
{
    private readonly IProductoRepository _productos;
    private readonly IExistenciaRepository _existencias;
    private readonly IVentaRepository _ventas;
    private readonly IMovimientoInventarioRepository _movimientos;
    private readonly IUnitOfWork _unidadDeTrabajo;
    private readonly IUsuarioActual _usuario;

    public RegistrarVentaHandler(
        IProductoRepository productos,
        IExistenciaRepository existencias,
        IVentaRepository ventas,
        IMovimientoInventarioRepository movimientos,
        IUnitOfWork unidadDeTrabajo,
        IUsuarioActual usuario)
    {
        _usuario = usuario;
        _productos = productos;
        _existencias = existencias;
        _ventas = ventas;
        _movimientos = movimientos;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<RegistrarVentaResultado> EjecutarAsync(
        RegistrarVentaComando comando, CancellationToken ct = default)
    {
        Validar(comando);

        RegistrarVentaResultado? resultado = null;

        await _unidadDeTrabajo.EjecutarEnTransaccionAsync(async token =>
        {
            resultado = await ProcesarAsync(comando, token);
        }, ct);

        return resultado!;
    }

    private async Task<RegistrarVentaResultado> ProcesarAsync(RegistrarVentaComando comando, CancellationToken ct)
    {
        var lineas = await ResolverLineasAsync(comando, ct);
        var existencias = await ValidarInventarioAsync(lineas, ct); // antes de modificar nada

        var venta = new Venta(comando.MetodoPago, comando.Fecha, comando.Notas, _usuario.Id);
        var salidas = new List<(long ProductoId, int Piezas, decimal CostoPorPieza)>();
        var detallesResultado = new List<DetalleVentaResultado>();

        foreach (var linea in lineas)
        {
            // El costo que se guarda es el costo promedio vigente en este momento.
            var costoPorPieza = linea.Producto.CostoPromedioPieza;

            var detalle = venta.AgregarDetalle(
                linea.Presentacion, linea.Comando.Cantidad, costoPorPieza, linea.Comando.PrecioUnitario);

            var existencia = existencias[linea.Producto.Id];
            existencia.Salir(detalle.PiezasTotales);

            salidas.Add((linea.Producto.Id, detalle.PiezasTotales, costoPorPieza));
            detallesResultado.Add(new DetalleVentaResultado(
                linea.Producto.Id, linea.Producto.Nombre, linea.Presentacion.Nombre,
                detalle.Cantidad, detalle.PrecioUnitario, detalle.PiezasTotales,
                detalle.CostoPorPieza, detalle.Subtotal, detalle.Utilidad, existencia.Piezas));
        }

        await _ventas.AgregarAsync(venta, ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct); // aquí la BD asigna venta.Id

        foreach (var salida in salidas)
        {
            await _movimientos.AgregarAsync(
                MovimientoInventario.PorVenta(
                    salida.ProductoId, salida.Piezas, salida.CostoPorPieza, venta.Id, venta.Fecha, _usuario.Id), ct);
        }
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return new RegistrarVentaResultado(
            venta.Id, venta.Fecha, venta.MetodoPago, venta.Total, venta.Utilidad, detallesResultado);
    }

    private async Task<List<LineaVenta>> ResolverLineasAsync(RegistrarVentaComando comando, CancellationToken ct)
    {
        var lineas = new List<LineaVenta>();

        foreach (var detalle in comando.Detalles)
        {
            var presentacion = await _productos.ObtenerPresentacionAsync(detalle.PresentacionId, ct)
                ?? throw new RecursoNoEncontradoException($"No existe la presentación {detalle.PresentacionId}.");

            var producto = presentacion.Producto
                ?? throw new InvalidOperationException("La presentación no tiene producto asociado.");

            if (!producto.Activo)
                throw new ReglaDeNegocioException($"El producto '{producto.Nombre}' está inactivo.");

            lineas.Add(new LineaVenta(detalle, presentacion, producto));
        }

        return lineas;
    }

    /// <summary>
    /// Suma las piezas pedidas por producto (por si el mismo producto viene en varias líneas,
    /// por ejemplo un six-pack más 5 piezas sueltas) y verifica que alcance el inventario.
    /// </summary>
    private async Task<Dictionary<long, Existencia>> ValidarInventarioAsync(
        List<LineaVenta> lineas, CancellationToken ct)
    {
        var existencias = new Dictionary<long, Existencia>();

        foreach (var grupo in lineas.GroupBy(l => l.Producto.Id))
        {
            var producto = grupo.First().Producto;
            var piezasPedidas = grupo.Sum(l => l.Presentacion.PiezasPara(l.Comando.Cantidad));

            var existencia = await _existencias.ObtenerAsync(grupo.Key, ct);
            var disponibles = existencia?.Piezas ?? 0;

            if (existencia is null || !existencia.HayDisponible(piezasPedidas))
                throw new ReglaDeNegocioException(
                    $"Inventario insuficiente de '{producto.Nombre}': hay {disponibles} piezas y se piden {piezasPedidas}.");

            existencias[grupo.Key] = existencia;
        }

        return existencias;
    }

    private static void Validar(RegistrarVentaComando comando)
    {
        if (comando.Detalles is null || comando.Detalles.Count == 0)
            throw new ReglaDeNegocioException("La venta debe tener al menos un producto.");

        if (!Enum.IsDefined(comando.MetodoPago))
            throw new ReglaDeNegocioException("El método de pago no es válido.");

        if (comando.Notas is { Length: > 500 })
            throw new ReglaDeNegocioException("Las notas no pueden pasar de 500 caracteres.");

        foreach (var d in comando.Detalles)
        {
            if (d.Cantidad <= 0)
                throw new ReglaDeNegocioException("La cantidad debe ser mayor a cero.");
            if (d.PrecioUnitario is < 0)
                throw new ReglaDeNegocioException("El precio no puede ser negativo.");
        }
    }

    private sealed record LineaVenta(DetalleVentaComando Comando, Presentacion Presentacion, Producto Producto);
}
