using BuenaOnda.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class MenuItemImageRecordConfiguration : IEntityTypeConfiguration<MenuItemImageRecord>
{
    public void Configure(EntityTypeBuilder<MenuItemImageRecord> builder)
    {
        builder.ToTable("menu_item_images");
        builder.HasKey(image => image.MenuItemId);
        builder.Property(image => image.MenuItemId).ValueGeneratedNever();
        builder.Property(image => image.ContentType).HasMaxLength(50);
        builder.Property(image => image.Content);
        builder.HasOne<MenuItem>().WithOne().HasForeignKey<MenuItemImageRecord>(image => image.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
