using Cerveza.Application.Productos.ConsultarProductos;
using Cerveza.Application.Ventas.RegistrarVenta;
using Cerveza.Domain.Enums;

namespace Cerveza.Api.Contratos;

// Estas respuestas ocultan costos y utilidades a quien no es dueño: los datos sensibles
// nunca salen del servidor, aunque alguien inspeccione la respuesta con las herramientas del navegador.

/// <summary>Producto para listados. Costo y valor del inventario solo los ve el dueño (si no, van nulos).</summary>
public sealed record ProductoRespuesta(
    long Id,
    string Nombre,
    string? Marca,
    decimal? CostoPromedioPieza,
    int ExistenciaPiezas,
    decimal? ValorInventario,
    bool Activo,
    IReadOnlyList<PresentacionConsulta> Presentaciones)
{
    public static ProductoRespuesta De(ProductoConsulta p, bool verCostos) => new(
        p.Id, p.Nombre, p.Marca,
        verCostos ? p.CostoPromedioPieza : null,
        p.ExistenciaPiezas,
        verCostos ? p.ValorInventario : null,
        p.Activo,
        p.Presentaciones);
}

public sealed record VentaRegistradaRespuesta(
    long VentaId,
    DateTimeOffset Fecha,
    MetodoPago MetodoPago,
    decimal Total,
    decimal? Utilidad,
    IReadOnlyList<DetalleVentaRegistradaRespuesta> Detalles)
{
    public static VentaRegistradaRespuesta De(RegistrarVentaResultado r, bool verUtilidad) => new(
        r.VentaId, r.Fecha, r.MetodoPago, r.Total,
        verUtilidad ? r.Utilidad : null,
        r.Detalles.Select(d => DetalleVentaRegistradaRespuesta.De(d, verUtilidad)).ToList());
}

public sealed record DetalleVentaRegistradaRespuesta(
    long ProductoId,
    string Producto,
    string Presentacion,
    int Cantidad,
    decimal PrecioUnitario,
    int PiezasVendidas,
    decimal Subtotal,
    decimal? CostoPorPieza,
    decimal? Utilidad,
    int ExistenciaRestante)
{
    public static DetalleVentaRegistradaRespuesta De(DetalleVentaResultado d, bool verUtilidad) => new(
        d.ProductoId, d.Producto, d.Presentacion, d.Cantidad, d.PrecioUnitario, d.PiezasVendidas, d.Subtotal,
        verUtilidad ? d.CostoPorPieza : null,
        verUtilidad ? d.Utilidad : null,
        d.ExistenciaRestante);
}
