using Cerveza.Api.Contratos;
using Cerveza.Application.Ventas.RegistrarVenta;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

[ApiController]
[Route("api/ventas")]
public class VentasController : ControllerBase
{
    private readonly IRegistrarVentaHandler _registrarVenta;

    public VentasController(IRegistrarVentaHandler registrarVenta)
        => _registrarVenta = registrarVenta;

    [HttpPost]
    public async Task<ActionResult<RegistrarVentaResultado>> Registrar(
        [FromBody] RegistrarVentaRequest request, CancellationToken ct)
    {
        var resultado = await _registrarVenta.EjecutarAsync(request.ToComando(), ct);
        return Ok(resultado);
    }
}
