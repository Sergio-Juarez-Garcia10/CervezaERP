using Cerveza.Application.Abstracciones;

namespace Cerveza.Application.Tiempo;

public sealed class RelojNegocio : IRelojNegocio
{
    private readonly TimeZoneInfo _zona;
    private readonly TimeProvider _reloj;

    public RelojNegocio(TimeZoneInfo zona, TimeProvider? reloj = null)
    {
        _zona = zona;
        _reloj = reloj ?? TimeProvider.System;
    }

    public DateOnly Hoy()
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_reloj.GetUtcNow(), _zona).DateTime);

    public (DateTimeOffset DesdeUtc, DateTimeOffset HastaUtc) RangoDelDia(DateOnly fecha)
    {
        var inicioLocal = fecha.ToDateTime(TimeOnly.MinValue);
        var finLocal = fecha.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var desde = new DateTimeOffset(inicioLocal, _zona.GetUtcOffset(inicioLocal));
        var hasta = new DateTimeOffset(finLocal, _zona.GetUtcOffset(finLocal));

        return (desde.ToUniversalTime(), hasta.ToUniversalTime());
    }
}
