using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using Microsoft.EntityFrameworkCore.Metadata.Conventions.Infrastructure;

namespace BuenaOnda.Infrastructure.Persistence;

/// <summary>
/// Indexa las claves foráneas como EF Core, salvo las que el SQL de referencia deja sin índice.
/// </summary>
internal sealed class ReferenceForeignKeyIndexConvention(ProviderConventionSetBuilderDependencies dependencies)
    : ForeignKeyIndexConvention(dependencies)
{
    private static readonly HashSet<(Type Entity, string Property)> Unindexed =
    [
        (typeof(RefreshToken), "ReplacedByTokenId"),
        (typeof(StockMovement), nameof(StockMovement.EmployeeId)),
    ];

    protected override IConventionIndex? CreateIndex(
        IReadOnlyList<IConventionProperty> properties,
        bool unique,
        IConventionEntityTypeBuilder entityTypeBuilder) =>
        properties is [var property] && Unindexed.Contains((entityTypeBuilder.Metadata.ClrType, property.Name))
            ? null
            : base.CreateIndex(properties, unique, entityTypeBuilder);
}
