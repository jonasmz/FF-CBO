namespace BuenaOnda.Domain.Common;

/// <summary>
/// Importe con dos decimales. Los decimales sobrantes se redondean alejándose de cero (S-01).
/// </summary>
public readonly record struct Money
{
    public const int Decimals = 2;

    private Money(decimal amount) => Amount = amount;

    public decimal Amount { get; }

    public static Money From(decimal amount) =>
        new(Math.Round(amount, Decimals, MidpointRounding.AwayFromZero));
}
