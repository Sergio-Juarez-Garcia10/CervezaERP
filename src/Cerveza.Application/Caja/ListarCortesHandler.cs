using Cerveza.Application.Abstracciones;

namespace Cerveza.Application.Caja;

public interface IListarCortesHandler
{
    Task<IReadOnlyList<CorteCajaResumen>> EjecutarAsync(int limite = 30, CancellationToken ct = default);
}

public sealed class ListarCortesHandler : IListarCortesHandler
{
    private const int LimiteMaximo = 200;

    private readonly ICorteCajaRepository _cortes;
    private readonly IUsuarioRepository _usuarios;

    public ListarCortesHandler(ICorteCajaRepository cortes, IUsuarioRepository usuarios)
    {
        _cortes = cortes;
        _usuarios = usuarios;
    }

    public async Task<IReadOnlyList<CorteCajaResumen>> EjecutarAsync(int limite = 30, CancellationToken ct = default)
    {
        var cortes = await _cortes.ListarAsync(Math.Clamp(limite, 1, LimiteMaximo), ct);
        var nombres = (await _usuarios.ListarAsync(ct)).ToDictionary(u => u.Id, u => u.NombreCompleto);

        return cortes
            .Select(c => CorteCajaResumen.De(c, c.UsuarioId is null ? null : nombres.GetValueOrDefault(c.UsuarioId.Value)))
            .ToList();
    }
}
