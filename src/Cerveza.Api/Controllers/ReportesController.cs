using Cerveza.Api.Seguridad;
using Cerveza.Application.Reportes.UtilidadDiaria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Dueno)]
[Route("api/reportes")]
public class ReportesController : ControllerBase
{
    private readonly IObtenerReporteUtilidadDiariaHandler _utilidadDiaria;

    public ReportesController(IObtenerReporteUtilidadDiariaHandler utilidadDiaria)
        => _utilidadDiaria = utilidadDiaria;

    /// <param name="fecha">Día local del negocio en formato AAAA-MM-DD. Si se omite, es hoy.</param>
    [HttpGet("utilidad-diaria")]
    public async Task<ActionResult<ReporteUtilidadDiaria>> UtilidadDiaria(
        [FromQuery] DateOnly? fecha, CancellationToken ct)
        => Ok(await _utilidadDiaria.EjecutarAsync(fecha, ct));
}
