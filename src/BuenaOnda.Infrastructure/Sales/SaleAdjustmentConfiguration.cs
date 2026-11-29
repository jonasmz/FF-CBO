using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class SaleAdjustmentConfiguration : IEntityTypeConfiguration<SaleAdjustment>
{
    private const int QuantityPrecision = 12;
    private const int AmountPrecision = 14;

    private const string ProductVoid = "PRODUCT_VOID";
    private const string Courtesy = "COURTESY";
    private const string Pending = "PENDING";
    private const string Confirmed = "CONFIRMED";
    private const string Cancelled = "CANCELLED";

    public void Configure(EntityTypeBuilder<SaleAdjustment> builder)
    {
        builder.ToTable(
            "sale_adjustments",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_sale_adjustments_type", $"adjustment_type IN ('{ProductVoid}', '{Courtesy}')");
                table.HasCheckConstraint("ck_sale_adjustments_amount", "amount > 0");
                table.HasCheckConstraint(
                    "ck_sale_adjustments_quantity", "quantity IS NULL OR quantity > 0");
                table.HasCheckConstraint(
                    "ck_sale_adjustments_product_void",
                    $"(adjustment_type <> '{ProductVoid}' "
                    + "OR (sale_item_id IS NOT NULL AND quantity IS NOT NULL)) "
                    + "AND (sale_item_id IS NULL OR quantity IS NOT NULL) "
                    + $"AND (adjustment_type <> '{Courtesy}' OR restock = FALSE)");
                table.HasCheckConstraint(
                    "ck_sale_adjustments_status",
                    $"status IN ('{Pending}', '{Confirmed}', '{Cancelled}')");
                table.HasCheckConstraint(
                    "ck_sale_adjustments_lifecycle",
                    $"(status = '{Pending}' AND confirmed_at IS NULL AND cancelled_at IS NULL "
                    + "AND confirmed_by_user_id IS NULL) "
                    + $"OR (status = '{Confirmed}' AND confirmed_at IS NOT NULL AND cancelled_at IS NULL "
                    + "AND confirmed_by_user_id IS NOT NULL) "
                    + $"OR (status = '{Cancelled}' AND confirmed_at IS NULL AND cancelled_at IS NOT NULL)");
            });

        // La clave foránea compuesta (sale_item_id, sale_id) hacia sale_items se crea en la migración.
        builder.Property(adjustment => adjustment.SaleItemId);
        builder.Property(adjustment => adjustment.AdjustmentType)
            .HasConversion(type => ToCode(type), code => TypeFromCode(code))
            .HasMaxLength(20);
        builder.Property(adjustment => adjustment.Quantity)
            .HasPrecision(QuantityPrecision, SaleItem.QuantityDecimals);
        builder.Property(adjustment => adjustment.Amount)
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(AmountPrecision, Money.Decimals);
        builder.Property(adjustment => adjustment.Restock)
            .HasDefaultValue(false)
            .ValueGeneratedNever();
        // Sin límite en la base, como el SQL de referencia: lo aplica el dominio.
        builder.Property(adjustment => adjustment.Reason);
        builder.Property(adjustment => adjustment.Status)
            .HasConversion(status => ToCode(status), code => StatusFromCode(code))
            .HasMaxLength(20)
            .HasDefaultValue(AdjustmentStatus.Pending)
            .ValueGeneratedNever();
        // Las claves foráneas a users se crean en la migración: EF no relaciona UserId con la clave de Identity.
        builder.Property(adjustment => adjustment.CreatedByUserId)
            .HasConversion(userId => userId.Value, value => new UserId(value));
        builder.Property(adjustment => adjustment.ConfirmedByUserId)
            .HasConversion(userId => userId!.Value.Value, value => new UserId(value));
        builder.Property(adjustment => adjustment.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(adjustment => adjustment.ConfirmedAt);
        builder.Property(adjustment => adjustment.CancelledAt);

        // Destino de la clave foránea de los asientos de caja. En la migración se crea como restricción.
        builder.HasIndex(adjustment => new { adjustment.Id, adjustment.AdjustmentType })
            .IsUnique()
            .HasDatabaseName("uq_sale_adjustments_id_type");
        builder.HasIndex(adjustment => new { adjustment.SaleId, adjustment.Status })
            .HasDatabaseName("ix_sale_adjustments_sale_status");
        builder.HasIndex(adjustment => adjustment.SaleItemId)
            .HasDatabaseName("ix_sale_adjustments_sale_item_id");
    }

    private static string ToCode(AdjustmentType type) => type switch
    {
        AdjustmentType.ProductVoid => ProductVoid,
        AdjustmentType.Courtesy => Courtesy,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de ajuste sin código."),
    };

    private static AdjustmentType TypeFromCode(string code) => code switch
    {
        ProductVoid => AdjustmentType.ProductVoid,
        Courtesy => AdjustmentType.Courtesy,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de tipo desconocido."),
    };

    private static string ToCode(AdjustmentStatus status) => status switch
    {
        AdjustmentStatus.Pending => Pending,
        AdjustmentStatus.Confirmed => Confirmed,
        AdjustmentStatus.Cancelled => Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Estado de ajuste sin código."),
    };

    private static AdjustmentStatus StatusFromCode(string code) => code switch
    {
        Pending => AdjustmentStatus.Pending,
        Confirmed => AdjustmentStatus.Confirmed,
        Cancelled => AdjustmentStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de estado desconocido."),
    };
}
