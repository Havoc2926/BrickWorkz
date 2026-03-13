using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Design_proj.Migrations
{
    /// <inheritdoc />
    public partial class AddIssues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "issues",
                columns: table => new
                {
                    Id = table.Column<string>(type: "text", nullable: false),
                    ExternalOrderId = table.Column<string>(type: "character varying(100)", nullable: false),
                    ItemId = table.Column<string>(type: "character varying(100)", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "character varying(100)", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_issues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_issues_order_items_ExternalOrderId_ItemId",
                        columns: x => new { x.ExternalOrderId, x.ItemId },
                        principalTable: "order_items",
                        principalColumns: new[] { "ExternalOrderId", "ItemId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_issues_orders_ExternalOrderId",
                        column: x => x.ExternalOrderId,
                        principalTable: "orders",
                        principalColumn: "ExternalOrderId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_issues_users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_issues_CreatedByUserId",
                table: "issues",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_issues_ExternalOrderId",
                table: "issues",
                column: "ExternalOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_issues_ExternalOrderId_ItemId",
                table: "issues",
                columns: new[] { "ExternalOrderId", "ItemId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "issues");
        }
    }
}
