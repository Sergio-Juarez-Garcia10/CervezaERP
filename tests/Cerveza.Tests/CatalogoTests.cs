using Cerveza.Application.Catalogo;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Tests;

public class CatalogoDominioTests
{
    private static Producto ProductoConPresentaciones()
    {
        var p = new Producto("Modelo Especial 355 ml lata", "Modelo");
        p.AgregarPresentacion("Charola", 24, null, seCompra: true, seVende: false);
        p.AgregarPresentacion("Six-pack", 6, 140m, seCompra: false, seVende: true);
        return p.ConIds(); // la base de datos asigna los Ids al guardar
    }

    [Fact]
    public void Una_presentacion_que_se_vende_necesita_precio()
    {
        var producto = new Producto("Corona");
        Assert.Throws<ReglaDeNegocioException>(() => producto.AgregarPresentacion("Pieza", 1, null, false, true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-6)]
    public void Las_piezas_deben_ser_mayores_a_cero(int piezas)
    {
        var producto = new Producto("Corona");
        Assert.Throws<ReglaDeNegocioException>(() => producto.AgregarPresentacion("Raro", piezas, 10m, false, true));
    }

    [Fact]
    public void Actualizar_una_presentacion_cambia_precio_y_uso_pero_no_las_piezas()
    {
        var producto = ProductoConPresentaciones();
        var sixPack = producto.Presentaciones.First(p => p.Nombre == "Six-pack");

        producto.ActualizarPresentacion(sixPack.Id, "Six pack", 150m, seCompra: true, seVende: true);

        Assert.Equal("Six pack", sixPack.Nombre);
        Assert.Equal(150m, sixPack.PrecioVenta);
        Assert.True(sixPack.SeCompra);
        Assert.Equal(6, sixPack.Piezas);
    }

    [Fact]
    public void Un_nombre_repetido_se_rechaza_sin_dejar_la_presentacion_a_medias()
    {
        var producto = ProductoConPresentaciones();
        var sixPack = producto.Presentaciones.First(p => p.Nombre == "Six-pack");

        Assert.Throws<ReglaDeNegocioException>(() =>
            producto.ActualizarPresentacion(sixPack.Id, " charola ", 999m, true, true));

        Assert.Equal("Six-pack", sixPack.Nombre);
        Assert.Equal(140m, sixPack.PrecioVenta);
    }

    [Fact]
    public void Una_presentacion_que_no_es_del_producto_lanza_no_encontrado()
    {
        var producto = ProductoConPresentaciones();

        Assert.Throws<RecursoNoEncontradoException>(() =>
            producto.ActualizarPresentacion(999, "X", 1m, true, true));
        Assert.Throws<RecursoNoEncontradoException>(() =>
            producto.CambiarEstadoPresentacion(999, false));
    }

    [Fact]
    public void Una_presentacion_desactivada_no_se_puede_vender_ni_comprar()
    {
        var producto = ProductoConPresentaciones();
        var sixPack = producto.Presentaciones.First(p => p.Nombre == "Six-pack");
        var charola = producto.Presentaciones.First(p => p.Nombre == "Charola");

        producto.CambiarEstadoPresentacion(sixPack.Id, false);
        producto.CambiarEstadoPresentacion(charola.Id, false);

        Assert.Throws<ReglaDeNegocioException>(() => new Venta().AgregarDetalle(sixPack, 1, 16m));
        Assert.Throws<ReglaDeNegocioException>(() => new Compra().AgregarDetalle(charola, 1, 400m));

        producto.CambiarEstadoPresentacion(sixPack.Id, true);
        new Venta().AgregarDetalle(sixPack, 1, 16m);
    }

    [Fact]
    public void Actualizar_los_datos_del_producto_valida_el_nombre()
    {
        var producto = ProductoConPresentaciones();

        producto.ActualizarDatos("  Modelo Especial  ", "  ");
        Assert.Equal("Modelo Especial", producto.Nombre);
        Assert.Null(producto.Marca);

        Assert.Throws<ReglaDeNegocioException>(() => producto.ActualizarDatos("   ", null));
    }
}

public class CatalogoHandlersTests
{
    private readonly FakeCatalogoRepository _productos = new();
    private readonly FakeBitacoraRepository _bitacora = new();
    private readonly FakeUsuarioActual _usuario = new() { Id = 1, NombreUsuario = "sergio", EsDueno = true };
    private readonly FakeUnitOfWork _unidad = new();

    private Producto Sembrar()
    {
        var p = new Producto("Modelo Especial 355 ml lata", "Modelo");
        p.AgregarPresentacion("Charola", 24, null, seCompra: true, seVende: false);
        p.AgregarPresentacion("Six-pack", 6, 140m, seCompra: false, seVende: true);
        p.AgregarPresentacion("Pieza", 1, 24m, seCompra: false, seVende: true);
        return _productos.Sembrar(p);
    }

    private static PresentacionNueva Pieza(decimal? precio = 20m) => new("Pieza", 1, precio, false, true);

    // ----- Crear producto -----
    [Fact]
    public async Task Crea_un_producto_con_sus_presentaciones_y_deja_bitacora()
    {
        var handler = new CrearProductoHandler(_productos, _bitacora, _usuario, _unidad);

        var id = await handler.EjecutarAsync(new CrearProductoComando("Corona Extra 355 ml lata", "Corona", new[]
        {
            new PresentacionNueva("Charola", 24, null, true, false),
            new PresentacionNueva("Six-pack", 6, 135m, false, true),
            Pieza(23m)
        }));

        var producto = Assert.Single(_productos.Productos);
        Assert.Equal(id, producto.Id);
        Assert.Equal(3, producto.Presentaciones.Count);
        var registro = Assert.Single(_bitacora.Registros);
        Assert.Equal(AccionesBitacora.ProductoCreado, registro.Accion);
        Assert.Equal(1, registro.UsuarioId);
    }

    [Fact]
    public async Task No_crea_un_producto_sin_presentaciones()
    {
        var handler = new CrearProductoHandler(_productos, _bitacora, _usuario, _unidad);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new CrearProductoComando("Corona", null, Array.Empty<PresentacionNueva>())));
        Assert.Empty(_productos.Productos);
    }

    [Fact]
    public async Task No_crea_un_producto_con_un_nombre_ya_usado_sin_importar_mayusculas()
    {
        Sembrar();
        var handler = new CrearProductoHandler(_productos, _bitacora, _usuario, _unidad);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new CrearProductoComando(
                "  MODELO especial 355 ML lata ", null, new[] { Pieza() })));
        Assert.Single(_productos.Productos);
    }

    [Fact]
    public async Task No_crea_el_producto_si_una_presentacion_es_invalida()
    {
        var handler = new CrearProductoHandler(_productos, _bitacora, _usuario, _unidad);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new CrearProductoComando("Victoria", null, new[] { Pieza(precio: null) })));
        Assert.Empty(_productos.Productos);
    }

    // ----- Agregar presentación -----
    [Fact]
    public async Task Agrega_una_presentacion_nueva_a_un_producto()
    {
        var producto = Sembrar();
        var handler = new AgregarPresentacionHandler(_productos, _bitacora, _usuario, _unidad);

        await handler.EjecutarAsync(new AgregarPresentacionComando(
            producto.Id, new PresentacionNueva("Caja 12", 12, 270m, true, true)));

        Assert.Equal(4, producto.Presentaciones.Count);
        Assert.Equal(AccionesBitacora.PresentacionCreada, Assert.Single(_bitacora.Registros).Accion);
    }

    [Fact]
    public async Task No_agrega_una_presentacion_con_nombre_repetido()
    {
        var producto = Sembrar();
        var handler = new AgregarPresentacionHandler(_productos, _bitacora, _usuario, _unidad);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new AgregarPresentacionComando(producto.Id, Pieza())));
        Assert.Equal(3, producto.Presentaciones.Count);
    }

    [Fact]
    public async Task Agregar_presentacion_a_un_producto_inexistente_lanza_no_encontrado()
    {
        var handler = new AgregarPresentacionHandler(_productos, _bitacora, _usuario, _unidad);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            handler.EjecutarAsync(new AgregarPresentacionComando(999, Pieza())));
    }

    // ----- Actualizar presentación -----
    [Fact]
    public async Task Cambiar_un_precio_queda_en_la_bitacora_con_el_antes_y_el_despues()
    {
        var producto = Sembrar();
        var sixPack = producto.Presentaciones.First(p => p.Nombre == "Six-pack");
        var handler = new ActualizarPresentacionHandler(_productos, _bitacora, _usuario, _unidad);

        await handler.EjecutarAsync(new ActualizarPresentacionComando(sixPack.Id, "Six-pack", 150m, false, true));

        Assert.Equal(150m, sixPack.PrecioVenta);
        var registro = Assert.Single(_bitacora.Registros);
        Assert.Equal(AccionesBitacora.PresentacionActualizada, registro.Accion);
        Assert.Contains("140.00→150.00", registro.Detalle!);
        Assert.Equal(1, registro.UsuarioId);
    }

    [Fact]
    public async Task Actualizar_una_presentacion_inexistente_lanza_no_encontrado()
    {
        var handler = new ActualizarPresentacionHandler(_productos, _bitacora, _usuario, _unidad);

        await Assert.ThrowsAsync<RecursoNoEncontradoException>(() =>
            handler.EjecutarAsync(new ActualizarPresentacionComando(999, "X", 1m, false, true)));
    }

    [Fact]
    public async Task No_permite_vender_una_presentacion_sin_precio()
    {
        var producto = Sembrar();
        var sixPack = producto.Presentaciones.First(p => p.Nombre == "Six-pack");
        var handler = new ActualizarPresentacionHandler(_productos, _bitacora, _usuario, _unidad);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new ActualizarPresentacionComando(sixPack.Id, "Six-pack", null, false, true)));
        Assert.Equal(140m, sixPack.PrecioVenta);
    }

    // ----- Estados -----
    [Fact]
    public async Task Desactiva_y_reactiva_una_presentacion()
    {
        var producto = Sembrar();
        var pieza = producto.Presentaciones.First(p => p.Nombre == "Pieza");
        var handler = new CambiarEstadoPresentacionHandler(_productos, _bitacora, _usuario, _unidad);

        await handler.EjecutarAsync(new CambiarEstadoPresentacionComando(pieza.Id, false));
        Assert.False(pieza.Activo);

        await handler.EjecutarAsync(new CambiarEstadoPresentacionComando(pieza.Id, true));
        Assert.True(pieza.Activo);

        Assert.Equal(
            new[] { AccionesBitacora.PresentacionDesactivada, AccionesBitacora.PresentacionActivada },
            _bitacora.Registros.Select(r => r.Accion).ToArray());
    }

    [Fact]
    public async Task Desactiva_y_reactiva_un_producto()
    {
        var producto = Sembrar();
        var handler = new CambiarEstadoProductoHandler(_productos, _bitacora, _usuario, _unidad);

        await handler.EjecutarAsync(new CambiarEstadoProductoComando(producto.Id, false));
        Assert.False(producto.Activo);

        await handler.EjecutarAsync(new CambiarEstadoProductoComando(producto.Id, true));
        Assert.True(producto.Activo);
    }

    // ----- Actualizar producto -----
    [Fact]
    public async Task Renombra_un_producto_y_permite_conservar_su_propio_nombre()
    {
        var producto = Sembrar();
        var handler = new ActualizarProductoHandler(_productos, _bitacora, _usuario, _unidad);

        await handler.EjecutarAsync(new ActualizarProductoComando(producto.Id, "Modelo Especial 355 ml lata", "Grupo Modelo"));
        Assert.Equal("Grupo Modelo", producto.Marca);

        await handler.EjecutarAsync(new ActualizarProductoComando(producto.Id, "Modelo Especial", "Modelo"));
        Assert.Equal("Modelo Especial", producto.Nombre);
    }

    [Fact]
    public async Task No_permite_renombrar_con_el_nombre_de_otro_producto()
    {
        var modelo = Sembrar();
        var corona = new Producto("Corona Extra 355 ml lata");
        corona.AgregarPresentacion("Pieza", 1, 20m, false, true);
        _productos.Sembrar(corona);
        var handler = new ActualizarProductoHandler(_productos, _bitacora, _usuario, _unidad);

        await Assert.ThrowsAsync<ReglaDeNegocioException>(() =>
            handler.EjecutarAsync(new ActualizarProductoComando(modelo.Id, "corona extra 355 ml LATA", null)));
    }
}
