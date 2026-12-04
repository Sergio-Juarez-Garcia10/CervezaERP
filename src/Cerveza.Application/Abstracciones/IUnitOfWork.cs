namespace Cerveza.Application.Abstracciones;

public interface IUnitOfWork
{
    Task<int> GuardarCambiosAsync(CancellationToken ct = default);

    /// <summary>Ejecuta la operación dentro de una transacción; si lanza excepción se revierte todo.</summary>
    Task EjecutarEnTransaccionAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default);
}
