namespace Cerveza.Domain.Inventario;

/// <summary>Motivos válidos para mermas y ajustes de inventario (se guardan como texto en la base).</summary>
public static class MotivosInventario
{
    // Mermas: piezas que se pierden
    public const string Rota = "ROTA";
    public const string Caducada = "CADUCADA";
    public const string Faltante = "FALTANTE";
    public const string ConsumoPropio = "CONSUMO_PROPIO";
    public const string Otro = "OTRO";

    // Ajustes
    public const string ConteoFisico = "CONTEO_FISICO";

    public static readonly IReadOnlyList<string> Mermas = new[] { Rota, Caducada, Faltante, ConsumoPropio, Otro };

    public static bool EsMotivoDeMerma(string? motivo) => motivo is not null && Mermas.Contains(motivo);
}
