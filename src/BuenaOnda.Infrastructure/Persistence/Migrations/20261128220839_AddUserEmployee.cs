using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUserEmployee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "employee_id",
                table: "users",
                type: "bigint",
                nullable: true);

            // Restricción, como en el SQL de referencia, y no solo el índice único que genera EF.
            migrationBuilder.AddUniqueConstraint(
                name: "users_employee_id_key",
                table: "users",
                column: "employee_id");

            migrationBuilder.AddForeignKey(
                name: "fk_users_employee",
                table: "users",
                column: "employee_id",
                principalTable: "employees",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_users_employee",
                table: "users");

            migrationBuilder.DropUniqueConstraint(
                name: "users_employee_id_key",
                table: "users");

            migrationBuilder.DropColumn(
                name: "employee_id",
                table: "users");
        }
    }
}
