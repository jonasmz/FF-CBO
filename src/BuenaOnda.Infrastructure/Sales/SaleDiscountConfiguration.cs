using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class SaleDiscountConfiguration : IEntityTypeConfiguration<SaleDiscount>
{
    private const int Precision = 12;

    public void Configure(EntityTypeBuilder<SaleDiscount> builder)
    {
        builder.ToTable(
            "sale_discounts",
            table => table.HasCheckConstraint("ck_sale_discounts_amount", "applied_amount > 0"));

        builder.Property(applied => applied.AppliedAmount)
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(Precision, Money.Decimals);
        builder.Property(applied => applied.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(applied => applied.Discount)
            .WithMany()
            .HasForeignKey(applied => applied.DiscountId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_discounts_discount");

        // Un descuento no se repite en una venta (RN-08-12). En la migración se crea como restricción.
        builder.HasIndex(applied => new { applied.SaleId, applied.DiscountId })
            .IsUnique()
            .HasDatabaseName("uq_sale_discounts_sale_discount");
        builder.HasIndex(applied => applied.DiscountId).HasDatabaseName("ix_sale_discounts_discount_id");
    }
}
