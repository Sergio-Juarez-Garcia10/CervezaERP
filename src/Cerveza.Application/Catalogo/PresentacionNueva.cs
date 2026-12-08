namespace Cerveza.Application.Catalogo;

/// <param name="Piezas">Cuántas piezas trae (24 una charola, 6 un six-pack, 1 una pieza). No se puede cambiar después.</param>
/// <param name="PrecioVenta">Obligatorio si se vende.</param>
public sealed record PresentacionNueva(
    string Nombre,
    int Piezas,
    decimal? PrecioVenta,
    bool SeCompra,
    bool SeVende);
