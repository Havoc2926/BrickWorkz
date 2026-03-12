using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Design_proj.Migrations
{
    /// <inheritdoc />
    public partial class AddPartOfMissingColumnsToItem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AvailableQuantity",
                table: "items",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ImagePath",
                table: "items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ItemDescription",
                table: "items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Warnings",
                table: "items",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AvailableQuantity",
                table: "items");

            migrationBuilder.DropColumn(
                name: "ImagePath",
                table: "items");

            migrationBuilder.DropColumn(
                name: "ItemDescription",
                table: "items");

            migrationBuilder.DropColumn(
                name: "Warnings",
                table: "items");
        }
    }
}
