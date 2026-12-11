using Cerveza.Application.Abstracciones;
using Cerveza.Application.Reportes.UtilidadDiaria;
using Cerveza.Application.Tiempo;
using Cerveza.Domain.Enums;

namespace Cerveza.Tests;

public class RelojNegocioTests
{
    // Zona fija UTC-6 (centro de México, sin horario de verano) para que la prueba no dependa del sistema operativo.
    private static readonly TimeZoneInfo CentroMexico =
        TimeZoneInfo.CreateCustomTimeZone("prueba-centro", TimeSpan.FromHours(-6), "Centro", "Centro");

    private sealed class RelojFijo : TimeProvider
    {
        private readonly DateTimeOffset _ahora;
        public RelojFijo(DateTimeOffset ahora) => _ahora = ahora;
        public override DateTimeOffset GetUtcNow() => _ahora;
    }

    [Fact]
    public void El_dia_local_empieza_a_las_6_am_UTC()
    {
        var reloj = new RelojNegocio(CentroMexico);

        var (desde, hasta) = reloj.RangoDelDia(new DateOnly(2026, 12, 4));

        Assert.Equal(new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero), desde);
        Assert.Equal(new DateTimeOffset(2026, 12, 5, 6, 0, 0, TimeSpan.Zero), hasta);
    }

    [Fact]
    public void Hoy_usa_la_fecha_local_aunque_en_UTC_ya_sea_el_dia_siguiente()
    {
        // 03:00 UTC del 5 de diciembre = 9:00 pm del 4 de diciembre en el centro de México.
        var reloj = new RelojNegocio(CentroMexico, new RelojFijo(new DateTimeOffset(2026, 12, 5, 3, 0, 0, TimeSpan.Zero)));

        Assert.Equal(new DateOnly(2026, 12, 4), reloj.Hoy());
    }
}

public class ObtenerReporteUtilidadDiariaHandlerTests
{
    private sealed class FakeReloj : IRelojNegocio
    {
        public DateOnly Hoy() => new(2026, 12, 4);

        public (DateTimeOffset DesdeUtc, DateTimeOffset HastaUtc) RangoDelDia(DateOnly fecha)
        {
            var desde = new DateTimeOffset(fecha.Year, fecha.Month, fecha.Day, 6, 0, 0, TimeSpan.Zero);
            return (desde, desde.AddDays(1));
        }
    }

    private sealed class FakeReporteQueries : IReporteQueries
    {
        private readonly ResumenPeriodo _resumen;
        public FakeReporteQueries(ResumenPeriodo resumen) => _resumen = resumen;

        public DateTimeOffset? DesdeRecibido { get; private set; }

        public Task<ResumenPeriodo> ObtenerResumenAsync(
            DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default)
        {
            DesdeRecibido = desdeUtc;
            return Task.FromResult(_resumen);
        }
    }

    private static ResumenPeriodo Resumen(decimal vendido, decimal costo) => new(
        NumeroVentas: 2,
        TotalVendido: vendido,
        CostoVentas: costo,
        TotalCompras: 1200m,
        PorMetodoPago: new[] { new VentaPorMetodoPago(MetodoPago.Efectivo, 2, vendido) },
        PorPresentacion: Array.Empty<VentaPorPresentacion>());

    [Fact]
    public async Task Calcula_utilidad_y_margen()
    {
        var handler = new ObtenerReporteUtilidadDiariaHandler(
            new FakeReporteQueries(Resumen(vendido: 188m, costo: 133.34m)), new FakeGastosQueries { Operativo = 20.16m }, new FakeReloj());

        var reporte = await handler.EjecutarAsync(new DateOnly(2026, 12, 3));

        Assert.Equal(new DateOnly(2026, 12, 3), reporte.Fecha);
        Assert.Equal(54.66m, reporte.Utilidad);
        Assert.Equal(29.07m, reporte.MargenPorcentaje); // 54.66 / 188 = 29.07 %
        Assert.Equal(1200m, reporte.TotalCompras);
        Assert.Equal(20.16m, reporte.GastosOperativos);
        Assert.Equal(34.50m, reporte.UtilidadNeta); // 54.66 - 20.16
    }

    [Fact]
    public async Task Sin_ventas_el_margen_es_cero()
    {
        var handler = new ObtenerReporteUtilidadDiariaHandler(
            new FakeReporteQueries(Resumen(vendido: 0m, costo: 0m)), new FakeGastosQueries(), new FakeReloj());

        var reporte = await handler.EjecutarAsync(null);

        Assert.Equal(0m, reporte.Utilidad);
        Assert.Equal(0m, reporte.MargenPorcentaje);
    }

    [Fact]
    public async Task Sin_fecha_usa_hoy_y_consulta_el_rango_de_ese_dia()
    {
        var consultas = new FakeReporteQueries(Resumen(0m, 0m));
        var handler = new ObtenerReporteUtilidadDiariaHandler(consultas, new FakeGastosQueries(), new FakeReloj());

        var reporte = await handler.EjecutarAsync(null);

        Assert.Equal(new DateOnly(2026, 12, 4), reporte.Fecha);
        Assert.Equal(new DateTimeOffset(2026, 12, 4, 6, 0, 0, TimeSpan.Zero), consultas.DesdeRecibido);
    }
}
