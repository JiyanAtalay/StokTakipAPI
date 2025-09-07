using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StokTakipAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddUsernameWarehouseActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UserName",
                table: "WarehouseActivities",
                type: "TEXT",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UserName",
                table: "WarehouseActivities");
        }
    }
}
