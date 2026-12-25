using Cerveza.Application.Gastos;

namespace Cerveza.Application.Abstracciones;

/// <summary>Lado de lectura de gastos. Nunca incluye gastos anulados en los totales.</summary>
public interface IGastosQueries
{
    /// <summary>Gastos y retiros pagados en efectivo (todas las categorías): lo que baja el efectivo de la caja.</summary>
    Task<decimal> TotalEfectivoAsync(DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default);

    /// <summary>Gastos de operación (cualquier método de pago, sin retiros del dueño ni pagos de compras): lo que resta a la utilidad.</summary>
    Task<decimal> TotalOperativoAsync(DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default);

    Task<IReadOnlyList<GastoResumen>> ListarAsync(
        DateTimeOffset desdeUtc,
        DateTimeOffset hastaUtc,
        string? categoria,
        bool incluirAnulados,
        int limite,
        CancellationToken ct = default);
}
