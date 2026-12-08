using Cerveza.Domain.Entidades;

namespace Cerveza.Application.Abstracciones;

public interface IBitacoraRepository
{
    Task AgregarAsync(RegistroBitacora registro, CancellationToken ct = default);
}
