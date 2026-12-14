using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSaleCombos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "sale_combo_id",
                table: "sale_items",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sale_combos",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<long>(type: "bigint", nullable: false),
                    combo_id = table.Column<long>(type: "bigint", nullable: false),
                    combo_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    discount_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    discount_value = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    discount_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("sale_combos_pkey", x => x.id);
                    table.UniqueConstraint("uq_sale_combos_id_sale", x => new { x.id, x.sale_id });
                    table.CheckConstraint("ck_sale_combos_discount", "discount_value > 0 AND discount_amount >= 0");
                    table.CheckConstraint("ck_sale_combos_discount_type", "discount_type IN ('PERCENTAGE', 'FIXED_AMOUNT')");
                    table.CheckConstraint("ck_sale_combos_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_sale_combos_combo",
                        column: x => x.combo_id,
                        principalTable: "combos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_sale_combos_sale",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_sale_items_sale_combo_id",
                table: "sale_items",
                columns: new[] { "sale_combo_id", "sale_id" });

            migrationBuilder.CreateIndex(
                name: "ix_sale_combos_combo_id",
                table: "sale_combos",
                column: "combo_id");

            migrationBuilder.CreateIndex(
                name: "ix_sale_combos_sale_id",
                table: "sale_combos",
                column: "sale_id");

            migrationBuilder.AddForeignKey(
                name: "fk_sale_items_sale_combo",
                table: "sale_items",
                columns: new[] { "sale_combo_id", "sale_id" },
                principalTable: "sale_combos",
                principalColumns: new[] { "id", "sale_id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_sale_items_sale_combo",
                table: "sale_items");

            migrationBuilder.DropTable(
                name: "sale_combos");

            migrationBuilder.DropIndex(
                name: "ix_sale_items_sale_combo_id",
                table: "sale_items");

            migrationBuilder.DropColumn(
                name: "sale_combo_id",
                table: "sale_items");
        }
    }
}
