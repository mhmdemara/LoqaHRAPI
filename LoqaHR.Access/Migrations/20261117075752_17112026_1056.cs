using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class _17112026_1056 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStepInstances_AssignedToUserId",
                table: "WorkflowStepInstances",
                column: "AssignedToUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowStepInstances_AspNetUsers_AssignedToUserId",
                table: "WorkflowStepInstances",
                column: "AssignedToUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowStepInstances_AspNetUsers_AssignedToUserId",
                table: "WorkflowStepInstances");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowStepInstances_AssignedToUserId",
                table: "WorkflowStepInstances");
        }
    }
}
