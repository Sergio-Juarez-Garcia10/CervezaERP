using Cerveza.Domain.Enums;

namespace Cerveza.Application.Reportes.UtilidadDiaria;

/// <summary>Datos crudos del periodo, calculados por la consulta a la base.</summary>
public sealed record ResumenPeriodo(
    int NumeroVentas,
    decimal TotalVendido,
    decimal CostoVentas,
    decimal TotalCompras,
    IReadOnlyList<VentaPorMetodoPago> PorMetodoPago,
    IReadOnlyList<VentaPorPresentacion> PorPresentacion);

public sealed record VentaPorMetodoPago(MetodoPago MetodoPago, int NumeroVentas, decimal Total);

public sealed record VentaPorPresentacion(
    string Producto,
    string Presentacion,
    int Cantidad,
    int Piezas,
    decimal Total,
    decimal Utilidad);

/// <param name="TotalCompras">Lo que se gastó en compras ese día (informativo; no se resta de la utilidad).</param>
/// <param name="Utilidad">Utilidad bruta: lo vendido menos el costo de lo vendido.</param>
/// <param name="GastosOperativos">Gastos del negocio ese día (renta, luz, sueldos...). No incluye retiros del dueño ni pagos de compras.</param>
/// <param name="UtilidadNeta">Utilidad bruta menos gastos operativos.</param>
public sealed record ReporteUtilidadDiaria(
    DateOnly Fecha,
    int NumeroVentas,
    decimal TotalVendido,
    decimal CostoVentas,
    decimal Utilidad,
    decimal MargenPorcentaje,
    decimal TotalCompras,
    IReadOnlyList<VentaPorMetodoPago> PorMetodoPago,
    IReadOnlyList<VentaPorPresentacion> PorPresentacion,
    decimal GastosOperativos,
    decimal UtilidadNeta);
