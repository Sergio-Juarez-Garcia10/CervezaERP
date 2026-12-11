using Cerveza.Domain.Common;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Domain.Entidades;

/// <summary>
/// Cierre de caja. Cubre desde el cierre del corte anterior hasta <see cref="Hasta"/>, sin huecos ni traslapes,
/// así que ninguna venta se cuenta dos veces ni se queda sin contar.
/// </summary>
public class CorteCaja : EntidadBase
{
    protected CorteCaja() { } // EF Core; la creación pasa por Crear

    public DateTimeOffset Desde { get; private set; }
    public DateTimeOffset Hasta { get; private set; }

    /// <summary>Efectivo con el que empezó la caja en este periodo.</summary>
    public decimal FondoInicial { get; private set; }

    public int NumeroVentas { get; private set; }
    public decimal VentasEfectivo { get; private set; }
    public decimal VentasTransferencia { get; private set; }
    public decimal VentasTarjeta { get; private set; }

    /// <summary>Gastos y retiros pagados en efectivo durante el periodo: lo que salió de la caja.</summary>
    public decimal Retiros { get; private set; }

    /// <summary>Fondo inicial + ventas en efectivo − retiros.</summary>
    public decimal EfectivoEsperado { get; private set; }

    public decimal EfectivoContado { get; private set; }

    /// <summary>Contado − esperado: negativo es faltante, positivo es sobrante.</summary>
    public decimal Diferencia { get; private set; }

    /// <summary>Efectivo que se queda en la caja para empezar el siguiente periodo.</summary>
    public decimal FondoSiguiente { get; private set; }

    public string? Notas { get; private set; }
    public long? UsuarioId { get; private set; }

    public decimal TotalVendido => VentasEfectivo + VentasTransferencia + VentasTarjeta;

    public static CorteCaja Crear(
        DateTimeOffset desde,
        DateTimeOffset hasta,
        decimal fondoInicial,
        int numeroVentas,
        decimal ventasEfectivo,
        decimal ventasTransferencia,
        decimal ventasTarjeta,
        decimal retiros,
        decimal efectivoContado,
        decimal? fondoSiguiente,
        string? notas,
        long? usuarioId)
    {
        if (hasta <= desde)
            throw new ReglaDeNegocioException("El corte debe terminar después de donde empieza.");
        if (numeroVentas < 0 || ventasEfectivo < 0 || ventasTransferencia < 0 || ventasTarjeta < 0)
            throw new ReglaDeNegocioException("Las ventas del periodo no son válidas.");
        if (fondoInicial < 0)
            throw new ReglaDeNegocioException("El fondo inicial no puede ser negativo.");
        if (retiros < 0)
            throw new ReglaDeNegocioException("Los retiros no pueden ser negativos.");
        if (efectivoContado < 0)
            throw new ReglaDeNegocioException("El efectivo contado no puede ser negativo.");

        var notasLimpias = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim();
        if (notasLimpias is { Length: > 500 })
            throw new ReglaDeNegocioException("Las notas no pueden pasar de 500 caracteres.");

        var esperado = Redondear(fondoInicial + ventasEfectivo - retiros);
        if (esperado < 0)
            throw new ReglaDeNegocioException(
                $"Los gastos y retiros en efectivo (${retiros:0.00}) son mayores al efectivo disponible (${fondoInicial + ventasEfectivo:0.00}). Revisa los gastos del periodo.");

        var contado = Redondear(efectivoContado);
        var diferencia = contado - esperado;
        if (diferencia != 0 && notasLimpias is null)
            throw new ReglaDeNegocioException(
                $"Hay una diferencia de ${diferencia:0.00}. Explícala en las notas para poder cerrar el corte.");

        var siguiente = Redondear(fondoSiguiente ?? contado);
        if (siguiente < 0 || siguiente > contado)
            throw new ReglaDeNegocioException("El fondo para el siguiente corte no puede ser mayor al efectivo contado.");

        return new CorteCaja
        {
            Desde = desde.ToUniversalTime(),
            Hasta = hasta.ToUniversalTime(),
            FondoInicial = Redondear(fondoInicial),
            NumeroVentas = numeroVentas,
            VentasEfectivo = Redondear(ventasEfectivo),
            VentasTransferencia = Redondear(ventasTransferencia),
            VentasTarjeta = Redondear(ventasTarjeta),
            Retiros = Redondear(retiros),
            EfectivoEsperado = esperado,
            EfectivoContado = contado,
            Diferencia = diferencia,
            FondoSiguiente = siguiente,
            Notas = notasLimpias,
            UsuarioId = usuarioId
        };
    }

    private static decimal Redondear(decimal valor) => decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
}
