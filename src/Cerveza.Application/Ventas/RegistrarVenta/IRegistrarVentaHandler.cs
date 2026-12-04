namespace Cerveza.Application.Ventas.RegistrarVenta;

public interface IRegistrarVentaHandler
{
    Task<RegistrarVentaResultado> EjecutarAsync(RegistrarVentaComando comando, CancellationToken ct = default);
}
