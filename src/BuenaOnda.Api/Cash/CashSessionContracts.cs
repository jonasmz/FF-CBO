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
