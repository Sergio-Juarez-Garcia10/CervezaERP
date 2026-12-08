using Cerveza.Application.Catalogo;

namespace Cerveza.Api.Contratos;

public sealed record PresentacionRequest(
    string? Nombre,
    int Piezas,
    decimal? PrecioVenta,
    bool SeCompra,
    bool SeVende)
{
    public PresentacionNueva ToNueva() => new(Nombre ?? string.Empty, Piezas, PrecioVenta, SeCompra, SeVende);
}

public sealed record CrearProductoRequest(string? Nombre, string? Marca, List<PresentacionRequest>? Presentaciones)
{
    public CrearProductoComando ToComando() => new(
        Nombre ?? string.Empty,
        Marca,
        (Presentaciones ?? new List<PresentacionRequest>()).Select(p => p.ToNueva()).ToList());
}

public sealed record ActualizarProductoRequest(string? Nombre, string? Marca);

public sealed record ActualizarPresentacionRequest(string? Nombre, decimal? PrecioVenta, bool SeCompra, bool SeVende);

public sealed record CambiarEstadoCatalogoRequest(bool Activo);

public sealed record CatalogoCreado(long Id);
