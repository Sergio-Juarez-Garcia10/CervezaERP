using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Application.Gastos;

/// <param name="Desde">Día local de inicio. Si es nulo, el primer día del mes actual.</param>
/// <param name="Hasta">Día local final (incluido). Si es nulo, hoy.</param>
public sealed record ListarGastosConsulta(
    DateOnly? Desde,
    DateOnly? Hasta,
    string? Categoria,
    bool IncluirAnulados,
    int Limite = 300);

public interface IListarGastosHandler
{
    Task<IReadOnlyList<GastoResumen>> EjecutarAsync(ListarGastosConsulta consulta, CancellationToken ct = default);
}

public sealed class ListarGastosHandler : IListarGastosHandler
{
    private const int LimiteMaximo = 1000;

    private readonly IGastosQueries _consultas;
    private readonly IRelojNegocio _reloj;

    public ListarGastosHandler(IGastosQueries consultas, IRelojNegocio reloj)
    {
        _consultas = consultas;
        _reloj = reloj;
    }

    public Task<IReadOnlyList<GastoResumen>> EjecutarAsync(ListarGastosConsulta consulta, CancellationToken ct = default)
    {
        var hoy = _reloj.Hoy();
        var hasta = consulta.Hasta ?? hoy;
        var desde = consulta.Desde ?? new DateOnly(hasta.Year, hasta.Month, 1);

        if (desde > hasta)
            throw new ReglaDeNegocioException("La fecha inicial no puede ser posterior a la final.");

        var categoria = string.IsNullOrWhiteSpace(consulta.Categoria) ? null : consulta.Categoria.Trim().ToUpperInvariant();
        if (categoria is not null && !CategoriasGasto.EsValida(categoria))
            throw new ReglaDeNegocioException("La categoría no es válida.");

        var (desdeUtc, _) = _reloj.RangoDelDia(desde);
        var (_, hastaUtc) = _reloj.RangoDelDia(hasta);

        return _consultas.ListarAsync(
            desdeUtc, hastaUtc, categoria, consulta.IncluirAnulados, Math.Clamp(consulta.Limite, 1, LimiteMaximo), ct);
    }
}
