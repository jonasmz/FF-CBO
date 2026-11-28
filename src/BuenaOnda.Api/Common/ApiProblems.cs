using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace BuenaOnda.Api.Common;

/// <summary>
/// Forma común de las respuestas de error (<see cref="ProblemDetails"/>).
/// </summary>
internal static class ApiProblems
{
    private const string CodeKey = "code";

    public static ProblemDetails Create(int status, string? code = null, string? detail = null)
    {
        var problem = new ProblemDetails { Status = status, Detail = detail };

        if (code is not null)
        {
            problem.Extensions[CodeKey] = code;
        }

        Complete(problem, status);
        return problem;
    }

    /// <summary>
    /// Completa los errores que genera el propio framework (rutas inexistentes, validación, etc.).
    /// </summary>
    public static void Customize(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        Complete(problem, problem.Status ?? context.HttpContext.Response.StatusCode);

        if (CorrelationIdMiddleware.GetCorrelationId(context.HttpContext) is { } correlationId)
        {
            problem.Extensions["correlationId"] = correlationId;
        }
    }

    private static void Complete(ProblemDetails problem, int status)
    {
        var (title, defaultCode) = status switch
        {
            StatusCodes.Status400BadRequest => ("Solicitud inválida", "common.invalid_request"),
            StatusCodes.Status401Unauthorized => ("No autenticado", "common.unauthorized"),
            StatusCodes.Status403Forbidden => ("Sin permiso", "common.forbidden"),
            StatusCodes.Status404NotFound => ("Recurso inexistente", "common.not_found"),
            StatusCodes.Status405MethodNotAllowed => ("Método no permitido", "common.method_not_allowed"),
            StatusCodes.Status409Conflict => ("Conflicto", "common.conflict"),
            StatusCodes.Status413PayloadTooLarge => ("Solicitud demasiado grande", "common.payload_too_large"),
            StatusCodes.Status415UnsupportedMediaType => ("Formato no admitido", "common.unsupported_media_type"),
            StatusCodes.Status422UnprocessableEntity => ("Regla de negocio incumplida", "common.business_rule"),
            StatusCodes.Status429TooManyRequests => ("Demasiadas solicitudes", "common.too_many_requests"),
            StatusCodes.Status503ServiceUnavailable => ("Servicio no disponible", "common.unavailable"),
            >= StatusCodes.Status500InternalServerError => ("Error interno", "common.unexpected_error"),
            _ => ("Error en la solicitud", "common.request_error"),
        };

        problem.Title = title;

        if (problem is HttpValidationProblemDetails validation)
        {
            validation.Detail ??= "Uno o más datos no son válidos.";
            validation.Extensions.TryAdd(CodeKey, "common.validation_failed");

            // Los campos se nombran como en el JSON de la solicitud.
            validation.Errors = validation.Errors.ToDictionary(
                error => ToCamelCasePath(error.Key),
                error => error.Value);
        }

        problem.Extensions.TryAdd(CodeKey, defaultCode);
    }

    private static string ToCamelCasePath(string path) =>
        string.Join('.', path.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));
}
