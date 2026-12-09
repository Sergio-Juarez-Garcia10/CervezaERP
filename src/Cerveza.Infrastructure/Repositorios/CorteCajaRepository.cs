using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;

namespace Cerveza.Infrastructure.Repositorios;

internal class CorteCajaRepository : ICorteCajaRepository
{
    private readonly AppDbContext _db;
    public CorteCajaRepository(AppDbContext db) => _db = db;

    public Task<CorteCaja?> ObtenerUltimoAsync(CancellationToken ct = default)
        => _db.CortesCaja.AsNoTracking().OrderByDescending(c => c.Hasta).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<CorteCaja>> ListarAsync(int limite, CancellationToken ct = default)
        => await _db.CortesCaja.AsNoTracking().OrderByDescending(c => c.Hasta).Take(limite).ToListAsync(ct);

    public async Task AgregarAsync(CorteCaja corte, CancellationToken ct = default)
        => await _db.CortesCaja.AddAsync(corte, ct);
}
