using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class SaleComboConfiguration : IEntityTypeConfiguration<SaleCombo>
{
    private const int Precision = 12;

    private const string Percentage = "PERCENTAGE";
    private const string FixedAmount = "FIXED_AMOUNT";

    public void Configure(EntityTypeBuilder<SaleCombo> builder)
    {
        builder.ToTable(
            "sale_combos",
            table =>
            {
                table.HasCheckConstraint("ck_sale_combos_quantity", "quantity > 0");
                table.HasCheckConstraint(
                    "ck_sale_combos_discount_type", $"discount_type IN ('{Percentage}', '{FixedAmount}')");
                table.HasCheckConstraint(
                    "ck_sale_combos_discount", "discount_value > 0 AND discount_amount >= 0");
            });

        builder.Property(saleCombo => saleCombo.ComboName).HasMaxLength(Combo.NameMaxLength);
        builder.Property(saleCombo => saleCombo.DiscountType)
            .HasConversion(type => ToCode(type), code => FromCode(code))
            .HasMaxLength(20);
        builder.Property(saleCombo => saleCombo.DiscountValue).HasPrecision(Precision, Money.Decimals);
        builder.Property(saleCombo => saleCombo.DiscountAmount)
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(Precision, Money.Decimals);
        builder.Property(saleCombo => saleCombo.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne<Combo>()
            .WithMany()
            .HasForeignKey(saleCombo => saleCombo.ComboId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_combos_combo");

        // Destino de la clave foránea de las líneas: el combo debe ser de la misma venta.
        builder.HasAlternateKey(saleCombo => new { saleCombo.Id, saleCombo.SaleId })
            .HasName("uq_sale_combos_id_sale");
        builder.HasIndex(saleCombo => saleCombo.SaleId).HasDatabaseName("ix_sale_combos_sale_id");
        builder.HasIndex(saleCombo => saleCombo.ComboId).HasDatabaseName("ix_sale_combos_combo_id");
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
