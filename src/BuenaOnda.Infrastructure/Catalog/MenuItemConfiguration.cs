using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable(
            "menu_items",
            table => table.HasCheckConstraint("ck_menu_items_price", "price >= 0"));

        builder.Property(item => item.Sku).HasMaxLength(MenuItem.SkuMaxLength);
        builder.Property(item => item.Name).HasMaxLength(MenuItem.NameMaxLength);
        builder.Property(item => item.Description).HasMaxLength(MenuItem.DescriptionMaxLength);
        builder.Property(item => item.Price)
            .HasConversion(price => price.Amount, amount => Money.From(amount))
            .HasPrecision(12, Money.Decimals);
        builder.Property(item => item.IsAvailable).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(item => item.ImageUpdatedAt);
        builder.Property(item => item.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(item => item.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(item => item.Version).IsRowVersion();

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(item => item.CategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_menu_items_category");

        builder.HasIndex(item => item.Sku)
            .IsUnique()
            .HasFilter("sku IS NOT NULL")
            .HasDatabaseName("ux_menu_items_sku");
    }
}
