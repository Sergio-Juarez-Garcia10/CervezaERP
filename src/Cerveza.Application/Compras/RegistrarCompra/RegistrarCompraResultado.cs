namespace Cerveza.Application.Compras.RegistrarCompra;

public sealed record RegistrarCompraResultado(
    long CompraId,
    DateTimeOffset Fecha,
    decimal Total,
    IReadOnlyList<DetalleCompraResultado> Detalles);

/// <summary>Estado del producto justo después de aplicar esta línea de la compra.</summary>
public sealed record DetalleCompraResultado(
    long ProductoId,
    string Producto,
    string Presentacion,
    int Cantidad,
    decimal CostoUnitario,
    int PiezasAgregadas,
    decimal CostoPorPieza,
    decimal CostoPromedioNuevo,
    int ExistenciaNueva);
