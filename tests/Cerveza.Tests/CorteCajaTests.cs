using Cerveza.Application.Caja;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Tests;

public class CorteCajaDominioTests
{
    private static readonly DateTimeOffset Desde = new(2026, 12, 8, 6, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Hasta = Desde.AddHours(14);

    private static CorteCaja Crear(
        decimal fondo = 500m, decimal efectivo = 1000m, decimal retiros = 300m,
        decimal contado = 1200m, decimal? fondoSiguiente = null, string? notas = null)
        => CorteCaja.Crear(Desde, Hasta, fondo, 12, efectivo, 300m, 0m, retiros, contado, fondoSiguiente, notas, 5);

    [Fact]
    public void Calcula_el_efectivo_esperado_y_la_diferencia()
    {
        var corte = Crear();

        Assert.Equal(1200m, corte.EfectivoEsperado); // 500 + 1000 - 300
        Assert.Equal(0m, corte.Diferencia);
        Assert.Equal(1300m, corte.TotalVendido);     // efectivo + transferencia
        Assert.Equal(5, corte.UsuarioId);
    }

    [Fact]
    public void Un_faltante_o_sobrante_exige_notas()
    {
        Assert.Throws<ReglaDeNegocioException>(() => Crear(contado: 1150m));
        Assert.Throws<ReglaDeNegocioException>(() => Crear(contado: 1250m, notas: "  "));

        var faltante = Crear(contado: 1150m, notas: "Se dio mal un cambio");
        Assert.Equal(-50m, faltante.Diferencia);

        var sobrante = Crear(contado: 1210m, notas: "Un cliente dejó propina");
        Assert.Equal(10m, sobrante.Diferencia);
    }

    [Fact]
    public void El_fondo_siguiente_por_defecto_es_todo_lo_contado_y_no_puede_pasarse()
    {
        Assert.Equal(1200m, Crear().FondoSiguiente);
        Assert.Equal(500m, Crear(fondoSiguiente: 500m).FondoSiguiente);

        Assert.Throws<ReglaDeNegocioException>(() => Crear(fondoSiguiente: 1300m));
        Assert.Throws<ReglaDeNegocioException>(() => Crear(fondoSiguiente: -1m));
    }

    [Fact]
    public void Los_retiros_no_pueden_ser_mayores_al_efectivo_disponible()
    {
        // Disponible: 500 + 1000 = 1500
        Assert.Throws<ReglaDeNegocioException>(() => Crear(retiros: 1600m, contado: 0m));
        Assert.Throws<ReglaDeNegocioException>(() => Crear(retiros: -1m));
    }

    [Fact]
    public void Rechaza_importes_negativos_y_periodos_al_reves()
    {
        Assert.Throws<ReglaDeNegocioException>(() => Crear(fondo: -1m));
        Assert.Throws<ReglaDeNegocioException>(() => Crear(contado: -1m, notas: "x"));
        Assert.Throws<ReglaDeNegocioException>(() =>
            CorteCaja.Crear(Hasta, Desde, 500m, 0, 0m, 0m, 0m, 0m, 500m, null, null, 5));
    }
}

public class CorteCajaHandlersTests
{
    private readonly FakeCorteCajaRepository _cortes = new();
    private readonly FakeResumenVentas _ventas = new();
    private readonly FakeGastosQueries _gastos = new();
    private readonly FakeRelojNegocio _negocio = new();
    private readonly RelojPrueba _tiempo = new() { Ahora = new DateTimeOffset(2026, 12, 9, 2, 0, 0, TimeSpan.Zero) }; // 8 dic, 8:00 pm
    private readonly FakeBitacoraRepository _bitacora = new();
    private readonly FakeUsuarioActual _usuario = new() { Id = 5, NombreUsuario = "sergio", EsDueno = true };
    private readonly FakeUsuarioRepository _usuarios = new();

    private ObtenerCortePreliminarHandler Preliminar() => new(_cortes, _ventas, _gastos, _negocio, _tiempo);

    private RegistrarCorteHandler Registrar()
        => new(_cortes, _ventas, _gastos, _negocio, _tiempo, _bitacora, _usuario, new FakeUnitOfWork());

    public CorteCajaHandlersTests()
    {
        _ventas.NumeroVentas = 12;
        _ventas.Efectivo = 1000m;
        _ventas.Transferencia = 300m;
    }

    // ---------- Preliminar ----------

    [Fact]
    public async Task Sin_cortes_previos_el_periodo_empieza_al_inicio_del_dia_local()
    {
        var preliminar = await Preliminar().EjecutarAsync();

        Assert.True(preliminar.EsPrimerCorte);
        Assert.Null(preliminar.FondoInicial);
        Assert.Equal(new DateTimeOffset(2026, 12, 8, 6, 0, 0, TimeSpan.Zero), preliminar.DesdeUtc);
        Assert.Equal(_tiempo.Ahora, preliminar.HastaUtc);
        Assert.Equal(1000m, preliminar.VentasEfectivo);
        Assert.Equal(300m, preliminar.VentasTransferencia);
        Assert.Equal(0m, preliminar.VentasTarjeta);
        Assert.Equal(1300m, preliminar.TotalVendido);
    }

    [Fact]
    public async Task Despues_de_un_corte_el_periodo_empieza_donde_termino_el_anterior_con_su_fondo()
    {
        await Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, 500m, 1500m, 400m, null));
        _tiempo.Ahora = _tiempo.Ahora.AddHours(3);

        var preliminar = await Preliminar().EjecutarAsync();

        Assert.False(preliminar.EsPrimerCorte);
        Assert.Equal(400m, preliminar.FondoInicial);
        Assert.Equal(new DateTimeOffset(2026, 12, 9, 2, 0, 0, TimeSpan.Zero), preliminar.DesdeUtc);
    }

    [Fact]
    public async Task No_se_puede_pedir_otro_corte_en_el_mismo_instante()
    {
        await Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, 500m, 1500m, null, null));

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() => Preliminar().EjecutarAsync());
    }

    [Fact]
    public async Task El_preliminar_incluye_los_gastos_en_efectivo_del_periodo()
    {
        _gastos.Efectivo = 275m;

        var preliminar = await Preliminar().EjecutarAsync();

        Assert.Equal(275m, preliminar.GastosEfectivo);
        Assert.Equal(preliminar.DesdeUtc, _gastos.Desde);
        Assert.Equal(preliminar.HastaUtc, _gastos.Hasta);
    }

    // ---------- Registrar ----------

    [Fact]
    public async Task El_primer_corte_exige_indicar_el_fondo_inicial()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, null, 1500m, null, null)));

        Assert.Empty(_cortes.Cortes);
    }

    [Fact]
    public async Task Registra_el_corte_con_el_rango_ventas_diferencia_y_usuario()
    {
        _gastos.Efectivo = 300m; // gastos pagados en efectivo en el periodo (antes se capturaban a mano como "retiros")
        var resultado = await Registrar().EjecutarAsync(
            new RegistrarCorteComando(_tiempo.Ahora, 500m, 1450m, 500m, "Se pagó la compra de charolas"));

        Assert.Equal(new DateTimeOffset(2026, 12, 8, 6, 0, 0, TimeSpan.Zero), _ventas.Desde);
        Assert.Equal(_tiempo.Ahora, _ventas.Hasta);

        Assert.Equal(300m, resultado.Retiros);
        Assert.Equal(1200m, resultado.EfectivoEsperado);  // 500 + 1000 - 300
        Assert.Equal(1450m, resultado.EfectivoContado);
        Assert.Equal(250m, resultado.Diferencia);         // sobrante
        Assert.Equal(12, resultado.NumeroVentas);
        Assert.Equal(1300m, resultado.TotalVendido);
        Assert.Equal("sergio", resultado.Usuario);

        var corte = Assert.Single(_cortes.Cortes);
        Assert.Equal(5, corte.UsuarioId);
        Assert.Equal(AccionesBitacora.CorteCaja, Assert.Single(_bitacora.Registros).Accion);
    }

    [Fact]
    public async Task Una_diferencia_sin_notas_no_se_puede_guardar()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, 500m, 1000m, null, null)));

        Assert.Empty(_cortes.Cortes);
        Assert.Empty(_bitacora.Registros);
    }

    [Fact]
    public async Task Despues_del_primero_el_fondo_inicial_es_el_que_dejo_el_corte_anterior()
    {
        await Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, 500m, 1500m, 600m, null));
        _tiempo.Ahora = _tiempo.Ahora.AddHours(4);
        _ventas.Efectivo = 200m;

        // Aunque el cliente mande otro fondo inicial (800), se usa el del corte anterior (600).
        var segundo = await Registrar().EjecutarAsync(
            new RegistrarCorteComando(_tiempo.Ahora, 800m, 800m, null, null));

        Assert.Equal(600m, segundo.FondoInicial);
        Assert.Equal(800m, segundo.EfectivoEsperado); // 600 + 200
        Assert.Equal(0m, segundo.Diferencia);
    }

    [Fact]
    public async Task Los_cortes_son_contiguos_sin_huecos_ni_traslapes()
    {
        var primero = await Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, 500m, 1500m, null, null));
        _tiempo.Ahora = _tiempo.Ahora.AddHours(2);
        _ventas.Efectivo = 0m; // en estas dos horas no hubo ventas en efectivo
        var segundo = await Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, null, 1500m, null, null));

        Assert.Equal(primero.HastaUtc, segundo.DesdeUtc);
    }

    [Fact]
    public async Task No_acepta_una_hora_futura_ni_un_periodo_ya_cortado()
    {
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora.AddHours(1), 500m, 1500m, null, null)));

        await Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, 500m, 1500m, null, null));
        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora.AddMinutes(-30), null, 1500m, null, null)));
    }

    // ---------- Listar ----------

    [Fact]
    public async Task El_historial_muestra_el_nombre_de_quien_hizo_cada_corte()
    {
        var ana = _usuarios.Sembrar(new Usuario("ana", "Ana López", "hash", Cerveza.Domain.Enums.RolUsuario.Dueno));
        _usuario.Id = ana.Id;
        _usuario.NombreUsuario = "ana";
        await Registrar().EjecutarAsync(new RegistrarCorteComando(_tiempo.Ahora, 500m, 1500m, null, null));

        var lista = await new ListarCortesHandler(_cortes, _usuarios).EjecutarAsync();

        Assert.Equal("Ana López", Assert.Single(lista).Usuario);
    }
}
