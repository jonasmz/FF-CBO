using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Da de alta un empleado.
/// </summary>
public sealed class CreateEmployee(
    IEmployeeRepository employees,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<Employee>> ExecuteAsync(
        string? employeeCode,
        string firstName,
        string lastName,
        string? phone,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<Employee>(
            async token =>
            {
                var created = Employee.Create(employeeCode, firstName, lastName, phone, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created;
                }

                var employee = created.Value;

                // El índice único cubre las altas simultáneas; esta consulta da el motivo preciso.
                if (employee.EmployeeCode is { } code
                    && await employees.IsCodeTakenAsync(code, cancellationToken: token))
                {
                    return AdministrationErrors.EmployeeCodeTaken;
                }

                await employees.AddAsync(employee, token);
                audit.Write(AdministrationAudit.OnEmployee(AdministrationAudit.EmployeeCreated, employee.Id) with
                {
                    NewValues = AdministrationAudit.Values(employee),
                });

                return employee;
            },
            cancellationToken);
}
