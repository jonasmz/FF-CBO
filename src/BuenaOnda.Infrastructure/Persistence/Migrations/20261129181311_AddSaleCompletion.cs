using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleCompletion : Migration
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
                name: "sale_item_id",
                table: "stock_movements",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "sale_id",
                table: "cash_register_entries",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_sale_item",
                table: "stock_movements",
                column: "sale_item_id",
                filter: "sale_item_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_stock_movements_sale_item_ingredient",
                table: "stock_movements",
                columns: new[] { "sale_item_id", "ingredient_id" },
                unique: true,
                filter: "movement_type = 'SALE' AND sale_item_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements",
                sql: "(movement_type = 'SALE' AND sale_item_id IS NOT NULL AND purchase_order_item_id IS NULL) OR (movement_type = 'PURCHASE' AND sale_item_id IS NULL AND purchase_order_item_id IS NOT NULL) OR (movement_type IN ('WASTE', 'ADJUSTMENT') AND sale_item_id IS NULL AND purchase_order_item_id IS NULL)");

            migrationBuilder.CreateIndex(
                name: "ux_cash_entries_sale",
                table: "cash_register_entries",
                column: "sale_id",
                unique: true,
                filter: "entry_type = 'SALE' AND sale_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries",
                sql: "(entry_type = 'SALE' AND amount > 0 AND sale_id IS NOT NULL) OR (((entry_type = 'CASH_IN' AND amount > 0) OR (entry_type = 'CASH_OUT' AND amount < 0)) AND sale_id IS NULL AND description IS NOT NULL AND LENGTH(BTRIM(description)) > 0)");

            migrationBuilder.AddForeignKey(
                name: "fk_cash_entries_sale",
                table: "cash_register_entries",
                column: "sale_id",
                principalTable: "sales",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_sale_item",
                table: "stock_movements",
                column: "sale_item_id",
                principalTable: "sale_items",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_cash_entries_sale",
                table: "cash_register_entries");

            migrationBuilder.DropForeignKey(
                name: "fk_stock_movements_sale_item",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ix_stock_movements_sale_item",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ux_stock_movements_sale_item_ingredient",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements");

            migrationBuilder.DropIndex(
                name: "ux_cash_entries_sale",
                table: "cash_register_entries");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries");

            migrationBuilder.DropColumn(
                name: "sale_item_id",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "sale_id",
                table: "cash_register_entries");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements",
                sql: "(movement_type = 'PURCHASE' AND purchase_order_item_id IS NOT NULL) OR (movement_type IN ('WASTE', 'ADJUSTMENT') AND purchase_order_item_id IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cash_entries_source_and_sign",
                table: "cash_register_entries",
                sql: "((entry_type = 'CASH_IN' AND amount > 0) OR (entry_type = 'CASH_OUT' AND amount < 0)) AND description IS NOT NULL AND LENGTH(BTRIM(description)) > 0");
        }
    }
}
