using CBK.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CBK.Migrations.SqlServer.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261103110000_AddDirectReceiving")]
public sealed class AddDirectReceiving : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Receivings_PurchaseOrders_PurchaseOrderId",
            table: "Receivings");
        migrationBuilder.DropForeignKey(
            name: "FK_ReceivingDetails_PurchaseOrderDetails_PurchaseOrderDetailId",
            table: "ReceivingDetails");

        migrationBuilder.AlterColumn<long>(
            name: "PurchaseOrderId",
            table: "Receivings",
            type: "bigint",
            nullable: true,
            oldClrType: typeof(long),
            oldType: "bigint");
        migrationBuilder.AlterColumn<long>(
            name: "PurchaseOrderDetailId",
            table: "ReceivingDetails",
            type: "bigint",
            nullable: true,
            oldClrType: typeof(long),
            oldType: "bigint");

        migrationBuilder.AddColumn<long>(
            name: "SupplierId",
            table: "Receivings",
            type: "bigint",
            nullable: true);
        migrationBuilder.AddColumn<long>(
            name: "ItemId",
            table: "ReceivingDetails",
            type: "bigint",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Receivings_SupplierId",
            table: "Receivings",
            column: "SupplierId");
        migrationBuilder.CreateIndex(
            name: "IX_ReceivingDetails_ItemId",
            table: "ReceivingDetails",
            column: "ItemId");

        migrationBuilder.AddForeignKey(
            name: "FK_Receivings_PurchaseOrders_PurchaseOrderId",
            table: "Receivings",
            column: "PurchaseOrderId",
            principalTable: "PurchaseOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_Receivings_Suppliers_SupplierId",
            table: "Receivings",
            column: "SupplierId",
            principalTable: "Suppliers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_ReceivingDetails_PurchaseOrderDetails_PurchaseOrderDetailId",
            table: "ReceivingDetails",
            column: "PurchaseOrderDetailId",
            principalTable: "PurchaseOrderDetails",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_ReceivingDetails_Items_ItemId",
            table: "ReceivingDetails",
            column: "ItemId",
            principalTable: "Items",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.Sql("""
            UPDATE PurchaseOrders
            SET Status = CASE
                WHEN Status = 'Fully Received' THEN 'Closed'
                ELSE 'Open'
            END
            WHERE Status IN ('Pending', 'Partially Received', 'Fully Received');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF EXISTS (SELECT 1 FROM Receivings WHERE PurchaseOrderId IS NULL)
                THROW 50001, 'Remove direct receivings before reverting this migration.', 1;

            UPDATE PurchaseOrders
            SET Status = CASE
                WHEN Status = 'Closed' THEN 'Fully Received'
                WHEN EXISTS (
                    SELECT 1 FROM Receivings r
                    WHERE r.PurchaseOrderId = PurchaseOrders.Id AND r.IsPosted = 1
                ) THEN 'Partially Received'
                ELSE 'Pending'
            END
            WHERE Status IN ('Open', 'Closed');
            """);

        migrationBuilder.DropForeignKey(
            name: "FK_Receivings_Suppliers_SupplierId",
            table: "Receivings");
        migrationBuilder.DropForeignKey(
            name: "FK_ReceivingDetails_Items_ItemId",
            table: "ReceivingDetails");
        migrationBuilder.DropForeignKey(
            name: "FK_Receivings_PurchaseOrders_PurchaseOrderId",
            table: "Receivings");
        migrationBuilder.DropForeignKey(
            name: "FK_ReceivingDetails_PurchaseOrderDetails_PurchaseOrderDetailId",
            table: "ReceivingDetails");

        migrationBuilder.DropIndex(name: "IX_Receivings_SupplierId", table: "Receivings");
        migrationBuilder.DropIndex(name: "IX_ReceivingDetails_ItemId", table: "ReceivingDetails");
        migrationBuilder.DropColumn(name: "SupplierId", table: "Receivings");
        migrationBuilder.DropColumn(name: "ItemId", table: "ReceivingDetails");

        migrationBuilder.AlterColumn<long>(
            name: "PurchaseOrderId",
            table: "Receivings",
            type: "bigint",
            nullable: false,
            oldClrType: typeof(long),
            oldType: "bigint",
            oldNullable: true);
        migrationBuilder.AlterColumn<long>(
            name: "PurchaseOrderDetailId",
            table: "ReceivingDetails",
            type: "bigint",
            nullable: false,
            oldClrType: typeof(long),
            oldType: "bigint",
            oldNullable: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Receivings_PurchaseOrders_PurchaseOrderId",
            table: "Receivings",
            column: "PurchaseOrderId",
            principalTable: "PurchaseOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddForeignKey(
            name: "FK_ReceivingDetails_PurchaseOrderDetails_PurchaseOrderDetailId",
            table: "ReceivingDetails",
            column: "PurchaseOrderDetailId",
            principalTable: "PurchaseOrderDetails",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
