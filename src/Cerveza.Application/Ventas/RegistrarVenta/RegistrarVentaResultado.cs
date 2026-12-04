using Cerveza.Domain.Enums;

namespace Cerveza.Application.Ventas.RegistrarVenta;

public sealed record RegistrarVentaResultado(
    long VentaId,
    DateTimeOffset Fecha,
    MetodoPago MetodoPago,
    decimal Total,
    decimal Utilidad,
    IReadOnlyList<DetalleVentaResultado> Detalles);

public sealed record DetalleVentaResultado(
    long ProductoId,
    string Producto,
    string Presentacion,
    int Cantidad,
    decimal PrecioUnitario,
    int PiezasVendidas,
    decimal CostoPorPieza,
    decimal Subtotal,
    decimal Utilidad,
    int ExistenciaRestante);
