using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Purchasing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Purchasing;

internal sealed class PurchaseOrderItemConfiguration : IEntityTypeConfiguration<PurchaseOrderItem>
{
    private const int Precision = 14;

    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.ToTable(
            "purchase_order_items",
            table =>
            {
                table.HasCheckConstraint("ck_purchase_order_items_quantity", "quantity > 0");
                table.HasCheckConstraint(
                    "ck_purchase_order_items_prices", "unit_price >= 0 AND line_total_amount >= 0");
            });

        builder.Property(item => item.Quantity)
            .HasConversion(quantity => quantity.Value, value => Quantity.From(value))
            .HasPrecision(Precision, Quantity.Decimals);
        builder.Property(item => item.UnitPrice).HasPrecision(Precision, Ingredient.UnitPriceDecimals);
        builder.Property(item => item.LineTotalAmount)
            .HasConversion(total => total.Amount, amount => Money.From(amount))
            .HasPrecision(Precision, Money.Decimals);
        builder.Property(item => item.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne<Ingredient>()
            .WithMany()
            .HasForeignKey(item => item.IngredientId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_purchase_order_items_ingredient");

        // Destino de la clave foránea compuesta de los movimientos de compra.
        builder.HasAlternateKey(item => new { item.Id, item.IngredientId })
            .HasName("uq_purchase_order_items_id_ingredient");
        builder.HasIndex(item => item.PurchaseOrderId).HasDatabaseName("ix_purchase_order_items_order_id");
        builder.HasIndex(item => item.IngredientId).HasDatabaseName("ix_purchase_order_items_ingredient_id");
    }
}
