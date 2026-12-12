using System.Security.Claims;
using Cerveza.Api.Contratos;
using Cerveza.Api.Seguridad;
using Cerveza.Application.Autenticacion;
using Cerveza.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Cerveza.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IIniciarSesionHandler _iniciarSesion;
    private readonly ICambiarContrasenaHandler _cambiarContrasena;

    public AuthController(IIniciarSesionHandler iniciarSesion, ICambiarContrasenaHandler cambiarContrasena)
    {
        _iniciarSesion = iniciarSesion;
        _cambiarContrasena = cambiarContrasena;
    }

    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<ActionResult<SesionRespuesta>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var sesion = await _iniciarSesion.EjecutarAsync(
            new IniciarSesionComando(
                request.Usuario ?? string.Empty,
                request.Contrasena ?? string.Empty,
                HttpContext.Connection.RemoteIpAddress?.ToString()),
            ct);

        await AbrirSesionAsync(sesion);
        return Ok(SesionRespuesta.De(sesion));
    }

    // Anónimo a propósito: así se puede cerrar la sesión aunque ya haya expirado.
    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    /// <summary>Quién tiene la sesión abierta. El frontend lo consulta al cargar.</summary>
    [HttpGet("yo")]
    public ActionResult<SesionRespuesta> Yo()
    {
        var id = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var rol = Enum.Parse<RolUsuario>(User.FindFirstValue(ClaimTypes.Role)!);

        return Ok(new SesionRespuesta(
            id,
            User.FindFirstValue(ClaimTypes.Name)!,
            User.FindFirstValue(ClaimsSesion.NombreCompleto)!,
            rol));
    }

    [HttpPost("cambiar-contrasena")]
    public async Task<ActionResult<SesionRespuesta>> CambiarContrasena(
        [FromBody] CambiarContrasenaRequest request, CancellationToken ct)
    {
        var sesion = await _cambiarContrasena.EjecutarAsync(
            new CambiarContrasenaComando(request.ContrasenaActual ?? string.Empty, request.ContrasenaNueva ?? string.Empty),
            ct);

        // El sello de seguridad cambió: se renueva la cookie para que esta sesión siga válida.
        await AbrirSesionAsync(sesion);
        return Ok(SesionRespuesta.De(sesion));
    }

    private Task AbrirSesionAsync(UsuarioSesion sesion)
        => HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            ClaimsSesion.Crear(sesion),
            new AuthenticationProperties { IsPersistent = false });
}
