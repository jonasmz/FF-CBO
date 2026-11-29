using BuenaOnda.Domain.Cash;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Cash;

internal sealed class PaymentMethodConfiguration : IEntityTypeConfiguration<PaymentMethod>
{
    public void Configure(EntityTypeBuilder<PaymentMethod> builder)
    {
        builder.ToTable("payment_methods");

        builder.Property(method => method.Code).HasMaxLength(PaymentMethod.CodeMaxLength);
        builder.Property(method => method.Name).HasMaxLength(PaymentMethod.NameMaxLength);
        builder.Property(method => method.AffectsCashBalance).HasDefaultValue(false).ValueGeneratedNever();
        builder.Property(method => method.IsActive).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(method => method.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(method => method.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(method => method.Version).IsRowVersion();

        // En la migración se crean como restricciones: una clave alternativa impediría cambiar los valores.
        builder.HasIndex(method => method.Code)
            .IsUnique()
            .HasDatabaseName("uq_payment_methods_code");
        builder.HasIndex(method => method.Name)
            .IsUnique()
            .HasDatabaseName("uq_payment_methods_name");
    }
}
