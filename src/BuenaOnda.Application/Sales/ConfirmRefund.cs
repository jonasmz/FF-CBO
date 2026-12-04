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

/// <summary>Devolución pedida al confirmar un reintegro.</summary>
public sealed record RefundPaymentInput(long PaymentMethodId, decimal Amount, string? Reference);

/// <summary>
/// Confirma un reintegro en una sola transacción: registra sus devoluciones en la caja abierta, asienta su total
/// y repone el stock que corresponda.
/// </summary>
public sealed class ConfirmRefund(
    ISaleRepository sales,
    IRefundRepository refunds,
    ICashSessionRepository sessions,
    IPaymentMethodRepository paymentMethods,
    ICashFlowQuery cashFlow,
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
    public Task<Result<RefundDetails>> ExecuteAsync(
        long refundId,
        IReadOnlyList<RefundPaymentInput> payments,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<RefundDetails>(
            async token =>
            {
                var settings = await settingsRepository.GetAsync(token);

                if (settings.RequiresReversalApproval && currentUser.Role != Role.Admin)
                {
                    return RefundErrors.ConfirmNotAllowed;
                }

                return await ConfirmPendingAsync(refundId, payments, token);
            },
            cancellationToken);

    /// <summary>
    /// Confirma el reintegro dentro de la transacción en curso, sin comprobar la aprobación.
    /// </summary>
    internal async Task<Result<RefundDetails>> ConfirmPendingAsync(
        long refundId,
        IReadOnlyList<RefundPaymentInput> payments,
        CancellationToken token)
    {
        var userId = currentUser.UserId
            ?? throw new InvalidOperationException("Confirmar requiere un usuario autenticado.");
        var account = await users.FindAsync(userId, token);

        if (await refunds.FindSaleIdAsync(refundId, token) is not { } saleId)
        {
            return RefundErrors.NotFound;
        }

        // Se bloquea siempre en este orden: venta, caja, medios de pago e ingredientes.
        var sale = await sales.LockAsync(saleId, token)
            ?? throw new InvalidOperationException("La venta del reintegro ya no existe.");
        var refund = sale.Refunds.Single(candidate => candidate.Id == refundId);
        CashRegisterSession? session = null;
        CashFlow? flow = null;

        if (await sessions.FindOpenAsync(token) is { } open)
        {
            session = await sessions.LockAsync(open.Id, token);
            flow = await cashFlow.GetAsync(open.Id, token);
        }

        var methods = new Dictionary<long, PaymentMethod>();

        foreach (var methodId in payments.Select(payment => payment.PaymentMethodId).Distinct().Order())
        {
            if (await paymentMethods.FindForUseAsync(methodId, token) is not { } method)
            {
                return CashErrors.PaymentMethodNotFound;
            }

            methods.Add(methodId, method);
        }

        // Leídos con la venta bloqueada: no pueden sumarse otros retornos de las líneas.
        var movements = new Dictionary<long, IReadOnlyList<StockMovement>>();

        foreach (var itemId in refund.Items.Where(item => item.Restock)
            .Select(item => item.SaleItemId)
            .Distinct())
        {
            movements.Add(itemId, await stockLedger.ListForSaleItemAsync(itemId, token));
        }

        var confirmed = sale.ConfirmRefund(
            refundId,
            [
                .. payments.Select(payment => new RefundPaymentLine(
                    methods[payment.PaymentMethodId], payment.Amount, payment.Reference)),
            ],
            session,
            flow,
            movements,
            userId,
            account?.EmployeeId,
            timeProvider.GetUtcNow());

        if (confirmed.IsFailure)
        {
            return confirmed.Error;
        }

        var confirmation = confirmed.Value;

        await sales.SaveAsync(sale, token);
        await cashLedger.AddAsync(confirmation.CashEntry, token);

        if (confirmation.StockMovements.Count > 0)
        {
            var recorded = await stockLedger.RecordAsync(confirmation.StockMovements, token);

            if (recorded.IsFailure)
            {
                return recorded.Error;
            }
        }

        audit.Write(RefundAudit.On(RefundAudit.Confirmed, refundId) with
        {
            OldValues = RefundAudit.Status(RefundStatus.Pending),
            NewValues = RefundAudit.Confirmation(confirmation),
        });

        return RefundDetails.From(confirmation.Refund);
    }
}
