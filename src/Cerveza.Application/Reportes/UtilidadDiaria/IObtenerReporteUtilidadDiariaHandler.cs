namespace Cerveza.Application.Reportes.UtilidadDiaria;

public interface IObtenerReporteUtilidadDiariaHandler
{
    /// <param name="fecha">Día local del negocio. Si es nulo, se usa hoy.</param>
    Task<ReporteUtilidadDiaria> EjecutarAsync(DateOnly? fecha, CancellationToken ct = default);
}
