using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDiscounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "discounts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    discount_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    value = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: true),
                    end_date = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("discounts_pkey", x => x.id);
                    table.CheckConstraint("ck_discounts_date_range", "start_date IS NULL OR end_date IS NULL OR start_date <= end_date");
                    table.CheckConstraint("ck_discounts_type", "discount_type IN ('PERCENTAGE', 'FIXED_AMOUNT')");
                    table.CheckConstraint("ck_discounts_value", "value > 0 AND (discount_type <> 'PERCENTAGE' OR value < 100)");
                });

            migrationBuilder.CreateTable(
                name: "sale_discounts",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sale_id = table.Column<long>(type: "bigint", nullable: false),
                    discount_id = table.Column<long>(type: "bigint", nullable: false),
                    applied_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("sale_discounts_pkey", x => x.id);
                    table.CheckConstraint("ck_sale_discounts_amount", "applied_amount > 0");
                    // Restricción, como en el SQL de referencia, y no solo el índice único que genera EF.
                    table.UniqueConstraint("uq_sale_discounts_sale_discount", x => new { x.sale_id, x.discount_id });
                    table.ForeignKey(
                        name: "fk_sale_discounts_discount",
                        column: x => x.discount_id,
                        principalTable: "discounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    // El modelo usa ClientCascade, que EF traduce sin acción: el SQL de referencia pide RESTRICT.
                    table.ForeignKey(
                        name: "fk_sale_discounts_sale",
                        column: x => x.sale_id,
                        principalTable: "sales",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_sale_discounts_discount_id",
                table: "sale_discounts",
                column: "discount_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sale_discounts");

            migrationBuilder.DropTable(
                name: "discounts");
        }
    }
}
