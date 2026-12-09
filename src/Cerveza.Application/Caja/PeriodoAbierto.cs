using Cerveza.Application.Abstracciones;
using Cerveza.Application.Reportes.UtilidadDiaria;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;

namespace Cerveza.Application.Caja;

/// <summary>El periodo que todavía no se ha cortado y las ventas que trae.</summary>
internal sealed record PeriodoAbierto(CorteCaja? CorteAnterior, DateTimeOffset DesdeUtc);

internal static class CalculoCorte
{
    /// <summary>
    /// El periodo abierto empieza donde terminó el corte anterior. Si nunca se ha hecho un corte,
    /// empieza al inicio del día de hoy (hora del negocio).
    /// </summary>
    public static async Task<PeriodoAbierto> ObtenerPeriodoAbiertoAsync(
        ICorteCajaRepository cortes, IRelojNegocio reloj, CancellationToken ct)
    {
        var anterior = await cortes.ObtenerUltimoAsync(ct);
        var desde = anterior?.Hasta ?? reloj.RangoDelDia(reloj.Hoy()).DesdeUtc;
        return new PeriodoAbierto(anterior, desde);
    }

    public static decimal TotalPorMetodo(ResumenPeriodo resumen, MetodoPago metodo)
        => resumen.PorMetodoPago.Where(m => m.MetodoPago == metodo).Sum(m => m.Total);

    /// <summary>Quita los microsegundos sobrantes para que la fecha viaje y se guarde idéntica.</summary>
    public static DateTimeOffset RedondearAMilisegundos(DateTimeOffset fecha)
    {
        var utc = fecha.ToUniversalTime();
        return new DateTimeOffset(utc.Ticks - utc.Ticks % TimeSpan.TicksPerMillisecond, TimeSpan.Zero);
    }
}
