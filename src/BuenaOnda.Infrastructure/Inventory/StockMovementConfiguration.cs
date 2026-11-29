using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Inventory;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Inventory;

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    private const string Purchase = "PURCHASE";
    private const string SaleCode = "SALE";
    private const string Waste = "WASTE";
    private const string Adjustment = "ADJUSTMENT";
    private const string Return = "RETURN";

    private const int Precision = 14;

    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable(
            "stock_movements",
            table =>
            {
                table.HasCheckConstraint(
                    "ck_stock_movements_type",
                    $"movement_type IN ('{Purchase}', '{SaleCode}', '{Waste}', '{Adjustment}', '{Return}')");
                table.HasCheckConstraint("ck_stock_movements_nonzero", "quantity_delta <> 0");
                table.HasCheckConstraint("ck_stock_movements_unit_cost", "unit_cost IS NULL OR unit_cost >= 0");
                table.HasCheckConstraint(
                    "ck_stock_movements_sign",
                    $"movement_type = '{Adjustment}' "
                    + $"OR (movement_type IN ('{Purchase}', '{Return}') AND quantity_delta > 0) "
                    + $"OR (movement_type IN ('{SaleCode}', '{Waste}') AND quantity_delta < 0)");
                table.HasCheckConstraint(
                    "ck_stock_movements_source",
                    $"(movement_type = '{SaleCode}' AND sale_item_id IS NOT NULL "
                    + "AND sale_adjustment_id IS NULL AND sale_refund_item_id IS NULL "
                    + "AND purchase_order_item_id IS NULL) "
                    + $"OR (movement_type = '{Purchase}' AND sale_item_id IS NULL "
                    + "AND sale_adjustment_id IS NULL AND sale_refund_item_id IS NULL "
                    + "AND purchase_order_item_id IS NOT NULL) "
                    + $"OR (movement_type = '{Return}' AND sale_item_id IS NULL "
                    + "AND purchase_order_item_id IS NULL "
                    + "AND ((sale_adjustment_id IS NOT NULL AND sale_refund_item_id IS NULL) "
                    + "OR (sale_adjustment_id IS NULL AND sale_refund_item_id IS NOT NULL))) "
                    + $"OR (movement_type IN ('{Waste}', '{Adjustment}') AND sale_item_id IS NULL "
                    + "AND sale_adjustment_id IS NULL AND sale_refund_item_id IS NULL "
                    + "AND purchase_order_item_id IS NULL)");
            });

        builder.Property(movement => movement.MovementType)
            .HasConversion(type => ToCode(type), code => FromCode(code))
            .HasMaxLength(20);
        builder.Property(movement => movement.QuantityDelta)
            .HasConversion(quantity => quantity.Value, value => Quantity.From(value))
            .HasPrecision(Precision, Quantity.Decimals);
        builder.Property(movement => movement.UnitCost).HasPrecision(Precision, Ingredient.UnitPriceDecimals);
        builder.Property(movement => movement.EmployeeId);
        // La clave foránea a users se crea en la migración: EF no relaciona UserId con la clave de Identity.
        builder.Property(movement => movement.UserId)
            .HasConversion(userId => userId!.Value.Value, value => new UserId(value));
        builder.Property(movement => movement.Reason);
        builder.Property(movement => movement.OccurredAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // La clave foránea compuesta con la línea de compra se crea en la migración.
        builder.Property(movement => movement.PurchaseOrderItemId);

        builder.HasOne<Ingredient>()
            .WithMany()
            .HasForeignKey(movement => movement.IngredientId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_stock_movements_ingredient");
        builder.HasOne<SaleItem>()
            .WithMany()
            .HasForeignKey(movement => movement.SaleItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_stock_movements_sale_item");
        builder.HasOne<SaleAdjustment>()
            .WithMany()
            .HasForeignKey(movement => movement.SaleAdjustmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_stock_movements_sale_adjustment");
        builder.HasOne<RefundItem>()
            .WithMany()
            .HasForeignKey(movement => movement.SaleRefundItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_stock_movements_refund_item");
        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(movement => movement.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_stock_movements_employee");

        builder.HasIndex(movement => new { movement.IngredientId, movement.OccurredAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_stock_movements_ingredient_occurred_at");
        builder.HasIndex(movement => movement.SaleItemId)
            .HasFilter("sale_item_id IS NOT NULL")
            .HasDatabaseName("ix_stock_movements_sale_item");
        builder.HasIndex(movement => movement.SaleAdjustmentId)
            .HasFilter("sale_adjustment_id IS NOT NULL")
            .HasDatabaseName("ix_stock_movements_adjustment");
        builder.HasIndex(movement => movement.SaleRefundItemId)
            .HasFilter("sale_refund_item_id IS NOT NULL")
            .HasDatabaseName("ix_stock_movements_refund_item");
        // Cada línea de venta consume un ingrediente una sola vez.
        builder.HasIndex(movement => new { movement.SaleItemId, movement.IngredientId })
            .IsUnique()
            .HasFilter($"movement_type = '{SaleCode}' AND sale_item_id IS NOT NULL")
            .HasDatabaseName("ux_stock_movements_sale_item_ingredient");
        // Cada línea de compra ingresa stock una sola vez.
        builder.HasIndex(movement => movement.PurchaseOrderItemId)
            .IsUnique()
            .HasFilter("purchase_order_item_id IS NOT NULL")
            .HasDatabaseName("ux_stock_movements_purchase_item");
    }

    private static string ToCode(StockMovementType type) => type switch
    {
        StockMovementType.Purchase => Purchase,
        StockMovementType.Sale => SaleCode,
        StockMovementType.Waste => Waste,
        StockMovementType.Adjustment => Adjustment,
        StockMovementType.Return => Return,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de movimiento sin código."),
    };

    private static StockMovementType FromCode(string code) => code switch
    {
        Purchase => StockMovementType.Purchase,
        SaleCode => StockMovementType.Sale,
        Waste => StockMovementType.Waste,
        Adjustment => StockMovementType.Adjustment,
        Return => StockMovementType.Return,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de movimiento desconocido."),
    };
}
