using System.Globalization;
using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Cambia los datos y el estado de un medio de pago.
/// </summary>
public sealed class UpdatePaymentMethod(
    IPaymentMethodRepository paymentMethods,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<PaymentMethod>> ExecuteAsync(
        long id,
        string code,
        string name,
        bool affectsCashBalance,
        bool isActive,
        string version,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<PaymentMethod>(
            async token =>
            {
                var method = await paymentMethods.FindAsync(id, token);

                if (method is null)
                {
                    return CashErrors.PaymentMethodNotFound;
                }

                if (method.Version.ToString(CultureInfo.InvariantCulture) != version)
                {
                    return CashErrors.PaymentMethodModified;
                }

                var oldValues = CashAudit.Values(method);
                var changed = method.Update(code, name, affectsCashBalance, isActive, timeProvider.GetUtcNow());

                if (changed.IsFailure)
                {
                    return changed.Error;
                }

                if (!changed.Value)
                {
                    return method;
                }

                if (await paymentMethods.IsCodeTakenAsync(method.Code, id, token))
                {
                    return CashErrors.PaymentMethodCodeTaken;
                }

                if (await paymentMethods.IsNameTakenAsync(method.Name, id, token))
                {
                    return CashErrors.PaymentMethodNameTaken;
                }

                audit.Write(CashAudit.OnPaymentMethod(id) with
                {
                    OldValues = oldValues,
                    NewValues = CashAudit.Values(method),
                });

                // La versión nueva queda asignada en la entidad al guardar.
                return method;
            },
            cancellationToken);
}
