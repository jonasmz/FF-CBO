using Microsoft.AspNetCore.Diagnostics;

namespace BuenaOnda.Api.Common;

/// <summary>
/// Convierte cualquier excepción en un <c>ProblemDetails</c> sin detalles internos.
/// </summary>
internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Las solicitudes mal formadas llegan como excepción con su propio código HTTP.
        var status = exception is BadHttpRequestException badRequest
            ? badRequest.StatusCode
            : StatusCodes.Status500InternalServerError;

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Error no controlado");
        }
        else
        {
            // Sin el mensaje de la excepción: puede incluir datos enviados por el cliente.
            logger.LogInformation("Solicitud rechazada con el código {StatusCode}", status);
        }

        var detail = status >= StatusCodes.Status500InternalServerError
            ? "Ocurrió un error inesperado."
            : "No se pudo interpretar la solicitud. Revise los parámetros y el cuerpo enviados.";
        var problem = ApiProblems.Create(status, detail: detail);

        await TypedResults.Problem(problem).ExecuteAsync(httpContext);
        return true;
    }
}
