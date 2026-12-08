using System.Globalization;
using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Catalogo;

public sealed record ActualizarPresentacionComando(
    long PresentacionId,
    string Nombre,
    decimal? PrecioVenta,
    bool SeCompra,
    bool SeVende);

public interface IActualizarPresentacionHandler
{
    Task EjecutarAsync(ActualizarPresentacionComando comando, CancellationToken ct = default);
}

/// <summary>
/// Cambia nombre, precio y uso de una presentación. Los cambios de precio quedan en la bitácora
/// (antes → después) y no afectan las ventas ya registradas, que guardan el precio con el que se hicieron.
/// </summary>
public sealed class ActualizarPresentacionHandler : IActualizarPresentacionHandler
{
    private readonly IProductoRepository _productos;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public ActualizarPresentacionHandler(
        IProductoRepository productos,
        IBitacoraRepository bitacora,
        IUsuarioActual usuario,
        IUnitOfWork unidadDeTrabajo)
    {
        _productos = productos;
        _bitacora = bitacora;
        _usuario = usuario;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task EjecutarAsync(ActualizarPresentacionComando comando, CancellationToken ct = default)
    {
        var producto = await _productos.ObtenerPorPresentacionIdAsync(comando.PresentacionId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe la presentación {comando.PresentacionId}.");

        var antes = producto.Presentaciones.First(x => x.Id == comando.PresentacionId);
        var nombreAnterior = antes.Nombre;
        var precioAnterior = antes.PrecioVenta;

        var presentacion = producto.ActualizarPresentacion(
            comando.PresentacionId, comando.Nombre, comando.PrecioVenta, comando.SeCompra, comando.SeVende);

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.PresentacionActualizada,
            $"producto={producto.Nombre}; presentacion={nombreAnterior}→{presentacion.Nombre}; " +
            $"precio={Formato(precioAnterior)}→{Formato(presentacion.PrecioVenta)}; " +
            $"seCompra={presentacion.SeCompra}; seVende={presentacion.SeVende}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);
    }

    private static string Formato(decimal? precio)
        => precio?.ToString("0.00", CultureInfo.InvariantCulture) ?? "sin precio";
}
