using BuenaOnda.Api.Common;
using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BuenaOnda.Api.Identity;

internal static class UserEndpoints
{
    private const string GetUserRoute = "GetUser";

    public static void MapUserEndpoints(this IEndpointRouteBuilder routes)
    {
        var users = routes.MapGroup("/users")
            .WithTags("Usuarios")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        users.MapGet("/", ListAsync)
            .WithName("ListUsers")
            .WithSummary("Lista los usuarios")
            .WithDescription("Solo ADMIN. Paginado: page desde 1; pageSize 20 por defecto y 100 como máximo.")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        users.MapGet("/{id:long}", GetAsync)
            .WithName(GetUserRoute)
            .WithSummary("Consulta un usuario")
            .WithDescription("Solo ADMIN.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        users.MapPost("/", CreateAsync)
            .WithName("CreateUser")
            .WithSummary("Da de alta un usuario")
            .WithDescription("Solo ADMIN. Con password la cuenta queda lista para iniciar sesión; sin ella, el usuario recibe por correo el enlace para definirla. Con employee se crea y vincula también su empleado, todo o nada.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        users.MapPut("/{id:long}", UpdateAsync)
            .WithName("UpdateUser")
            .WithSummary("Cambia el correo o el rol")
            .WithDescription(
                "Solo ADMIN. Requiere la versión leída: si el usuario cambió desde entonces responde 409. Un "
                + "password informado reemplaza al actual. Un cambio de rol o de contraseña cierra sus sesiones. El último ADMIN activo no puede dejar de serlo.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        users.MapPost("/{id:long}/activate", ActivateAsync)
            .WithName("ActivateUser")
            .WithSummary("Activa un usuario")
            .WithDescription("Solo ADMIN. Repetirlo no produce cambios.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        users.MapPost("/{id:long}/deactivate", DeactivateAsync)
            .WithName("DeactivateUser")
            .WithSummary("Desactiva un usuario")
            .WithDescription(
                "Solo ADMIN. Cierra sus sesiones; el access token ya emitido sirve hasta vencer. El último "
                + "ADMIN activo no se puede desactivar.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        users.MapPut("/{id:long}/employee", LinkEmployeeAsync)
            .WithName("LinkUserEmployee")
            .WithSummary("Vincula o desvincula un empleado")
            .WithDescription(
                "Solo ADMIN. employeeId reemplaza al vínculo actual; null lo quita. Un empleado vinculado "
                + "con otro usuario responde 409 y uno inactivo, 422. Repetir el vínculo no produce cambios.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<Results<Ok<Page<UserResponse>>, ProblemHttpResult>> ListAsync(
        int? page,
        int? pageSize,
        UserQueries users,
        CancellationToken cancellationToken)
    {
        var request = PageRequest.Create(page, pageSize);

        if (request.IsFailure)
        {
            return request.Error.ToProblem();
        }

        var result = await users.ListAsync(request.Value, cancellationToken);

        return TypedResults.Ok(new Page<UserResponse>([.. result.Items.Select(UserResponse.From)], result.Total));
    }

    private static async Task<Results<Ok<UserResponse>, ProblemHttpResult>> GetAsync(
        long id,
        UserQueries users,
        CancellationToken cancellationToken) =>
        ToResponse(await users.GetAsync(new UserId(id), cancellationToken));

    private static async Task<Results<CreatedAtRoute<UserResponse>, ProblemHttpResult>> CreateAsync(
        CreateUserRequest request,
        CreateUser createUser,
        CancellationToken cancellationToken)
    {
        var result = await createUser.ExecuteAsync(request.Email, request.Role!.Value, request.Password,
            request.Employee is { } e ? new NewEmployeeData(e.EmployeeCode, e.FirstName, e.LastName, e.Phone) : null,
            cancellationToken);

        return result.IsSuccess
            ? TypedResults.CreatedAtRoute(
                UserResponse.From(result.Value), GetUserRoute, new { id = result.Value.Id.Value })
            : result.Error.ToProblem();
    }

    private static async Task<Results<Ok<UserResponse>, ProblemHttpResult>> UpdateAsync(
        long id,
        UpdateUserRequest request,
        UpdateUser updateUser,
        CancellationToken cancellationToken) =>
        ToResponse(await updateUser.ExecuteAsync(
            new UserId(id), request.Email, request.Role!.Value, request.Version, request.Password, cancellationToken));

    private static async Task<Results<Ok<UserResponse>, ProblemHttpResult>> LinkEmployeeAsync(
        long id,
        LinkEmployeeRequest request,
        LinkUserEmployee linkUserEmployee,
        CancellationToken cancellationToken) =>
        ToResponse(await linkUserEmployee.ExecuteAsync(new UserId(id), request.EmployeeId, cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> ActivateAsync(
        long id,
        UserActivation activation,
        CancellationToken cancellationToken) =>
        ToResponse(await activation.ActivateAsync(new UserId(id), cancellationToken));

    private static async Task<Results<NoContent, ProblemHttpResult>> DeactivateAsync(
        long id,
        UserActivation activation,
        CancellationToken cancellationToken) =>
        ToResponse(await activation.DeactivateAsync(new UserId(id), cancellationToken));

    private static Results<Ok<UserResponse>, ProblemHttpResult> ToResponse(Result<UserAccount> result) =>
        result.IsSuccess
            ? TypedResults.Ok(UserResponse.From(result.Value))
            : result.Error.ToProblem();

    private static Results<NoContent, ProblemHttpResult> ToResponse(Result result) =>
        result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
}
