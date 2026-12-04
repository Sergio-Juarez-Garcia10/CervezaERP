using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;

namespace Cerveza.Tests;

public class ProductoTests
{
    [Fact]
    public void Primera_compra_deja_el_costo_de_la_compra()
    {
        var producto = new Producto("Modelo Especial 355 ml lata");

        producto.ActualizarCostoPromedio(piezasEnExistencia: 0, piezasCompradas: 72, costoPorPiezaCompra: 16.6667m);

        Assert.Equal(16.6667m, producto.CostoPromedioPieza);
    }

    [Fact]
    public void Costo_promedio_se_pondera_con_la_existencia()
    {
        var producto = new Producto("Modelo Especial 355 ml lata");
        producto.ActualizarCostoPromedio(0, 10, 16.00m);   // 10 piezas a $16

        producto.ActualizarCostoPromedio(10, 10, 18.00m);  // 10 piezas a $18

        Assert.Equal(17.0000m, producto.CostoPromedioPieza);
    }

    [Fact]
    public void No_permite_dos_presentaciones_con_el_mismo_nombre()
    {
        var producto = new Producto("Modelo Especial 355 ml lata");
        producto.AgregarPresentacion("Charola", 24, null, true, false);

        Assert.Throws<ReglaDeNegocioException>(() =>
            producto.AgregarPresentacion("charola", 24, null, true, false));
    }
}

public class ExistenciaTests
{
    [Fact]
    public void No_permite_sacar_mas_piezas_de_las_que_hay()
    {
        var existencia = new Existencia(1);
        existencia.Entrar(10);

        Assert.Throws<ReglaDeNegocioException>(() => existencia.Salir(11));
    }
}

public class VentaTests
{
    [Fact]
    public void Utilidad_de_un_six_pack_es_40_pesos()
    {
        var producto = new Producto("Modelo Especial 355 ml lata");
        var sixPack = producto.AgregarPresentacion("Six-pack", 6, 140m, false, true);
        var venta = new Venta();

        venta.AgregarDetalle(sixPack, cantidad: 1, costoPorPieza: 16.6667m);

        Assert.Equal(140m, venta.Total);
        Assert.Equal(39.9998m, venta.Utilidad); // 140 - (6 * 16.6667)
    }
}
