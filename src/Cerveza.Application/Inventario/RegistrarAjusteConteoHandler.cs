using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Inventario;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Inventario;

/// <param name="PiezasContadas">Lo que realmente hay en el local, en piezas.</param>
public sealed record RegistrarAjusteConteoComando(long ProductoId, int PiezasContadas, string? Notas);

public interface IRegistrarAjusteConteoHandler
{
    Task<MovimientoRegistrado> EjecutarAsync(RegistrarAjusteConteoComando comando, CancellationToken ct = default);
}

/// <summary>
/// Conteo físico: compara lo que hay en el local con lo que dice el sistema y registra la diferencia
/// (sobrante o faltante) como ajuste, con las notas que la explican y quién la hizo.
/// </summary>
public sealed class RegistrarAjusteConteoHandler : IRegistrarAjusteConteoHandler
{
    private readonly IProductoRepository _productos;
    private readonly IExistenciaRepository _existencias;
    private readonly IMovimientoInventarioRepository _movimientos;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public RegistrarAjusteConteoHandler(
        IProductoRepository productos,
        IExistenciaRepository existencias,
        IMovimientoInventarioRepository movimientos,
        IBitacoraRepository bitacora,
        IUsuarioActual usuario,
        IUnitOfWork unidadDeTrabajo)
    {
        _productos = productos;
        _existencias = existencias;
        _movimientos = movimientos;
        _bitacora = bitacora;
        _usuario = usuario;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<MovimientoRegistrado> EjecutarAsync(
        RegistrarAjusteConteoComando comando, CancellationToken ct = default)
    {
        if (comando.PiezasContadas < 0)
            throw new ReglaDeNegocioException("Las piezas contadas no pueden ser negativas.");

        var notas = string.IsNullOrWhiteSpace(comando.Notas) ? null : comando.Notas.Trim();
        if (notas is { Length: > 500 })
            throw new ReglaDeNegocioException("Las notas no pueden pasar de 500 caracteres.");

        var producto = await _productos.ObtenerPorIdAsync(comando.ProductoId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe el producto {comando.ProductoId}.");

        var existencia = await _existencias.ObtenerAsync(producto.Id, ct);
        var anterior = existencia?.Piezas ?? 0;
        var diferencia = comando.PiezasContadas - anterior;

        if (diferencia == 0)
            throw new ReglaDeNegocioException("El conteo coincide con el sistema: no hay nada que ajustar.");
        if (notas is null)
            throw new ReglaDeNegocioException("Explica la diferencia en las notas (por ejemplo, \"se cayó una charola\").");
        if (diferencia > 0 && producto.CostoPromedioPieza == 0)
            throw new ReglaDeNegocioException(
                $"'{producto.Nombre}' todavía no tiene un costo registrado. Da de alta las existencias con una compra, " +
                "para que las utilidades se calculen bien.");

        if (existencia is null)
        {
            existencia = new Existencia(producto.Id);
            await _existencias.AgregarAsync(existencia, ct);
        }

        if (diferencia > 0) existencia.Entrar(diferencia);
        else existencia.Salir(-diferencia);

        var costo = producto.CostoPromedioPieza; // un ajuste no cambia el costo promedio
        await _movimientos.AgregarAsync(
            MovimientoInventario.PorAjuste(
                producto.Id, diferencia, costo, MotivosInventario.ConteoFisico, notas, null, _usuario.Id), ct);
        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.AjusteInventario,
            $"producto={producto.Nombre}; sistema={anterior}; contado={comando.PiezasContadas}; diferencia={diferencia}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return new MovimientoRegistrado(
            producto.Id, producto.Nombre, diferencia, anterior, existencia.Piezas,
            costo, decimal.Round(diferencia * costo, 2, MidpointRounding.AwayFromZero));
    }
}
