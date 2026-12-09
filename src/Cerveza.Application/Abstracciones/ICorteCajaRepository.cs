using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface ICorteCajaRepository
{
    /// <summary>El corte más reciente (el que cerró más tarde), o null si nunca se ha hecho uno.</summary>
    Task<CorteCaja?> ObtenerUltimoAsync(CancellationToken ct = default);

    /// <returns>Los más recientes primero.</returns>
    Task<IReadOnlyList<CorteCaja>> ListarAsync(int limite, CancellationToken ct = default);

    Task AgregarAsync(CorteCaja corte, CancellationToken ct = default);
}
