using Cerveza.Domain.Common;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

/// <summary>Kardex: cada entrada o salida de piezas. Positivo entra, negativo sale.</summary>
public class MovimientoInventario : EntidadBase
{
    protected MovimientoInventario() { } // EF Core

    private MovimientoInventario(
        long productoId, TipoMovimiento tipo, int piezas, decimal costoPorPieza,
        long? referenciaId, string? motivo, string? notas, DateTimeOffset? fecha, long? usuarioId)
    {
        UsuarioId = usuarioId;
        if (piezas == 0)
            throw new ReglaDeNegocioException("Un movimiento no puede tener cero piezas.");
        if (costoPorPieza < 0)
            throw new ReglaDeNegocioException("El costo no puede ser negativo.");

        ProductoId = productoId;
        Tipo = tipo;
        Piezas = piezas;
        CostoPorPieza = costoPorPieza;
        ReferenciaId = referenciaId;
        Motivo = motivo;
        Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim();
        Fecha = (fecha ?? DateTimeOffset.UtcNow).ToUniversalTime();
    }

    public long ProductoId { get; private set; }
    public DateTimeOffset Fecha { get; private set; }
    public TipoMovimiento Tipo { get; private set; }
    public int Piezas { get; private set; }
    public decimal CostoPorPieza { get; private set; }
    public long? ReferenciaId { get; private set; }
    public string? Notas { get; private set; }

    /// <summary>Por qué se perdió o ajustó (ver MotivosInventario). Nulo en compras y ventas.</summary>
    public string? Motivo { get; private set; }

    public long? UsuarioId { get; private set; }

    public static MovimientoInventario PorCompra(
        long productoId, int piezas, decimal costoPorPieza, long compraId,
        DateTimeOffset? fecha = null, long? usuarioId = null)
        => new(productoId, TipoMovimiento.Compra, Math.Abs(piezas), costoPorPieza, compraId, null, null, fecha, usuarioId);

    public static MovimientoInventario PorVenta(
        long productoId, int piezas, decimal costoPorPieza, long ventaId,
        DateTimeOffset? fecha = null, long? usuarioId = null)
        => new(productoId, TipoMovimiento.Venta, -Math.Abs(piezas), costoPorPieza, ventaId, null, null, fecha, usuarioId);

    /// <param name="piezas">Positivo si sobran piezas, negativo si faltan.</param>
    public static MovimientoInventario PorAjuste(
        long productoId, int piezas, decimal costoPorPieza, string motivo, string? notas,
        DateTimeOffset? fecha = null, long? usuarioId = null)
        => new(productoId, TipoMovimiento.Ajuste, piezas, costoPorPieza, null, motivo, notas, fecha, usuarioId);

    /// <param name="piezas">Piezas perdidas (rotas, caducadas, faltantes). Se registran como salida.</param>
    public static MovimientoInventario PorMerma(
        long productoId, int piezas, decimal costoPorPieza, string motivo, string? notas,
        DateTimeOffset? fecha = null, long? usuarioId = null)
        => new(productoId, TipoMovimiento.Merma, -Math.Abs(piezas), costoPorPieza, null, motivo, notas, fecha, usuarioId);
}
