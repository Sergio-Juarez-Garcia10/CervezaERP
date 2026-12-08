using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface IUsuarioRepository
{
    Task<Usuario?> ObtenerPorIdAsync(long id, CancellationToken ct = default);

    /// <param name="nombreUsuario">Ya normalizado (minúsculas, sin espacios).</param>
    Task<Usuario?> ObtenerPorNombreUsuarioAsync(string nombreUsuario, CancellationToken ct = default);

    Task<IReadOnlyList<Usuario>> ListarAsync(CancellationToken ct = default);
    Task<bool> ExisteAlgunoAsync(CancellationToken ct = default);
    Task<int> ContarDuenosActivosAsync(CancellationToken ct = default);
    Task AgregarAsync(Usuario usuario, CancellationToken ct = default);
}
