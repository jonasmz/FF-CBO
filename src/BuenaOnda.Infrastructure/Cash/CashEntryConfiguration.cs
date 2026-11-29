using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Cash;

internal sealed class CashEntryConfiguration : IEntityTypeConfiguration<CashEntry>
{
    internal const string Sale = "SALE";
    internal const string CashIn = "CASH_IN";
    internal const string CashOut = "CASH_OUT";
    internal const string ProductVoid = "PRODUCT_VOID";
    internal const string Courtesy = "COURTESY";
    internal const string Refund = "REFUND";

    public void Configure(EntityTypeBuilder<CashEntry> builder)
    {
        builder.ToTable(
            "cash_register_entries",
            table =>
                table.HasCheckConstraint(
                    "ck_cash_entries_source_and_sign",
                    $"(entry_type = '{Sale}' AND amount > 0 AND sale_id IS NOT NULL "
                    + "AND sale_adjustment_id IS NULL AND sale_refund_id IS NULL) "
                    + $"OR (entry_type IN ('{ProductVoid}', '{Courtesy}') AND amount < 0 "
                    + "AND sale_id IS NULL AND sale_adjustment_id IS NOT NULL AND sale_refund_id IS NULL) "
                    + $"OR (entry_type = '{Refund}' AND amount < 0 "
                    + "AND sale_id IS NULL AND sale_adjustment_id IS NULL AND sale_refund_id IS NOT NULL) "
                    + $"OR (((entry_type = '{CashIn}' AND amount > 0) "
                    + $"OR (entry_type = '{CashOut}' AND amount < 0)) "
                    + "AND sale_id IS NULL AND sale_adjustment_id IS NULL AND sale_refund_id IS NULL "
                    + "AND description IS NOT NULL AND LENGTH(BTRIM(description)) > 0)"));

        builder.Property(entry => entry.EntryType)
            .HasConversion(type => ToCode(type), code => FromCode(code))
            .HasMaxLength(20);
        builder.Property(entry => entry.Amount)
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(14, Money.Decimals);
        // Sin límite en la base, como el SQL de referencia: lo aplica el dominio.
        builder.Property(entry => entry.Description);
        // La clave foránea a users se crea en la migración: EF no relaciona UserId con la clave de Identity.
        builder.Property(entry => entry.RecordedByUserId)
            .HasConversion(userId => userId.Value, value => new UserId(value));
        builder.Property(entry => entry.OccurredAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne<CashRegisterSession>()
            .WithMany()
            .HasForeignKey(entry => entry.CashRegisterSessionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_cash_entries_session");

        builder.HasOne<Sale>()
            .WithMany()
            .HasForeignKey(entry => entry.SaleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_cash_entries_sale");

        builder.HasOne<Domain.Sales.Refund>()
            .WithMany()
            .HasForeignKey(entry => entry.SaleRefundId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_cash_entries_refund");

        // Cada venta ingresa a la caja una sola vez.
        builder.HasIndex(entry => entry.SaleId)
            .IsUnique()
            .HasFilter($"entry_type = '{Sale}' AND sale_id IS NOT NULL")
            .HasDatabaseName("ux_cash_entries_sale");
        // Cada ajuste tiene un solo asiento. La clave foránea compuesta (sale_adjustment_id, entry_type) se
        // crea en la migración.
        builder.HasIndex(entry => entry.SaleAdjustmentId)
            .IsUnique()
            .HasFilter("sale_adjustment_id IS NOT NULL")
            .HasDatabaseName("ux_cash_entries_adjustment");
        // Cada reintegro tiene un solo asiento.
        builder.HasIndex(entry => entry.SaleRefundId)
            .IsUnique()
            .HasFilter("sale_refund_id IS NOT NULL")
            .HasDatabaseName("ux_cash_entries_refund");
        builder.HasIndex(entry => new { entry.CashRegisterSessionId, entry.OccurredAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_cash_entries_session_occurred_at");
    }

    private static string ToCode(CashEntryType type) => type switch
    {
        CashEntryType.Sale => Sale,
        CashEntryType.CashIn => CashIn,
        CashEntryType.CashOut => CashOut,
        CashEntryType.ProductVoid => ProductVoid,
        CashEntryType.Courtesy => Courtesy,
        CashEntryType.Refund => Refund,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de asiento sin código."),
    };

    private static CashEntryType FromCode(string code) => code switch
    {
        Sale => CashEntryType.Sale,
        CashIn => CashEntryType.CashIn,
        CashOut => CashEntryType.CashOut,
        ProductVoid => CashEntryType.ProductVoid,
        Courtesy => CashEntryType.Courtesy,
        Refund => CashEntryType.Refund,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de asiento desconocido."),
    };
}
