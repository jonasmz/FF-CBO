using BuenaOnda.Domain.Administration;
using BuenaOnda.Domain.Catalog;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class SaleConfiguration : IEntityTypeConfiguration<Sale>
{
    private const int Precision = 14;

    private const string Table = "TABLE";
    private const string Direct = "DIRECT";
    private const string Open = "OPEN";
    private const string Completed = "COMPLETED";
    private const string Cancelled = "CANCELLED";

    public void Configure(EntityTypeBuilder<Sale> builder)
    {
        builder.ToTable(
            "sales",
            table =>
            {
                table.HasCheckConstraint("ck_sales_type", $"sale_type IN ('{Table}', '{Direct}')");
                table.HasCheckConstraint(
                    "ck_sales_status", $"status IN ('{Open}', '{Completed}', '{Cancelled}')");
                table.HasCheckConstraint(
                    "ck_sales_table_assignment",
                    $"(sale_type = '{Table}' AND table_id IS NOT NULL) "
                    + $"OR (sale_type = '{Direct}' AND table_id IS NULL)");
                table.HasCheckConstraint(
                    "ck_sales_amounts",
                    "subtotal_amount >= 0 AND discount_amount >= 0 AND discount_amount <= subtotal_amount "
                    + "AND total_amount = subtotal_amount - discount_amount");
                table.HasCheckConstraint(
                    "ck_sales_lifecycle",
                    $"(status = '{Open}' AND completed_at IS NULL AND cancelled_at IS NULL) "
                    + $"OR (status = '{Completed}' AND completed_at IS NOT NULL AND cancelled_at IS NULL "
                    + "AND total_amount > 0) "
                    + $"OR (status = '{Cancelled}' AND completed_at IS NULL AND cancelled_at IS NOT NULL)");
            });

        builder.Property(sale => sale.SaleType)
            .HasConversion(type => ToCode(type), code => TypeFromCode(code))
            .HasMaxLength(20);
        builder.Property(sale => sale.Status)
            .HasConversion(status => ToCode(status), code => StatusFromCode(code))
            .HasMaxLength(20)
            .HasDefaultValue(SaleStatus.Open)
            .ValueGeneratedNever();
        builder.Property(sale => sale.TableId);
        builder.Property(sale => sale.EmployeeId);
        // La clave foránea a users se crea en la migración: EF no relaciona UserId con la clave de Identity.
        builder.Property(sale => sale.CreatedByUserId)
            .HasConversion(userId => userId.Value, value => new UserId(value));

        Amount(builder.Property(sale => sale.SubtotalAmount));
        Amount(builder.Property(sale => sale.DiscountAmount));
        Amount(builder.Property(sale => sale.TotalAmount));

        // Sin límite en la base, como el SQL de referencia: lo aplica el dominio.
        builder.Property(sale => sale.Notes);
        builder.Property(sale => sale.OpenedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(sale => sale.CompletedAt);
        builder.Property(sale => sale.CancelledAt);
        builder.Property(sale => sale.CancellationReason);
        builder.Property(sale => sale.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(sale => sale.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        // Columna de sistema xmin: no agrega nada a la tabla.
        builder.Property(sale => sale.Version).IsRowVersion();

        builder.HasOne<DiningTable>()
            .WithMany()
            .HasForeignKey(sale => sale.TableId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sales_table");
        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(sale => sale.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sales_employee");
        // Las líneas quitadas se borran desde la aplicación; en la base la clave queda RESTRICT.
        builder.HasMany(sale => sale.Items)
            .WithOne()
            .HasForeignKey(item => item.SaleId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .HasConstraintName("fk_sale_items_sale");
        builder.HasMany(sale => sale.Combos)
            .WithOne()
            .HasForeignKey(saleCombo => saleCombo.SaleId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .HasConstraintName("fk_sale_combos_sale");
        builder.HasMany(sale => sale.Discounts)
            .WithOne()
            .HasForeignKey(applied => applied.SaleId)
            .OnDelete(DeleteBehavior.ClientCascade)
            .HasConstraintName("fk_sale_discounts_sale");
        // Los cobros no se eliminan (RN-08-19).
        builder.HasMany(sale => sale.Payments)
            .WithOne()
            .HasForeignKey(payment => payment.SaleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_payments_sale");

        // Los ajustes tampoco se eliminan.
        builder.HasMany(sale => sale.Adjustments)
            .WithOne()
            .HasForeignKey(adjustment => adjustment.SaleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_adjustments_sale");

        // Tampoco los reintegros.
        builder.HasMany(sale => sale.Refunds)
            .WithOne()
            .HasForeignKey(refund => refund.SaleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_refunds_sale");

        builder.HasIndex(sale => sale.OpenedAt)
            .IsDescending()
            .HasDatabaseName("ix_sales_created_at");
        builder.HasIndex(sale => sale.Status).HasDatabaseName("ix_sales_status");
        builder.HasIndex(sale => sale.EmployeeId).HasDatabaseName("ix_sales_employee_id");
        builder.HasIndex(sale => sale.CreatedByUserId).HasDatabaseName("ix_sales_created_by_user_id");
        // Una sola venta abierta por mesa (RN-08-02).
        builder.HasIndex(sale => sale.TableId)
            .IsUnique()
            .HasFilter($"sale_type = '{Table}' AND status = '{Open}' AND table_id IS NOT NULL")
            .HasDatabaseName("ux_sales_one_open_per_table");
    }

    private static void Amount(PropertyBuilder<Money> property) =>
        property
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(Precision, Money.Decimals)
            .HasDefaultValue(Money.From(0m))
            .ValueGeneratedNever();

    private static string ToCode(SaleType type) => type switch
    {
        SaleType.Table => Table,
        SaleType.Direct => Direct,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de venta sin código."),
    };

    private static SaleType TypeFromCode(string code) => code switch
    {
        Table => SaleType.Table,
        Direct => SaleType.Direct,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de tipo desconocido."),
    };

    private static string ToCode(SaleStatus status) => status switch
    {
        SaleStatus.Open => Open,
        SaleStatus.Completed => Completed,
        SaleStatus.Cancelled => Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Estado de venta sin código."),
    };

    private static SaleStatus StatusFromCode(string code) => code switch
    {
        Open => SaleStatus.Open,
        Completed => SaleStatus.Completed,
        Cancelled => SaleStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de estado desconocido."),
    };
}
