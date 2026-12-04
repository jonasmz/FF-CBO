using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BuenaOnda.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReversalApprovalSetting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "requires_reversal_approval",
                table: "restaurant_settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "requires_reversal_approval",
                table: "restaurant_settings");
        }
    }
}
