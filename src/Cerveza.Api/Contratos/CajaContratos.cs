using Cerveza.Application.Caja;

namespace Cerveza.Api.Contratos;

public sealed record RegistrarCorteRequest(
    DateTimeOffset HastaUtc,
    decimal? FondoInicial,
    decimal EfectivoContado,
    decimal? FondoSiguiente,
    string? Notas)
{
    public RegistrarCorteComando ToComando() => new(HastaUtc, FondoInicial, EfectivoContado, FondoSiguiente, Notas);
}
