using Cerveza.Application.Inventario;

namespace Cerveza.Api.Contratos;

public sealed record RegistrarMermaRequest(long PresentacionId, int Cantidad, string? Motivo, string? Notas)
{
    public RegistrarMermaComando ToComando() => new(PresentacionId, Cantidad, Motivo ?? string.Empty, Notas);
}

public sealed record RegistrarAjusteConteoRequest(long ProductoId, int PiezasContadas, string? Notas)
{
    public RegistrarAjusteConteoComando ToComando() => new(ProductoId, PiezasContadas, Notas);
}
