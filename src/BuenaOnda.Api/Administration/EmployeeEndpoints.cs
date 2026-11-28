using BuenaOnda.Api.Common;
using BuenaOnda.Api.Identity;
using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Administration;

internal static class EmployeeEndpoints
{
    private const string GetEmployeeRoute = "GetEmployee";

    public static void MapEmployeeEndpoints(this IEndpointRouteBuilder routes)
    {
        var employees = routes.MapGroup("/employees")
            .WithTags("Empleados")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        employees.MapGet("/", ListAsync)
            .WithName("ListEmployees")
            .WithSummary("Lista los empleados")
            .WithDescription(
                "Cualquier usuario autenticado; CASHIER solo ve los activos y sin datos de contacto. Ordenado "
                + "por apellido y nombre. Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        employees.MapGet("/{id:long}", GetAsync)
            .WithName(GetEmployeeRoute)
            .WithSummary("Consulta un empleado")
            .WithDescription(
                "Cualquier usuario autenticado; para CASHIER un empleado inactivo no existe y no se informan "
                + "los datos de contacto.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        employees.MapPost("/", CreateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("CreateEmployee")
            .WithSummary("Da de alta un empleado")
            .WithDescription("Solo ADMIN. El código es opcional y no puede repetirse.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);

        employees.MapPut("/{id:long}", UpdateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("UpdateEmployee")
            .WithSummary("Cambia los datos de un empleado")
            .WithDescription(
                "Solo ADMIN. Reemplaza todos los datos: los opcionales omitidos quedan vacíos. Requiere la "
                + "versión leída: si el empleado cambió desde entonces responde 409, igual que con un código "
                + "repetido.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        employees.MapPost("/{id:long}/activate", ActivateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("ActivateEmployee")
            .WithSummary("Activa un empleado")
            .WithDescription("Solo ADMIN. Repetirlo no produce cambios.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        employees.MapPost("/{id:long}/deactivate", DeactivateAsync)
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .WithName("DeactivateEmployee")
            .WithSummary("Desactiva un empleado")
            .WithDescription(
                "Solo ADMIN. Repetirlo no produce cambios. No desactiva al usuario vinculado.")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<Page<EmployeeResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        EmployeeQueries queries,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await queries.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<EmployeeResponse>(
            [.. result.Items.Select(EmployeeResponse.From)], result.Total));
    }

    private static async Task<Results<Ok<EmployeeResponse>, ProblemHttpResult>> GetAsync(
        long id,
        EmployeeQueries queries,
        CancellationToken cancellationToken)
    {
        var result = await queries.GetAsync(id, cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(EmployeeResponse.From(result.Value))
            : result.Error.ToProblem();
    }

    private static async Task<Results<CreatedAtRoute<EmployeeResponse>, ProblemHttpResult>> CreateAsync(
        CreateEmployeeRequest request,
        CreateEmployee createEmployee,
        CancellationToken cancellationToken)
    {
        var result = await createEmployee.ExecuteAsync(
            request.EmployeeCode, request.FirstName, request.LastName, request.Phone, cancellationToken);

        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        // Solo ADMIN llega hasta aquí: la respuesta incluye el contacto.
        var employee = EmployeeResponse.From(EmployeeDetails.From(result.Value, includeContact: true));
        return TypedResults.CreatedAtRoute(employee, GetEmployeeRoute, new { id = employee.Id });
    }

    private static async Task<Results<Ok<EmployeeResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateEmployeeRequest request,
        UpdateEmployee updateEmployee,
        CancellationToken cancellationToken)
    {
        var result = await updateEmployee.ExecuteAsync(
            id,
            request.EmployeeCode,
            request.FirstName,
            request.LastName,
            request.Phone,
            request.Version,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(EmployeeResponse.From(EmployeeDetails.From(result.Value, includeContact: true)))
            : result.Error.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> ActivateAsync(
        long id,
        EmployeeActivation activation,
        CancellationToken cancellationToken) =>
        ToResponse(await activation.ActivateAsync(id, cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> DeactivateAsync(
        long id,
        EmployeeActivation activation,
        CancellationToken cancellationToken) =>
        ToResponse(await activation.DeactivateAsync(id, cancellationToken));

    private static Results<NoContent, ProblemHttpResult> ToResponse(Result result) =>
        result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
}
