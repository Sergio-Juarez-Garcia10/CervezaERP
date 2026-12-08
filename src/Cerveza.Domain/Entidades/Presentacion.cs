using Cerveza.Domain.Common;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

/// <summary>Forma de comprar o vender un producto: Charola (24), Six-pack (6), Pieza (1).</summary>
public class Presentacion : EntidadBase
{
    protected Presentacion() { Nombre = string.Empty; } // EF Core

    internal Presentacion(string nombre, int piezas, decimal? precioVenta, bool seCompra, bool seVende)
    {
        if (piezas <= 0)
            throw new ReglaDeNegocioException("Las piezas por presentación deben ser mayores a cero.");
        if (piezas > 10_000)
            throw new ReglaDeNegocioException("Las piezas por presentación no pueden pasar de 10,000.");

        Nombre = ValidarNombre(nombre);
        Piezas = piezas;
        ValidarVenta(precioVenta, seVende);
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

    /// <summary>Cambia nombre, precio y para qué se usa. Las piezas no se cambian: redefinirían la unidad del historial.</summary>
    internal void Actualizar(string nombre, decimal? precioVenta, bool seCompra, bool seVende)
    {
        var nombreValido = ValidarNombre(nombre);
        ValidarVenta(precioVenta, seVende);

        Nombre = nombreValido;
        PrecioVenta = precioVenta;
        SeCompra = seCompra;
        SeVende = seVende;
    }

    internal void CambiarEstado(bool activa) => Activo = activa;

    private static string ValidarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaDeNegocioException("El nombre de la presentación es obligatorio.");
        if (nombre.Trim().Length > 50)
            throw new ReglaDeNegocioException("El nombre de la presentación no puede pasar de 50 caracteres.");
        return nombre.Trim();
    }

    private static void ValidarVenta(decimal? precioVenta, bool seVende)
    {
        if (precioVenta is < 0)
            throw new ReglaDeNegocioException("El precio de venta no puede ser negativo.");
        if (precioVenta is > 9_999_999)
            throw new ReglaDeNegocioException("El precio de venta es demasiado alto.");
        if (seVende && precioVenta is null)
            throw new ReglaDeNegocioException("Una presentación que se vende debe tener precio.");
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
