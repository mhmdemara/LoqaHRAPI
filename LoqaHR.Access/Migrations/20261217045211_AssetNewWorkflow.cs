using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class AssetNewWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsNewAsset",
                table: "AssetChangeRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsNewAsset",
                table: "AssetChangeRequests");
        }
    }
}
