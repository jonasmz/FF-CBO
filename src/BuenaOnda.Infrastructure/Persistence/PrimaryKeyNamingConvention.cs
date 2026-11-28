using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace BuenaOnda.Infrastructure.Persistence;

/// <summary>
/// Nombra las claves primarias <c>&lt;tabla&gt;_pkey</c>, como el SQL de referencia.
/// </summary>
internal sealed class PrimaryKeyNamingConvention : IModelFinalizingConvention
{
    public void ProcessModelFinalizing(
        IConventionModelBuilder modelBuilder,
        IConventionContext<IConventionModelBuilder> context)
    {
        foreach (var entityType in modelBuilder.Metadata.GetEntityTypes())
        {
            if (entityType.GetTableName() is { } table)
            {
                entityType.FindPrimaryKey()?.SetName($"{table}_pkey");
            }
        }
    }
}
