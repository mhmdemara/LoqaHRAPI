using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class _03062026_0212 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCanceled",
                table: "LeaveRequests",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCanceledIntegrated",
                table: "LeaveRequests",
                type: "bit",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsCanceled",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "IsCanceledIntegrated",
                table: "LeaveRequests");
        }
    }
}
