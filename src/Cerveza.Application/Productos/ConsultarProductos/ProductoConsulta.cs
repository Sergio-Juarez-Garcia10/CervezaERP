namespace Cerveza.Application.Productos.ConsultarProductos;

public sealed record ProductoConsulta(
    long Id,
    string Nombre,
    string? Marca,
    decimal CostoPromedioPieza,
    int ExistenciaPiezas,
    decimal ValorInventario,
    bool Activo,
    IReadOnlyList<PresentacionConsulta> Presentaciones);

/// <param name="Disponibles">Cuántas unidades completas de esta presentación caben en el inventario (ej. 11 six-packs).</param>
public sealed record PresentacionConsulta(
    long Id,
    string Nombre,
    int Piezas,
    decimal? PrecioVenta,
    bool SeCompra,
    bool SeVende,
    int Disponibles,
    bool Activo = true);
