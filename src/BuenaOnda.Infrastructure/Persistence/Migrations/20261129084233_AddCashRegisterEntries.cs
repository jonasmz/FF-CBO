using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCashRegisterEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cash_register_entries",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cash_register_session_id = table.Column<long>(type: "bigint", nullable: false),
                    entry_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    recorded_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("cash_register_entries_pkey", x => x.id);
                    table.CheckConstraint("ck_cash_entries_source_and_sign", "((entry_type = 'CASH_IN' AND amount > 0) OR (entry_type = 'CASH_OUT' AND amount < 0)) AND description IS NOT NULL AND LENGTH(BTRIM(description)) > 0");
                    table.ForeignKey(
                        name: "fk_cash_entries_session",
                        column: x => x.cash_register_session_id,
                        principalTable: "cash_register_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_cash_entries_session_occurred_at",
                table: "cash_register_entries",
                columns: new[] { "cash_register_session_id", "occurred_at" },
                descending: new[] { false, true });

            // Fuera del modelo: EF no relaciona UserId (dominio) con la clave de Identity. Sin índice, como
            // en el SQL de referencia.
            migrationBuilder.AddForeignKey(
                name: "fk_cash_entries_recorded_by",
                table: "cash_register_entries",
                column: "recorded_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cash_register_entries");
        }
    }
}
