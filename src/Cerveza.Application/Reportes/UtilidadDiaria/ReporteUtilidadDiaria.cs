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
public sealed record ReporteUtilidadDiaria(
    DateOnly Fecha,
    int NumeroVentas,
    decimal TotalVendido,
    decimal CostoVentas,
    decimal Utilidad,
    decimal MargenPorcentaje,
    decimal TotalCompras,
    IReadOnlyList<VentaPorMetodoPago> PorMetodoPago,
    IReadOnlyList<VentaPorPresentacion> PorPresentacion);
