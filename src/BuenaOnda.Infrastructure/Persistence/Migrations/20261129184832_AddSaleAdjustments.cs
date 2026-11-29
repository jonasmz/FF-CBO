using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleAdjustments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sale_adjustments",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<long>(type: "bigint", nullable: false),
                    sale_item_id = table.Column<long>(type: "bigint", nullable: true),
                    adjustment_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    quantity = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    restock = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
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
                    table.PrimaryKey("sale_adjustments_pkey", x => x.id);
                    table.CheckConstraint("ck_sale_adjustments_amount", "amount > 0");
                    table.CheckConstraint("ck_sale_adjustments_lifecycle", "(status = 'PENDING' AND confirmed_at IS NULL AND cancelled_at IS NULL AND confirmed_by_user_id IS NULL) OR (status = 'CONFIRMED' AND confirmed_at IS NOT NULL AND cancelled_at IS NULL AND confirmed_by_user_id IS NOT NULL) OR (status = 'CANCELLED' AND confirmed_at IS NULL AND cancelled_at IS NOT NULL)");
                    table.CheckConstraint("ck_sale_adjustments_product_void", "(adjustment_type <> 'PRODUCT_VOID' OR (sale_item_id IS NOT NULL AND quantity IS NOT NULL)) AND (sale_item_id IS NULL OR quantity IS NOT NULL) AND (adjustment_type <> 'COURTESY' OR restock = FALSE)");
                    table.CheckConstraint("ck_sale_adjustments_quantity", "quantity IS NULL OR quantity > 0");
                    table.CheckConstraint("ck_sale_adjustments_status", "status IN ('PENDING', 'CONFIRMED', 'CANCELLED')");
                    table.CheckConstraint("ck_sale_adjustments_type", "adjustment_type IN ('PRODUCT_VOID', 'COURTESY')");
                    // Restricción, como en el SQL de referencia, y no solo el índice único que genera EF.
                    table.UniqueConstraint("uq_sale_adjustments_id_type", x => new { x.id, x.adjustment_type });
                    table.ForeignKey(
                        name: "fk_sale_adjustments_sale",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_sale_adjustments_sale_item_id",
                table: "sale_adjustments",
                column: "sale_item_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_adjustments_sale_status",
                table: "sale_adjustments",
                columns: new[] { "sale_id", "status" });

            // La línea debe ser de la misma venta.
            migrationBuilder.AddForeignKey(
                name: "fk_sale_adjustments_item",
                table: "sale_adjustments",
                columns: new[] { "sale_item_id", "sale_id" },
                principalTable: "sale_items",
                principalColumns: new[] { "id", "sale_id" },
                onDelete: ReferentialAction.Restrict);

            // EF no relaciona UserId con la clave de Identity.
            migrationBuilder.AddForeignKey(
                name: "fk_sale_adjustments_created_by",
                table: "sale_adjustments",
                column: "created_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_sale_adjustments_confirmed_by",
                table: "sale_adjustments",
                column: "confirmed_by_user_id",
                principalTable: "users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sale_adjustments");
        }
    }
}
