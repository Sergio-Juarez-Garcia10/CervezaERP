using Cerveza.Application.Abstracciones;

namespace Cerveza.Application.Usuarios;

public interface IListarUsuariosHandler
{
    Task<IReadOnlyList<UsuarioResumen>> EjecutarAsync(CancellationToken ct = default);
}

public sealed class ListarUsuariosHandler : IListarUsuariosHandler
{
    private readonly IUsuarioRepository _usuarios;

    public ListarUsuariosHandler(IUsuarioRepository usuarios) => _usuarios = usuarios;

    public async Task<IReadOnlyList<UsuarioResumen>> EjecutarAsync(CancellationToken ct = default)
    {
        var usuarios = await _usuarios.ListarAsync(ct);
        return usuarios.Select(UsuarioResumen.De).ToList();
    }
}
