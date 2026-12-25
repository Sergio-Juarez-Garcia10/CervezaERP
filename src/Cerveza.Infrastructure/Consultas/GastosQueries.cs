using Cerveza.Application.Abstracciones;
using Cerveza.Application.Gastos;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Consultas;

internal class GastosQueries : IGastosQueries
{
    private readonly AppDbContext _db;
    public GastosQueries(AppDbContext db) => _db = db;

    public async Task<decimal> TotalEfectivoAsync(DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default)
    {
        // PostgreSQL (timestamptz) solo acepta fechas con desfase UTC.
        desdeUtc = desdeUtc.ToUniversalTime();
        hastaUtc = hastaUtc.ToUniversalTime();

        return await _db.Gastos.AsNoTracking()
            .Where(g => !g.Anulado && g.MetodoPago == MetodoPago.Efectivo && g.Fecha >= desdeUtc && g.Fecha < hastaUtc)
            .SumAsync(g => g.Monto, ct);
    }

    public async Task<decimal> TotalOperativoAsync(DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default)
    {
        desdeUtc = desdeUtc.ToUniversalTime();
        hastaUtc = hastaUtc.ToUniversalTime();

        return await _db.Gastos.AsNoTracking()
            .Where(g => !g.Anulado
                && g.Categoria != CategoriasGasto.RetiroDueno
                && g.Categoria != CategoriasGasto.PagoCompra
                && g.Fecha >= desdeUtc && g.Fecha < hastaUtc)
            .SumAsync(g => g.Monto, ct);
    }

    public async Task<IReadOnlyList<GastoResumen>> ListarAsync(
        DateTimeOffset desdeUtc,
        DateTimeOffset hastaUtc,
        string? categoria,
        bool incluirAnulados,
        int limite,
        CancellationToken ct = default)
    {
        desdeUtc = desdeUtc.ToUniversalTime();
        hastaUtc = hastaUtc.ToUniversalTime();

        var consulta = _db.Gastos.AsNoTracking().Where(g => g.Fecha >= desdeUtc && g.Fecha < hastaUtc);

        if (categoria is not null)
            consulta = consulta.Where(g => g.Categoria == categoria);
        if (!incluirAnulados)
            consulta = consulta.Where(g => !g.Anulado);

        var gastos = await consulta
            .OrderByDescending(g => g.Fecha)
            .ThenByDescending(g => g.Id)
            .Take(limite)
            .ToListAsync(ct);

        var usuarioIds = gastos.Where(g => g.UsuarioId != null).Select(g => g.UsuarioId!.Value).Distinct().ToList();
        var usuarios = await _db.Usuarios.AsNoTracking()
            .Where(u => usuarioIds.Contains(u.Id))
            .Select(u => new { u.Id, u.NombreCompleto })
            .ToDictionaryAsync(u => u.Id, u => u.NombreCompleto, ct);

        return gastos
            .Select(g => GastoResumen.De(g, g.UsuarioId is null ? null : usuarios.GetValueOrDefault(g.UsuarioId.Value)))
            .ToList();
    }
}
