using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface IExistenciaRepository
{
    Task<Existencia?> ObtenerAsync(long productoId, CancellationToken ct = default);
    Task AgregarAsync(Existencia existencia, CancellationToken ct = default);
}
