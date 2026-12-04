using Cerveza.Domain.Common;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

public class Producto : EntidadBase
{
    private readonly List<Presentacion> _presentaciones = new();

    protected Producto() { Nombre = string.Empty; } // EF Core

    public Producto(string nombre, string? marca = null)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaDeNegocioException("El nombre del producto es obligatorio.");

        Nombre = nombre.Trim();
        Marca = string.IsNullOrWhiteSpace(marca) ? null : marca.Trim();
    }

    public string Nombre { get; private set; }
    public string? Marca { get; private set; }

    /// <summary>Costo promedio ponderado por pieza.</summary>
    public decimal CostoPromedioPieza { get; private set; }

    public bool Activo { get; private set; } = true;

    public IReadOnlyCollection<Presentacion> Presentaciones => _presentaciones;

    public Presentacion AgregarPresentacion(
        string nombre, int piezas, decimal? precioVenta, bool seCompra, bool seVende)
    {
        var presentacion = new Presentacion(nombre, piezas, precioVenta, seCompra, seVende);

        if (_presentaciones.Any(p => p.Nombre.Equals(presentacion.Nombre, StringComparison.OrdinalIgnoreCase)))
            throw new ReglaDeNegocioException($"Ya existe la presentación '{presentacion.Nombre}'.");

        presentacion.AsignarProducto(this);
        _presentaciones.Add(presentacion);
        return presentacion;
    }

    /// <summary>
    /// Recalcula el costo promedio ponderado. Debe llamarse ANTES de sumar
    /// las piezas compradas a la existencia.
    /// nuevo = (existencia * costoActual + compradas * costoCompra) / (existencia + compradas)
    /// </summary>
    public void ActualizarCostoPromedio(int piezasEnExistencia, int piezasCompradas, decimal costoPorPiezaCompra)
    {
        if (piezasEnExistencia < 0)
            throw new ReglaDeNegocioException("La existencia no puede ser negativa.");
        if (piezasCompradas <= 0)
            throw new ReglaDeNegocioException("Las piezas compradas deben ser mayores a cero.");
        if (costoPorPiezaCompra < 0)
            throw new ReglaDeNegocioException("El costo no puede ser negativo.");

        var piezasTotales = piezasEnExistencia + piezasCompradas;
        var valorTotal = (piezasEnExistencia * CostoPromedioPieza) + (piezasCompradas * costoPorPiezaCompra);

        CostoPromedioPieza = decimal.Round(valorTotal / piezasTotales, 4, MidpointRounding.AwayFromZero);
    }

    public void Desactivar() => Activo = false;
    public void Activar() => Activo = true;
}
