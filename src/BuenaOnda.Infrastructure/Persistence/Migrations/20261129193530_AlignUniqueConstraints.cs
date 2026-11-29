using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignUniqueConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El SQL de referencia las declara como restricciones UNIQUE. EF Core solo conoce el índice, así
            // que se convierte con SQL: un cambio futuro de estos índices también lo requiere.
            migrationBuilder.Sql(
                """
                ALTER TABLE recipe_items
                    ADD CONSTRAINT uq_recipe_items_menu_item_ingredient
                    UNIQUE USING INDEX uq_recipe_items_menu_item_ingredient;
                ALTER TABLE purchase_orders
                    ADD CONSTRAINT uq_purchase_orders_order_number
                    UNIQUE USING INDEX uq_purchase_orders_order_number;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ALTER TABLE recipe_items DROP CONSTRAINT uq_recipe_items_menu_item_ingredient;
                CREATE UNIQUE INDEX uq_recipe_items_menu_item_ingredient
                    ON recipe_items (menu_item_id, ingredient_id);
                ALTER TABLE purchase_orders DROP CONSTRAINT uq_purchase_orders_order_number;
                CREATE UNIQUE INDEX uq_purchase_orders_order_number ON purchase_orders (order_number);
                """);
        }
    }
}
