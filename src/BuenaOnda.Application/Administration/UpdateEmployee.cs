using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Cambia los datos de un empleado.
/// </summary>
public sealed class UpdateEmployee(
    IEmployeeRepository employees,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Employee>> ExecuteAsync(
        long id,
        string? employeeCode,
        string firstName,
        string lastName,
        string? phone,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<Employee>(
            async token =>
            {
                var employee = await employees.FindAsync(id, token);

                if (employee is null)
                {
                    return AdministrationErrors.EmployeeNotFound;
                }

                if (employee.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return AdministrationErrors.EmployeeModified;
                }

                var oldValues = AdministrationAudit.Values(employee);
                var changed = employee.Update(employeeCode, firstName, lastName, phone, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return employee;
                }

                if (employee.EmployeeCode is { } code
                    && await employees.IsCodeTakenAsync(code, id, token))
                {
                    return AdministrationErrors.EmployeeCodeTaken;
                }

                audit.Write(AdministrationAudit.OnEmployee(AdministrationAudit.EmployeeUpdated, id) with
                {
                    OldValues = oldValues,
                    NewValues = AdministrationAudit.Values(employee),
                });

                // La versión nueva queda asignada en la entidad al guardar.
                return employee;
            },
            cancellationToken);
}
