using Cerveza.Application.Abstracciones;
using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;
using Cerveza.Domain.Exceptions;
using Cerveza.Domain.Seguridad;

namespace Cerveza.Application.Caja;

/// <param name="HastaUtc">El "hasta" que devolvió el corte preliminar: el corte cubre exactamente hasta ese momento.</param>
/// <param name="FondoInicial">Solo se usa en el primer corte; después el fondo es el que dejó el corte anterior.</param>
/// <param name="FondoSiguiente">Efectivo que se queda en caja para el siguiente periodo. Por defecto, todo lo contado.</param>
public sealed record RegistrarCorteComando(
    DateTimeOffset HastaUtc,
    decimal? FondoInicial,
    decimal EfectivoContado,
    decimal? FondoSiguiente,
    string? Notas);

public interface IRegistrarCorteHandler
{
    Task<CorteCajaResumen> EjecutarAsync(RegistrarCorteComando comando, CancellationToken ct = default);
}

/// <summary>
/// Cierra el periodo: el servidor recalcula las ventas y los gastos en efectivo (no se fía de cifras del cliente),
/// compara el efectivo esperado contra el contado y guarda el corte con quién lo hizo.
/// </summary>
public sealed class RegistrarCorteHandler : IRegistrarCorteHandler
{
    private readonly ICorteCajaRepository _cortes;
    private readonly IReporteQueries _reporte;
    private readonly IGastosQueries _gastos;
    private readonly IRelojNegocio _reloj;
    private readonly TimeProvider _tiempo;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUsuarioActual _usuario;
    private readonly IUnitOfWork _unidadDeTrabajo;

    public RegistrarCorteHandler(
        ICorteCajaRepository cortes,
        IReporteQueries reporte,
        IGastosQueries gastos,
        IRelojNegocio reloj,
        TimeProvider tiempo,
        IBitacoraRepository bitacora,
        IUsuarioActual usuario,
        IUnitOfWork unidadDeTrabajo)
    {
        _cortes = cortes;
        _reporte = reporte;
        _gastos = gastos;
        _reloj = reloj;
        _tiempo = tiempo;
        _bitacora = bitacora;
        _usuario = usuario;
        _unidadDeTrabajo = unidadDeTrabajo;
    }

    public async Task<CorteCajaResumen> EjecutarAsync(RegistrarCorteComando comando, CancellationToken ct = default)
    {
        var hasta = CalculoCorte.RedondearAMilisegundos(comando.HastaUtc);
        if (hasta > _tiempo.GetUtcNow().AddMinutes(1))
            throw new ReglaDeNegocioException("La hora del corte no puede estar en el futuro.");

        var periodo = await CalculoCorte.ObtenerPeriodoAbiertoAsync(_cortes, _reloj, ct);
        if (hasta <= periodo.DesdeUtc)
            throw new ReglaDeNegocioException(
                "Ya hay un corte posterior a esa hora. Vuelve a consultar el corte preliminar.");

        var fondoInicial = periodo.CorteAnterior?.FondoSiguiente
            ?? comando.FondoInicial
            ?? throw new ReglaDeNegocioException("Escribe con cuánto efectivo empezó la caja (fondo inicial).");

        var resumen = await _reporte.ObtenerResumenAsync(periodo.DesdeUtc, hasta, ct);
        var gastosEfectivo = await _gastos.TotalEfectivoAsync(periodo.DesdeUtc, hasta, ct);

        var corte = CorteCaja.Crear(
            periodo.DesdeUtc,
            hasta,
            fondoInicial,
            resumen.NumeroVentas,
            CalculoCorte.TotalPorMetodo(resumen, MetodoPago.Efectivo),
            CalculoCorte.TotalPorMetodo(resumen, MetodoPago.Transferencia),
            CalculoCorte.TotalPorMetodo(resumen, MetodoPago.Tarjeta),
            gastosEfectivo,
            comando.EfectivoContado,
            comando.FondoSiguiente,
            comando.Notas,
            _usuario.Id);

        await _cortes.AgregarAsync(corte, ct);
        await _bitacora.AgregarAsync(RegistroBitacora.Crear(
            AccionesBitacora.CorteCaja,
            $"esperado={corte.EfectivoEsperado:0.00}; contado={corte.EfectivoContado:0.00}; diferencia={corte.Diferencia:0.00}; ventas={corte.NumeroVentas}; gastos_efectivo={corte.Retiros:0.00}",
            _usuario.Id), ct);
        await _unidadDeTrabajo.GuardarCambiosAsync(ct);

        return CorteCajaResumen.De(corte, _usuario.NombreUsuario);
    }
}
