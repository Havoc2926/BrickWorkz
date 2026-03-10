using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Design_proj.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderStatusPriorityPicker : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PickerId",
                table: "orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Priority",
                table: "orders",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "orders",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_orders_PickerId",
                table: "orders",
                column: "PickerId");

            migrationBuilder.AddForeignKey(
                name: "FK_orders_users_PickerId",
                table: "orders",
                column: "PickerId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_orders_users_PickerId",
                table: "orders");

            migrationBuilder.DropIndex(
                name: "IX_orders_PickerId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "PickerId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "orders");
        }
    }
}
