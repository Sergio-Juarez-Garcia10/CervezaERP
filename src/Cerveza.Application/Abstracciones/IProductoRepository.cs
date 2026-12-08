using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface IProductoRepository
{
    Task<Producto?> ObtenerPorIdAsync(long id, CancellationToken ct = default);
    Task<Presentacion?> ObtenerPresentacionAsync(long presentacionId, CancellationToken ct = default);

    /// <summary>El producto dueño de la presentación, con TODAS sus presentaciones cargadas.</summary>
    Task<Producto?> ObtenerPorPresentacionIdAsync(long presentacionId, CancellationToken ct = default);

    /// <summary>¿Ya hay un producto con ese nombre (sin distinguir mayúsculas)?</summary>
    /// <param name="excluirProductoId">Para editar: ignora al propio producto.</param>
    Task<bool> ExisteNombreAsync(string nombre, long? excluirProductoId = null, CancellationToken ct = default);
    Task<IReadOnlyList<Producto>> ListarActivosAsync(CancellationToken ct = default);
    Task AgregarAsync(Producto producto, CancellationToken ct = default);
}
