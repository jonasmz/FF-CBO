using BuenaOnda.Domain.Administration;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Identity;

/// <summary>
/// Ajusta el modelo por defecto de Identity a los nombres y restricciones de la base.
/// </summary>
internal sealed class IdentityModelConfiguration :
    IEntityTypeConfiguration<AppUser>,
    IEntityTypeConfiguration<AppRole>,
    IEntityTypeConfiguration<IdentityUserRole<long>>,
    IEntityTypeConfiguration<IdentityUserClaim<long>>,
    IEntityTypeConfiguration<IdentityRoleClaim<long>>,
    IEntityTypeConfiguration<IdentityUserLogin<long>>,
    IEntityTypeConfiguration<IdentityUserToken<long>>
{
    private const int EmailMaxLength = 320;

    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("users");

        // El nombre de usuario es el email.
        builder.Property(user => user.UserName).HasMaxLength(EmailMaxLength).IsRequired();
        builder.Property(user => user.NormalizedUserName).HasMaxLength(EmailMaxLength).IsRequired();
        builder.Property(user => user.Email).HasMaxLength(EmailMaxLength).IsRequired();
        builder.Property(user => user.NormalizedEmail).HasMaxLength(EmailMaxLength).IsRequired();
        // Admite nulo: un usuario nuevo define su contraseña con el enlace de recuperación.
        builder.Property(user => user.PasswordHash).HasMaxLength(255);

        builder.Property(user => user.IsActive).HasDefaultValue(true).HasSentinel(true);
        builder.Property(user => user.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(user => user.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasIndex(user => user.NormalizedUserName)
            .IsUnique()
            .HasDatabaseName("ux_users_normalized_user_name");
        builder.HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasDatabaseName("ux_users_normalized_email");

        builder.HasOne<Employee>().WithOne()
            .HasForeignKey<AppUser>(user => user.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_users_employee");
        // En la migración se crea como restricción, con el nombre que le da el SQL de referencia.
        builder.HasIndex(user => user.EmployeeId)
            .IsUnique()
            .HasDatabaseName("users_employee_id_key");
    }

    public void Configure(EntityTypeBuilder<AppRole> builder)
    {
        builder.ToTable("roles");
        builder.Property(role => role.Name).IsRequired();
        builder.Property(role => role.NormalizedName).IsRequired();
        builder.HasIndex(role => role.NormalizedName)
            .IsUnique()
            .HasDatabaseName("ux_roles_normalized_name");
    }

    public void Configure(EntityTypeBuilder<IdentityUserRole<long>> builder)
    {
        builder.ToTable("user_roles");
        // Cada usuario tiene exactamente un rol (RN-01-03).
        builder.HasIndex(userRole => userRole.UserId)
            .IsUnique()
            .HasDatabaseName("ux_user_roles_user_id");
        builder.HasOne<AppUser>().WithMany()
            .HasForeignKey(userRole => userRole.UserId)
            .HasConstraintName("fk_user_roles_user");
        builder.HasOne<AppRole>().WithMany()
            .HasForeignKey(userRole => userRole.RoleId)
            .HasConstraintName("fk_user_roles_role");
    }

    public void Configure(EntityTypeBuilder<IdentityUserClaim<long>> builder)
    {
        builder.ToTable("user_claims");
        builder.HasOne<AppUser>().WithMany()
            .HasForeignKey(claim => claim.UserId)
            .HasConstraintName("fk_user_claims_user");
    }

    public void Configure(EntityTypeBuilder<IdentityRoleClaim<long>> builder)
    {
        builder.ToTable("role_claims");
        builder.HasOne<AppRole>().WithMany()
            .HasForeignKey(claim => claim.RoleId)
            .HasConstraintName("fk_role_claims_role");
    }

    public void Configure(EntityTypeBuilder<IdentityUserLogin<long>> builder)
    {
        builder.ToTable("user_logins");
        builder.HasOne<AppUser>().WithMany()
            .HasForeignKey(login => login.UserId)
            .HasConstraintName("fk_user_logins_user");
    }

    public void Configure(EntityTypeBuilder<IdentityUserToken<long>> builder)
    {
        builder.ToTable("user_tokens");
        builder.HasOne<AppUser>().WithMany()
            .HasForeignKey(token => token.UserId)
            .HasConstraintName("fk_user_tokens_user");
    }
}
