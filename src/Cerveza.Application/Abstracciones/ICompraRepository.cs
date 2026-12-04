using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface ICompraRepository
{
    Task AgregarAsync(Compra compra, CancellationToken ct = default);
}
