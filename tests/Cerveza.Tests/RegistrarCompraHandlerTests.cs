using Cerveza.Application.Abstracciones;
using Cerveza.Application.Compras.RegistrarCompra;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Tests;

public class RegistrarCompraHandlerTests
{
    private const long CharolaId = 1;
    private const long SixPackId = 2;

    private readonly Producto _producto = new("Modelo Especial 355 ml lata");
    private readonly FakeProductoRepository _productos;
    private readonly FakeExistenciaRepository _existencias = new();
    private readonly FakeCompraRepository _compras = new();
    private readonly FakeMovimientoRepository _movimientos = new();
    private readonly RegistrarCompraHandler _handler;

    public RegistrarCompraHandlerTests()
    {
        var charola = _producto.AgregarPresentacion("Charola", 24, null, seCompra: true, seVende: false);
        var sixPack = _producto.AgregarPresentacion("Six-pack", 6, 140m, seCompra: false, seVende: true);

        _productos = new FakeProductoRepository(
            new Dictionary<long, Presentacion> { [CharolaId] = charola, [SixPackId] = sixPack });

        _handler = new RegistrarCompraHandler(
            _productos, _existencias, _compras, _movimientos, new FakeUnitOfWork());
    }

    private static RegistrarCompraComando Comando(params DetalleCompraComando[] detalles)
        => new(null, null, detalles);

    [Fact]
    public async Task Tres_charolas_a_400_dejan_72_piezas_a_16_6667()
    {
        var resultado = await _handler.EjecutarAsync(Comando(new DetalleCompraComando(CharolaId, 3, 400m)));

        Assert.Equal(1200m, resultado.Total);
        var linea = Assert.Single(resultado.Detalles);
        Assert.Equal(72, linea.PiezasAgregadas);
        Assert.Equal(72, linea.ExistenciaNueva);
        Assert.Equal(16.6667m, linea.CostoPromedioNuevo);

        var movimiento = Assert.Single(_movimientos.Registrados);
        Assert.Equal(TipoMovimiento.Compra, movimiento.Tipo);
        Assert.Equal(72, movimiento.Piezas);
    }

    [Fact]
    public async Task Segunda_compra_calcula_el_costo_promedio_ponderado()
    {
        await _handler.EjecutarAsync(Comando(new DetalleCompraComando(CharolaId, 3, 400m)));   // 72 piezas a 16.6667

        var resultado = await _handler.EjecutarAsync(Comando(new DetalleCompraComando(CharolaId, 2, 450m))); // 48 piezas a 18.75

        var linea = Assert.Single(resultado.Detalles);
        Assert.Equal(120, linea.ExistenciaNueva);
        Assert.Equal(17.5000m, linea.CostoPromedioNuevo);
    }

    [Fact]
    public async Task Presentacion_inexistente_lanza_no_encontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            _handler.EjecutarAsync(Comando(new DetalleCompraComando(999, 1, 400m))));
    }

    [Fact]
    public async Task Presentacion_que_no_se_compra_lanza_regla_de_negocio()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(Comando(new DetalleCompraComando(SixPackId, 1, 100m))));
    }

    [Fact]
    public async Task Compra_sin_detalles_lanza_regla_de_negocio()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(Comando()));
    }

    // ---------- Dobles de prueba en memoria ----------

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> GuardarCambiosAsync(CancellationToken ct = default) => Task.FromResult(0);

        public Task EjecutarEnTransaccionAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default)
            => operacion(ct);
    }

    private sealed class FakeProductoRepository : IProductoRepository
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

    private sealed class FakeExistenciaRepository : IExistenciaRepository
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

    private sealed class FakeCompraRepository : ICompraRepository
    {
        public List<Compra> Registradas { get; } = new();

        public Task AgregarAsync(Compra compra, CancellationToken ct = default)
        {
            Registradas.Add(compra);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeMovimientoRepository : IMovimientoInventarioRepository
    {
        public List<MovimientoInventario> Registrados { get; } = new();

        public Task AgregarAsync(MovimientoInventario movimiento, CancellationToken ct = default)
        {
            Registrados.Add(movimiento);
            return Task.CompletedTask;
        }
    }
}
