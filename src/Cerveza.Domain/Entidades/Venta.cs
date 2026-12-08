using Cerveza.Domain.Common;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

public class Venta : EntidadBase
{
    private readonly List<VentaDetalle> _detalles = new();

    protected Venta() { } // EF Core

    public Venta(
        MetodoPago metodoPago = MetodoPago.Efectivo,
        DateTimeOffset? fecha = null,
        string? notas = null,
        long? usuarioId = null)
    {
        UsuarioId = usuarioId;
        MetodoPago = metodoPago;
        Fecha = (fecha ?? DateTimeOffset.UtcNow).ToUniversalTime();
        Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim();
    }

    public DateTimeOffset Fecha { get; private set; }
    public decimal Total { get; private set; }
    public MetodoPago MetodoPago { get; private set; }
    public string? Notas { get; private set; }

    /// <summary>Quién registró la venta (nulo en registros anteriores a los usuarios).</summary>
    public long? UsuarioId { get; private set; }

    public IReadOnlyCollection<VentaDetalle> Detalles => _detalles;

    public decimal Utilidad => _detalles.Sum(d => d.Utilidad);

    /// <param name="costoPorPieza">Costo promedio vigente del producto al momento de vender.</param>
    /// <param name="precioUnitario">Opcional: si no se indica, se usa el precio de la presentación.</param>
    public VentaDetalle AgregarDetalle(
        Presentacion presentacion, int cantidad, decimal costoPorPieza, decimal? precioUnitario = null)
    {
        if (!presentacion.Activo)
            throw new ReglaDeNegocioException($"La presentación '{presentacion.Nombre}' está desactivada.");
        if (!presentacion.SeVende)
            throw new ReglaDeNegocioException($"La presentación '{presentacion.Nombre}' no está habilitada para venta.");

        var precio = precioUnitario ?? presentacion.PrecioVenta
            ?? throw new ReglaDeNegocioException($"La presentación '{presentacion.Nombre}' no tiene precio de venta.");

        if (precio < 0)
            throw new ReglaDeNegocioException("El precio no puede ser negativo.");

        var detalle = new VentaDetalle(presentacion, cantidad, precio, costoPorPieza);
        _detalles.Add(detalle);
        Total = _detalles.Sum(d => d.Subtotal);
        return detalle;
    }
}

public class VentaDetalle : EntidadBase
{
    protected VentaDetalle() { } // EF Core

    internal VentaDetalle(Presentacion presentacion, int cantidad, decimal precioUnitario, decimal costoPorPieza)
    {
        Presentacion = presentacion;
        PresentacionId = presentacion.Id;
        Cantidad = cantidad;
        PrecioUnitario = precioUnitario;
        PiezasTotales = presentacion.PiezasPara(cantidad);
        CostoPorPieza = costoPorPieza;
    }

    public long VentaId { get; private set; }
    public long PresentacionId { get; private set; }
    public Presentacion? Presentacion { get; private set; }

    public int Cantidad { get; private set; }
    public decimal PrecioUnitario { get; private set; }
    public int PiezasTotales { get; private set; }
    public decimal CostoPorPieza { get; private set; }

    public decimal Subtotal => Cantidad * PrecioUnitario;
    public decimal Costo => PiezasTotales * CostoPorPieza;
    public decimal Utilidad => Subtotal - Costo;
}
