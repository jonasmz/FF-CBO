using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRefunds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries");

            migrationBuilder.AddColumn<long>(
                name: "sale_refund_item_id",
                table: "stock_movements",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "sale_refund_id",
                table: "cash_register_entries",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sale_refunds",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<long>(type: "bigint", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "PENDING"),
                    created_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    confirmed_by_user_id = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("sale_refunds_pkey", x => x.id);
                    table.UniqueConstraint("uq_sale_refunds_id_sale", x => new { x.id, x.sale_id });
                    table.CheckConstraint("ck_sale_refunds_lifecycle", "(status = 'PENDING' AND confirmed_at IS NULL AND cancelled_at IS NULL AND confirmed_by_user_id IS NULL) OR (status = 'CONFIRMED' AND confirmed_at IS NOT NULL AND cancelled_at IS NULL AND confirmed_by_user_id IS NOT NULL) OR (status = 'CANCELLED' AND confirmed_at IS NULL AND cancelled_at IS NOT NULL)");
                    table.CheckConstraint("ck_sale_refunds_status", "status IN ('PENDING', 'CONFIRMED', 'CANCELLED')");
                    table.CheckConstraint("ck_sale_refunds_total", "total_amount > 0");
                    table.ForeignKey(
                        name: "fk_sale_refunds_sale",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_refund_items",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    refund_id = table.Column<long>(type: "bigint", nullable: false),
                    sale_id = table.Column<long>(type: "bigint", nullable: false),
                    sale_item_id = table.Column<long>(type: "bigint", nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false),
                    unit_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    restock = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("sale_refund_items_pkey", x => x.id);
                    table.CheckConstraint("ck_sale_refund_items_amounts", "unit_amount >= 0 AND amount > 0");
                    table.CheckConstraint("ck_sale_refund_items_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_sale_refund_items_refund",
                        columns: x => new { x.refund_id, x.sale_id },
                        principalTable: "sale_refunds",
                        principalColumns: new[] { "id", "sale_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sale_refund_payments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    refund_id = table.Column<long>(type: "bigint", nullable: false),
                    payment_method_id = table.Column<long>(type: "bigint", nullable: false),
                    cash_register_session_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    reference = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    recorded_by_user_id = table.Column<long>(type: "bigint", nullable: false),
                    refunded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("sale_refund_payments_pkey", x => x.id);
                    table.CheckConstraint("ck_sale_refund_payments_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_sale_refund_payments_method",
                        column: x => x.payment_method_id,
                        principalTable: "payment_methods",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_refund_payments_refund",
                        column: x => x.refund_id,
                        principalTable: "sale_refunds",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_refund_payments_session",
                        column: x => x.cash_register_session_id,
                        principalTable: "cash_register_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_refund_item",
                table: "stock_movements",
                column: "sale_refund_item_id",
                filter: "sale_refund_item_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements",
                sql: "(movement_type = 'SALE' AND sale_item_id IS NOT NULL AND sale_adjustment_id IS NULL AND sale_refund_item_id IS NULL AND purchase_order_item_id IS NULL) OR (movement_type = 'PURCHASE' AND sale_item_id IS NULL AND sale_adjustment_id IS NULL AND sale_refund_item_id IS NULL AND purchase_order_item_id IS NOT NULL) OR (movement_type = 'RETURN' AND sale_item_id IS NULL AND purchase_order_item_id IS NULL AND ((sale_adjustment_id IS NOT NULL AND sale_refund_item_id IS NULL) OR (sale_adjustment_id IS NULL AND sale_refund_item_id IS NOT NULL))) OR (movement_type IN ('WASTE', 'ADJUSTMENT') AND sale_item_id IS NULL AND sale_adjustment_id IS NULL AND sale_refund_item_id IS NULL AND purchase_order_item_id IS NULL)");

            migrationBuilder.CreateIndex(
                name: "ux_cash_entries_refund",
                table: "cash_register_entries",
                column: "sale_refund_id",
                unique: true,
                filter: "sale_refund_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries",
                sql: "(entry_type = 'SALE' AND amount > 0 AND sale_id IS NOT NULL AND sale_adjustment_id IS NULL AND sale_refund_id IS NULL) OR (entry_type IN ('PRODUCT_VOID', 'COURTESY') AND amount < 0 AND sale_id IS NULL AND sale_adjustment_id IS NOT NULL AND sale_refund_id IS NULL) OR (entry_type = 'REFUND' AND amount < 0 AND sale_id IS NULL AND sale_adjustment_id IS NULL AND sale_refund_id IS NOT NULL) OR (((entry_type = 'CASH_IN' AND amount > 0) OR (entry_type = 'CASH_OUT' AND amount < 0)) AND sale_id IS NULL AND sale_adjustment_id IS NULL AND sale_refund_id IS NULL AND description IS NOT NULL AND LENGTH(BTRIM(description)) > 0)");

            migrationBuilder.CreateIndex(
                name: "ix_sale_refund_items_refund_id",
                table: "sale_refund_items",
                column: "refund_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_refund_items_sale_item_id",
                table: "sale_refund_items",
                column: "sale_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_refund_payments_refund_id",
                table: "sale_refund_payments",
                column: "refund_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_refund_payments_session_id",
                table: "sale_refund_payments",
                column: "cash_register_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_refunds_sale_status",
                table: "sale_refunds",
                columns: new[] { "sale_id", "status" });

            migrationBuilder.AddForeignKey(
                name: "fk_cash_entries_refund",
                table: "cash_register_entries",
                column: "sale_refund_id",
                principalTable: "sale_refunds",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_refund_item",
                table: "stock_movements",
                column: "sale_refund_item_id",
                principalTable: "sale_refund_items",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // La línea debe ser de la misma venta.
            migrationBuilder.AddForeignKey(
                name: "fk_sale_refund_items_sale_item",
                table: "sale_refund_items",
                columns: new[] { "sale_item_id", "sale_id" },
                principalTable: "sale_items",
                principalColumns: new[] { "id", "sale_id" },
                onDelete: ReferentialAction.Restrict);

            // EF no relaciona UserId con la clave de Identity.
            migrationBuilder.AddForeignKey(
                name: "fk_sale_refunds_created_by",
                table: "sale_refunds",
                column: "created_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sale_refunds_confirmed_by",
                table: "sale_refunds",
                column: "confirmed_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sale_refund_payments_user",
                table: "sale_refund_payments",
                column: "recorded_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_cash_entries_refund",
                table: "cash_register_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_refund_item",
                table: "stock_movements");

            migrationBuilder.DropTable(
                name: "sale_refund_items");

            migrationBuilder.DropTable(
                name: "sale_refund_payments");

            migrationBuilder.DropTable(
                name: "sale_refunds");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_refund_item",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ux_cash_entries_refund",
                table: "cash_register_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries");

            migrationBuilder.DropColumn(
                name: "sale_refund_item_id",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "sale_refund_id",
                table: "cash_register_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements",
                sql: "(movement_type = 'SALE' AND sale_item_id IS NOT NULL AND sale_adjustment_id IS NULL AND purchase_order_item_id IS NULL) OR (movement_type = 'PURCHASE' AND sale_item_id IS NULL AND sale_adjustment_id IS NULL AND purchase_order_item_id IS NOT NULL) OR (movement_type = 'RETURN' AND sale_item_id IS NULL AND sale_adjustment_id IS NOT NULL AND purchase_order_item_id IS NULL) OR (movement_type IN ('WASTE', 'ADJUSTMENT') AND sale_item_id IS NULL AND sale_adjustment_id IS NULL AND purchase_order_item_id IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries",
                sql: "(entry_type = 'SALE' AND amount > 0 AND sale_id IS NOT NULL AND sale_adjustment_id IS NULL) OR (entry_type IN ('PRODUCT_VOID', 'COURTESY') AND amount < 0 AND sale_id IS NULL AND sale_adjustment_id IS NOT NULL) OR (((entry_type = 'CASH_IN' AND amount > 0) OR (entry_type = 'CASH_OUT' AND amount < 0)) AND sale_id IS NULL AND sale_adjustment_id IS NULL AND description IS NOT NULL AND LENGTH(BTRIM(description)) > 0)");
        }
    }
}
