using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Application.Caja;

public interface IObtenerCortePreliminarHandler
{
    Task<CortePreliminar> EjecutarAsync(CancellationToken ct = default);
}

/// <summary>Calcula lo vendido desde el último corte hasta este momento, para que el dueño cuente el efectivo contra eso.</summary>
public sealed class ObtenerCortePreliminarHandler : IObtenerCortePreliminarHandler
{
    private readonly ICorteCajaRepository _cortes;
    private readonly IReporteQueries _reporte;
    private readonly IGastosQueries _gastos;
    private readonly IRelojNegocio _reloj;
    private readonly TimeProvider _tiempo;

    public ObtenerCortePreliminarHandler(
        ICorteCajaRepository cortes, IReporteQueries reporte, IGastosQueries gastos, IRelojNegocio reloj, TimeProvider tiempo)
    {
        _cortes = cortes;
        _reporte = reporte;
        _gastos = gastos;
        _reloj = reloj;
        _tiempo = tiempo;
    }

    public async Task<CortePreliminar> EjecutarAsync(CancellationToken ct = default)
    {
        var periodo = await CalculoCorte.ObtenerPeriodoAbiertoAsync(_cortes, _reloj, ct);
        var hasta = CalculoCorte.RedondearAMilisegundos(_tiempo.GetUtcNow());

        if (hasta <= periodo.DesdeUtc)
            throw new ReglaDeNegocioException("Acabas de hacer un corte. Espera un momento antes de hacer otro.");

        var resumen = await _reporte.ObtenerResumenAsync(periodo.DesdeUtc, hasta, ct);
        var gastosEfectivo = await _gastos.TotalEfectivoAsync(periodo.DesdeUtc, hasta, ct);

        return new CortePreliminar(
            periodo.DesdeUtc,
            hasta,
            periodo.CorteAnterior is null,
            periodo.CorteAnterior?.FondoSiguiente,
            resumen.NumeroVentas,
            CalculoCorte.TotalPorMetodo(resumen, MetodoPago.Efectivo),
            CalculoCorte.TotalPorMetodo(resumen, MetodoPago.Transferencia),
            CalculoCorte.TotalPorMetodo(resumen, MetodoPago.Tarjeta),
            resumen.TotalVendido,
            gastosEfectivo);
    }
}
