using Cerveza.Application.Gastos;
using Cerveza.Domain.Enums;

namespace Cerveza.Api.Contratos;

public sealed record RegistrarGastoRequest(
    DateTimeOffset? Fecha,
    string? Categoria,
    string? Descripcion,
    decimal Monto,
    MetodoPago? MetodoPago,
    string? Beneficiario,
    string? Notas)
{
    // Si no se indica, se asume efectivo (lo más común en un negocio pequeño).
    public RegistrarGastoComando ToComando() => new(
        Fecha,
        Categoria ?? string.Empty,
        Descripcion ?? string.Empty,
        Monto,
        MetodoPago ?? global::Cerveza.Domain.Enums.MetodoPago.Efectivo,
        Beneficiario,
        Notas);
}

public sealed record AnularGastoRequest(string? Motivo);
