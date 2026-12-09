using Cerveza.Api.Contratos;
using Cerveza.Api.Seguridad;
using Cerveza.Application.Inventario;
using Cerveza.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

/// <summary>Mermas, ajustes por conteo físico y kardex: solo el dueño.</summary>
[ApiController]
[Authorize(Roles = Roles.Dueno)]
[Route("api/inventario")]
public class InventarioController : ControllerBase
{
    private readonly IRegistrarMermaHandler _merma;
    private readonly IRegistrarAjusteConteoHandler _ajuste;
    private readonly IListarMovimientosHandler _movimientos;

    public InventarioController(
        IRegistrarMermaHandler merma,
        IRegistrarAjusteConteoHandler ajuste,
        IListarMovimientosHandler movimientos)
    {
        _merma = merma;
        _ajuste = ajuste;
        _movimientos = movimientos;
    }

    [HttpPost("mermas")]
    public async Task<ActionResult<MovimientoRegistrado>> RegistrarMerma(
        [FromBody] RegistrarMermaRequest request, CancellationToken ct)
        => Ok(await _merma.EjecutarAsync(request.ToComando(), ct));

    [HttpPost("ajustes")]
    public async Task<ActionResult<MovimientoRegistrado>> RegistrarAjuste(
        [FromBody] RegistrarAjusteConteoRequest request, CancellationToken ct)
        => Ok(await _ajuste.EjecutarAsync(request.ToComando(), ct));

    /// <param name="desde">Día local AAAA-MM-DD. Por defecto, hace 30 días.</param>
    /// <param name="hasta">Día local AAAA-MM-DD (incluido). Por defecto, hoy.</param>
    /// <param name="tipo">Compra, Venta, Merma o Ajuste.</param>
    [HttpGet("movimientos")]
    public async Task<ActionResult<IReadOnlyList<MovimientoConsulta>>> Movimientos(
        [FromQuery] DateOnly? desde,
        [FromQuery] DateOnly? hasta,
        [FromQuery] TipoMovimiento? tipo,
        [FromQuery] long? productoId,
        CancellationToken ct)
        => Ok(await _movimientos.EjecutarAsync(new ListarMovimientosConsulta(desde, hasta, tipo, productoId), ct));
}
