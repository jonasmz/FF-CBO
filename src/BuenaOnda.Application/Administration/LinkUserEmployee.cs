using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Vincula un usuario con un empleado, o quita el vínculo. Repetir el actual no produce cambios.
/// </summary>
public sealed class LinkUserEmployee(
    IUserAdministration users,
    IEmployeeRepository employees,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    /// <param name="userId">Usuario a modificar.</param>
    /// <param name="employeeId">Empleado a vincular, que reemplaza al anterior; <c>null</c> desvincula.</param>
    /// <param name="cancellationToken">Cancelación de la operación.</param>
    public Task<Result<UserAccount>> ExecuteAsync(
        UserId userId,
        long? employeeId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<UserAccount>(
            async token =>
            {
                var current = await users.FindForUpdateAsync(userId, token);

                if (current is null)
                {
                    return IdentityErrors.UserNotFound;
                }

                if (current.EmployeeId == employeeId)
                {
                    return current;
                }

                if (employeeId is { } requested)
                {
                    var employee = await employees.FindForAssignmentAsync(requested, token);

                    if (employee is null)
                    {
                        return AdministrationErrors.EmployeeNotFound;
                    }

                    if (await users.IsEmployeeLinkedAsync(requested, token))
                    {
                        return AdministrationErrors.EmployeeAlreadyLinked;
                    }

                    // RN-03-07.
                    if (!employee.IsActive)
                    {
                        return AdministrationErrors.EmployeeInactive;
                    }
                }

                var updated = await users.SetEmployeeAsync(userId, employeeId, token);

                var eventType = employeeId is null
                    ? AdministrationAudit.UserEmployeeUnlinked
                    : AdministrationAudit.UserEmployeeLinked;
                audit.Write(new AuditEntry(eventType, IdentityAudit.UserEntity, userId.Value)
                {
                    OldValues = new Dictionary<string, object?> { ["employeeId"] = current.EmployeeId },
                    NewValues = new Dictionary<string, object?> { ["employeeId"] = employeeId },
                });

                return updated;
            },
            cancellationToken);
}
