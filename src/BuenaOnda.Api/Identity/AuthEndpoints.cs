using System.Security.Claims;
using BuenaOnda.Api.Common;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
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
                "Acceso anónimo. Devuelve un access token y un refresh token. Responde 401 con el mismo "
                + "mensaje si las credenciales no son válidas o la cuenta está inactiva o bloqueada.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        auth.MapPost("/refresh", RefreshAsync)
            .AllowAnonymous()
            .WithName("RefreshSession")
            .WithSummary("Renueva la sesión")
            .WithDescription(
                "Acceso anónimo con el refresh token, que queda revocado y se reemplaza por otro. Usar uno "
                + "ya utilizado o vencido responde 401 y cierra la sesión.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        auth.MapPost("/logout", LogoutAsync)
            .RequireAuthorization()
            .WithName("Logout")
            .WithSummary("Cierra la sesión")
            .WithDescription(
                "Requiere autenticación. Revoca la sesión del refresh token enviado, si es del usuario. "
                + "El access token sigue válido hasta vencer.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        auth.MapPost("/forgot-password", ForgotPasswordAsync)
            .AllowAnonymous()
            .WithName("ForgotPassword")
            .WithSummary("Pide el enlace de recuperación")
            .WithDescription(
                "Acceso anónimo. Responde 202 siempre: si el correo es de un usuario activo, recibe un enlace "
                + "que vence en 1 hora y sirve una sola vez, como mucho uno cada 5 minutos por cuenta.")
            .ProducesValidationProblem();

        auth.MapPost("/reset-password", ResetPasswordAsync)
            .AllowAnonymous()
            .WithName("ResetPassword")
            .WithSummary("Restablece la contraseña")
            .WithDescription(
                "Acceso anónimo con el correo y el token del enlace. Cierra todas las sesiones del usuario.")
            .ProducesValidationProblem();

        auth.MapPost("/change-password", ChangePasswordAsync)
            .RequireAuthorization()
            .WithName("ChangePassword")
            .WithSummary("Cambia la propia contraseña")
            .WithDescription(
                "Requiere autenticación. Cierra todas las sesiones del usuario, incluida la actual. Una "
                + "contraseña actual errónea cuenta para el bloqueo de la cuenta.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        auth.MapGet("/me", GetSession)
            .RequireAuthorization()
            .WithName("GetSession")
            .WithSummary("Datos de la sesión")
            .WithDescription("Requiere autenticación, con cualquier rol.")
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<Results<Ok<SessionTokensResponse>, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        Login login,
        HttpContext httpContext,
        CancellationToken cancellationToken) =>
        ToResponse(await login.ExecuteAsync(
            request.Email, request.Password, ClientOf(httpContext), cancellationToken));

    private static async Task<Results<Ok<SessionTokensResponse>, ProblemHttpResult>> RefreshAsync(
        RefreshTokenRequest request,
        RefreshSession refreshSession,
        HttpContext httpContext,
        CancellationToken cancellationToken) =>
        ToResponse(await refreshSession.ExecuteAsync(
            request.RefreshToken, ClientOf(httpContext), cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> LogoutAsync(
        RefreshTokenRequest request,
        Logout logout,
        CancellationToken cancellationToken)
    {
        var result = await logout.ExecuteAsync(request.RefreshToken, cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }

    private static async Task<Accepted> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        ForgotPassword forgotPassword,
        CancellationToken cancellationToken)
    {
        await forgotPassword.ExecuteAsync(request.Email, cancellationToken);

        return TypedResults.Accepted((string?)null);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ResetPasswordAsync(
        ResetPasswordRequest request,
        ResetPassword resetPassword,
        CancellationToken cancellationToken)
    {
        var result = await resetPassword.ExecuteAsync(
            request.Email, request.Token, request.NewPassword, cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ChangePasswordAsync(
        ChangePasswordRequest request,
        ChangePassword changePassword,
        CancellationToken cancellationToken)
    {
        var result = await changePassword.ExecuteAsync(
            request.CurrentPassword, request.NewPassword, cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }

    private static Ok<SessionResponse> GetSession(ICurrentUser currentUser, ClaimsPrincipal principal) =>
        TypedResults.Ok(new SessionResponse(
            currentUser.UserId!.Value.Value,
            principal.FindFirstValue(AccessTokenClaims.Email)!,
            currentUser.Role!.Value));

    private static ClientInfo ClientOf(HttpContext httpContext)
    {
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();

        return new ClientInfo(
            httpContext.Connection.RemoteIpAddress,
            userAgent.Length > 0 ? userAgent : null);
    }

    private static Results<Ok<SessionTokensResponse>, ProblemHttpResult> ToResponse(Result<SessionTokens> result)
    {
        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        var (access, refresh) = result.Value;

        return TypedResults.Ok(new SessionTokensResponse(
            access.Value, access.ExpiresAt, refresh.Value, refresh.ExpiresAt));
    }
}
