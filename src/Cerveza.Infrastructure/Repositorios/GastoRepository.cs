using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Repositorios;

internal class GastoRepository : IGastoRepository
{
    private readonly AppDbContext _db;
    public GastoRepository(AppDbContext db) => _db = db;

    public Task<Gasto?> ObtenerPorIdAsync(long id, CancellationToken ct = default)
        => _db.Gastos.FirstOrDefaultAsync(g => g.Id == id, ct);

    public async Task AgregarAsync(Gasto gasto, CancellationToken ct = default)
        => await _db.Gastos.AddAsync(gasto, ct);
}
