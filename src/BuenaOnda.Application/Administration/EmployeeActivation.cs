using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Activa y desactiva empleados. Repetir el estado actual no produce cambios.
/// </summary>
/// <remarks>No modifica al usuario vinculado: se desactiva por separado.</remarks>
public sealed class EmployeeActivation(
    IEmployeeRepository employees,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result> ActivateAsync(long id, CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, isActive: true, cancellationToken);

    public Task<Result> DeactivateAsync(long id, CancellationToken cancellationToken = default) =>
        SetActiveAsync(id, isActive: false, cancellationToken);

    private Task<Result> SetActiveAsync(long id, bool isActive, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteAsync(
            async token =>
            {
                var employee = await employees.FindAsync(id, token);

                if (employee is null)
                {
                    return AdministrationErrors.EmployeeNotFound;
                }

                var now = timeProvider.GetUtcNow();
                var changed = isActive ? employee.Activate(now) : employee.Deactivate(now);

                if (!changed)
                {
                    return Result.Success();
                }

                // La reactivación no tiene evento propio: se registra como una edición.
                var eventType = isActive
                    ? AdministrationAudit.EmployeeUpdated
                    : AdministrationAudit.EmployeeDeactivated;
                audit.Write(AdministrationAudit.OnEmployee(eventType, id) with
                {
                    OldValues = new Dictionary<string, object?> { ["isActive"] = !isActive },
                    NewValues = new Dictionary<string, object?> { ["isActive"] = isActive },
                });

                return Result.Success();
            },
            cancellationToken);
}
