using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class RefundItemConfiguration : IEntityTypeConfiguration<RefundItem>
{
    public void Configure(EntityTypeBuilder<RefundItem> builder)
    {
        builder.ToTable(
            "sale_refund_items",
            table =>
            {
                table.HasCheckConstraint("ck_sale_refund_items_quantity", "quantity > 0");
                table.HasCheckConstraint("ck_sale_refund_items_amounts", "unit_amount >= 0 AND amount > 0");
            });

        builder.Property(item => item.RefundId);
        builder.Property(item => item.SaleId);
        // La clave foránea compuesta (sale_item_id, sale_id) hacia sale_items se crea en la migración.
        builder.Property(item => item.SaleItemId);
        builder.Property(item => item.Quantity).HasPrecision(12, SaleItem.QuantityDecimals);
        builder.Property(item => item.UnitAmount)
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(12, Money.Decimals);
        builder.Property(item => item.Amount)
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(14, Money.Decimals);
        builder.Property(item => item.Restock)
            .HasDefaultValue(false)
            .ValueGeneratedNever();
        builder.Property(item => item.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(item => item.RefundId).HasDatabaseName("ix_sale_refund_items_refund_id");
        builder.HasIndex(item => item.SaleItemId).HasDatabaseName("ix_sale_refund_items_sale_item_id");
    }
}
