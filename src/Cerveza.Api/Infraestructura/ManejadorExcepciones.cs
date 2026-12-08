using Cerveza.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Cerveza.Api.Infraestructura;

/// <summary>Traduce las excepciones del negocio a respuestas HTTP claras.</summary>
internal sealed class ManejadorExcepciones : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext contexto, Exception excepcion, CancellationToken ct)
    {
        var (estado, titulo) = excepcion switch
        {
            CredencialesInvalidasException => (StatusCodes.Status401Unauthorized, "Credenciales inválidas"),
            ReglaDeNegocioException => (StatusCodes.Status422UnprocessableEntity, "No se pudo completar la operación"),
            RecursoNoEncontradoException => (StatusCodes.Status404NotFound, "No encontrado"),
            _ => (0, string.Empty)
        };

        if (estado == 0)
            return false; // cualquier otra excepción sigue como 500

        contexto.Response.StatusCode = estado;
        await contexto.Response.WriteAsJsonAsync(
            new ProblemDetails { Status = estado, Title = titulo, Detail = excepcion.Message }, ct);
        return true;
    }
}
