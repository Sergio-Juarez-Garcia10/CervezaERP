using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;

namespace Cerveza.Tests;

// Dobles de prueba en memoria, compartidos por las pruebas de los casos de uso.

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public Task<int> GuardarCambiosAsync(CancellationToken ct = default) => Task.FromResult(0);

    public Task EjecutarEnTransaccionAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default)
        => operacion(ct);
}

internal sealed class FakeProductoRepository : IProductoRepository
{
    private readonly Dictionary<long, Presentacion> _presentaciones;
    public FakeProductoRepository(Dictionary<long, Presentacion> presentaciones) => _presentaciones = presentaciones;

    public Task<Presentacion?> ObtenerPresentacionAsync(long presentacionId, CancellationToken ct = default)
        => Task.FromResult(_presentaciones.GetValueOrDefault(presentacionId));

    public Task<Producto?> ObtenerPorIdAsync(long id, CancellationToken ct = default)
        => Task.FromResult<Producto?>(null);

    public Task<IReadOnlyList<Producto>> ListarActivosAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Producto>>(Array.Empty<Producto>());

    public Task AgregarAsync(Producto producto, CancellationToken ct = default) => Task.CompletedTask;
}

internal sealed class FakeExistenciaRepository : IExistenciaRepository
{
    private readonly Dictionary<long, Existencia> _almacen = new();

    public Task<Existencia?> ObtenerAsync(long productoId, CancellationToken ct = default)
        => Task.FromResult(_almacen.GetValueOrDefault(productoId));

    public Task AgregarAsync(Existencia existencia, CancellationToken ct = default)
    {
        _almacen[existencia.ProductoId] = existencia;
        return Task.CompletedTask;
    }
}

internal sealed class FakeCompraRepository : ICompraRepository
{
    public List<Compra> Registradas { get; } = new();

    public Task AgregarAsync(Compra compra, CancellationToken ct = default)
    {
        Registradas.Add(compra);
        return Task.CompletedTask;
    }
}

internal sealed class FakeVentaRepository : IVentaRepository
{
    public List<Venta> Registradas { get; } = new();

    public Task AgregarAsync(Venta venta, CancellationToken ct = default)
    {
        Registradas.Add(venta);
        return Task.CompletedTask;
    }
}

internal sealed class FakeMovimientoRepository : IMovimientoInventarioRepository
{
    public List<MovimientoInventario> Registrados { get; } = new();

    public Task AgregarAsync(MovimientoInventario movimiento, CancellationToken ct = default)
    {
        Registrados.Add(movimiento);
        return Task.CompletedTask;
    }
}
