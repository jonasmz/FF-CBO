using BuenaOnda.Application.Common;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Consulta de medios de pago, activos e inactivos.
/// </summary>
public sealed class PaymentMethodQueries(IPaymentMethodRepository paymentMethods)
{
    public async Task<Page<PaymentMethodDetails>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken = default)
    {
        var found = await paymentMethods.ListAsync(page, cancellationToken);

        return new Page<PaymentMethodDetails>([.. found.Items.Select(PaymentMethodDetails.From)], found.Total);
    }
}
