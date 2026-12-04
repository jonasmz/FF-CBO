using BuenaOnda.Api.Identity;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.PrintAgent;

internal static class PrintAgentEndpoints
{
    public static void MapPrintAgentEndpoints(this IEndpointRouteBuilder routes)
    {
        var printAgent = routes.MapGroup("/print-agent")
            .WithTags("Agente de impresión")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        printAgent.MapGet("/{platform}", Download)
            .WithName("DownloadPrintAgent")
            .WithSummary("Descarga el agente de impresión")
            .WithDescription(
                "Solo ADMIN. platform: windows (.zip) o linux (.tar.gz), ambos x64. Trae el agente autónomo (no "
                + "requiere .NET), su configuración con el origen de la aplicación y el instalador que lo deja "
                + "corriendo como servicio. 404 si la plataforma no existe o el servidor no tiene el paquete.")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static Results<FileStreamHttpResult, ProblemHttpResult> Download(
        string platform,
        HttpRequest request,
        PrintAgentPackages packages)
    {
        var package = PrintAgentPackages.IsPlatform(platform) ? packages.Create(platform, request) : null;

        return package is null
            ? TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "El agente de impresión para esa plataforma no está disponible en este servidor.")
            : TypedResults.Stream(package.Content, package.ContentType, package.FileName);
    }
}
