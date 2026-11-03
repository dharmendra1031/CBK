using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CBK.Migrations.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddReceivingDraftStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StockTransactions_MovementType_SourceId",
                table: "StockTransactions");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PostedAt",
                table: "Receivings",
                type: "datetime2",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<bool>(
                name: "IsPosted",
                table: "Receivings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_MovementType_SourceId_LocationId",
                table: "StockTransactions",
                columns: new[] { "MovementType", "SourceId", "LocationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StockTransactions_MovementType_SourceId_LocationId",
                table: "StockTransactions");

            migrationBuilder.DropColumn(
                name: "IsPosted",
                table: "Receivings");

            migrationBuilder.AlterColumn<DateTime>(
                name: "PostedAt",
                table: "Receivings",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockTransactions_MovementType_SourceId",
                table: "StockTransactions",
                columns: new[] { "MovementType", "SourceId" });
        }
    }
}
