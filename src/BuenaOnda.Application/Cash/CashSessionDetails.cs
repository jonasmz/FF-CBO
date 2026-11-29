using BuenaOnda.Domain.Cash;

namespace BuenaOnda.Application.Cash;

/// <summary>
/// Datos de una sesión de caja.
/// </summary>
public sealed record CashSessionDetails(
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
    /// <param name="session">Sesión ya guardada.</param>
    public static CashSessionDetails From(CashRegisterSession session) => new(
        session.Id,
        session.Status,
        session.OpeningAmount.Amount,
        session.OpenedByUserId.Value,
        session.OpenedAt,
        session.ClosedByUserId?.Value,
        session.ClosedAt,
        session.ExpectedClosingAmount?.Amount,
        session.CountedClosingAmount?.Amount,
        session.DifferenceAmount?.Amount);
}
