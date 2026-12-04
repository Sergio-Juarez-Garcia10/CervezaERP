using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Repositorios;

internal class ProductoRepository : IProductoRepository
{
    private readonly AppDbContext _db;
    public ProductoRepository(AppDbContext db) => _db = db;

    public Task<Producto?> ObtenerPorIdAsync(long id, CancellationToken ct = default)
        => _db.Productos.Include(p => p.Presentaciones).FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<Presentacion?> ObtenerPresentacionAsync(long presentacionId, CancellationToken ct = default)
        => _db.Presentaciones.Include(p => p.Producto).FirstOrDefaultAsync(p => p.Id == presentacionId, ct);

    public async Task<IReadOnlyList<Producto>> ListarActivosAsync(CancellationToken ct = default)
        => await _db.Productos.Include(p => p.Presentaciones)
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .ToListAsync(ct);

    public async Task AgregarAsync(Producto producto, CancellationToken ct = default)
        => await _db.Productos.AddAsync(producto, ct);
}
