using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Repositorios;

internal class ExistenciaRepository : IExistenciaRepository
{
    private readonly AppDbContext _db;
    public ExistenciaRepository(AppDbContext db) => _db = db;

    public Task<Existencia?> ObtenerAsync(long productoId, CancellationToken ct = default)
        => _db.Existencias.FirstOrDefaultAsync(e => e.ProductoId == productoId, ct);

    public async Task AgregarAsync(Existencia existencia, CancellationToken ct = default)
        => await _db.Existencias.AddAsync(existencia, ct);
}
