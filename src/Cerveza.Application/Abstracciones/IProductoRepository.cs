using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface IProductoRepository
{
    Task<Producto?> ObtenerPorIdAsync(long id, CancellationToken ct = default);
    Task<Presentacion?> ObtenerPresentacionAsync(long presentacionId, CancellationToken ct = default);
    Task<IReadOnlyList<Producto>> ListarActivosAsync(CancellationToken ct = default);
    Task AgregarAsync(Producto producto, CancellationToken ct = default);
}
