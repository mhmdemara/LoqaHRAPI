using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class _25112026_1141 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AssetModel_DepartmentCode_BusinessUnitCode",
                table: "AssetModel");

            migrationBuilder.CreateIndex(
                name: "IX_AssetModel_DepartmentCode_BusinessUnitCode",
                table: "AssetModel",
                columns: new[] { "DepartmentCode", "BusinessUnitCode" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AssetModel_DepartmentCode_BusinessUnitCode",
                table: "AssetModel");

            migrationBuilder.CreateIndex(
                name: "IX_AssetModel_DepartmentCode_BusinessUnitCode",
                table: "AssetModel",
                columns: new[] { "DepartmentCode", "BusinessUnitCode" },
                unique: true);
        }
    }
}
