using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Inventario;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Inventario;

/// <param name="PresentacionId">Qué se perdió (ej. Charola).</param>
/// <param name="Cantidad">Cuántas de esa presentación (ej. 2 charolas = 48 piezas).</param>
public sealed record RegistrarMermaComando(long PresentacionId, int Cantidad, string Motivo, string? Notas);

public interface IRegistrarMermaHandler
{
    Task<MovimientoRegistrado> EjecutarAsync(RegistrarMermaComando comando, CancellationToken ct = default);
}

/// <summary>
/// Baja de inventario por pérdida (rota, caducada, faltante, consumo propio). Se valúa al costo promedio vigente
/// y queda en el kardex con el motivo y quién la registró.
/// </summary>
public sealed class RegistrarMermaHandler : IRegistrarMermaHandler
{
    private readonly IProductoRepository _productos;
    private readonly IExistenciaRepository _existencias;
    private readonly IMovimientoInventarioRepository _movimientos;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public RegistrarMermaHandler(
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

    public async Task<MovimientoRegistrado> EjecutarAsync(RegistrarMermaComando comando, CancellationToken ct = default)
    {
        var motivo = (comando.Motivo ?? string.Empty).Trim().ToUpperInvariant();
        var notas = string.IsNullOrWhiteSpace(comando.Notas) ? null : comando.Notas.Trim();

        if (!MotivosInventario.EsMotivoDeMerma(motivo))
            throw new ReglaDeNegocioException("El motivo de la merma no es válido.");
        if (motivo == MotivosInventario.Otro && notas is null)
            throw new ReglaDeNegocioException("Si el motivo es \"Otro\", explica qué pasó en las notas.");
        if (notas is { Length: > 500 })
            throw new ReglaDeNegocioException("Las notas no pueden pasar de 500 caracteres.");

        var presentacion = await _productos.ObtenerPresentacionAsync(comando.PresentacionId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe la presentación {comando.PresentacionId}.");
        var producto = presentacion.Producto
            ?? throw new InvalidOperationException("La presentación no tiene producto asociado.");

        var piezas = presentacion.PiezasPara(comando.Cantidad); // valida cantidad > 0

        var existencia = await _existencias.ObtenerAsync(producto.Id, ct);
        var anterior = existencia?.Piezas ?? 0;
        if (existencia is null || !existencia.HayDisponible(piezas))
            throw new ReglaDeNegocioException(
                $"No se puede dar de baja: '{producto.Nombre}' tiene {anterior} piezas y se piden {piezas}.");

        existencia.Salir(piezas);

        var costo = producto.CostoPromedioPieza;
        await _movimientos.AgregarAsync(
            MovimientoInventario.PorMerma(producto.Id, piezas, costo, motivo, notas, null, _usuario.Id), ct);
        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.MermaRegistrada,
            $"producto={producto.Nombre}; piezas={piezas}; motivo={motivo}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return new MovimientoRegistrado(
            producto.Id, producto.Nombre, -piezas, anterior, existencia.Piezas,
            costo, decimal.Round(-piezas * costo, 2, MidpointRounding.AwayFromZero));
    }
}
