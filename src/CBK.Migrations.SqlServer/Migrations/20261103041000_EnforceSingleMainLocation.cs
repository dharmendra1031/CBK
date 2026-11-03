using CBK.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CBK.Migrations.SqlServer.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261103041000_EnforceSingleMainLocation")]
public sealed class EnforceSingleMainLocation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX IX_Locations_SingleMain
            ON dbo.Locations (IsMain)
            WHERE IsMain = 1;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP INDEX IX_Locations_SingleMain ON dbo.Locations;");
    }
}
