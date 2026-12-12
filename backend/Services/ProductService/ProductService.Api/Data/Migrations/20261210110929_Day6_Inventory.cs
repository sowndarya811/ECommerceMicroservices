
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductService.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Day6_Inventory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Inventories",
                columns: table => new
                {
                    InventoryId = table.Column<int>(
                        type: "int",
                        nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),

                    ProductId = table.Column<int>(
                        type: "int",
                        nullable: false),

                    AvailableStock = table.Column<int>(
                        type: "int",
                        nullable: false),

                    ReorderLevel = table.Column<int>(
                        type: "int",
                        nullable: false),

                    LastUpdated = table.Column<DateTime>(
                        type: "datetime2",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_Inventories",
                        x => x.InventoryId);

                    table.CheckConstraint(
                        "CK_Inventory_AvailableStock",
                        "[AvailableStock] >= 0");

                    table.CheckConstraint(
                        "CK_Inventory_ReorderLevel",
                        "[ReorderLevel] >= 0");

                    table.ForeignKey(
                        name: "FK_Inventories_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "ProductId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Inventories_ProductId",
                table: "Inventories",
                column: "ProductId",
                unique: true);

            // Preserve existing product stock while creating inventory records.
            migrationBuilder.Sql("""
                INSERT INTO Inventories
                    (ProductId, AvailableStock, ReorderLevel, LastUpdated)
                SELECT
                    ProductId,
                    StockQuantity,
                    10,
                    GETUTCDATE()
                FROM Products;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Inventories");
        }
    }
}
