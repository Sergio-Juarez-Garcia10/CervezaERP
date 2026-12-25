using Cerveza.Application.Gastos;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Tests;

public class GastoDominioTests
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 8, 18, 0, 0, TimeSpan.Zero);

    private static Gasto Crear(
        string categoria = "servicios", string descripcion = "Recibo de luz", decimal monto = 1234.567m,
        MetodoPago metodo = MetodoPago.Efectivo)
        => Gasto.Crear(Ahora, categoria, descripcion, monto, metodo, " CFE ", null, 5);

    [Fact]
    public void Crea_el_gasto_normalizando_categoria_y_redondeando_el_monto()
    {
        var gasto = Crear();

        Assert.Equal("SERVICIOS", gasto.Categoria);
        Assert.Equal(1234.57m, gasto.Monto);
        Assert.Equal("CFE", gasto.Beneficiario);
        Assert.Equal(5, gasto.UsuarioId);
        Assert.False(gasto.Anulado);
    }

    [Theory]
    [InlineData("REGALOS", "Algo", 10)]
    [InlineData("", "Algo", 10)]
    [InlineData("RENTA", "   ", 10)]
    [InlineData("RENTA", "Renta del local", 0)]
    [InlineData("RENTA", "Renta del local", -50)]
    [InlineData("RENTA", "Renta del local", 20000000)]
    public void Rechaza_datos_invalidos(string categoria, string descripcion, double monto)
    {
        Assert.Throws<ReglaDeNegocioException>(() => Crear(categoria, descripcion, (decimal)monto));
    }

    [Fact]
    public void Rechaza_un_metodo_de_pago_invalido()
    {
        Assert.Throws<ReglaDeNegocioException>(() => Crear(metodo: (MetodoPago)99));
    }

    [Fact]
    public void El_retiro_del_dueno_no_es_un_gasto_de_operacion()
    {
        Assert.True(CategoriasGasto.EsOperativa(CategoriasGasto.Renta));
        Assert.False(CategoriasGasto.EsOperativa(CategoriasGasto.RetiroDueno));
        Assert.True(CategoriasGasto.EsValida(CategoriasGasto.RetiroDueno));
    }

    [Fact]
    public void El_pago_de_una_compra_baja_la_caja_pero_no_es_un_gasto_de_operacion()
    {
        // Si contara como gasto, el costo de la mercancía se restaría dos veces: al comprarla y al venderla.
        Assert.True(CategoriasGasto.EsValida(CategoriasGasto.PagoCompra));
        Assert.False(CategoriasGasto.EsOperativa(CategoriasGasto.PagoCompra));

        var gasto = Gasto.Crear(Ahora, "pago_compra", "Pago de 3 charolas", 1200m, MetodoPago.Efectivo, "Distribuidora", null, 5);
        Assert.Equal("PAGO_COMPRA", gasto.Categoria);
    }

    [Fact]
    public void Solo_las_categorias_de_operacion_restan_a_la_utilidad()
    {
        var operativas = CategoriasGasto.Todas.Where(CategoriasGasto.EsOperativa).ToList();

        Assert.Equal(9, operativas.Count); // todas menos RETIRO_DUENO y PAGO_COMPRA
        Assert.False(operativas.Contains(CategoriasGasto.PagoCompra));
        Assert.False(operativas.Contains(CategoriasGasto.RetiroDueno));
    }

    [Fact]
    public void Anular_exige_motivo_y_solo_se_puede_una_vez()
    {
        var gasto = Crear();

        Assert.Throws<ReglaDeNegocioException>(() => gasto.Anular("  ", 5, Ahora));

        gasto.Anular("Lo capturé dos veces", 5, Ahora.AddMinutes(10));
        Assert.True(gasto.Anulado);
        Assert.Equal("Lo capturé dos veces", gasto.MotivoAnulacion);
        Assert.Equal(5, gasto.AnuladoPorUsuarioId);
        Assert.Equal(Ahora.AddMinutes(10), gasto.AnuladoEn);

        Assert.Throws<ReglaDeNegocioException>(() => gasto.Anular("Otra vez", 5, Ahora));
    }
}

public class GastosHandlersTests
{
    private readonly FakeGastoRepository _gastos = new();
    private readonly FakeCorteCajaRepository _cortes = new();
    private readonly FakeRelojNegocio _negocio = new();
    private readonly RelojPrueba _tiempo = new() { Ahora = new DateTimeOffset(2026, 12, 9, 2, 0, 0, TimeSpan.Zero) }; // 8 dic, 8:00 pm
    private readonly FakeBitacoraRepository _bitacora = new();
    private readonly FakeUsuarioActual _usuario = new() { Id = 5, NombreUsuario = "sergio", EsDueno = true };
    private readonly FakeGastosQueries _consultas = new();

    private RegistrarGastoHandler Registrar()
        => new(_gastos, _cortes, _negocio, _tiempo, _bitacora, _usuario, new FakeUnitOfWork());

    private AnularGastoHandler Anular()
        => new(_gastos, _cortes, _tiempo, _bitacora, _usuario, new FakeUnitOfWork());

    private static RegistrarGastoComando Comando(
        MetodoPago metodo = MetodoPago.Efectivo, DateTimeOffset? fecha = null, decimal monto = 350m)
        => new(fecha, "transporte", "Flete de las charolas", monto, metodo, "Don Chuy", null);

    private async Task CorteCerradoEnAsync(DateTimeOffset hasta)
        => await _cortes.AgregarAsync(CorteCaja.Crear(hasta.AddHours(-10), hasta, 500m, 0, 0m, 0m, 0m, 0m, 500m, null, null, 5));

    // ---------- Registrar ----------

    [Fact]
    public async Task Registra_un_gasto_en_efectivo_con_usuario_y_bitacora()
    {
        var resultado = await Registrar().EjecutarAsync(Comando());

        Assert.Equal("TRANSPORTE", resultado.Categoria);
        Assert.Equal(350m, resultado.Monto);
        Assert.Equal("sergio", resultado.Usuario);

        var gasto = Assert.Single(_gastos.Gastos);
        Assert.Equal(_tiempo.Ahora, gasto.Fecha);
        Assert.Equal(5, gasto.UsuarioId);
        Assert.Equal(AccionesBitacora.GastoRegistrado, Assert.Single(_bitacora.Registros).Accion);
    }

    [Fact]
    public async Task No_acepta_fechas_en_el_futuro()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Registrar().EjecutarAsync(Comando(fecha: _tiempo.Ahora.AddHours(2))));
        Assert.Empty(_gastos.Gastos);
    }

    [Fact]
    public async Task Un_gasto_en_efectivo_no_puede_ser_anterior_al_ultimo_corte()
    {
        await CorteCerradoEnAsync(_tiempo.Ahora.AddHours(-3));

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Registrar().EjecutarAsync(Comando(fecha: _tiempo.Ahora.AddHours(-5))));

        // Después del corte sí se acepta.
        await Registrar().EjecutarAsync(Comando(fecha: _tiempo.Ahora.AddHours(-1)));
        Assert.Single(_gastos.Gastos);
    }

    [Fact]
    public async Task Un_gasto_por_transferencia_si_puede_tener_fecha_anterior_al_corte()
    {
        await CorteCerradoEnAsync(_tiempo.Ahora.AddHours(-3));

        await Registrar().EjecutarAsync(Comando(MetodoPago.Transferencia, _tiempo.Ahora.AddDays(-2)));

        Assert.Single(_gastos.Gastos);
    }

    [Fact]
    public async Task Sin_cortes_previos_un_gasto_en_efectivo_de_antes_de_hoy_se_rechaza()
    {
        // El primer corte empieza al inicio del día local (8 dic, 06:00 UTC).
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Registrar().EjecutarAsync(Comando(fecha: new DateTimeOffset(2026, 12, 7, 18, 0, 0, TimeSpan.Zero))));
    }

    [Fact]
    public async Task Los_datos_invalidos_no_guardan_nada()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Registrar().EjecutarAsync(Comando(monto: 0m)));

        Assert.Empty(_gastos.Gastos);
        Assert.Empty(_bitacora.Registros);
    }

    // ---------- Anular ----------

    [Fact]
    public async Task Anula_un_gasto_del_periodo_abierto_y_queda_en_la_bitacora()
    {
        var creado = await Registrar().EjecutarAsync(Comando());

        await Anular().EjecutarAsync(new AnularGastoComando(creado.Id, "Era de otro mes"));

        var gasto = Assert.Single(_gastos.Gastos);
        Assert.True(gasto.Anulado);
        Assert.Equal("Era de otro mes", gasto.MotivoAnulacion);
        Assert.Equal(
            new[] { AccionesBitacora.GastoRegistrado, AccionesBitacora.GastoAnulado },
            _bitacora.Registros.Select(r => r.Accion).ToArray());
    }

    [Fact]
    public async Task Un_gasto_en_efectivo_ya_incluido_en_un_corte_cerrado_no_se_puede_anular()
    {
        var creado = await Registrar().EjecutarAsync(Comando());
        await CorteCerradoEnAsync(_tiempo.Ahora.AddMinutes(30)); // el corte cierra después del gasto

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Anular().EjecutarAsync(new AnularGastoComando(creado.Id, "Error")));

        Assert.False(_gastos.Gastos[0].Anulado);
    }

    [Fact]
    public async Task Un_gasto_por_transferencia_si_se_puede_anular_aunque_haya_corte()
    {
        var creado = await Registrar().EjecutarAsync(Comando(MetodoPago.Transferencia));
        await CorteCerradoEnAsync(_tiempo.Ahora.AddMinutes(30));

        await Anular().EjecutarAsync(new AnularGastoComando(creado.Id, "Capturado dos veces"));

        Assert.True(_gastos.Gastos[0].Anulado);
    }

    [Fact]
    public async Task Anular_exige_motivo_no_se_repite_y_el_gasto_debe_existir()
    {
        var creado = await Registrar().EjecutarAsync(Comando());

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Anular().EjecutarAsync(new AnularGastoComando(creado.Id, " ")));

        await Anular().EjecutarAsync(new AnularGastoComando(creado.Id, "Error"));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Anular().EjecutarAsync(new AnularGastoComando(creado.Id, "Otra vez")));

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            Anular().EjecutarAsync(new AnularGastoComando(999, "No existe")));
    }

    // ---------- Listar ----------

    [Fact]
    public async Task Por_defecto_lista_el_mes_en_curso()
    {
        var handler = new ListarGastosHandler(_consultas, _negocio);

        await handler.EjecutarAsync(new ListarGastosConsulta(null, null, null, false));

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 6, 0, 0, TimeSpan.Zero), _consultas.Desde);   // 1 dic local
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 6, 0, 0, TimeSpan.Zero), _consultas.Hasta);   // hasta el 8 dic incluido
    }

    [Fact]
    public async Task Valida_la_categoria_y_el_rango()
    {
        var handler = new ListarGastosHandler(_consultas, _negocio);

        await handler.EjecutarAsync(new ListarGastosConsulta(null, null, "renta", false));
        Assert.Equal("RENTA", _consultas.CategoriaPedida);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new ListarGastosConsulta(null, null, "REGALOS", false)));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new ListarGastosConsulta(new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 1), null, false)));
    }
}
