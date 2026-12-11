using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface IGastoRepository
{
    Task<Gasto?> ObtenerPorIdAsync(long id, CancellationToken ct = default);
    Task AgregarAsync(Gasto gasto, CancellationToken ct = default);
}
