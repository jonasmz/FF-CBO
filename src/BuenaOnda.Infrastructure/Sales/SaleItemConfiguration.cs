using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class SaleItemConfiguration : IEntityTypeConfiguration<SaleItem>
{
    private const int QuantityPrecision = 12;
    private const int PricePrecision = 12;
    private const int TotalPrecision = 14;

    public void Configure(EntityTypeBuilder<SaleItem> builder)
    {
        builder.ToTable(
            "sale_items",
            table =>
            {
                table.HasCheckConstraint("ck_sale_items_quantity", "quantity > 0");
                table.HasCheckConstraint(
                    "ck_sale_items_prices", "unit_price >= 0 AND line_total_amount >= 0");
            });

        builder.Property(item => item.ItemName).HasMaxLength(MenuItem.NameMaxLength);
        builder.Property(item => item.Quantity).HasPrecision(QuantityPrecision, SaleItem.QuantityDecimals);
        builder.Property(item => item.UnitPrice)
            .HasConversion(price => price.Amount, amount => Money.From(amount))
            .HasPrecision(PricePrecision, Money.Decimals);
        builder.Property(item => item.LineTotalAmount)
            .HasConversion(total => total.Amount, amount => Money.From(amount))
            .HasPrecision(TotalPrecision, Money.Decimals);
        // Sin límite en la base, como el SQL de referencia: lo aplica el dominio.
        builder.Property(item => item.Notes);
        builder.Property(item => item.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(item => item.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne<MenuItem>()
            .WithMany()
            .HasForeignKey(item => item.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_items_menu_item");

        // Las líneas de un combo son de su misma venta y se eliminan con él.
        builder.HasOne(item => item.SaleCombo)
            .WithMany()
            .HasForeignKey(item => new { item.SaleComboId, item.SaleId })
            .HasPrincipalKey(saleCombo => new { saleCombo.Id, saleCombo.SaleId })
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_sale_items_sale_combo");

        // Destino de las claves foráneas compuestas de ajustes y reintegros (spec 09).
        builder.HasAlternateKey(item => new { item.Id, item.SaleId }).HasName("uq_sale_items_id_sale");
        builder.HasIndex(item => item.SaleId).HasDatabaseName("ix_sale_items_sale_id");
        builder.HasIndex(item => new { item.SaleComboId, item.SaleId }).HasDatabaseName("ix_sale_items_sale_combo_id");
        builder.HasIndex(item => item.MenuItemId).HasDatabaseName("ix_sale_items_menu_item_id");
    }
}
