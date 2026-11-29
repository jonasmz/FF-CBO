using BuenaOnda.Application.Audit;
using BuenaOnda.Application.Common;
using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Da de alta un medio de pago.
/// </summary>
public sealed class CreatePaymentMethod(
    IPaymentMethodRepository paymentMethods,
    TimeProvider timeProvider,
    IAuditWriter audit,
    IUnitOfWork unitOfWork)
{
    public Task<Result<PaymentMethod>> ExecuteAsync(
        string code,
        string name,
        bool affectsCashBalance,
        CancellationToken cancellationToken = default) =>
        unitOfWork.ExecuteAsync<PaymentMethod>(
            async token =>
            {
                var created = PaymentMethod.Create(code, name, affectsCashBalance, timeProvider.GetUtcNow());

                if (created.IsFailure)
                {
                    return created;
                }

                var method = created.Value;

                // Las restricciones únicas cubren las altas simultáneas; estas consultas dan el motivo preciso.
                if (await paymentMethods.IsCodeTakenAsync(method.Code, cancellationToken: token))
                {
                    return CashErrors.PaymentMethodCodeTaken;
                }

                if (await paymentMethods.IsNameTakenAsync(method.Name, cancellationToken: token))
                {
                    return CashErrors.PaymentMethodNameTaken;
                }

                await paymentMethods.AddAsync(method, token);
                audit.Write(CashAudit.OnPaymentMethod(method.Id) with
                {
                    NewValues = CashAudit.Values(method),
                });

                return method;
            },
            cancellationToken);
}
