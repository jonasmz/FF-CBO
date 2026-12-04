using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Administration;

internal static class SettingsEndpoints
{
    public static void MapSettingsEndpoints(this IEndpointRouteBuilder routes)
    {
        var settings = routes.MapGroup("/settings")
            .WithTags("Configuración")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        settings.MapGet("/", GetAsync)
            .WithName("GetSettings")
            .WithSummary("Consulta la configuración del restaurante")
            .WithDescription("Cualquier usuario autenticado.");

        settings.MapPut("/", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("UpdateSettings")
            .WithSummary("Actualiza la configuración del restaurante")
            .WithDescription(
                "Solo ADMIN. Reemplaza todos los datos: los opcionales omitidos quedan vacíos. Requiere la "
                + "versión leída: si la configuración cambió desde entonces responde 409. requiresReversalApproval: si "
                + "las anulaciones, cortesías y reintegros esperan la aprobación de un ADMIN; sin ella se confirman al "
                + "crearlas.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Ok<SettingsResponse>> GetAsync(
        SettingsQueries queries,
        IRestaurantCalendar calendar,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(SettingsResponse.From(await queries.GetAsync(cancellationToken), calendar.TimeZone));

    private static async Task<Results<Ok<SettingsResponse>, ProblemHttpResult>> UpdateAsync(
        UpdateSettingsRequest request,
        UpdateSettings updateSettings,
        IRestaurantCalendar calendar,
        CancellationToken cancellationToken)
    {
        var result = await updateSettings.ExecuteAsync(
            request.Name,
            request.Address,
            request.Phone,
            request.Email,
            request.CurrencyCode,
            request.RequiresReversalApproval!.Value,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(SettingsResponse.From(result.Value, calendar.TimeZone))
            : result.Error.ToProblem();
    }
}
