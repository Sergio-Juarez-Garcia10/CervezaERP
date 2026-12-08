using Cerveza.Api.Contratos;
using Cerveza.Application.Abstracciones;
using Cerveza.Application.Ventas.RegistrarVenta;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

[ApiController]
[Route("api/ventas")]
public class VentasController : ControllerBase
{
    private readonly IRegistrarVentaHandler _registrarVenta;
    private readonly IUsuarioActual _usuario;

    public VentasController(IRegistrarVentaHandler registrarVenta, IUsuarioActual usuario)
    {
        _registrarVenta = registrarVenta;
        _usuario = usuario;
    }

    /// <summary>Registra una venta. La utilidad y los costos solo se devuelven al dueño.</summary>
    [HttpPost]
    public async Task<ActionResult<VentaRegistradaRespuesta>> Registrar(
        [FromBody] RegistrarVentaRequest request, CancellationToken ct)
    {
        var resultado = await _registrarVenta.EjecutarAsync(request.ToComando(), ct);
        return Ok(VentaRegistradaRespuesta.De(resultado, verUtilidad: _usuario.EsDueno));
    }
}
