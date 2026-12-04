using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Infrastructure.Persistencia;

namespace Cerveza.Infrastructure.Repositorios;

internal class CompraRepository : ICompraRepository
{
    private readonly AppDbContext _db;
    public CompraRepository(AppDbContext db) => _db = db;

    public async Task AgregarAsync(Compra compra, CancellationToken ct = default)
        => await _db.Compras.AddAsync(compra, ct);
}

internal class VentaRepository : IVentaRepository
{
    private readonly AppDbContext _db;
    public VentaRepository(AppDbContext db) => _db = db;

    public async Task AgregarAsync(Venta venta, CancellationToken ct = default)
        => await _db.Ventas.AddAsync(venta, ct);
}

internal class MovimientoInventarioRepository : IMovimientoInventarioRepository
{
    private readonly AppDbContext _db;
    public MovimientoInventarioRepository(AppDbContext db) => _db = db;

    public async Task AgregarAsync(MovimientoInventario movimiento, CancellationToken ct = default)
        => await _db.MovimientosInventario.AddAsync(movimiento, ct);
}
