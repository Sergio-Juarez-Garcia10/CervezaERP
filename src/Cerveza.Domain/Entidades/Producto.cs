using Cerveza.Domain.Common;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

public class Producto : EntidadBase
{
    private readonly List<Presentacion> _presentaciones = new();

    protected Producto() { Nombre = string.Empty; } // EF Core

    public Producto(string nombre, string? marca = null)
    {
        (Nombre, Marca) = ValidarDatos(nombre, marca);
    }

    public string Nombre { get; private set; }
    public string? Marca { get; private set; }

    /// <summary>Costo promedio ponderado por pieza.</summary>
    public decimal CostoPromedioPieza { get; private set; }

    public bool Activo { get; private set; } = true;

    public IReadOnlyCollection<Presentacion> Presentaciones => _presentaciones;

    public void ActualizarDatos(string nombre, string? marca)
    {
        (Nombre, Marca) = ValidarDatos(nombre, marca);
    }

    private static (string Nombre, string? Marca) ValidarDatos(string nombre, string? marca)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ReglaDeNegocioException("El nombre del producto es obligatorio.");
        if (nombre.Trim().Length > 150)
            throw new ReglaDeNegocioException("El nombre del producto no puede pasar de 150 caracteres.");
        if (marca is { Length: > 100 })
            throw new ReglaDeNegocioException("La marca no puede pasar de 100 caracteres.");

        return (nombre.Trim(), string.IsNullOrWhiteSpace(marca) ? null : marca.Trim());
    }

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

    /// <summary>Edita nombre, precio y uso de una presentación de este producto (las piezas no cambian).</summary>
    public Presentacion ActualizarPresentacion(
        long presentacionId, string nombre, decimal? precioVenta, bool seCompra, bool seVende)
    {
        var presentacion = ObtenerPresentacion(presentacionId);

        // Se revisa antes de cambiar nada, para no dejar la presentación a medias si el nombre ya existe.
        var nombreNuevo = nombre?.Trim() ?? string.Empty;
        if (nombreNuevo.Length > 0 && _presentaciones.Any(p => p != presentacion
                && p.Nombre.Equals(nombreNuevo, StringComparison.OrdinalIgnoreCase)))
            throw new ReglaDeNegocioException($"Ya existe la presentación '{nombreNuevo}'.");

        presentacion.Actualizar(nombre!, precioVenta, seCompra, seVende);
        return presentacion;
    }

    public Presentacion CambiarEstadoPresentacion(long presentacionId, bool activa)
    {
        var presentacion = ObtenerPresentacion(presentacionId);
        presentacion.CambiarEstado(activa);
        return presentacion;
    }

    private Presentacion ObtenerPresentacion(long presentacionId)
        => _presentaciones.FirstOrDefault(p => p.Id == presentacionId)
           ?? throw new RecursoNoEncontradoException($"El producto '{Nombre}' no tiene la presentación {presentacionId}.");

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
