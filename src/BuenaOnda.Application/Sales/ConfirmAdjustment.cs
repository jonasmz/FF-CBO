using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using BuenaOnda.Application.Identity;
using BuenaOnda.Application.Inventory;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Confirma una anulación o cortesía en una sola transacción. En una venta completada asienta su importe en la
/// caja abierta y repone el stock que corresponda.
/// </summary>
public sealed class ConfirmAdjustment(
    ISaleRepository sales,
    IAdjustmentRepository adjustments,
    ICashSessionRepository sessions,
    ICashLedger cashLedger,
    IStockLedger stockLedger,
    ICurrentUser currentUser,
    IUserAdministration users,
    IRestaurantSettingsRepository settingsRepository,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    /// <summary>
    /// Confirma una solicitud pendiente. Si la configuración exige aprobación, solo un ADMIN puede hacerlo.
    /// </summary>
    public Task<Result<AdjustmentDetails>> ExecuteAsync(
        long adjustmentId,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<AdjustmentDetails>(
            async token =>
            {
                var settings = await settingsRepository.GetAsync(token);

                if (settings.RequiresReversalApproval && currentUser.Role != Role.Admin)
                {
                    return AdjustmentErrors.ConfirmNotAllowed;
                }

                return await ConfirmPendingAsync(adjustmentId, token);
            },
            cancellationToken);

    /// <summary>
    /// Confirma la anulación o cortesía dentro de la transacción en curso, sin comprobar la aprobación.
    /// </summary>
    internal async Task<Result<AdjustmentDetails>> ConfirmPendingAsync(
        long adjustmentId,
        CancellationToken token)
    {
        var userId = currentUser.UserId
            ?? throw new InvalidOperationException("Confirmar requiere un usuario autenticado.");
        var account = await users.FindAsync(userId, token);

        if (await adjustments.FindSaleIdAsync(adjustmentId, token) is not { } saleId)
        {
            return AdjustmentErrors.NotFound;
        }

        // Se bloquea siempre en este orden: venta, caja e ingredientes.
        var sale = await sales.LockAsync(saleId, token)
            ?? throw new InvalidOperationException("La venta del ajuste ya no existe.");
        var adjustment = sale.Adjustments.Single(candidate => candidate.Id == adjustmentId);
        var completed = sale.Status == SaleStatus.Completed;
        CashRegisterSession? session = null;

        if (completed && await sessions.FindOpenAsync(token) is { } open)
        {
            session = await sessions.LockAsync(open.Id, token);
        }

        // Leídos con la venta bloqueada: no pueden sumarse otros retornos de la línea.
        IReadOnlyList<StockMovement> lineMovements =
            completed && adjustment is { Restock: true, SaleItemId: { } itemId }
                ? await stockLedger.ListForSaleItemAsync(itemId, token)
                : [];

        var confirmed = sale.ConfirmAdjustment(
            adjustmentId,
            session,
            lineMovements,
            userId,
            account?.EmployeeId,
            timeProvider.GetUtcNow());

        if (confirmed.IsFailure)
        {
            return confirmed.Error;
        }

        var confirmation = confirmed.Value;

        await sales.SaveAsync(sale, token);

        if (confirmation.CashEntry is { } entry)
        {
            await cashLedger.AddAsync(entry, token);
        }

        if (confirmation.StockMovements.Count > 0)
        {
            var recorded = await stockLedger.RecordAsync(confirmation.StockMovements, token);

            if (recorded.IsFailure)
            {
                return recorded.Error;
            }
        }

        audit.Write(AdjustmentAudit.On(AdjustmentAudit.Confirmed, adjustmentId) with
        {
            OldValues = AdjustmentAudit.Status(AdjustmentStatus.Pending),
            NewValues = AdjustmentAudit.Confirmation(confirmation),
        });

        return AdjustmentDetails.From(confirmation.Adjustment);
    }
}
