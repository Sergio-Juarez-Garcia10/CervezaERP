using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Catalogo;

public sealed record ActualizarProductoComando(long ProductoId, string Nombre, string? Marca);

public interface IActualizarProductoHandler
{
    Task EjecutarAsync(ActualizarProductoComando comando, CancellationToken ct = default);
}

public sealed class ActualizarProductoHandler : IActualizarProductoHandler
{
    private readonly IProductoRepository _productos;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public ActualizarProductoHandler(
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

    public async Task EjecutarAsync(ActualizarProductoComando comando, CancellationToken ct = default)
    {
        var producto = await _productos.ObtenerPorIdAsync(comando.ProductoId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe el producto {comando.ProductoId}.");

        var nombreAnterior = producto.Nombre;
        producto.ActualizarDatos(comando.Nombre, comando.Marca); // valida

        if (await _productos.ExisteNombreAsync(producto.Nombre, producto.Id, ct))
            throw new ReglaDeNegocioException($"Ya existe un producto llamado '{producto.Nombre}'.");

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.ProductoActualizado,
            $"producto={nombreAnterior}→{producto.Nombre}; marca={producto.Marca}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);
    }
}
