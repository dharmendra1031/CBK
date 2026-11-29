using CBK.Data.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace CBK.Migrations.Oracle.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261129130000_ReuseDepartmentsAcrossBranches")]
public sealed class ReuseDepartmentsAcrossBranches : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BranchDepartments",
            columns: table => new
            {
                Id = table.Column<long>(type: "NUMBER(19)", nullable: false)
                    .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                DepartmentId = table.Column<long>(type: "NUMBER(19)", nullable: false),
                LocationId = table.Column<long>(type: "NUMBER(19)", nullable: false),
                IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BranchDepartments", x => x.Id);
                table.ForeignKey("FK_BranchDepartments_Departments_DepartmentId", x => x.DepartmentId,
                    "Departments", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_BranchDepartments_Locations_LocationId", x => x.LocationId,
                    "Locations", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_BranchDepartments_DepartmentId_LocationId", "BranchDepartments",
            new[] { "DepartmentId", "LocationId" }, unique: true);
        migrationBuilder.CreateIndex("IX_BranchDepartments_LocationId", "BranchDepartments", "LocationId");
        migrationBuilder.Sql("ALTER TABLE \"BranchDepartments\" ALLOCATE EXTENT");
        migrationBuilder.Sql("INSERT INTO \"BranchDepartments\" (\"DepartmentId\", \"LocationId\", \"IsActive\") SELECT \"Id\", \"LocationId\", 1 FROM \"Departments\"");
        migrationBuilder.DropForeignKey("FK_Departments_Locations_LocationId", "Departments");
        migrationBuilder.DropIndex("IX_Departments_LocationId", "Departments");
        migrationBuilder.DropColumn("LocationId", "Departments");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => throw new NotSupportedException("Restoring a single branch per department would lose mappings. Restore the pre-migration backup instead.");
}
