using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements");

            migrationBuilder.AddColumn<long>(
                name: "purchase_order_item_id",
                table: "stock_movements",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_stock_movements_purchase_item",
                table: "stock_movements",
                column: "purchase_order_item_id",
                unique: true,
                filter: "purchase_order_item_id IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements",
                sql: "(movement_type = 'PURCHASE' AND purchase_order_item_id IS NOT NULL) OR (movement_type IN ('WASTE', 'ADJUSTMENT') AND purchase_order_item_id IS NULL)");

            // Compuesta: el movimiento es del mismo ingrediente que la línea de compra que lo originó.
            migrationBuilder.Sql(
                """
                ALTER TABLE stock_movements
                    ADD CONSTRAINT fk_stock_movements_purchase_item
                    FOREIGN KEY (purchase_order_item_id, ingredient_id)
                    REFERENCES purchase_order_items (id, ingredient_id) ON DELETE RESTRICT;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE stock_movements DROP CONSTRAINT fk_stock_movements_purchase_item;");

            migrationBuilder.DropIndex(
                name: "ux_stock_movements_purchase_item",
                table: "stock_movements");

            migrationBuilder.DropCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements");

            migrationBuilder.DropColumn(
                name: "purchase_order_item_id",
                table: "stock_movements");

            migrationBuilder.AddCheckConstraint(
                name: "ck_stock_movements_source",
                table: "stock_movements",
                sql: "movement_type IN ('WASTE', 'ADJUSTMENT')");
        }
    }
}
