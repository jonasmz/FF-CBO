using System.Security.Claims;
using BuenaOnda.Api.Common;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Identity;

internal static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var auth = routes.MapGroup("/auth")
            .WithTags("Identidad")
            .RequireRateLimiting(AuthRateLimitOptions.PolicyName)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapPost("/login", LoginAsync)
            .AllowAnonymous()
            .WithName("Login")
            .WithSummary("Inicia sesión")
            .WithDescription(
                "Acceso anónimo. Devuelve un access token. Responde 401 con el mismo mensaje si las "
                + "credenciales no son válidas o la cuenta está inactiva o bloqueada.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        auth.MapGet("/me", GetSession)
            .RequireAuthorization()
            .WithName("GetSession")
            .WithSummary("Datos de la sesión")
            .WithDescription("Requiere autenticación, con cualquier rol.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        Login login,
        CancellationToken cancellationToken)
    {
        var result = await login.ExecuteAsync(request.Email, request.Password, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(new LoginResponse(result.Value.Value, result.Value.ExpiresAt))
            : result.Error.ToProblem();
    }

    private static Ok<SessionResponse> GetSession(ICurrentUser currentUser, ClaimsPrincipal principal) =>
        TypedResults.Ok(new SessionResponse(
            currentUser.UserId!.Value.Value,
            principal.FindFirstValue(AccessTokenClaims.Email)!,
            currentUser.Role!.Value));
}
