using BuenaOnda.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.Property(category => category.Name).HasMaxLength(Category.NameMaxLength);
        builder.Property(category => category.Description).HasMaxLength(Category.DescriptionMaxLength);
        builder.Property(category => category.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(category => category.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(category => category.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(category => category.Version).IsRowVersion();

        // El índice único sobre LOWER(name) se crea con SQL en la migración.
    }
}
