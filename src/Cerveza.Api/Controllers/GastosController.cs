using Cerveza.Api.Contratos;
using Cerveza.Api.Seguridad;
using Cerveza.Application.Gastos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

/// <summary>Gastos del negocio: solo el dueño.</summary>
[ApiController]
[Authorize(Roles = Roles.Dueno)]
[Route("api/gastos")]
public class GastosController : ControllerBase
{
    private readonly IRegistrarGastoHandler _registrar;
    private readonly IAnularGastoHandler _anular;
    private readonly IListarGastosHandler _listar;

    public GastosController(IRegistrarGastoHandler registrar, IAnularGastoHandler anular, IListarGastosHandler listar)
    {
        _registrar = registrar;
        _anular = anular;
        _listar = listar;
    }

    [HttpPost]
    public async Task<ActionResult<GastoResumen>> Registrar([FromBody] RegistrarGastoRequest request, CancellationToken ct)
        => Ok(await _registrar.EjecutarAsync(request.ToComando(), ct));

    /// <param name="desde">Día local AAAA-MM-DD. Por defecto, el primer día del mes.</param>
    /// <param name="hasta">Día local AAAA-MM-DD (incluido). Por defecto, hoy.</param>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GastoResumen>>> Listar(
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta,
        [FromQuery] string? categoria,
        [FromQuery] bool incluirAnulados = false,
        CancellationToken ct = default)
        => Ok(await _listar.EjecutarAsync(new ListarGastosConsulta(desde, hasta, categoria, incluirAnulados), ct));

    [HttpPost("{id:long}/anular")]
    public async Task<IActionResult> Anular(long id, [FromBody] AnularGastoRequest request, CancellationToken ct)
    {
        await _anular.EjecutarAsync(new AnularGastoComando(id, request.Motivo ?? string.Empty), ct);
        return NoContent();
    }
}
