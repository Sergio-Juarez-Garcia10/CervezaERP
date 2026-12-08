using Cerveza.Api.Contratos;
using Cerveza.Api.Seguridad;
using Cerveza.Application.Usuarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Controllers;

/// <summary>Administración de usuarios: solo el dueño.</summary>
[ApiController]
[Authorize(Roles = Roles.Dueno)]
[Route("api/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly IListarUsuariosHandler _listar;
    private readonly ICrearUsuarioHandler _crear;
    private readonly ICambiarEstadoUsuarioHandler _cambiarEstado;
    private readonly IRestablecerContrasenaHandler _restablecer;

    public UsuariosController(
        IListarUsuariosHandler listar,
        ICrearUsuarioHandler crear,
        ICambiarEstadoUsuarioHandler cambiarEstado,
        IRestablecerContrasenaHandler restablecer)
    {
        _listar = listar;
        _crear = crear;
        _cambiarEstado = cambiarEstado;
        _restablecer = restablecer;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UsuarioResumen>>> Listar(CancellationToken ct)
        => Ok(await _listar.EjecutarAsync(ct));

    [HttpPost]
    public async Task<ActionResult<UsuarioResumen>> Crear([FromBody] CrearUsuarioRequest request, CancellationToken ct)
        => Ok(await _crear.EjecutarAsync(request.ToComando(), ct));

    [HttpPut("{id:long}/activo")]
    public async Task<ActionResult<UsuarioResumen>> CambiarEstado(
        long id, [FromBody] CambiarEstadoRequest request, CancellationToken ct)
        => Ok(await _cambiarEstado.EjecutarAsync(new CambiarEstadoUsuarioComando(id, request.Activo), ct));

    [HttpPost("{id:long}/restablecer-contrasena")]
    public async Task<IActionResult> RestablecerContrasena(
        long id, [FromBody] RestablecerContrasenaRequest request, CancellationToken ct)
    {
        await _restablecer.EjecutarAsync(
            new RestablecerContrasenaComando(id, request.ContrasenaNueva ?? string.Empty), ct);
        return NoContent();
    }
}
