using BuenaOnda.Domain.Administration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Administration;

internal sealed class RestaurantSettingsConfiguration : IEntityTypeConfiguration<RestaurantSettings>
{
    public void Configure(EntityTypeBuilder<RestaurantSettings> builder)
    {
        builder.ToTable("restaurant_settings", table => table.HasCheckConstraint(
            "ck_restaurant_settings_singleton",
            "id = 1"));

        builder.Property(settings => settings.Id)
            .HasDefaultValueSql("1")
            .ValueGeneratedNever();
        builder.Property(settings => settings.Name).HasMaxLength(RestaurantSettings.NameMaxLength);
        builder.Property(settings => settings.Address).HasMaxLength(RestaurantSettings.AddressMaxLength);
        builder.Property(settings => settings.Phone).HasMaxLength(RestaurantSettings.PhoneMaxLength);
        builder.Property(settings => settings.Email).HasMaxLength(RestaurantSettings.EmailMaxLength);
        builder.Property(settings => settings.CurrencyCode)
            .HasMaxLength(RestaurantSettings.CurrencyCodeLength)
            .IsFixedLength()
            .HasDefaultValue(RestaurantSettings.DefaultCurrencyCode);
        builder.Property(settings => settings.RequiresReversalApproval).HasDefaultValue(true);
        builder.Property(settings => settings.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(settings => settings.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(settings => settings.Version).IsRowVersion();
    }
}
