using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface IMovimientoInventarioRepository
{
    Task AgregarAsync(MovimientoInventario movimiento, CancellationToken ct = default);
}
