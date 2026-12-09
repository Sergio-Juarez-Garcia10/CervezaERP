using Cerveza.Application.Abstracciones;
using Cerveza.Application.Inventario;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Inventario;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Tests;

public class MermasYAjustesTests
{
    private readonly FakeCatalogoRepository _productos = new();
    private readonly FakeExistenciaRepository _existencias = new();
    private readonly FakeMovimientoRepository _movimientos = new();
    private readonly FakeBitacoraRepository _bitacora = new();
    private readonly FakeUsuarioActual _usuario = new() { Id = 5, NombreUsuario = "sergio", EsDueno = true };

    private readonly Producto _producto;
    private readonly Presentacion _charola;
    private readonly Presentacion _pieza;

    public MermasYAjustesTests()
    {
        _producto = new Producto("Modelo Especial 355 ml lata", "Modelo");
        _charola = _producto.AgregarPresentacion("Charola", 24, null, seCompra: true, seVende: false);
        _pieza = _producto.AgregarPresentacion("Pieza", 1, 24m, seCompra: false, seVende: true);
        _productos.Sembrar(_producto);
    }

    private RegistrarMermaHandler Merma()
        => new(_productos, _existencias, _movimientos, _bitacora, _usuario, new FakeUnitOfWork());

    private RegistrarAjusteConteoHandler Ajuste()
        => new(_productos, _existencias, _movimientos, _bitacora, _usuario, new FakeUnitOfWork());

    /// <summary>Como si ya se hubieran registrado compras: hay piezas y un costo promedio.</summary>
    private async Task<Existencia> ConInventarioAsync(int piezas, decimal costo = 16.6667m)
    {
        var existencia = new Existencia(_producto.Id);
        existencia.Entrar(piezas);
        await _existencias.AgregarAsync(existencia);
        _producto.ActualizarCostoPromedio(0, piezas, costo);
        return existencia;
    }

    // ------------------------------ Mermas ------------------------------

    [Fact]
    public async Task Una_merma_baja_el_inventario_y_queda_valuada_al_costo_promedio()
    {
        var existencia = await ConInventarioAsync(72);

        var resultado = await Merma().EjecutarAsync(new RegistrarMermaComando(_pieza.Id, 3, "rota", "Se cayó la charola"));

        Assert.Equal(69, existencia.Piezas);
        Assert.Equal(-3, resultado.PiezasAfectadas);
        Assert.Equal(72, resultado.ExistenciaAnterior);
        Assert.Equal(69, resultado.ExistenciaNueva);
        Assert.Equal(-50.00m, resultado.Valor); // 3 × 16.6667 = 50.0001

        var movimiento = Assert.Single(_movimientos.Registrados);
        Assert.Equal(TipoMovimiento.Merma, movimiento.Tipo);
        Assert.Equal(-3, movimiento.Piezas);
        Assert.Equal(MotivosInventario.Rota, movimiento.Motivo);
        Assert.Equal("Se cayó la charola", movimiento.Notas);
        Assert.Equal(5, movimiento.UsuarioId);

        var registro = Assert.Single(_bitacora.Registros);
        Assert.Equal(AccionesBitacora.MermaRegistrada, registro.Accion);
    }

    [Fact]
    public async Task La_merma_por_presentacion_se_convierte_a_piezas()
    {
        var existencia = await ConInventarioAsync(72);

        var resultado = await Merma().EjecutarAsync(new RegistrarMermaComando(_charola.Id, 2, "CADUCADA", null));

        Assert.Equal(-48, resultado.PiezasAfectadas);
        Assert.Equal(24, existencia.Piezas);
    }

    [Fact]
    public async Task No_se_puede_dar_de_baja_mas_de_lo_que_hay_y_no_se_toca_nada()
    {
        var existencia = await ConInventarioAsync(10);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Merma().EjecutarAsync(new RegistrarMermaComando(_charola.Id, 1, "ROTA", null)));

        Assert.Equal(10, existencia.Piezas);
        Assert.Empty(_movimientos.Registrados);
        Assert.Empty(_bitacora.Registros);
    }

    [Fact]
    public async Task Sin_existencia_registrada_no_se_puede_dar_de_baja()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Merma().EjecutarAsync(new RegistrarMermaComando(_pieza.Id, 1, "ROTA", null)));
    }

    [Fact]
    public async Task El_motivo_debe_ser_valido()
    {
        await ConInventarioAsync(72);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Merma().EjecutarAsync(new RegistrarMermaComando(_pieza.Id, 1, "REGALO", null)));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Merma().EjecutarAsync(new RegistrarMermaComando(_pieza.Id, 1, "CONTEO_FISICO", null)));
    }

    [Fact]
    public async Task El_motivo_otro_exige_notas()
    {
        await ConInventarioAsync(72);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Merma().EjecutarAsync(new RegistrarMermaComando(_pieza.Id, 1, "OTRO", "  ")));

        await Merma().EjecutarAsync(new RegistrarMermaComando(_pieza.Id, 1, "OTRO", "Muestra para un cliente"));
        Assert.Single(_movimientos.Registrados);
    }

    [Fact]
    public async Task La_cantidad_debe_ser_mayor_a_cero_y_la_presentacion_existir()
    {
        await ConInventarioAsync(72);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Merma().EjecutarAsync(new RegistrarMermaComando(_pieza.Id, 0, "ROTA", null)));
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            Merma().EjecutarAsync(new RegistrarMermaComando(999, 1, "ROTA", null)));
    }

    // ------------------------------ Ajustes por conteo ------------------------------

    [Fact]
    public async Task Un_conteo_menor_registra_un_faltante()
    {
        var existencia = await ConInventarioAsync(72);

        var resultado = await Ajuste().EjecutarAsync(
            new RegistrarAjusteConteoComando(_producto.Id, 66, "Falta un six-pack, no se sabe dónde"));

        Assert.Equal(66, existencia.Piezas);
        Assert.Equal(-6, resultado.PiezasAfectadas);
        Assert.Equal(-100.00m, resultado.Valor);

        var movimiento = Assert.Single(_movimientos.Registrados);
        Assert.Equal(TipoMovimiento.Ajuste, movimiento.Tipo);
        Assert.Equal(-6, movimiento.Piezas);
        Assert.Equal(MotivosInventario.ConteoFisico, movimiento.Motivo);
        Assert.Equal(5, movimiento.UsuarioId);
        Assert.Equal(AccionesBitacora.AjusteInventario, Assert.Single(_bitacora.Registros).Accion);
    }

    [Fact]
    public async Task Un_conteo_mayor_registra_un_sobrante_sin_cambiar_el_costo_promedio()
    {
        var existencia = await ConInventarioAsync(72);
        var costoAntes = _producto.CostoPromedioPieza;

        var resultado = await Ajuste().EjecutarAsync(
            new RegistrarAjusteConteoComando(_producto.Id, 75, "Había latas en la bodega"));

        Assert.Equal(75, existencia.Piezas);
        Assert.Equal(3, resultado.PiezasAfectadas);
        Assert.Equal(costoAntes, _producto.CostoPromedioPieza);
        Assert.Equal(3, Assert.Single(_movimientos.Registrados).Piezas);
    }

    [Fact]
    public async Task Si_el_conteo_coincide_no_hay_nada_que_ajustar()
    {
        await ConInventarioAsync(72);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Ajuste().EjecutarAsync(new RegistrarAjusteConteoComando(_producto.Id, 72, "Todo bien")));
        Assert.Empty(_movimientos.Registrados);
    }

    [Fact]
    public async Task El_ajuste_exige_explicar_la_diferencia()
    {
        var existencia = await ConInventarioAsync(72);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Ajuste().EjecutarAsync(new RegistrarAjusteConteoComando(_producto.Id, 60, null)));
        Assert.Equal(72, existencia.Piezas);
    }

    [Fact]
    public async Task El_conteo_no_puede_ser_negativo()
    {
        await ConInventarioAsync(72);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Ajuste().EjecutarAsync(new RegistrarAjusteConteoComando(_producto.Id, -1, "Error")));
    }

    [Fact]
    public async Task No_se_dan_de_alta_existencias_de_un_producto_sin_costo()
    {
        // Producto nuevo, sin compras: el costo promedio es 0 y una "alta" por ajuste inflaría las utilidades.
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Ajuste().EjecutarAsync(new RegistrarAjusteConteoComando(_producto.Id, 10, "Inventario inicial")));
    }

    [Fact]
    public async Task Crea_la_fila_de_existencia_si_el_producto_ya_tiene_costo_pero_no_existencia()
    {
        _producto.ActualizarCostoPromedio(0, 24, 17m); // tuvo compras, pero aún no hay fila de existencia

        var resultado = await Ajuste().EjecutarAsync(
            new RegistrarAjusteConteoComando(_producto.Id, 24, "Conteo inicial"));

        Assert.Equal(24, resultado.ExistenciaNueva);
        Assert.Equal(24, (await _existencias.ObtenerAsync(_producto.Id))!.Piezas);
    }

    [Fact]
    public async Task Ajustar_un_producto_inexistente_lanza_no_encontrado()
    {
        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            Ajuste().EjecutarAsync(new RegistrarAjusteConteoComando(999, 5, "X")));
    }
}

public class ListarMovimientosHandlerTests
{
    private sealed class RelojDelNegocioFijo : IRelojNegocio
    {
        public DateOnly Hoy() => new(2026, 12, 8);

        public (DateTimeOffset DesdeUtc, DateTimeOffset HastaUtc) RangoDelDia(DateOnly fecha)
        {
            var desde = new DateTimeOffset(fecha.Year, fecha.Month, fecha.Day, 6, 0, 0, TimeSpan.Zero);
            return (desde, desde.AddDays(1));
        }
    }

    private sealed class ConsultasEspia : IMovimientosQueries
    {
        public DateTimeOffset? Desde { get; private set; }
        public DateTimeOffset? Hasta { get; private set; }
        public TipoMovimiento? Tipo { get; private set; }
        public int? Limite { get; private set; }

        public Task<IReadOnlyList<MovimientoConsulta>> ListarAsync(
            DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, TipoMovimiento? tipo, long? productoId, int limite,
            CancellationToken ct = default)
        {
            Desde = desdeUtc;
            Hasta = hastaUtc;
            Tipo = tipo;
            Limite = limite;
            return Task.FromResult<IReadOnlyList<MovimientoConsulta>>(Array.Empty<MovimientoConsulta>());
        }
    }

    [Fact]
    public async Task Por_defecto_consulta_los_ultimos_30_dias_incluyendo_hoy()
    {
        var consultas = new ConsultasEspia();
        var handler = new ListarMovimientosHandler(consultas, new RelojDelNegocioFijo());

        await handler.EjecutarAsync(new ListarMovimientosConsulta(null, null, TipoMovimiento.Merma, null));

        Assert.Equal(new DateTimeOffset(2026, 11, 8, 6, 0, 0, TimeSpan.Zero), consultas.Desde);
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 6, 0, 0, TimeSpan.Zero), consultas.Hasta);
        Assert.Equal(TipoMovimiento.Merma, consultas.Tipo);
    }

    [Fact]
    public async Task El_limite_no_pasa_del_maximo()
    {
        var consultas = new ConsultasEspia();
        var handler = new ListarMovimientosHandler(consultas, new RelojDelNegocioFijo());

        await handler.EjecutarAsync(new ListarMovimientosConsulta(null, null, null, null, Limite: 100000));

        Assert.Equal(500, consultas.Limite);
    }

    [Fact]
    public async Task Rechaza_un_rango_invertido()
    {
        var handler = new ListarMovimientosHandler(new ConsultasEspia(), new RelojDelNegocioFijo());

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new ListarMovimientosConsulta(new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 1), null, null)));
    }
}
