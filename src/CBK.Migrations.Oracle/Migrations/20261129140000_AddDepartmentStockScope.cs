using CBK.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CBK.Migrations.Oracle.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261129140000_AddDepartmentStockScope")]
public sealed class AddDepartmentStockScope : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddUniqueConstraint("AK_BranchDepartments_Id_LocationId", "BranchDepartments", new[] { "Id", "LocationId" });
        migrationBuilder.AddColumn<long>("BranchDepartmentId", "Stocks", type: "NUMBER(19)", nullable: true);
        migrationBuilder.CreateIndex("IX_Stocks_BranchDepartmentId_LocationId", "Stocks", new[] { "BranchDepartmentId", "LocationId" });
        migrationBuilder.AddForeignKey("FK_Stocks_BranchDepartments_BranchDepartmentId_LocationId", "Stocks",
            new[] { "BranchDepartmentId", "LocationId" }, "BranchDepartments", principalColumns: new[] { "Id", "LocationId" },
            onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddColumn<long>("BranchDepartmentId", "StockTransactions", type: "NUMBER(19)", nullable: true);
        migrationBuilder.CreateIndex("IX_StockTransactions_BranchDepartmentId_LocationId", "StockTransactions", new[] { "BranchDepartmentId", "LocationId" });
        migrationBuilder.AddForeignKey("FK_StockTransactions_BranchDepartments_BranchDepartmentId_LocationId", "StockTransactions",
            new[] { "BranchDepartmentId", "LocationId" }, "BranchDepartments", principalColumns: new[] { "Id", "LocationId" },
            onDelete: ReferentialAction.Restrict);
        migrationBuilder.AddColumn<long>("BranchDepartmentId", "StockTransfers", type: "NUMBER(19)", nullable: true);
        migrationBuilder.CreateIndex("IX_StockTransfers_BranchDepartmentId_ToLocationId", "StockTransfers", new[] { "BranchDepartmentId", "ToLocationId" });
        migrationBuilder.AddForeignKey("FK_StockTransfers_BranchDepartments_BranchDepartmentId_ToLocationId", "StockTransfers",
            new[] { "BranchDepartmentId", "ToLocationId" }, "BranchDepartments", principalColumns: new[] { "Id", "LocationId" },
            onDelete: ReferentialAction.Restrict);
        migrationBuilder.DropIndex("IX_Stocks_LocationId_ItemId", "Stocks");
        migrationBuilder.CreateIndex("IX_Stocks_LocationId_ItemId_BranchDepartmentId", "Stocks",
            new[] { "LocationId", "ItemId", "BranchDepartmentId" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => throw new NotSupportedException("Department stock cannot be collapsed into branch stock without losing allocation history. Restore the pre-migration backup.");
}
