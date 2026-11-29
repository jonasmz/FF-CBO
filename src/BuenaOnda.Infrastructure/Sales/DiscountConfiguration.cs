using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class DiscountConfiguration : IEntityTypeConfiguration<Discount>
{
    private const int ValuePrecision = 12;

    private const string Percentage = "PERCENTAGE";
    private const string FixedAmount = "FIXED_AMOUNT";

    public void Configure(EntityTypeBuilder<Discount> builder)
    {
        builder.ToTable(
            "discounts",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_discounts_type", $"discount_type IN ('{Percentage}', '{FixedAmount}')");
                table.HasCheckConstraint(
                    "ck_discounts_value",
                    $"value > 0 AND (discount_type <> '{Percentage}' OR value < 100)");
                table.HasCheckConstraint(
                    "ck_discounts_date_range",
                    "start_date IS NULL OR end_date IS NULL OR start_date <= end_date");
            });

        builder.Property(discount => discount.Name).HasMaxLength(Discount.NameMaxLength);
        builder.Property(discount => discount.DiscountType)
            .HasConversion(type => ToCode(type), code => FromCode(code))
            .HasMaxLength(20);
        builder.Property(discount => discount.Value).HasPrecision(ValuePrecision, Money.Decimals);
        builder.Property(discount => discount.StartDate);
        builder.Property(discount => discount.EndDate);
        builder.Property(discount => discount.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(discount => discount.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(discount => discount.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(discount => discount.Version).IsRowVersion();
    }

    private static string ToCode(DiscountType type) => type switch
    {
        DiscountType.Percentage => Percentage,
        DiscountType.FixedAmount => FixedAmount,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de descuento sin código."),
    };

    private static DiscountType FromCode(string code) => code switch
    {
        Percentage => DiscountType.Percentage,
        FixedAmount => DiscountType.FixedAmount,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de tipo desconocido."),
    };
}
