using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Caja;

/// <summary>Lo que lleva el periodo abierto, antes de contar el efectivo.</summary>
/// <param name="HastaUtc">Hasta dónde se calculó; se manda de vuelta al registrar para que el corte cubra exactamente esto.</param>
/// <param name="EsPrimerCorte">Si es true, no hay un corte previo: hay que indicar el fondo inicial.</param>
/// <param name="FondoInicial">El fondo que dejó el corte anterior (nulo en el primer corte).</param>
/// <param name="GastosEfectivo">Gastos y retiros pagados en efectivo en el periodo (salen de la caja).</param>
public sealed record CortePreliminar(
    DateTimeOffset DesdeUtc,
    DateTimeOffset HastaUtc,
    bool EsPrimerCorte,
    decimal? FondoInicial,
    int NumeroVentas,
    decimal VentasEfectivo,
    decimal VentasTransferencia,
    decimal VentasTarjeta,
    decimal TotalVendido,
    decimal GastosEfectivo);

/// <param name="Retiros">Gastos y retiros en efectivo del periodo, tal como se calcularon al cerrar el corte.</param>
public sealed record CorteCajaResumen(
    long Id,
    DateTimeOffset DesdeUtc,
    DateTimeOffset HastaUtc,
    decimal FondoInicial,
    int NumeroVentas,
    decimal VentasEfectivo,
    decimal VentasTransferencia,
    decimal VentasTarjeta,
    decimal TotalVendido,
    decimal Retiros,
    decimal EfectivoEsperado,
    decimal EfectivoContado,
    decimal Diferencia,
    decimal FondoSiguiente,
    string? Notas,
    string? Usuario)
{
    public static CorteCajaResumen De(CorteCaja c, string? usuario) => new(
        c.Id, c.Desde, c.Hasta, c.FondoInicial, c.NumeroVentas,
        c.VentasEfectivo, c.VentasTransferencia, c.VentasTarjeta, c.TotalVendido,
        c.Retiros, c.EfectivoEsperado, c.EfectivoContado, c.Diferencia, c.FondoSiguiente,
        c.Notas, usuario);
}
