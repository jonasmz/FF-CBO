using BuenaOnda.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace BuenaOnda.Infrastructure.Persistence;

/// <summary>
/// Contexto único de la aplicación, para que identidad y negocio compartan transacción.
/// </summary>
public sealed class BuenaOndaDbContext(DbContextOptions<BuenaOndaDbContext> options)
    : IdentityDbContext<AppUser, AppRole, long>(options), IDataProtectionKeyContext
{
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Primero el modelo de Identity; las configuraciones propias lo ajustan.
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(BuenaOndaDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Conventions.Add(_ => new PrimaryKeyNamingConvention());
        configurationBuilder.Conventions.Replace<ForeignKeyIndexConvention>(provider =>
            new ReferenceForeignKeyIndexConvention(
                provider.GetRequiredService<ProviderConventionSetBuilderDependencies>()));
    }
}
