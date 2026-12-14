using BuenaOnda.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Catalog;

internal sealed class ComboImageRecordConfiguration : IEntityTypeConfiguration<ComboImageRecord>
{
    public void Configure(EntityTypeBuilder<ComboImageRecord> builder)
    {
        builder.ToTable("combo_images");
        builder.HasKey(image => image.ComboId);
        builder.Property(image => image.ComboId).ValueGeneratedNever();
        builder.Property(image => image.ContentType).HasMaxLength(50);
        builder.Property(image => image.Content);
        builder.HasOne<Combo>().WithOne().HasForeignKey<ComboImageRecord>(image => image.ComboId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
