using Cerveza.Domain.Common;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

/// <summary>Forma de comprar o vender un producto: Charola (24), Six-pack (6), Pieza (1).</summary>
public class Presentacion : EntidadBase
{
    protected Presentacion() { Nombre = string.Empty; } // EF Core

    internal Presentacion(string nombre, int piezas, decimal? precioVenta, bool seCompra, bool seVende)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaDeNegocioException("El nombre de la presentación es obligatorio.");
        if (piezas <= 0)
            throw new ReglaDeNegocioException("Las piezas por presentación deben ser mayores a cero.");
        if (precioVenta is < 0)
            throw new ReglaDeNegocioException("El precio de venta no puede ser negativo.");
        if (seVende && precioVenta is null)
            throw new ReglaDeNegocioException("Una presentación que se vende debe tener precio.");

        Nombre = nombre.Trim();
        Piezas = piezas;
        PrecioVenta = precioVenta;
        SeCompra = seCompra;
        SeVende = seVende;
    }

    public long ProductoId { get; private set; }
    public Producto? Producto { get; private set; }

    public string Nombre { get; private set; }
    public int Piezas { get; private set; }
    public decimal? PrecioVenta { get; private set; }
    public bool SeCompra { get; private set; }
    public bool SeVende { get; private set; }
    public bool Activo { get; private set; } = true;

    /// <summary>Mantiene la relación consistente en memoria (EF Core la completa solo al leer de la BD).</summary>
    internal void AsignarProducto(Producto producto)
    {
        Producto = producto;
        ProductoId = producto.Id;
    }

    public int PiezasPara(int cantidad)
    {
        if (cantidad <= 0)
            throw new ReglaDeNegocioException("La cantidad debe ser mayor a cero.");
        return checked(cantidad * Piezas);
    }

    public decimal CostoPorPiezaDesde(decimal costoUnitario)
        => decimal.Round(costoUnitario / Piezas, 4, MidpointRounding.AwayFromZero);

    public void CambiarPrecioVenta(decimal nuevoPrecio)
    {
        if (nuevoPrecio < 0)
            throw new ReglaDeNegocioException("El precio de venta no puede ser negativo.");
        PrecioVenta = nuevoPrecio;
    }
}
