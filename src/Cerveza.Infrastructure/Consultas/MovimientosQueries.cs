using Cerveza.Application.Abstracciones;
using Cerveza.Application.Inventario;
using Cerveza.Domain.Enums;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Consultas;

internal class MovimientosQueries : IMovimientosQueries
{
    private readonly AppDbContext _db;
    public MovimientosQueries(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<MovimientoConsulta>> ListarAsync(
        DateTimeOffset desdeUtc,
        DateTimeOffset hastaUtc,
        TipoMovimiento? tipo,
        long? productoId,
        int limite,
        CancellationToken ct = default)
    {
        // PostgreSQL (timestamptz) solo acepta fechas con desfase UTC.
        desdeUtc = desdeUtc.ToUniversalTime();
        hastaUtc = hastaUtc.ToUniversalTime();

        var consulta = _db.MovimientosInventario.AsNoTracking()
            .Where(m => m.Fecha >= desdeUtc && m.Fecha < hastaUtc);

        if (tipo is not null)
            consulta = consulta.Where(m => m.Tipo == tipo.Value);
        if (productoId is not null)
            consulta = consulta.Where(m => m.ProductoId == productoId.Value);

        var filas = await consulta
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.Id)
            .Take(limite)
            .Select(m => new
            {
                m.Id, m.Fecha, m.ProductoId, m.Tipo, m.Motivo, m.Piezas, m.CostoPorPieza, m.Notas, m.UsuarioId
            })
            .ToListAsync(ct);

        var productoIds = filas.Select(f => f.ProductoId).Distinct().ToList();
        var productos = await _db.Productos.AsNoTracking()
            .Where(p => productoIds.Contains(p.Id))
            .Select(p => new { p.Id, p.Nombre })
            .ToDictionaryAsync(p => p.Id, p => p.Nombre, ct);

        var usuarioIds = filas.Where(f => f.UsuarioId != null).Select(f => f.UsuarioId!.Value).Distinct().ToList();
        var usuarios = await _db.Usuarios.AsNoTracking()
            .Where(u => usuarioIds.Contains(u.Id))
            .Select(u => new { u.Id, u.NombreCompleto })
            .ToDictionaryAsync(u => u.Id, u => u.NombreCompleto, ct);

        return filas.Select(f => new MovimientoConsulta(
            f.Id,
            f.Fecha,
            f.ProductoId,
            productos.GetValueOrDefault(f.ProductoId, "(producto eliminado)"),
            f.Tipo,
            f.Motivo,
            f.Piezas,
            f.CostoPorPieza,
            decimal.Round(f.Piezas * f.CostoPorPieza, 2, MidpointRounding.AwayFromZero),
            f.Notas,
            f.UsuarioId is null ? null : usuarios.GetValueOrDefault(f.UsuarioId.Value))).ToList();
    }
}
