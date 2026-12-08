using Cerveza.Application.Ventas.RegistrarVenta;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Tests;

public class RegistrarVentaHandlerTests
{
    private const long CharolaId = 1;
    private const long SixPackId = 2;
    private const long PiezaId = 3;

    private readonly Producto _producto = new("Modelo Especial 355 ml lata");
    private readonly FakeExistenciaRepository _existencias = new();
    private readonly FakeVentaRepository _ventas = new();
    private readonly FakeMovimientoRepository _movimientos = new();
    private readonly FakeUsuarioActual _usuario = new() { Id = 9, NombreUsuario = "beto" };
    private readonly RegistrarVentaHandler _handler;

    public RegistrarVentaHandlerTests()
    {
        var charola = _producto.AgregarPresentacion("Charola", 24, null, seCompra: true, seVende: false);
        var sixPack = _producto.AgregarPresentacion("Six-pack", 6, 140m, seCompra: false, seVende: true);
        var pieza = _producto.AgregarPresentacion("Pieza", 1, 24m, seCompra: false, seVende: true);

        var productos = new FakeProductoRepository(new Dictionary<long, Presentacion>
        {
            [CharolaId] = charola,
            [SixPackId] = sixPack,
            [PiezaId] = pieza
        });

        _handler = new RegistrarVentaHandler(
            productos, _existencias, _ventas, _movimientos, new FakeUnitOfWork(), _usuario);
    }

    /// <summary>Deja el producto con inventario y costo promedio, como si ya se hubieran hecho compras.</summary>
    private async Task<Existencia> PrepararInventarioAsync(int piezas, decimal costoPorPieza = 16.6667m)
    {
        var existencia = new Existencia(_producto.Id);
        existencia.Entrar(piezas);
        await _existencias.AgregarAsync(existencia);
        _producto.ActualizarCostoPromedio(0, piezas, costoPorPieza);
        return existencia;
    }

    private static RegistrarVentaComando Comando(params DetalleVentaComando[] detalles)
        => new(MetodoPago.Efectivo, null, null, detalles);

    [Fact]
    public async Task Un_six_pack_descuenta_6_piezas_y_deja_utilidad()
    {
        var existencia = await PrepararInventarioAsync(72);

        var resultado = await _handler.EjecutarAsync(Comando(new DetalleVentaComando(SixPackId, 1)));

        Assert.Equal(140m, resultado.Total);
        Assert.Equal(39.9998m, resultado.Utilidad); // 140 - (6 * 16.6667)
        var linea = Assert.Single(resultado.Detalles);
        Assert.Equal(6, linea.PiezasVendidas);
        Assert.Equal(66, linea.ExistenciaRestante);
        Assert.Equal(66, existencia.Piezas);

        var movimiento = Assert.Single(_movimientos.Registrados);
        Assert.Equal(TipoMovimiento.Venta, movimiento.Tipo);
        Assert.Equal(-6, movimiento.Piezas);
    }

    [Fact]
    public async Task La_venta_y_sus_movimientos_guardan_quien_la_registro()
    {
        await PrepararInventarioAsync(72);

        await _handler.EjecutarAsync(Comando(new DetalleVentaComando(SixPackId, 1)));

        Assert.Equal(9, Assert.Single(_ventas.Registradas).UsuarioId);
        Assert.Equal(9, Assert.Single(_movimientos.Registrados).UsuarioId);
    }

    [Fact]
    public async Task Tres_piezas_sueltas_a_24_pesos()
    {
        await PrepararInventarioAsync(72);

        var resultado = await _handler.EjecutarAsync(Comando(new DetalleVentaComando(PiezaId, 3)));

        Assert.Equal(72m, resultado.Total);
        Assert.Equal(21.9999m, resultado.Utilidad); // 72 - (3 * 16.6667)
    }

    [Fact]
    public async Task Se_puede_vender_a_un_precio_distinto_al_de_lista()
    {
        await PrepararInventarioAsync(72);

        var resultado = await _handler.EjecutarAsync(Comando(new DetalleVentaComando(SixPackId, 1, 130m)));

        Assert.Equal(130m, resultado.Total);
    }

    [Fact]
    public async Task Suma_las_piezas_de_todas_las_lineas_del_mismo_producto_antes_de_validar()
    {
        // Un six-pack (6) + 5 piezas sueltas = 11 piezas, pero solo hay 10.
        var existencia = await PrepararInventarioAsync(10);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(Comando(
                new DetalleVentaComando(SixPackId, 1),
                new DetalleVentaComando(PiezaId, 5))));

        Assert.Equal(10, existencia.Piezas);       // no se tocó el inventario
        Assert.Empty(_ventas.Registradas);
        Assert.Empty(_movimientos.Registrados);
    }

    [Fact]
    public async Task Sin_inventario_no_se_puede_vender()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(Comando(new DetalleVentaComando(SixPackId, 1))));
    }

    [Fact]
    public async Task Presentacion_que_no_se_vende_lanza_regla_de_negocio()
    {
        await PrepararInventarioAsync(72);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(Comando(new DetalleVentaComando(CharolaId, 1))));
    }

    [Fact]
    public async Task Presentacion_inexistente_lanza_no_encontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            _handler.EjecutarAsync(Comando(new DetalleVentaComando(999, 1))));
    }

    [Fact]
    public async Task Venta_sin_detalles_lanza_regla_de_negocio()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            _handler.EjecutarAsync(Comando()));
    }
}
