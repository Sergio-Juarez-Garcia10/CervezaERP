using Cerveza.Application.Inventario;
using Cerveza.Domain.Enums;

namespace Cerveza.Application.Abstracciones;

public interface IMovimientosQueries
{
    /// <param name="desdeUtc">Incluido.</param>
    /// <param name="hastaUtc">Excluido.</param>
    /// <returns>Los más recientes primero, hasta <paramref name="limite"/> filas.</returns>
    Task<IReadOnlyList<MovimientoConsulta>> ListarAsync(
        DateTimeOffset desdeUtc,
        DateTimeOffset hastaUtc,
        TipoMovimiento? tipo,
        long? productoId,
        int limite,
        CancellationToken ct = default);
}
