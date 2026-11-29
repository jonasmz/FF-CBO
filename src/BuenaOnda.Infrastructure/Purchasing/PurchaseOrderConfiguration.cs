using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Purchasing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Purchasing;

internal sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    private const string Draft = "DRAFT";
    private const string Ordered = "ORDERED";
    private const string Received = "RECEIVED";
    private const string Cancelled = "CANCELLED";

    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable(
            "purchase_orders",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_purchase_orders_status",
                    $"status IN ('{Draft}', '{Ordered}', '{Received}', '{Cancelled}')");
                table.HasCheckConstraint("ck_purchase_orders_total", "total_amount >= 0");
                table.HasCheckConstraint(
                    "ck_purchase_orders_received_at",
                    $"(status = '{Received}' AND received_at IS NOT NULL) "
                    + $"OR (status <> '{Received}' AND received_at IS NULL)");
            });

        builder.Property(order => order.OrderNumber).HasMaxLength(PurchaseOrder.OrderNumberMaxLength);
        builder.Property(order => order.OrderDate).HasDefaultValueSql("CURRENT_DATE");
        builder.Property(order => order.Status)
            .HasConversion(status => ToCode(status), code => FromCode(code))
            .HasMaxLength(20)
            .HasDefaultValue(PurchaseOrderStatus.Draft)
            .ValueGeneratedNever();
        builder.Property(order => order.TotalAmount)
            .HasConversion(total => total.Amount, amount => Money.From(amount))
            .HasPrecision(14, Money.Decimals)
            .HasDefaultValue(Money.From(0m))
            .ValueGeneratedNever();
        // Sin límite en la base, como el SQL de referencia: lo aplica el dominio.
        builder.Property(order => order.Notes);
        // La clave foránea a users se crea en la migración: EF no relaciona UserId con la clave de Identity.
        builder.Property(order => order.CreatedByUserId)
            .HasConversion(userId => userId.Value, value => new UserId(value));
        builder.Property(order => order.ReceivedAt);
        builder.Property(order => order.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(order => order.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(order => order.Version).IsRowVersion();

        builder.HasOne<Supplier>()
            .WithMany()
            .HasForeignKey(order => order.SupplierId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_purchase_orders_supplier");
        // Las líneas reemplazadas se borran desde la aplicación; en la base la clave queda RESTRICT.
        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey(item => item.PurchaseOrderId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .HasConstraintName("fk_purchase_order_items_order");

        builder.HasIndex(order => order.OrderNumber)
            .IsUnique()
            .HasDatabaseName("uq_purchase_orders_order_number");
        builder.HasIndex(order => new { order.SupplierId, order.OrderDate })
            .IsDescending(false, true)
            .HasDatabaseName("ix_purchase_orders_supplier_date");
    }

    private static string ToCode(PurchaseOrderStatus status) => status switch
    {
        PurchaseOrderStatus.Draft => Draft,
        PurchaseOrderStatus.Ordered => Ordered,
        PurchaseOrderStatus.Received => Received,
        PurchaseOrderStatus.Cancelled => Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Estado de orden sin código."),
    };

    private static PurchaseOrderStatus FromCode(string code) => code switch
    {
        Draft => PurchaseOrderStatus.Draft,
        Ordered => PurchaseOrderStatus.Ordered,
        Received => PurchaseOrderStatus.Received,
        Cancelled => PurchaseOrderStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de estado desconocido."),
    };
}
