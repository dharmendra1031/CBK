using CBK.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CBK.Migrations.SqlServer.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261129160000_EnforceBranchLevelStockUniqueness")]
public sealed class EnforceBranchLevelStockUniqueness : Migration
{
    private const string IndexName = "IX_Stocks_LocationId_ItemId_BranchDepartmentId";
    private static readonly string[] Columns = ["LocationId", "ItemId", "BranchDepartmentId"];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF EXISTS (
                SELECT 1 FROM [Stocks]
                WHERE [BranchDepartmentId] IS NULL
                GROUP BY [LocationId], [ItemId]
                HAVING COUNT(*) > 1
            )
                THROW 51000, 'Resolve duplicate branch-level stock balances before applying this migration.', 1;
            """);

        migrationBuilder.DropIndex(IndexName, "Stocks");
        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX [IX_Stocks_LocationId_ItemId_BranchDepartmentId]
            ON [Stocks] ([LocationId], [ItemId], [BranchDepartmentId]);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(IndexName, "Stocks");
        migrationBuilder.CreateIndex(IndexName, "Stocks", Columns, unique: true,
            filter: "[LocationId] IS NOT NULL AND [ItemId] IS NOT NULL AND [BranchDepartmentId] IS NOT NULL");
    }
}
