using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;

namespace BuenaOnda.Domain.Tests.Cash;

public class CashClosingTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Closing_compares_the_counted_cash_with_the_opening_plus_the_movements()
    {
        var user = new UserId(1);
        var session = CashRegisterSession.Open(1000m, user, Now).Value;

        // Ingreso 500 y egreso 200.
        var result = session.Close(1250m, new CashFlow(Money.From(300m)), user, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(CashSessionStatus.Closed, session.Status);
        Assert.Equal(1300m, session.ExpectedClosingAmount?.Amount);
        Assert.Equal(1250m, session.CountedClosingAmount?.Amount);
        Assert.Equal(-50m, session.DifferenceAmount?.Amount);
    }
}
