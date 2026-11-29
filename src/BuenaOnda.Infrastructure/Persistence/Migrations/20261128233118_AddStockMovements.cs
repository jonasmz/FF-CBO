using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStockMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "stock_movements",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ingredient_id = table.Column<long>(type: "bigint", nullable: false),
                    movement_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    quantity_delta = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(14,4)", precision: 14, scale: 4, nullable: true),
                    employee_id = table.Column<long>(type: "bigint", nullable: true),
                    user_id = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("stock_movements_pkey", x => x.id);
                    table.CheckConstraint("ck_stock_movements_nonzero", "quantity_delta <> 0");
                    table.CheckConstraint("ck_stock_movements_sign", "movement_type = 'ADJUSTMENT' OR (movement_type IN ('PURCHASE', 'RETURN') AND quantity_delta > 0) OR (movement_type IN ('SALE', 'WASTE') AND quantity_delta < 0)");
                    table.CheckConstraint("ck_stock_movements_source", "movement_type IN ('WASTE', 'ADJUSTMENT')");
                    table.CheckConstraint("ck_stock_movements_type", "movement_type IN ('PURCHASE', 'SALE', 'WASTE', 'ADJUSTMENT', 'RETURN')");
                    table.CheckConstraint("ck_stock_movements_unit_cost", "unit_cost IS NULL OR unit_cost >= 0");
                    table.ForeignKey(
                        name: "fk_stock_movements_employee",
                        column: x => x.employee_id,
                        principalTable: "employees",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_movements_ingredient",
                        column: x => x.ingredient_id,
                        principalTable: "ingredients",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stock_movements_ingredient_occurred_at",
                table: "stock_movements",
                columns: new[] { "ingredient_id", "occurred_at" },
                descending: new[] { false, true });

            // Fuera del modelo: EF no relaciona UserId (dominio) con la clave de Identity.
            migrationBuilder.AddForeignKey(
                name: "fk_stock_movements_user",
                table: "stock_movements",
                column: "user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stock_movements");
        }
    }
}
