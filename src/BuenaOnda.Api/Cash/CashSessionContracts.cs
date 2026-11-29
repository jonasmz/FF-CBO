using System.ComponentModel.DataAnnotations;
using BuenaOnda.Application.Cash;
using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Api.Cash;

/// <summary>Apertura de la caja.</summary>
public sealed record OpenCashSessionRequest(
    [Required(ErrorMessage = "El monto inicial es obligatorio.")]
    [Range(typeof(decimal), "0", "999999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El monto inicial debe estar entre 0 y 999999999999,99.")]
    decimal? OpeningAmount);

/// <summary>Cierre de la caja con el efectivo contado.</summary>
public sealed record CloseCashSessionRequest(
    [Required(ErrorMessage = "El monto contado es obligatorio.")]
    [Range(typeof(decimal), "0", "999999999999.99", ParseLimitsInInvariantCulture = true,
        ErrorMessage = "El monto contado debe estar entre 0 y 999999999999,99.")]
    decimal? CountedAmount);

/// <summary>Sesión de caja. Los datos del cierre son nulos mientras está abierta.</summary>
public sealed record CashSessionResponse(
    long Id,
    CashSessionStatus Status,
    decimal OpeningAmount,
    long OpenedByUserId,
    DateTimeOffset OpenedAt,
    long? ClosedByUserId,
    DateTimeOffset? ClosedAt,
    decimal? ExpectedClosingAmount,
    decimal? CountedClosingAmount,
    decimal? DifferenceAmount)
{
    internal static CashSessionResponse From(CashSessionDetails session) => new(
        session.Id,
        session.Status,
        session.OpeningAmount,
        session.OpenedByUserId,
        session.OpenedAt,
        session.ClosedByUserId,
        session.ClosedAt,
        session.ExpectedClosingAmount,
        session.CountedClosingAmount,
        session.DifferenceAmount);
}

/// <summary>
/// Arqueo completo de una sesión. <c>cash</c> explica el efectivo esperado, a partir de cobros y devoluciones;
/// <c>salesResult</c>, lo vendido según los asientos de la sesión. No tienen por qué coincidir: una venta puede
/// cobrarse en una sesión y completarse en otra, o quedar con saldo.
/// </summary>
public sealed record CashSessionSummaryResponse(
    CashSessionResponse Session,
    IReadOnlyList<PaymentMethodTotalsResponse> PaymentMethods,
    ManualMovementsResponse ManualMovements,
    ExpectedCashResponse Cash,
    SalesResultResponse SalesResult)
{
    internal static CashSessionSummaryResponse From(CashSessionSummary summary) => new(
        CashSessionResponse.From(summary.Session),
        [
            .. summary.PaymentMethods.Select(method => new PaymentMethodTotalsResponse(
                method.PaymentMethodId,
                method.Code,
                method.Name,
                method.AffectsCashBalance,
                method.PaymentsAmount,
                method.RefundsAmount,
                method.PaymentsAmount - method.RefundsAmount)),
        ],
        new ManualMovementsResponse(
            summary.EntryTotals.CashIn.Amount,
            summary.EntryTotals.CashOut.Amount,
            summary.EntryTotals.ManualNet.Amount),
        new ExpectedCashResponse(
            summary.Session.OpeningAmount,
            summary.CashFlow.CashPayments.Amount,
            summary.CashFlow.CashRefunds.Amount,
            summary.CashFlow.ManualNet.Amount,
            summary.ExpectedCashAmount),
        new SalesResultResponse(
            summary.EntryTotals.Sales.Amount,
            summary.EntryTotals.ProductVoids.Amount,
            summary.EntryTotals.Courtesies.Amount,
            summary.EntryTotals.Refunds.Amount,
            summary.EntryTotals.SalesResult.Amount));
}

/// <summary>Cobros y devoluciones por un medio de pago; <c>netAmount</c> es su diferencia.</summary>
public sealed record PaymentMethodTotalsResponse(
    long PaymentMethodId,
    string Code,
    string Name,
    bool AffectsCashBalance,
    decimal PaymentsAmount,
    decimal RefundsAmount,
    decimal NetAmount);

/// <summary>Movimientos manuales; <c>cashOutAmount</c> es negativo o cero.</summary>
public sealed record ManualMovementsResponse(decimal CashInAmount, decimal CashOutAmount, decimal NetAmount);

/// <summary>
/// Efectivo esperado: <c>openingAmount + paymentsAmount − refundsAmount + manualNetAmount</c>, solo con los
/// medios que afectan el efectivo.
/// </summary>
public sealed record ExpectedCashResponse(
    decimal OpeningAmount,
    decimal PaymentsAmount,
    decimal RefundsAmount,
    decimal ManualNetAmount,
    decimal ExpectedAmount);

/// <summary>
/// Resultado de ventas: <c>netAmount</c> es la suma de los demás importes; anulaciones, cortesías y reintegros
/// son negativos o cero.
/// </summary>
public sealed record SalesResultResponse(
    decimal SalesAmount,
    decimal ProductVoidsAmount,
    decimal CourtesiesAmount,
    decimal RefundsAmount,
    decimal NetAmount);
