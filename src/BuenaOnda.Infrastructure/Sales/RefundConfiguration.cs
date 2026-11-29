using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    private const int AmountPrecision = 14;

    private const string Pending = "PENDING";
    private const string Confirmed = "CONFIRMED";
    private const string Cancelled = "CANCELLED";

    public void Configure(EntityTypeBuilder<Refund> builder)
    {
        builder.ToTable(
            "sale_refunds",
            table =>
            {
                table.HasCheckConstraint("ck_sale_refunds_total", "total_amount > 0");
                table.HasCheckConstraint(
                    "ck_sale_refunds_status", $"status IN ('{Pending}', '{Confirmed}', '{Cancelled}')");
                table.HasCheckConstraint(
                    "ck_sale_refunds_lifecycle",
                    $"(status = '{Pending}' AND confirmed_at IS NULL AND cancelled_at IS NULL "
                    + "AND confirmed_by_user_id IS NULL) "
                    + $"OR (status = '{Confirmed}' AND confirmed_at IS NOT NULL AND cancelled_at IS NULL "
                    + "AND confirmed_by_user_id IS NOT NULL) "
                    + $"OR (status = '{Cancelled}' AND confirmed_at IS NULL AND cancelled_at IS NOT NULL)");
            });

        builder.Property(refund => refund.TotalAmount)
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(AmountPrecision, Money.Decimals);
        // Sin límite en la base, como el SQL de referencia: lo aplica el dominio.
        builder.Property(refund => refund.Reason);
        builder.Property(refund => refund.Status)
            .HasConversion(status => ToCode(status), code => FromCode(code))
            .HasMaxLength(20)
            .HasDefaultValue(RefundStatus.Pending)
            .ValueGeneratedNever();
        // Las claves foráneas a users se crean en la migración: EF no relaciona UserId con la clave de Identity.
        builder.Property(refund => refund.CreatedByUserId)
            .HasConversion(userId => userId.Value, value => new UserId(value));
        builder.Property(refund => refund.ConfirmedByUserId)
            .HasConversion(userId => userId!.Value.Value, value => new UserId(value));
        builder.Property(refund => refund.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(refund => refund.ConfirmedAt);
        builder.Property(refund => refund.CancelledAt);

        // Destino de la clave foránea de las líneas: son de la misma venta que su reintegro.
        builder.HasAlternateKey(refund => new { refund.Id, refund.SaleId }).HasName("uq_sale_refunds_id_sale");

        // Las líneas y las devoluciones no se eliminan.
        builder.HasMany(refund => refund.Items)
            .WithOne()
            .HasForeignKey(item => new { item.RefundId, item.SaleId })
            .HasPrincipalKey(refund => new { refund.Id, refund.SaleId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_refund_items_refund");
        builder.HasMany(refund => refund.Payments)
            .WithOne()
            .HasForeignKey(payment => payment.RefundId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_refund_payments_refund");

        builder.HasIndex(refund => new { refund.SaleId, refund.Status })
            .HasDatabaseName("ix_sale_refunds_sale_status");
    }

    private static string ToCode(RefundStatus status) => status switch
    {
        RefundStatus.Pending => Pending,
        RefundStatus.Confirmed => Confirmed,
        RefundStatus.Cancelled => Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Estado de reintegro sin código."),
    };

    private static RefundStatus FromCode(string code) => code switch
    {
        Pending => RefundStatus.Pending,
        Confirmed => RefundStatus.Confirmed,
        Cancelled => RefundStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de estado desconocido."),
    };
}
