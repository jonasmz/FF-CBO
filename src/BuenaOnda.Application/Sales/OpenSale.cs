using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Catalog;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Abre una venta de mesa o directa, a nombre del usuario de la solicitud.
/// </summary>
public sealed class OpenSale(
    ISaleRepository sales,
    IDiningTableRepository tables,
    IEmployeeRepository employees,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SaleDetails>> ExecuteAsync(
        SaleType saleType,
        long? tableId,
        long? employeeId,
        string? notes,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("La venta requiere un usuario autenticado.");
                DiningTable? table = null;
                Employee? employee = null;

                if (tableId is { } requestedTable)
                {
                    table = await tables.FindAsync(requestedTable, token);

                    if (table is null)
                    {
                        return CatalogErrors.TableNotFound;
                    }
                }

                if (employeeId is { } requestedEmployee)
                {
                    // Bloqueado: no puede desactivarse mientras se le asigna la venta.
                    employee = await employees.FindForAssignmentAsync(requestedEmployee, token);

                    if (employee is null)
                    {
                        return AdministrationErrors.EmployeeNotFound;
                    }
                }

                var opened = Sale.Open(saleType, table, employee, notes, userId, timeProvider.GetUtcNow());

                if (opened.IsFailure)
                {
                    return opened.Error;
                }

                var sale = opened.Value;

                // El índice único cubre las aperturas simultáneas; esta consulta da el motivo preciso.
                if (sale.TableId is { } occupied && await sales.IsTableOccupiedAsync(occupied, token))
                {
                    return SalesErrors.TableOccupied;
                }

                await sales.AddAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.Opened, sale.Id) with
                {
                    NewValues = SaleAudit.Values(sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
