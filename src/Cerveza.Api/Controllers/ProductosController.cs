using Cerveza.Api.Contratos;
using Cerveza.Application.Abstracciones;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

[ApiController]
[Route("api/productos")]
public class ProductosController : ControllerBase
{
    private readonly IConsultaProductos _consulta;
    private readonly IUsuarioActual _usuario;

    public ProductosController(IConsultaProductos consulta, IUsuarioActual usuario)
    {
        _consulta = consulta;
        _usuario = usuario;
    }

    /// <summary>
    /// Productos con sus presentaciones y existencia. Los empleados no ven costos ni valor del inventario.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductoRespuesta>>> Listar(
        [FromQuery] bool incluirInactivos = false, CancellationToken ct = default)
    {
        var verCostos = _usuario.EsDueno;

        // Ver productos y presentaciones desactivados (para administrar el catálogo) es cosa del dueño.
        var productos = await _consulta.ListarAsync(incluirInactivos && verCostos, ct);

        return Ok(productos.Select(p => ProductoRespuesta.De(p, verCostos)).ToList());
    }
}
