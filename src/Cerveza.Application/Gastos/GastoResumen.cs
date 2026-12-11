using Cerveza.Domain.Entidades;
using Cerveza.Domain.Enums;

namespace Cerveza.Application.Gastos;

public sealed record GastoResumen(
    long Id,
    DateTimeOffset Fecha,
    string Categoria,
    string Descripcion,
    decimal Monto,
    MetodoPago MetodoPago,
    string? Beneficiario,
    string? Notas,
    bool Anulado,
    string? MotivoAnulacion,
    string? Usuario)
{
    public static GastoResumen De(Gasto g, string? usuario) => new(
        g.Id, g.Fecha, g.Categoria, g.Descripcion, g.Monto, g.MetodoPago,
        g.Beneficiario, g.Notas, g.Anulado, g.MotivoAnulacion, usuario);
}
