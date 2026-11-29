using BuenaOnda.Domain.Cash;
using BuenaOnda.Domain.Common;
using BuenaOnda.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BuenaOnda.Infrastructure.Cash;

internal sealed class CashRegisterSessionConfiguration : IEntityTypeConfiguration<CashRegisterSession>
{
    private const string Open = "OPEN";
    private const string Closed = "CLOSED";

    public void Configure(EntityTypeBuilder<CashRegisterSession> builder)
    {
        builder.ToTable(
            "cash_register_sessions",
            table =>
            {
                table.HasCheckConstraint("ck_cash_sessions_status", $"status IN ('{Open}', '{Closed}')");
                table.HasCheckConstraint("ck_cash_sessions_opening_amount", "opening_amount >= 0");
                table.HasCheckConstraint(
                    "ck_cash_sessions_closing_amounts",
                    "(expected_closing_amount IS NULL OR expected_closing_amount >= 0) "
                    + "AND (counted_closing_amount IS NULL OR counted_closing_amount >= 0)");
                table.HasCheckConstraint(
                    "ck_cash_sessions_difference",
                    "difference_amount IS NULL OR (expected_closing_amount IS NOT NULL "
                    + "AND counted_closing_amount IS NOT NULL "
                    + "AND difference_amount = counted_closing_amount - expected_closing_amount)");
                table.HasCheckConstraint(
                    "ck_cash_sessions_lifecycle",
                    $"(status = '{Open}' AND closed_by_user_id IS NULL AND closed_at IS NULL "
                    + "AND expected_closing_amount IS NULL AND counted_closing_amount IS NULL "
                    + "AND difference_amount IS NULL) "
                    + $"OR (status = '{Closed}' AND closed_by_user_id IS NOT NULL AND closed_at IS NOT NULL "
                    + "AND expected_closing_amount IS NOT NULL AND counted_closing_amount IS NOT NULL "
                    + "AND difference_amount IS NOT NULL)");
            });

        var money = new ValueConverter<Money, decimal>(value => value.Amount, amount => Money.From(amount));
        // Las claves foráneas a users se crean en la migración: EF no relaciona UserId con la clave de Identity.
        var userId = new ValueConverter<UserId, long>(id => id.Value, value => new UserId(value));

        builder.Property(session => session.Status)
            .HasConversion(status => ToCode(status), code => FromCode(code))
            .HasMaxLength(20)
            .HasDefaultValue(CashSessionStatus.Open)
            .ValueGeneratedNever();
        builder.Property(session => session.OpeningAmount)
            .HasConversion(money)
            .HasPrecision(14, Money.Decimals)
            .HasDefaultValue(Money.From(0m))
            .ValueGeneratedNever();
        builder.Property(session => session.OpenedByUserId).HasConversion(userId);
        builder.Property(session => session.OpenedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(session => session.ClosedByUserId).HasConversion(userId);
        builder.Property(session => session.ClosedAt);
        builder.Property(session => session.ExpectedClosingAmount)
            .HasConversion(money)
            .HasPrecision(14, Money.Decimals);
        builder.Property(session => session.CountedClosingAmount)
            .HasConversion(money)
            .HasPrecision(14, Money.Decimals);
        builder.Property(session => session.DifferenceAmount)
            .HasConversion(money)
            .HasPrecision(14, Money.Decimals);

        // Sobre el estado, solo para las abiertas: impide una segunda sesión abierta (RN-07-01).
        builder.HasIndex(session => session.Status)
            .IsUnique()
            .HasFilter($"status = '{Open}'")
            .HasDatabaseName("ux_cash_register_one_open_session");
    }

    private static string ToCode(CashSessionStatus status) => status switch
    {
        CashSessionStatus.Open => Open,
        CashSessionStatus.Closed => Closed,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Estado de caja sin código."),
    };

    private static CashSessionStatus FromCode(string code) => code switch
    {
        Open => CashSessionStatus.Open,
        Closed => CashSessionStatus.Closed,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Código de estado desconocido."),
    };
}
