using Cerveza.Domain.Enums;

namespace Cerveza.Application.Inventario;

/// <summary>Una fila del kardex, lista para mostrar.</summary>
public sealed record MovimientoConsulta(
    long Id,
    DateTimeOffset Fecha,
    long ProductoId,
    string Producto,
    TipoMovimiento Tipo,
    string? Motivo,
    int Piezas,
    decimal CostoPorPieza,
    decimal Valor,
    string? Notas,
    string? Usuario);

/// <summary>Resultado de una merma o un ajuste.</summary>
/// <param name="PiezasAfectadas">Con signo: negativo si bajó el inventario, positivo si subió.</param>
/// <param name="Valor">Piezas × costo promedio vigente, con signo.</param>
public sealed record MovimientoRegistrado(
    long ProductoId,
    string Producto,
    int PiezasAfectadas,
    int ExistenciaAnterior,
    int ExistenciaNueva,
    decimal CostoPorPieza,
    decimal Valor);
