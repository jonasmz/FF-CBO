using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Inventory;

internal sealed class RecipeItemConfiguration : IEntityTypeConfiguration<RecipeItem>
{
    private const int Precision = 14;

    public void Configure(EntityTypeBuilder<RecipeItem> builder)
    {
        builder.ToTable(
            "recipe_items",
            table => table.HasCheckConstraint("ck_recipe_items_quantity", "quantity_required > 0"));

        builder.Property(item => item.QuantityRequired)
            .HasConversion(quantity => quantity.Value, value => Quantity.From(value))
            .HasPrecision(Precision, Quantity.Decimals);
        builder.Property(item => item.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(item => item.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne<MenuItem>()
            .WithMany()
            .HasForeignKey(item => item.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_recipe_items_menu_item");
        builder.HasOne<Ingredient>()
            .WithMany()
            .HasForeignKey(item => item.IngredientId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_recipe_items_ingredient");

        // El índice único cubre las consultas por producto, como en el SQL de referencia.
        builder.HasIndex(item => new { item.MenuItemId, item.IngredientId })
            .IsUnique()
            .HasDatabaseName("uq_recipe_items_menu_item_ingredient");
    }
}
