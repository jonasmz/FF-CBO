using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using BuenaOnda.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuenaOnda.Infrastructure.Sales;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    private const int Precision = 14;

    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable(
            "sale_payments",
            table => table.HasCheckConstraint("ck_sale_payments_amount", "amount > 0"));

        builder.Property(payment => payment.Amount)
            .HasConversion(money => money.Amount, amount => Money.From(amount))
            .HasPrecision(Precision, Money.Decimals);
        builder.Property(payment => payment.Reference).HasMaxLength(Payment.ReferenceMaxLength);
        // La clave foránea a users se crea en la migración: EF no relaciona UserId con la clave de Identity.
        builder.Property(payment => payment.RecordedByUserId)
            .HasConversion(userId => userId.Value, value => new UserId(value));
        builder.Property(payment => payment.PaidAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne<PaymentMethod>()
            .WithMany()
            .HasForeignKey(payment => payment.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_payments_method");
        builder.HasOne<CashRegisterSession>()
            .WithMany()
            .HasForeignKey(payment => payment.CashRegisterSessionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_sale_payments_session");

        builder.HasIndex(payment => payment.SaleId).HasDatabaseName("ix_sale_payments_sale_id");
        builder.HasIndex(payment => payment.CashRegisterSessionId)
            .HasDatabaseName("ix_sale_payments_session_id");
        builder.HasIndex(payment => payment.PaymentMethodId).HasDatabaseName("ix_sale_payments_method_id");
    }
}
