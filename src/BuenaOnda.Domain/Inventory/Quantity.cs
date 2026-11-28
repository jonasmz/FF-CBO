namespace BuenaOnda.Domain.Inventory;

/// <summary>
/// Cantidad de stock en la unidad base del ingrediente, con cuatro decimales. Admite cualquier signo
/// (RN-05-04). Los decimales sobrantes se redondean alejándose de cero (S-01).
/// </summary>
public readonly record struct Quantity
{
    public const int Decimals = 4;

    private Quantity(decimal value) => Value = value;

    public static Quantity Zero => default;

    public decimal Value { get; }

    public static Quantity From(decimal value) =>
        new(Math.Round(value, Decimals, MidpointRounding.AwayFromZero));
}
