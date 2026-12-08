using Cerveza.Api.Contratos;
using Cerveza.Api.Seguridad;
using Cerveza.Application.Catalogo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

/// <summary>Alta y edición del catálogo de productos y presentaciones: solo el dueño.</summary>
[ApiController]
[Authorize(Roles = Roles.Dueno)]
[Route("api/catalogo")]
public class CatalogoController : ControllerBase
{
    private readonly ICrearProductoHandler _crearProducto;
    private readonly IActualizarProductoHandler _actualizarProducto;
    private readonly ICambiarEstadoProductoHandler _estadoProducto;
    private readonly IAgregarPresentacionHandler _agregarPresentacion;
    private readonly IActualizarPresentacionHandler _actualizarPresentacion;
    private readonly ICambiarEstadoPresentacionHandler _estadoPresentacion;

    public CatalogoController(
        ICrearProductoHandler crearProducto,
        IActualizarProductoHandler actualizarProducto,
        ICambiarEstadoProductoHandler estadoProducto,
        IAgregarPresentacionHandler agregarPresentacion,
        IActualizarPresentacionHandler actualizarPresentacion,
        ICambiarEstadoPresentacionHandler estadoPresentacion)
    {
        _crearProducto = crearProducto;
        _actualizarProducto = actualizarProducto;
        _estadoProducto = estadoProducto;
        _agregarPresentacion = agregarPresentacion;
        _actualizarPresentacion = actualizarPresentacion;
        _estadoPresentacion = estadoPresentacion;
    }

    [HttpPost("productos")]
    public async Task<ActionResult<CatalogoCreado>> CrearProducto(
        [FromBody] CrearProductoRequest request, CancellationToken ct)
        => Ok(new CatalogoCreado(await _crearProducto.EjecutarAsync(request.ToComando(), ct)));

    [HttpPut("productos/{id:long}")]
    public async Task<IActionResult> ActualizarProducto(
        long id, [FromBody] ActualizarProductoRequest request, CancellationToken ct)
    {
        await _actualizarProducto.EjecutarAsync(
            new ActualizarProductoComando(id, request.Nombre ?? string.Empty, request.Marca), ct);
        return NoContent();
    }

    [HttpPut("productos/{id:long}/activo")]
    public async Task<IActionResult> CambiarEstadoProducto(
        long id, [FromBody] CambiarEstadoCatalogoRequest request, CancellationToken ct)
    {
        await _estadoProducto.EjecutarAsync(new CambiarEstadoProductoComando(id, request.Activo), ct);
        return NoContent();
    }

    [HttpPost("productos/{id:long}/presentaciones")]
    public async Task<ActionResult<CatalogoCreado>> AgregarPresentacion(
        long id, [FromBody] PresentacionRequest request, CancellationToken ct)
        => Ok(new CatalogoCreado(
            await _agregarPresentacion.EjecutarAsync(new AgregarPresentacionComando(id, request.ToNueva()), ct)));

    [HttpPut("presentaciones/{id:long}")]
    public async Task<IActionResult> ActualizarPresentacion(
        long id, [FromBody] ActualizarPresentacionRequest request, CancellationToken ct)
    {
        await _actualizarPresentacion.EjecutarAsync(
            new ActualizarPresentacionComando(
                id, request.Nombre ?? string.Empty, request.PrecioVenta, request.SeCompra, request.SeVende),
            ct);
        return NoContent();
    }

    [HttpPut("presentaciones/{id:long}/activo")]
    public async Task<IActionResult> CambiarEstadoPresentacion(
        long id, [FromBody] CambiarEstadoCatalogoRequest request, CancellationToken ct)
    {
        await _estadoPresentacion.EjecutarAsync(new CambiarEstadoPresentacionComando(id, request.Activo), ct);
        return NoContent();
    }
}
