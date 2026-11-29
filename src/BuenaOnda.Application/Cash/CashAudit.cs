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
    public const string MovementRecorded = "cash.movement_recorded";
    public const string SessionClosed = "cash.session_closed";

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
        ["closedByUserId"] = session.ClosedByUserId?.Value,
        ["expectedClosingAmount"] = session.ExpectedClosingAmount?.Amount,
        ["countedClosingAmount"] = session.CountedClosingAmount?.Amount,
        ["differenceAmount"] = session.DifferenceAmount?.Amount,
    };

    /// <summary>Datos auditables de un asiento y el efectivo esperado que dejó.</summary>
    internal static Dictionary<string, object?> Values(CashEntry entry, decimal expectedCashAmount) => new()
    {
        ["entryId"] = entry.Id,
        ["entryType"] = entry.EntryType,
        ["amount"] = entry.Amount.Amount,
        ["description"] = entry.Description,
        ["expectedCashAmount"] = expectedCashAmount,
    };

    /// <summary>Evento sobre una sesión de caja.</summary>
    internal static AuditEntry OnSession(string eventType, long sessionId) =>
        new(eventType, SessionEntity, sessionId);
}
