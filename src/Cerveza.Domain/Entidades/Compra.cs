using Cerveza.Domain.Common;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

public class Compra : EntidadBase
{
    private readonly List<CompraDetalle> _detalles = new();

    protected Compra() { } // EF Core

    public Compra(DateTimeOffset? fecha = null, string? notas = null, long? usuarioId = null)
    {
        UsuarioId = usuarioId;
        Fecha = (fecha ?? DateTimeOffset.UtcNow).ToUniversalTime();
        Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim();
    }

    public DateTimeOffset Fecha { get; private set; }
    public decimal Total { get; private set; }
    public string? Notas { get; private set; }

    /// <summary>Quién registró la compra (nulo en registros anteriores a los usuarios).</summary>
    public long? UsuarioId { get; private set; }

    public IReadOnlyCollection<CompraDetalle> Detalles => _detalles;

    /// <param name="costoUnitario">Costo de UNA presentación (ej. $400 por charola).</param>
    public CompraDetalle AgregarDetalle(Presentacion presentacion, int cantidad, decimal costoUnitario)
    {
        if (!presentacion.Activo)
            throw new ReglaDeNegocioException($"La presentación '{presentacion.Nombre}' está desactivada.");
        if (!presentacion.SeCompra)
            throw new ReglaDeNegocioException($"La presentación '{presentacion.Nombre}' no está habilitada para compra.");
        if (costoUnitario < 0)
            throw new ReglaDeNegocioException("El costo no puede ser negativo.");

        var detalle = new CompraDetalle(presentacion, cantidad, costoUnitario);
        _detalles.Add(detalle);
        Total = _detalles.Sum(d => d.Subtotal);
        return detalle;
    }
}

public class CompraDetalle : EntidadBase
{
    protected CompraDetalle() { } // EF Core

    internal CompraDetalle(Presentacion presentacion, int cantidad, decimal costoUnitario)
    {
        Presentacion = presentacion;
        PresentacionId = presentacion.Id;
        Cantidad = cantidad;
        CostoUnitario = costoUnitario;
        PiezasTotales = presentacion.PiezasPara(cantidad);
        CostoPorPieza = presentacion.CostoPorPiezaDesde(costoUnitario);
    }

    public long CompraId { get; private set; }
    public long PresentacionId { get; private set; }
    public Presentacion? Presentacion { get; private set; }

    public int Cantidad { get; private set; }
    public decimal CostoUnitario { get; private set; }
    public int PiezasTotales { get; private set; }
    public decimal CostoPorPieza { get; private set; }

    public decimal Subtotal => Cantidad * CostoUnitario;
}
