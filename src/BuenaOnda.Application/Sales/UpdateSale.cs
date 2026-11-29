using System.Globalization;
using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Cambia el empleado y las observaciones de una venta abierta.
/// </summary>
public sealed class UpdateSale(
    ISaleRepository sales,
    IEmployeeRepository employees,
    TimeProvider timeProvider,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SaleDetails>> ExecuteAsync(
        long id,
        long? employeeId,
        string? notes,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var sale = await sales.LockAsync(id, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                if (sale.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return SalesErrors.SaleModified;
                }

                Employee? employee = null;

                if (employeeId is { } requested)
                {
                    employee = await employees.FindForAssignmentAsync(requested, token);

                    if (employee is null)
                    {
                        return AdministrationErrors.EmployeeNotFound;
                    }
                }

                var changed = sale.UpdateDetails(employee, notes, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (changed.Value)
                {
                    await sales.SaveAsync(sale, token);
                }

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
