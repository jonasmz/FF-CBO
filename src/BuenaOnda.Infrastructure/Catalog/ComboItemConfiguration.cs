using BuenaOnda.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class ComboItemConfiguration : IEntityTypeConfiguration<ComboItem>
{
    public void Configure(EntityTypeBuilder<ComboItem> builder)
    {
        builder.ToTable(
            "combo_items",
            table => table.HasCheckConstraint("ck_combo_items_quantity", "quantity > 0"));

        builder.HasKey(item => new { item.ComboId, item.MenuItemId });
        builder.Property(item => item.Quantity).HasPrecision(12, Combo.QuantityDecimals);

        builder.HasOne<MenuItem>()
            .WithMany()
            .HasForeignKey(item => item.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_combo_items_menu_item");
        builder.HasIndex(item => item.MenuItemId).HasDatabaseName("ix_combo_items_menu_item_id");
    }
}
