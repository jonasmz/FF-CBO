using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Cash;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;

namespace BuenaOnda.Application.Sales;

/// <summary>
/// Registra un cobro en la caja abierta, a nombre del usuario de la solicitud.
/// </summary>
public sealed class RecordPayment(
    ISaleRepository sales,
    ICashSessionRepository sessions,
    IPaymentMethodRepository paymentMethods,
    ICashFlowQuery cashFlow,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<SaleDetails>> ExecuteAsync(
        long saleId,
        long paymentMethodId,
        decimal amount,
        string? reference,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<SaleDetails>(
            async token =>
            {
                var userId = currentUser.UserId
                    ?? throw new InvalidOperationException("El cobro requiere un usuario autenticado.");

                // Primero la venta y después la caja, como en toda operación que bloquea ambas.
                var sale = await sales.LockAsync(saleId, token);

                if (sale is null)
                {
                    return SalesErrors.SaleNotFound;
                }

                var open = await sessions.FindOpenAsync(token);

                if (open is null)
                {
                    return CashErrors.SessionRequired;
                }

                // Bloqueada: no puede cerrarse ni recibir otro asiento mientras se registra el cobro.
                var session = await sessions.LockAsync(open.Id, token)
                    ?? throw new InvalidOperationException("La sesión de caja abierta ya no existe.");
                var method = await paymentMethods.FindForUseAsync(paymentMethodId, token);

                if (method is null)
                {
                    return CashErrors.PaymentMethodNotFound;
                }

                var flow = await cashFlow.GetAsync(session.Id, token);
                var recorded = sale.RecordPayment(
                    method, session, flow, amount, reference, userId, timeProvider.GetUtcNow());

                if (recorded.IsFailure)
                {
                    return recorded.Error;
                }

                await sales.SaveAsync(sale, token);
                audit.Write(SaleAudit.OnSale(SaleAudit.PaymentRecorded, saleId) with
                {
                    NewValues = SaleAudit.Values(recorded.Value, sale),
                });

                return SaleDetails.From(sale);
            },
            cancellationToken);
}
