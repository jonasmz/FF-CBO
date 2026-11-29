using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Sales;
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
    // Las propiedades de una clave compuesta van separadas por comas, en su orden.
    private static readonly HashSet<(Type Entity, string Properties)> Unindexed =
    [
        (typeof(RefreshToken), "ReplacedByTokenId"),
        (typeof(StockMovement), nameof(StockMovement.EmployeeId)),
        // Basta con el índice sobre refund_id.
        (typeof(RefundItem), $"{nameof(RefundItem.RefundId)},{nameof(RefundItem.SaleId)}"),
        (typeof(RefundPayment), nameof(RefundPayment.PaymentMethodId)),
    ];

    protected override IConventionIndex? CreateIndex(
        IReadOnlyList<IConventionProperty> properties,
        bool unique,
        IConventionEntityTypeBuilder entityTypeBuilder) =>
        Unindexed.Contains((
            entityTypeBuilder.Metadata.ClrType,
            string.Join(",", properties.Select(property => property.Name))))
            ? null
            : base.CreateIndex(properties, unique, entityTypeBuilder);
}
