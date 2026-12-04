using Cerveza.Application.Compras.RegistrarCompra;

namespace Cerveza.Api.Contratos;

public sealed record RegistrarCompraRequest(
    DateTimeOffset? Fecha,
    string? Notas,
    List<DetalleCompraRequest>? Detalles)
{
    public RegistrarCompraComando ToComando() => new(
        Fecha,
        Notas,
        (Detalles ?? new List<DetalleCompraRequest>())
            .Select(d => new DetalleCompraComando(d.PresentacionId, d.Cantidad, d.CostoUnitario))
            .ToList());
}

public sealed record DetalleCompraRequest(long PresentacionId, int Cantidad, decimal CostoUnitario);
