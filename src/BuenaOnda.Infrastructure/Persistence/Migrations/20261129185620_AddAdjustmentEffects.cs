using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdjustmentEffects : Migration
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
                name: "sale_adjustment_id",
                table: "stock_movements",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "sale_adjustment_id",
                table: "cash_register_entries",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_adjustment",
                table: "stock_movements",
                column: "sale_adjustment_id",
                filter: "sale_adjustment_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements",
                sql: "(movement_type = 'SALE' AND sale_item_id IS NOT NULL AND sale_adjustment_id IS NULL AND purchase_order_item_id IS NULL) OR (movement_type = 'PURCHASE' AND sale_item_id IS NULL AND sale_adjustment_id IS NULL AND purchase_order_item_id IS NOT NULL) OR (movement_type = 'RETURN' AND sale_item_id IS NULL AND sale_adjustment_id IS NOT NULL AND purchase_order_item_id IS NULL) OR (movement_type IN ('WASTE', 'ADJUSTMENT') AND sale_item_id IS NULL AND sale_adjustment_id IS NULL AND purchase_order_item_id IS NULL)");

            migrationBuilder.CreateIndex(
                name: "ux_cash_entries_adjustment",
                table: "cash_register_entries",
                column: "sale_adjustment_id",
                unique: true,
                filter: "sale_adjustment_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries",
                sql: "(entry_type = 'SALE' AND amount > 0 AND sale_id IS NOT NULL AND sale_adjustment_id IS NULL) OR (entry_type IN ('PRODUCT_VOID', 'COURTESY') AND amount < 0 AND sale_id IS NULL AND sale_adjustment_id IS NOT NULL) OR (((entry_type = 'CASH_IN' AND amount > 0) OR (entry_type = 'CASH_OUT' AND amount < 0)) AND sale_id IS NULL AND sale_adjustment_id IS NULL AND description IS NOT NULL AND LENGTH(BTRIM(description)) > 0)");

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_sale_adjustment",
                table: "stock_movements",
                column: "sale_adjustment_id",
                principalTable: "sale_adjustments",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // El tipo del asiento coincide con el del ajuste. Une enumerados distintos: EF no la modela.
            migrationBuilder.AddForeignKey(
                name: "fk_cash_entries_adjustment",
                table: "cash_register_entries",
                columns: new[] { "sale_adjustment_id", "entry_type" },
                principalTable: "sale_adjustments",
                principalColumns: new[] { "id", "adjustment_type" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_cash_entries_adjustment",
                table: "cash_register_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_sale_adjustment",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_adjustment",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ux_cash_entries_adjustment",
                table: "cash_register_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries");

            migrationBuilder.DropColumn(
                name: "sale_adjustment_id",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "sale_adjustment_id",
                table: "cash_register_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements",
                sql: "(movement_type = 'SALE' AND sale_item_id IS NOT NULL AND purchase_order_item_id IS NULL) OR (movement_type = 'PURCHASE' AND sale_item_id IS NULL AND purchase_order_item_id IS NOT NULL) OR (movement_type IN ('WASTE', 'ADJUSTMENT') AND sale_item_id IS NULL AND purchase_order_item_id IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries",
                sql: "(entry_type = 'SALE' AND amount > 0 AND sale_id IS NOT NULL) OR (((entry_type = 'CASH_IN' AND amount > 0) OR (entry_type = 'CASH_OUT' AND amount < 0)) AND sale_id IS NULL AND description IS NOT NULL AND LENGTH(BTRIM(description)) > 0)");
        }
    }
}
