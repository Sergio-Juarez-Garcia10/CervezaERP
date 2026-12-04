namespace Cerveza.Application.Compras.RegistrarCompra;

public interface IRegistrarCompraHandler
{
    Task<RegistrarCompraResultado> EjecutarAsync(RegistrarCompraComando comando, CancellationToken ct = default);
}
