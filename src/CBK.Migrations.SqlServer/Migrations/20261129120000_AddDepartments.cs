using CBK.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CBK.Migrations.SqlServer.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261129120000_AddDepartments")]
public sealed class AddDepartments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Departments",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                EnglishName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                ArabicName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                LocationId = table.Column<long>(type: "bigint", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Departments", x => x.Id);
                table.ForeignKey("FK_Departments_Locations_LocationId", x => x.LocationId,
                    "Locations", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_Departments_Code", "Departments", "Code", unique: true);
        migrationBuilder.CreateIndex("IX_Departments_LocationId", "Departments", "LocationId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable("Departments");
}
