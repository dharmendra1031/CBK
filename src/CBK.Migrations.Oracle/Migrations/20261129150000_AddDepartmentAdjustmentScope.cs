using CBK.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CBK.Migrations.Oracle.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261129150000_AddDepartmentAdjustmentScope")]
public sealed class AddDepartmentAdjustmentScope : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>("BranchDepartmentId", "StockAdjustments", type: "NUMBER(19)", nullable: true);
        migrationBuilder.CreateIndex("IX_StockAdjustments_BranchDepartmentId_LocationId", "StockAdjustments",
            new[] { "BranchDepartmentId", "LocationId" });
        migrationBuilder.AddForeignKey("FK_StockAdjustments_BranchDepartments_BranchDepartmentId_LocationId", "StockAdjustments",
            new[] { "BranchDepartmentId", "LocationId" }, "BranchDepartments", principalColumns: new[] { "Id", "LocationId" },
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => throw new NotSupportedException("Restore the pre-migration backup to preserve department adjustment history.");
}
