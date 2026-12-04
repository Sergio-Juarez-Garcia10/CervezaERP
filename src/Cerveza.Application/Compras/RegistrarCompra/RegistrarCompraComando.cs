namespace Cerveza.Application.Compras.RegistrarCompra;

/// <param name="Fecha">Opcional; si no se manda, se usa la fecha actual.</param>
public sealed record RegistrarCompraComando(
    DateTimeOffset? Fecha,
    string? Notas,
    IReadOnlyList<DetalleCompraComando> Detalles);

/// <param name="CostoUnitario">Costo de UNA presentación (ej. 400 por charola).</param>
public sealed record DetalleCompraComando(
    long PresentacionId,
    int Cantidad,
    decimal CostoUnitario);
