using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashRegisterSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cash_register_sessions",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "OPEN"),
                    opening_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false, defaultValue: 0m),
                    opened_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    closed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    expected_closing_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    counted_closing_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true),
                    difference_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("cash_register_sessions_pkey", x => x.id);
                    table.CheckConstraint("ck_cash_sessions_closing_amounts", "(expected_closing_amount IS NULL OR expected_closing_amount >= 0) AND (counted_closing_amount IS NULL OR counted_closing_amount >= 0)");
                    table.CheckConstraint("ck_cash_sessions_difference", "difference_amount IS NULL OR (expected_closing_amount IS NOT NULL AND counted_closing_amount IS NOT NULL AND difference_amount = counted_closing_amount - expected_closing_amount)");
                    table.CheckConstraint("ck_cash_sessions_lifecycle", "(status = 'OPEN' AND closed_by_user_id IS NULL AND closed_at IS NULL AND expected_closing_amount IS NULL AND counted_closing_amount IS NULL AND difference_amount IS NULL) OR (status = 'CLOSED' AND closed_by_user_id IS NOT NULL AND closed_at IS NOT NULL AND expected_closing_amount IS NOT NULL AND counted_closing_amount IS NOT NULL AND difference_amount IS NOT NULL)");
                    table.CheckConstraint("ck_cash_sessions_opening_amount", "opening_amount >= 0");
                    table.CheckConstraint("ck_cash_sessions_status", "status IN ('OPEN', 'CLOSED')");
                });

            migrationBuilder.CreateIndex(
                name: "ux_cash_register_one_open_session",
                table: "cash_register_sessions",
                column: "status",
                unique: true,
                filter: "status = 'OPEN'");

            // Fuera del modelo: EF no relaciona UserId (dominio) con la clave de Identity. Sin índices, como
            // en el SQL de referencia.
            migrationBuilder.AddForeignKey(
                name: "fk_cash_sessions_opened_by",
                table: "cash_register_sessions",
                column: "opened_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_cash_sessions_closed_by",
                table: "cash_register_sessions",
                column: "closed_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cash_register_sessions");
        }
    }
}
