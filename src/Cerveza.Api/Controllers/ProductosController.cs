using Cerveza.Application.Abstracciones;
using Cerveza.Application.Productos.ConsultarProductos;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductosController : ControllerBase
{
    private readonly IConsultaProductos _consulta;

    public ProductosController(IConsultaProductos consulta) => _consulta = consulta;

    /// <summary>Productos con sus presentaciones, existencia en piezas y valor del inventario.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductoConsulta>>> Listar(
        [FromQuery] bool incluirInactivos = false, CancellationToken ct = default)
        => Ok(await _consulta.ListarAsync(incluirInactivos, ct));
}
