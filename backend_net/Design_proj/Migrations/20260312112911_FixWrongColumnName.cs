using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Design_proj.Migrations
{
    /// <inheritdoc />
    public partial class FixWrongColumnName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "iamgePath",
                table: "items",
                newName: "ImagePath");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ImagePath",
                table: "items",
                newName: "iamgePath");
        }
    }
}
