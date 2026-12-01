using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CBK.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class PurchaseOrderDocument : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DocumentKey",
                table: "PurchaseOrders",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DocumentName",
                table: "PurchaseOrders",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DocumentKey",
                table: "PurchaseOrders");

            migrationBuilder.DropColumn(
                name: "DocumentName",
                table: "PurchaseOrders");
        }
    }
}
