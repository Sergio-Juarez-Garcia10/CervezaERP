using Cerveza.Domain.Enums;

namespace Cerveza.Application.Ventas.RegistrarVenta;

/// <param name="Fecha">Opcional; si no se manda, se usa la fecha actual.</param>
public sealed record RegistrarVentaComando(
    MetodoPago MetodoPago,
    DateTimeOffset? Fecha,
    string? Notas,
    IReadOnlyList<DetalleVentaComando> Detalles);

/// <param name="PrecioUnitario">
/// Opcional. Si no se manda se usa el precio de la presentación; sirve para descuentos o precios especiales.
/// </param>
public sealed record DetalleVentaComando(
    long PresentacionId,
    int Cantidad,
    decimal? PrecioUnitario = null);
