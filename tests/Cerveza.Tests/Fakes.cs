using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Common;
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

    public Task<Producto?> ObtenerPorPresentacionIdAsync(long presentacionId, CancellationToken ct = default)
        => Task.FromResult<Producto?>(null);

    public Task<bool> ExisteNombreAsync(string nombre, long? excluirProductoId = null, CancellationToken ct = default)
        => Task.FromResult(false);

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

internal sealed class FakeUsuarioActual : IUsuarioActual
{
    public long? Id { get; set; }
    public string? NombreUsuario { get; set; }
    public bool EsDueno { get; set; }
}

internal sealed class FakeHasheador : IHasheadorContrasena
{
    /// <summary>Cuántas veces se verificó contra un usuario inexistente (el "trabajo falso" anti-enumeración).</summary>
    public int VerificacionesSinUsuario { get; private set; }

    public string Hash(string contrasena) => "hash:" + contrasena;

    public bool Verificar(string? hash, string contrasena)
    {
        if (hash is null)
        {
            VerificacionesSinUsuario++;
            return false;
        }

        return hash == "hash:" + contrasena;
    }
}

internal sealed class FakeBitacoraRepository : IBitacoraRepository
{
    public List<RegistroBitacora> Registros { get; } = new();

    public Task AgregarAsync(RegistroBitacora registro, CancellationToken ct = default)
    {
        Registros.Add(registro);
        return Task.CompletedTask;
    }
}

internal sealed class FakeUsuarioRepository : IUsuarioRepository
{
    private long _siguienteId = 1;

    public List<Usuario> Usuarios { get; } = new();

    /// <summary>Agrega un usuario ya creado, con Id asignado (como si viniera de la base de datos).</summary>
    public Usuario Sembrar(Usuario usuario)
    {
        Asignar(usuario);
        Usuarios.Add(usuario);
        return usuario;
    }

    public Task<Usuario?> ObtenerPorIdAsync(long id, CancellationToken ct = default)
        => Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));

    public Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken ct = default)
        => Task.FromResult(Usuarios.FirstOrDefault(u => u.NombreUsuario == nombreUsuario));

    public Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Usuario>>(Usuarios.OrderBy(u => u.NombreUsuario).ToList());

    public Task<bool> ExisteAlgunoAsync(CancellationToken ct = default)
        => Task.FromResult(Usuarios.Count > 0);

    public Task<int> ContarDuenosActivosAsync(CancellationToken ct = default)
        => Task.FromResult(Usuarios.Count(u => u.Rol == Cerveza.Domain.Enums.RolUsuario.Dueno && u.Activo));

    public Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
    {
        Sembrar(usuario);
        return Task.CompletedTask;
    }

    private void Asignar(Usuario usuario)
    {
        if (usuario.Id == 0)
            typeof(EntidadBase).GetProperty(nameof(EntidadBase.Id))!.SetValue(usuario, _siguienteId++);
    }
}

/// <summary>Reloj controlable para probar bloqueos por tiempo.</summary>
internal sealed class RelojPrueba : TimeProvider
{
    public DateTimeOffset Ahora { get; set; } = new(2026, 12, 7, 15, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Ahora;
}

/// <summary>Catálogo en memoria para probar el alta y edición de productos.</summary>
internal sealed class FakeCatalogoRepository : IProductoRepository
{
    private long _siguienteId = 1;

    public List<Producto> Productos { get; } = new();

    /// <summary>Agrega un producto ya creado, con Ids asignados (como si viniera de la base de datos).</summary>
    public Producto Sembrar(Producto producto)
    {
        AsignarIds(producto);
        Productos.Add(producto);
        return producto;
    }

    public Task<Producto?> ObtenerPorIdAsync(long id, CancellationToken ct = default)
        => Task.FromResult(Productos.FirstOrDefault(p => p.Id == id));

    public Task<Presentacion?> ObtenerPresentacionAsync(long presentacionId, CancellationToken ct = default)
        => Task.FromResult(Productos.SelectMany(p => p.Presentaciones).FirstOrDefault(x => x.Id == presentacionId));

    public Task<Producto?> ObtenerPorPresentacionIdAsync(long presentacionId, CancellationToken ct = default)
        => Task.FromResult(Productos.FirstOrDefault(p => p.Presentaciones.Any(x => x.Id == presentacionId)));

    public Task<bool> ExisteNombreAsync(string nombre, long? excluirProductoId = null, CancellationToken ct = default)
        => Task.FromResult(Productos.Any(p =>
            p.Nombre.Equals(nombre.Trim(), StringComparison.OrdinalIgnoreCase)
            && (excluirProductoId is null || p.Id != excluirProductoId)));

    public Task<IReadOnlyList<Producto>> ListarActivosAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Producto>>(Productos.Where(p => p.Activo).ToList());

    public Task AgregarAsync(Producto producto, CancellationToken ct = default)
    {
        Sembrar(producto);
        return Task.CompletedTask;
    }

    private void AsignarIds(Producto producto)
    {
        var propiedadId = typeof(EntidadBase).GetProperty(nameof(EntidadBase.Id))!;
        if (producto.Id == 0) propiedadId.SetValue(producto, _siguienteId++);
        foreach (var presentacion in producto.Presentaciones)
            if (presentacion.Id == 0) propiedadId.SetValue(presentacion, _siguienteId++);
    }
}

internal static class IdsDePrueba
{
    private static long _siguiente = 1000;

    /// <summary>Asigna Ids al producto y a sus presentaciones, como haría la base de datos al guardar.</summary>
    public static Producto ConIds(this Producto producto)
    {
        var propiedadId = typeof(EntidadBase).GetProperty(nameof(EntidadBase.Id))!;
        if (producto.Id == 0) propiedadId.SetValue(producto, _siguiente++);
        foreach (var presentacion in producto.Presentaciones)
            if (presentacion.Id == 0) propiedadId.SetValue(presentacion, _siguiente++);
        return producto;
    }
}

internal sealed class FakeCorteCajaRepository : ICorteCajaRepository
{
    private long _siguienteId = 1;

    public List<CorteCaja> Cortes { get; } = new();

    public Task<CorteCaja?> ObtenerUltimoAsync(CancellationToken ct = default)
        => Task.FromResult(Cortes.OrderByDescending(c => c.Hasta).FirstOrDefault());

    public Task<IReadOnlyList<CorteCaja>> ListarAsync(int limite, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<CorteCaja>>(Cortes.OrderByDescending(c => c.Hasta).Take(limite).ToList());

    public Task AgregarAsync(CorteCaja corte, CancellationToken ct = default)
    {
        typeof(EntidadBase).GetProperty(nameof(EntidadBase.Id))!.SetValue(corte, _siguienteId++);
        Cortes.Add(corte);
        return Task.CompletedTask;
    }
}

/// <summary>Reporte de ventas controlado por la prueba; guarda el rango que se le pidió.</summary>
internal sealed class FakeResumenVentas : IReporteQueries
{
    public int NumeroVentas { get; set; }
    public decimal Efectivo { get; set; }
    public decimal Transferencia { get; set; }
    public decimal Tarjeta { get; set; }

    public DateTimeOffset? Desde { get; private set; }
    public DateTimeOffset? Hasta { get; private set; }

    public Task<Cerveza.Application.Reportes.UtilidadDiaria.ResumenPeriodo> ObtenerResumenAsync(
        DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default)
    {
        Desde = desdeUtc;
        Hasta = hastaUtc;

        var porMetodo = new List<Cerveza.Application.Reportes.UtilidadDiaria.VentaPorMetodoPago>();
        if (Efectivo > 0) porMetodo.Add(new(Cerveza.Domain.Enums.MetodoPago.Efectivo, 1, Efectivo));
        if (Transferencia > 0) porMetodo.Add(new(Cerveza.Domain.Enums.MetodoPago.Transferencia, 1, Transferencia));
        if (Tarjeta > 0) porMetodo.Add(new(Cerveza.Domain.Enums.MetodoPago.Tarjeta, 1, Tarjeta));

        return Task.FromResult(new Cerveza.Application.Reportes.UtilidadDiaria.ResumenPeriodo(
            NumeroVentas, Efectivo + Transferencia + Tarjeta, 0m, 0m, porMetodo,
            Array.Empty<Cerveza.Application.Reportes.UtilidadDiaria.VentaPorPresentacion>()));
    }
}

/// <summary>Zona horaria fija UTC-6 (centro de México): el día local empieza a las 06:00 UTC.</summary>
internal sealed class FakeRelojNegocio : IRelojNegocio
{
    public DateOnly Dia { get; set; } = new(2026, 12, 8);

    public DateOnly Hoy() => Dia;

    public (DateTimeOffset DesdeUtc, DateTimeOffset HastaUtc) RangoDelDia(DateOnly fecha)
    {
        var desde = new DateTimeOffset(fecha.Year, fecha.Month, fecha.Day, 6, 0, 0, TimeSpan.Zero);
        return (desde, desde.AddDays(1));
    }
}

internal sealed class FakeGastoRepository : IGastoRepository
{
    private long _siguienteId = 1;

    public List<Gasto> Gastos { get; } = new();

    public Task<Gasto?> ObtenerPorIdAsync(long id, CancellationToken ct = default)
        => Task.FromResult(Gastos.FirstOrDefault(g => g.Id == id));

    public Task AgregarAsync(Gasto gasto, CancellationToken ct = default)
    {
        typeof(EntidadBase).GetProperty(nameof(EntidadBase.Id))!.SetValue(gasto, _siguienteId++);
        Gastos.Add(gasto);
        return Task.CompletedTask;
    }
}

/// <summary>Totales de gastos controlados por la prueba; guarda el rango que se le pidió.</summary>
internal sealed class FakeGastosQueries : IGastosQueries
{
    public decimal Efectivo { get; set; }
    public decimal Operativo { get; set; }

    public DateTimeOffset? Desde { get; private set; }
    public DateTimeOffset? Hasta { get; private set; }
    public string? CategoriaPedida { get; private set; }

    public Task<decimal> TotalEfectivoAsync(DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default)
    {
        Desde = desdeUtc;
        Hasta = hastaUtc;
        return Task.FromResult(Efectivo);
    }

    public Task<decimal> TotalOperativoAsync(DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default)
        => Task.FromResult(Operativo);

    public Task<IReadOnlyList<Cerveza.Application.Gastos.GastoResumen>> ListarAsync(
        DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, string? categoria, bool incluirAnulados, int limite,
        CancellationToken ct = default)
    {
        Desde = desdeUtc;
        Hasta = hastaUtc;
        CategoriaPedida = categoria;
        return Task.FromResult<IReadOnlyList<Cerveza.Application.Gastos.GastoResumen>>(
            Array.Empty<Cerveza.Application.Gastos.GastoResumen>());
    }
}
