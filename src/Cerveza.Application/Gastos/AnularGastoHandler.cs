using System.Globalization;
using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Gastos;

public sealed record AnularGastoComando(long GastoId, string Motivo);

public interface IAnularGastoHandler
{
    Task EjecutarAsync(AnularGastoComando comando, CancellationToken ct = default);
}

/// <summary>
/// Anula un gasto capturado por error (no se borra: queda quién y por qué). Un gasto en efectivo que ya entró
/// en un corte cerrado no se puede anular, porque cambiaría un corte que ya se cerró.
/// </summary>
public sealed class AnularGastoHandler : IAnularGastoHandler
{
    private readonly IGastoRepository _gastos;
    private readonly ICorteCajaRepository _cortes;
    private readonly TimeProvider _tiempo;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public AnularGastoHandler(
        IGastoRepository gastos,
        ICorteCajaRepository cortes,
        TimeProvider tiempo,
        IBitacoraRepository bitacora,
        IUsuarioActual usuario,
        IUnitOfWork unidadDeTrabajo)
    {
        _gastos = gastos;
        _cortes = cortes;
        _tiempo = tiempo;
        _bitacora = bitacora;
        _usuario = usuario;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task EjecutarAsync(AnularGastoComando comando, CancellationToken ct = default)
    {
        var gasto = await _gastos.ObtenerPorIdAsync(comando.GastoId, ct)
            ?? throw new RecursoNoEncontradoException($"No existe el gasto {comando.GastoId}.");

        if (gasto.MetodoPago == MetodoPago.Efectivo)
        {
            var ultimo = await _cortes.ObtenerUltimoAsync(ct);
            if (ultimo is not null && gasto.Fecha < ultimo.Hasta)
                throw new ReglaDeNegocioException(
                    "Este gasto en efectivo ya está incluido en un corte de caja cerrado y no se puede anular.");
        }

        gasto.Anular(comando.Motivo, _usuario.Id, _tiempo.GetUtcNow()); // valida el motivo

        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.GastoAnulado,
            $"gasto={gasto.Id}; categoria={gasto.Categoria}; monto={gasto.Monto.ToString("0.00", CultureInfo.InvariantCulture)}; motivo={gasto.MotivoAnulacion}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);
    }
}
