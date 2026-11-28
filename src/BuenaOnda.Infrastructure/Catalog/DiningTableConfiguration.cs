using BuenaOnda.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class DiningTableConfiguration : IEntityTypeConfiguration<DiningTable>
{
    public void Configure(EntityTypeBuilder<DiningTable> builder)
    {
        builder.ToTable(
            "dining_tables",
            table =>
            {
                table.HasCheckConstraint("ck_dining_tables_number", "table_number > 0");
                table.HasCheckConstraint("ck_dining_tables_capacity", "capacity > 0");
            });

        builder.Property(table => table.Name).HasMaxLength(DiningTable.NameMaxLength);
        builder.Property(table => table.Capacity).HasDefaultValue((short)1).ValueGeneratedNever();
        builder.Property(table => table.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(table => table.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(table => table.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(table => table.Version).IsRowVersion();

        // En la migración se crea como restricción: una clave alternativa impediría cambiar el número.
        builder.HasIndex(table => table.TableNumber)
            .IsUnique()
            .HasDatabaseName("uq_dining_tables_number");
    }
}
