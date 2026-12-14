using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class ComboConfiguration : IEntityTypeConfiguration<Combo>
{
    private const int ValuePrecision = 12;

    private const string Percentage = "PERCENTAGE";
    private const string FixedAmount = "FIXED_AMOUNT";

    public void Configure(EntityTypeBuilder<Combo> builder)
    {
        builder.ToTable(
            "combos",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_combos_discount_type", $"discount_type IN ('{Percentage}', '{FixedAmount}')");
                table.HasCheckConstraint(
                    "ck_combos_discount_value",
                    $"discount_value > 0 AND (discount_type <> '{Percentage}' OR discount_value < 100)");
            });

        builder.Property(combo => combo.Name).HasMaxLength(Combo.NameMaxLength);
        builder.Property(combo => combo.Description).HasMaxLength(Combo.DescriptionMaxLength);
        builder.Property(combo => combo.DiscountType)
            .HasConversion(type => ToCode(type), code => FromCode(code))
            .HasMaxLength(20);
        builder.Property(combo => combo.DiscountValue).HasPrecision(ValuePrecision, Money.Decimals);
        builder.Property(combo => combo.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(combo => combo.ImageUpdatedAt);
        builder.Property(combo => combo.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(combo => combo.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(combo => combo.Version).IsRowVersion();

        builder.HasMany(combo => combo.Items)
            .WithOne()
            .HasForeignKey(item => item.ComboId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_combo_items_combo");
        builder.Navigation(combo => combo.Items).HasField("_items");

        builder.HasIndex(combo => combo.Name).HasDatabaseName("ix_combos_name");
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
