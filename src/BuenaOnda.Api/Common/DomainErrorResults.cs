using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Common;

/// <summary>
/// Traducción de los errores de dominio a respuestas HTTP.
/// </summary>
internal static class DomainErrorResults
{
    public static ProblemHttpResult ToProblem(this DomainError error) =>
        TypedResults.Problem(ApiProblems.Create(StatusCodeFor(error.Type), error.Code, error.Message));

    private static int StatusCodeFor(DomainErrorType type) => type switch
    {
        DomainErrorType.Validation => StatusCodes.Status400BadRequest,
        DomainErrorType.NotFound => StatusCodes.Status404NotFound,
        DomainErrorType.Conflict => StatusCodes.Status409Conflict,
        DomainErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        DomainErrorType.Unauthenticated => StatusCodes.Status401Unauthorized,
        DomainErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de error sin código HTTP."),
    };
}
