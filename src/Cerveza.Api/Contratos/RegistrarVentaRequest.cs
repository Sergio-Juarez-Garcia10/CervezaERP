using Cerveza.Application.Ventas.RegistrarVenta;
using Cerveza.Domain.Enums;

namespace Cerveza.Api.Contratos;

public sealed record RegistrarVentaRequest(
    MetodoPago? MetodoPago,
    DateTimeOffset? Fecha,
    string? Notas,
    List<DetalleVentaRequest>? Detalles)
{
    public RegistrarVentaComando ToComando() => new(
        MetodoPago ?? global::Cerveza.Domain.Enums.MetodoPago.Efectivo,
        Fecha,
        Notas,
        (Detalles ?? new List<DetalleVentaRequest>())
            .Select(d => new DetalleVentaComando(d.PresentacionId, d.Cantidad, d.PrecioUnitario))
            .ToList());
}

public sealed record DetalleVentaRequest(long PresentacionId, int Cantidad, decimal? PrecioUnitario);
