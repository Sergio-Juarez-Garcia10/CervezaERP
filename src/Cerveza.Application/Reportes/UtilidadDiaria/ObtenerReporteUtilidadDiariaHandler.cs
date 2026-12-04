using Cerveza.Application.Abstracciones;

namespace Cerveza.Application.Reportes.UtilidadDiaria;

/// <summary>
/// Utilidad del día = lo vendido menos el costo de lo vendido (costo promedio vigente al momento de cada venta).
/// Las compras del día se muestran aparte: son inversión en inventario, no un gasto del día.
/// </summary>
public sealed class ObtenerReporteUtilidadDiariaHandler : IObtenerReporteUtilidadDiariaHandler
{
    private readonly IReporteQueries _consultas;
    private readonly IRelojNegocio _reloj;

    public ObtenerReporteUtilidadDiariaHandler(IReporteQueries consultas, IRelojNegocio reloj)
    {
        _consultas = consultas;
        _reloj = reloj;
    }

    public async Task<ReporteUtilidadDiaria> EjecutarAsync(DateOnly? fecha, CancellationToken ct = default)
    {
        var dia = fecha ?? _reloj.Hoy();
        var (desdeUtc, hastaUtc) = _reloj.RangoDelDia(dia);

        var resumen = await _consultas.ObtenerResumenAsync(desdeUtc, hastaUtc, ct);

        var utilidad = resumen.TotalVendido - resumen.CostoVentas;
        var margen = resumen.TotalVendido == 0
            ? 0m
            : decimal.Round(utilidad / resumen.TotalVendido * 100m, 2, MidpointRounding.AwayFromZero);

        return new ReporteUtilidadDiaria(
            dia, resumen.NumeroVentas, resumen.TotalVendido, resumen.CostoVentas,
            utilidad, margen, resumen.TotalCompras, resumen.PorMetodoPago, resumen.PorPresentacion);
    }
}
