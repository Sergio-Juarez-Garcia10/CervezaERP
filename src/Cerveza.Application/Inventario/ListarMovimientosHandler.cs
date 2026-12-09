using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Application.Inventario;

/// <param name="Desde">Día local de inicio. Si es nulo, hace 30 días.</param>
/// <param name="Hasta">Día local final (incluido). Si es nulo, hoy.</param>
public sealed record ListarMovimientosConsulta(
    DateOnly? Desde,
    DateOnly? Hasta,
    TipoMovimiento? Tipo,
    long? ProductoId,
    int Limite = 200);

public interface IListarMovimientosHandler
{
    Task<IReadOnlyList<MovimientoConsulta>> EjecutarAsync(ListarMovimientosConsulta consulta, CancellationToken ct = default);
}

public sealed class ListarMovimientosHandler : IListarMovimientosHandler
{
    private const int LimiteMaximo = 500;

    private readonly IMovimientosQueries _consultas;
    private readonly IRelojNegocio _reloj;

    public ListarMovimientosHandler(IMovimientosQueries consultas, IRelojNegocio reloj)
    {
        _consultas = consultas;
        _reloj = reloj;
    }

    public Task<IReadOnlyList<MovimientoConsulta>> EjecutarAsync(
        ListarMovimientosConsulta consulta, CancellationToken ct = default)
    {
        var hasta = consulta.Hasta ?? _reloj.Hoy();
        var desde = consulta.Desde ?? hasta.AddDays(-30);

        if (desde > hasta)
            throw new ReglaDeNegocioException("La fecha inicial no puede ser posterior a la final.");

        var (desdeUtc, _) = _reloj.RangoDelDia(desde);
        var (_, hastaUtc) = _reloj.RangoDelDia(hasta);
        var limite = Math.Clamp(consulta.Limite, 1, LimiteMaximo);

        return _consultas.ListarAsync(desdeUtc, hastaUtc, consulta.Tipo, consulta.ProductoId, limite, ct);
    }
}
