using BuenaOnda.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Inventory;

internal sealed class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    private const int Precision = 14;

    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        builder.ToTable(
            "ingredients",
            table =>
            {
                table.HasCheckConstraint("ck_ingredients_unit_not_empty", "LENGTH(BTRIM(base_unit)) > 0");
                table.HasCheckConstraint("ck_ingredients_unit_price", "unit_price >= 0");
            });

        builder.Property(ingredient => ingredient.Name).HasMaxLength(Ingredient.NameMaxLength);
        builder.Property(ingredient => ingredient.BaseUnit).HasMaxLength(Ingredient.BaseUnitMaxLength);
        builder.Property(ingredient => ingredient.UnitPrice)
            .HasPrecision(Precision, Ingredient.UnitPriceDecimals)
            .HasDefaultValue(0m)
            .ValueGeneratedNever();
        builder.Property(ingredient => ingredient.StockQuantity)
            .HasConversion(quantity => quantity.Value, value => Quantity.From(value))
            .HasPrecision(Precision, Quantity.Decimals)
            .HasDefaultValue(Quantity.Zero)
            .ValueGeneratedNever();
        builder.Property(ingredient => ingredient.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(ingredient => ingredient.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(ingredient => ingredient.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(ingredient => ingredient.Version).IsRowVersion();

        // El índice único sobre LOWER(name) se crea con SQL en la migración.
    }
}
