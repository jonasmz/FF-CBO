using BuenaOnda.Application.Audit;
using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Eventos de auditoría del módulo de caja.
/// </summary>
public static class CashAudit
{
    public const string PaymentMethodEntity = "payment_method";

    public const string SessionEntity = "cash_register_session";

    public const string PaymentMethodChanged = "cash.payment_method_changed";
    public const string SessionOpened = "cash.session_opened";

    /// <summary>Datos auditables de un medio de pago.</summary>
    internal static Dictionary<string, object?> Values(PaymentMethod method) => new()
    {
        ["code"] = method.Code,
        ["name"] = method.Name,
        ["affectsCashBalance"] = method.AffectsCashBalance,
        ["isActive"] = method.IsActive,
    };

    /// <summary>Evento de alta o cambio de un medio de pago.</summary>
    internal static AuditEntry OnPaymentMethod(long paymentMethodId) =>
        new(PaymentMethodChanged, PaymentMethodEntity, paymentMethodId);

    /// <summary>Datos auditables de una sesión de caja.</summary>
    internal static Dictionary<string, object?> Values(CashRegisterSession session) => new()
    {
        ["status"] = session.Status,
        ["openingAmount"] = session.OpeningAmount.Amount,
        ["openedByUserId"] = session.OpenedByUserId.Value,
    };

    /// <summary>Evento sobre una sesión de caja.</summary>
    internal static AuditEntry OnSession(string eventType, long sessionId) =>
        new(eventType, SessionEntity, sessionId);
}
