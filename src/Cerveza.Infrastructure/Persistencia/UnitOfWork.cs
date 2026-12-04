using Cerveza.Application.Abstracciones;

namespace Cerveza.Infrastructure.Persistencia;

internal class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _db;
    public UnitOfWork(AppDbContext db) => _db = db;

    public Task<int> GuardarCambiosAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);

    public async Task EjecutarEnTransaccionAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default)
    {
        await using var transaccion = await _db.Database.BeginTransactionAsync(ct);
        await operacion(ct);
        await transaccion.CommitAsync(ct); // si hubo excepción, al salir sin Commit se revierte
    }
}
