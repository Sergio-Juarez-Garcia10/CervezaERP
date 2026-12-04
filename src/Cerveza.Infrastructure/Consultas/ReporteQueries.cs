using Cerveza.Application.Abstracciones;
using Cerveza.Application.Reportes.UtilidadDiaria;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Consultas;

internal class ReporteQueries : IReporteQueries
{
    private readonly AppDbContext _db;
    public ReporteQueries(AppDbContext db) => _db = db;

    public async Task<ResumenPeriodo> ObtenerResumenAsync(
        DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default)
    {
        // PostgreSQL (timestamptz) solo acepta fechas con desfase UTC.
        desdeUtc = desdeUtc.ToUniversalTime();
        hastaUtc = hastaUtc.ToUniversalTime();

        var ventas = await _db.Ventas.AsNoTracking()
            .Where(v => v.Fecha >= desdeUtc && v.Fecha < hastaUtc)
            .Select(v => new
            {
                v.MetodoPago,
                v.Total,
                Detalles = v.Detalles
                    .Select(d => new { d.PresentacionId, d.Cantidad, d.PrecioUnitario, d.PiezasTotales, d.CostoPorPieza })
                    .ToList()
            })
            .ToListAsync(ct);

        var detalles = ventas.SelectMany(v => v.Detalles).ToList();
        var presentacionIds = detalles.Select(d => d.PresentacionId).Distinct().ToList();

        var nombres = await _db.Presentaciones.AsNoTracking()
            .Where(p => presentacionIds.Contains(p.Id))
            .Select(p => new { p.Id, Presentacion = p.Nombre, Producto = p.Producto!.Nombre })
            .ToDictionaryAsync(p => p.Id, ct);

        var porMetodoPago = ventas
            .GroupBy(v => v.MetodoPago)
            .Select(g => new VentaPorMetodoPago(g.Key, g.Count(), Redondear(g.Sum(v => v.Total))))
            .OrderBy(x => x.MetodoPago)
            .ToList();

        var porPresentacion = detalles
            .GroupBy(d => d.PresentacionId)
            .Select(g =>
            {
                var nombre = nombres[g.Key];
                var total = g.Sum(d => d.Cantidad * d.PrecioUnitario);
                var costo = g.Sum(d => d.PiezasTotales * d.CostoPorPieza);

                return new VentaPorPresentacion(
                    nombre.Producto,
                    nombre.Presentacion,
                    g.Sum(d => d.Cantidad),
                    g.Sum(d => d.PiezasTotales),
                    Redondear(total),
                    Redondear(total - costo));
            })
            .OrderByDescending(x => x.Total)
            .ToList();

        var totalCompras = await _db.Compras.AsNoTracking()
            .Where(c => c.Fecha >= desdeUtc && c.Fecha < hastaUtc)
            .SumAsync(c => c.Total, ct);

        return new ResumenPeriodo(
            ventas.Count,
            Redondear(ventas.Sum(v => v.Total)),
            Redondear(detalles.Sum(d => d.PiezasTotales * d.CostoPorPieza)),
            Redondear(totalCompras),
            porMetodoPago,
            porPresentacion);
    }

    private static decimal Redondear(decimal valor) => decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
}
