using BuenaOnda.Domain.Purchasing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Purchasing;

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> builder)
    {
        builder.ToTable("suppliers");

        builder.Property(supplier => supplier.Name).HasMaxLength(Supplier.NameMaxLength);
        builder.Property(supplier => supplier.ContactName).HasMaxLength(Supplier.ContactNameMaxLength);
        builder.Property(supplier => supplier.Phone).HasMaxLength(Supplier.PhoneMaxLength);
        builder.Property(supplier => supplier.Email).HasMaxLength(Supplier.EmailMaxLength);
        builder.Property(supplier => supplier.Address).HasMaxLength(Supplier.AddressMaxLength);
        builder.Property(supplier => supplier.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(supplier => supplier.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(supplier => supplier.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(supplier => supplier.Version).IsRowVersion();
    }
}
