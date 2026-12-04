using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface IVentaRepository
{
    Task AgregarAsync(Venta venta, CancellationToken ct = default);
}
