namespace Cerveza.Application.Abstracciones;

/// <summary>
/// "Hoy" y los límites de un día según la zona horaria del negocio.
/// Las fechas se guardan en UTC; los reportes se piden por día local.
/// </summary>
public interface IRelojNegocio
{
    DateOnly Hoy();

    /// <summary>Inicio (incluido) y fin (excluido) del día local, expresados en UTC.</summary>
    (DateTimeOffset DesdeUtc, DateTimeOffset HastaUtc) RangoDelDia(DateOnly fecha);
}
