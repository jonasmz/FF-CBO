using BuenaOnda.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Identity;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens", table => table.HasCheckConstraint(
            "ck_refresh_tokens_expiration",
            "expires_at > created_at"));

        // La clave foránea a users se crea en la migración: EF no relaciona UserId con la clave de Identity.
        builder.Property(token => token.UserId)
            .HasConversion(userId => userId.Value, value => new UserId(value));
        builder.Property(token => token.FamilyId);
        builder.Property(token => token.TokenHash).HasMaxLength(128);
        builder.Property(token => token.ExpiresAt);
        builder.Property(token => token.RevokedAt);
        builder.Property(token => token.IpAddress);
        builder.Property(token => token.UserAgent);
        builder.Property(token => token.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasAlternateKey(token => token.TokenHash).HasName("uq_refresh_tokens_token_hash");
        builder.HasIndex(token => token.UserId).HasDatabaseName("ix_refresh_tokens_user_id");
        builder.HasIndex(token => token.FamilyId).HasDatabaseName("ix_refresh_tokens_family_id");

        builder.HasOne(token => token.ReplacedBy).WithMany()
            .HasForeignKey("ReplacedByTokenId")
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_refresh_tokens_replaced_by");
    }
}
