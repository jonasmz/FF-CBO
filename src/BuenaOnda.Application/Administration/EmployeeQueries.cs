using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Application.Administration;

/// <summary>
/// Consulta de empleados. Quien no es ADMIN solo ve los activos y sin datos de contacto.
/// </summary>
public sealed class EmployeeQueries(IEmployeeRepository employees, ICurrentUser currentUser)
{
    private bool SeesEverything => currentUser.Role == Role.Admin;

    public async Task<Page<EmployeeDetails>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var all = SeesEverything;
        var found = await employees.ListAsync(onlyActive: !all, page, cancellationToken);

        return new Page<EmployeeDetails>(
            [.. found.Items.Select(employee => EmployeeDetails.From(employee, all))], found.Total);
    }

    public async Task<Result<EmployeeDetails>> GetAsync(long id, CancellationToken cancellationToken = default)
    {
        var all = SeesEverything;
        var employee = await employees.FindAsync(id, cancellationToken);

        // Un empleado que no se puede ver se informa como inexistente.
        if (employee is null || (!all && !employee.IsActive))
        {
            return AdministrationErrors.EmployeeNotFound;
        }

        return EmployeeDetails.From(employee, all);
    }
}
