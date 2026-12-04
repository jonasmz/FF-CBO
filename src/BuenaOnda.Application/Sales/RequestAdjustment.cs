using BuenaOnda.Application.Administration;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Solicita una anulación o una cortesía, a nombre del usuario de la solicitud. Si la configuración no exige
/// aprobación, la confirma en la misma transacción.
/// </summary>
public sealed class RequestAdjustment(
    ISaleRepository sales,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IRestaurantSettingsRepository settingsRepository,
    ConfirmAdjustment confirm,
    IUnitOfWork unitOfWork)
{
    public Task<Result<AdjustmentDetails>> ExecuteAsync(
        long saleId,
        AdjustmentType adjustmentType,
        long? saleItemId,
        decimal? quantity,
        bool restock,
        string reason,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<AdjustmentDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("La solicitud requiere un usuario autenticado.");

                // Bloqueada: los límites se comprueban sin que la venta cambie a la vez.
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var requested = sale.RequestAdjustment(
                    adjustmentType,
                    saleItemId,
                    quantity,
                    restock,
                    reason,
                    userId,
                    timeProvider.GetUtcNow());

                if (requested.IsFailure)
                {
                    return requested.Error;
                }

                await sales.SaveAsync(sale, token);
                var adjustment = requested.Value;
                audit.Write(AdjustmentAudit.On(AdjustmentAudit.Requested, adjustment.Id) with
                {
                    NewValues = AdjustmentAudit.Values(adjustment),
                });

                var settings = await settingsRepository.GetAsync(token);

                // Sin aprobación se confirma en la misma transacción; las dos acciones quedan auditadas.
                return settings.RequiresReversalApproval
                    ? AdjustmentDetails.From(adjustment)
                    : await confirm.ConfirmPendingAsync(adjustment.Id, token);
            },
            cancellationToken);
}
