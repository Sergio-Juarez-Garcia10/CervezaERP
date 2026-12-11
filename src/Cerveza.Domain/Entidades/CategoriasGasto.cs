namespace Cerveza.Domain.Entidades;

/// <summary>Categorías de gasto (se guardan como texto en la base).</summary>
public static class CategoriasGasto
{
    public const string Renta = "RENTA";
    public const string Servicios = "SERVICIOS";
    public const string Sueldos = "SUELDOS";
    public const string Transporte = "TRANSPORTE";
    public const string Mantenimiento = "MANTENIMIENTO";
    public const string Publicidad = "PUBLICIDAD";
    public const string Impuestos = "IMPUESTOS";
    public const string Insumos = "INSUMOS";
    public const string Otros = "OTROS";

    /// <summary>
    /// Dinero que el dueño saca para sí. Baja el efectivo de la caja, pero NO es un gasto del negocio:
    /// no se resta de la utilidad.
    /// </summary>
    public const string RetiroDueno = "RETIRO_DUENO";

    public static readonly IReadOnlyList<string> Todas = new[]
    {
        Renta, Servicios, Sueldos, Transporte, Mantenimiento, Publicidad, Impuestos, Insumos, Otros, RetiroDueno
    };

    public static bool EsValida(string? categoria) => categoria is not null && Todas.Contains(categoria);

    /// <summary>Gasto de operación: cuenta para la utilidad neta.</summary>
    public static bool EsOperativa(string categoria) => categoria != RetiroDueno;
}
