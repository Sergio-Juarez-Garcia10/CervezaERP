using Cerveza.Api.Contratos;
using Cerveza.Api.Seguridad;
using Cerveza.Application.Caja;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

/// <summary>Corte de caja: solo el dueño.</summary>
[ApiController]
[Authorize(Roles = Roles.Dueno)]
[Route("api/cortes")]
public class CortesController : ControllerBase
{
    private readonly IObtenerCortePreliminarHandler _preliminar;
    private readonly IRegistrarCorteHandler _registrar;
    private readonly IListarCortesHandler _listar;

    public CortesController(
        IObtenerCortePreliminarHandler preliminar,
        IRegistrarCorteHandler registrar,
        IListarCortesHandler listar)
    {
        _preliminar = preliminar;
        _registrar = registrar;
        _listar = listar;
    }

    /// <summary>Lo vendido desde el último corte hasta ahora, por método de pago. No guarda nada.</summary>
    [HttpGet("preliminar")]
    public async Task<ActionResult<CortePreliminar>> Preliminar(CancellationToken ct)
        => Ok(await _preliminar.EjecutarAsync(ct));

    [HttpPost]
    public async Task<ActionResult<CorteCajaResumen>> Registrar(
        [FromBody] RegistrarCorteRequest request, CancellationToken ct)
        => Ok(await _registrar.EjecutarAsync(request.ToComando(), ct));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CorteCajaResumen>>> Listar(
        [FromQuery] int limite = 30, CancellationToken ct = default)
        => Ok(await _listar.EjecutarAsync(limite, ct));
}
