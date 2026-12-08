using Cerveza.Api.Contratos;
using Cerveza.Api.Seguridad;
using Cerveza.Application.Compras.RegistrarCompra;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Dueno)]
[Route("api/compras")]
public class ComprasController : ControllerBase
{
    private readonly IRegistrarCompraHandler _registrarCompra;

    public ComprasController(IRegistrarCompraHandler registrarCompra)
        => _registrarCompra = registrarCompra;

    [HttpPost]
    public async Task<ActionResult<RegistrarCompraResultado>> Registrar(
        [FromBody] RegistrarCompraRequest request, CancellationToken ct)
    {
        var resultado = await _registrarCompra.EjecutarAsync(request.ToComando(), ct);
        return Ok(resultado);
    }
}
