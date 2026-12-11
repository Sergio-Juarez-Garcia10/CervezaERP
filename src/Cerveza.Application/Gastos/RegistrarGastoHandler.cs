using System.Globalization;
using Cerveza.Application.Abstracciones;
using Cerveza.Application.Caja;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Gastos;

/// <param name="Fecha">Cuándo se pagó. Si no se manda, ahora.</param>
public sealed record RegistrarGastoComando(
    DateTimeOffset? Fecha,
    string Categoria,
    string Descripcion,
    decimal Monto,
    MetodoPago MetodoPago,
    string? Beneficiario,
    string? Notas);

public interface IRegistrarGastoHandler
{
    Task<GastoResumen> EjecutarAsync(RegistrarGastoComando comando, CancellationToken ct = default);
}

/// <summary>
/// Registra un gasto. Los pagados en efectivo bajan el efectivo esperado del corte de caja, así que solo se aceptan
/// dentro del periodo abierto (después del último corte): un corte cerrado no se puede alterar.
/// </summary>
public sealed class RegistrarGastoHandler : IRegistrarGastoHandler
{
    private readonly IGastoRepository _gastos;
    private readonly ICorteCajaRepository _cortes;
    private readonly IRelojNegocio _reloj;
    private readonly TimeProvider _tiempo;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public RegistrarGastoHandler(
        IGastoRepository gastos,
        ICorteCajaRepository cortes,
        IRelojNegocio reloj,
        TimeProvider tiempo,
        IBitacoraRepository bitacora,
        IUsuarioActual usuario,
        IUnitOfWork unidadDeTrabajo)
    {
        _gastos = gastos;
        _cortes = cortes;
        _reloj = reloj;
        _tiempo = tiempo;
        _bitacora = bitacora;
        _usuario = usuario;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<GastoResumen> EjecutarAsync(RegistrarGastoComando comando, CancellationToken ct = default)
    {
        var ahora = _tiempo.GetUtcNow();
        var fecha = comando.Fecha?.ToUniversalTime() ?? ahora;

        if (fecha > ahora.AddMinutes(1))
            throw new ReglaDeNegocioException("La fecha del gasto no puede estar en el futuro.");

        // El constructor valida categoría, descripción, monto y demás.
        var gasto = Gasto.Crear(
            fecha, comando.Categoria, comando.Descripcion, comando.Monto, comando.MetodoPago,
            comando.Beneficiario, comando.Notas, _usuario.Id);

        if (gasto.MetodoPago == MetodoPago.Efectivo)
        {
            var periodo = await CalculoCorte.ObtenerPeriodoAbiertoAsync(_cortes, _reloj, ct);
            if (fecha < periodo.DesdeUtc)
                throw new ReglaDeNegocioException(
                    "Un gasto en efectivo solo se puede registrar después del último corte de caja: " +
                    "los cortes cerrados no se modifican. Usa la fecha de hoy.");
        }

        await _gastos.AgregarAsync(gasto, ct);
        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.GastoRegistrado,
            $"categoria={gasto.Categoria}; monto={gasto.Monto.ToString("0.00", CultureInfo.InvariantCulture)}; metodo={gasto.MetodoPago}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return GastoResumen.De(gasto, _usuario.NombreUsuario);
    }
}
