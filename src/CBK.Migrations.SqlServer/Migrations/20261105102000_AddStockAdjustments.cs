using CBK.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CBK.Migrations.SqlServer.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261105102000_AddStockAdjustments")]
public sealed class AddStockAdjustments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StockAdjustments",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LocationId = table.Column<long>(type: "bigint", nullable: false),
                RequestedById = table.Column<long>(type: "bigint", nullable: false),
                RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                Remarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                ReviewedById = table.Column<long>(type: "bigint", nullable: true),
                ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                ReviewRemarks = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                PostedById = table.Column<long>(type: "bigint", nullable: true),
                PostedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockAdjustments", x => x.Id);
                table.ForeignKey(
                    name: "FK_StockAdjustments_Locations_LocationId",
                    column: x => x.LocationId,
                    principalTable: "Locations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "StockAdjustmentDetails",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StockAdjustmentId = table.Column<long>(type: "bigint", nullable: false),
                ItemId = table.Column<long>(type: "bigint", nullable: false),
                SystemQuantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                CountedQuantity = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockAdjustmentDetails", x => x.Id);
                table.ForeignKey(
                    name: "FK_StockAdjustmentDetails_StockAdjustments_StockAdjustmentId",
                    column: x => x.StockAdjustmentId,
                    principalTable: "StockAdjustments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_StockAdjustmentDetails_Items_ItemId",
                    column: x => x.ItemId,
                    principalTable: "Items",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StockAdjustments_LocationId",
            table: "StockAdjustments",
            column: "LocationId");
        migrationBuilder.CreateIndex(
            name: "IX_StockAdjustments_Status_RequestedAt",
            table: "StockAdjustments",
            columns: new[] { "Status", "RequestedAt" });
        migrationBuilder.CreateIndex(
            name: "IX_StockAdjustmentDetails_ItemId",
            table: "StockAdjustmentDetails",
            column: "ItemId");
        migrationBuilder.CreateIndex(
            name: "IX_StockAdjustmentDetails_StockAdjustmentId_ItemId",
            table: "StockAdjustmentDetails",
            columns: new[] { "StockAdjustmentId", "ItemId" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "StockAdjustmentDetails");
        migrationBuilder.DropTable(name: "StockAdjustments");
    }
}
