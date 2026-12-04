using Cerveza.Application.Reportes.UtilidadDiaria;

namespace Cerveza.Application.Abstracciones;

public interface IReporteQueries
{
    /// <param name="desdeUtc">Incluido.</param>
    /// <param name="hastaUtc">Excluido.</param>
    Task<ResumenPeriodo> ObtenerResumenAsync(
        DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default);
}
