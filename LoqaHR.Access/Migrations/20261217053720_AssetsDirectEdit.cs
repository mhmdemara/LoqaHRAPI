using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class AssetsDirectEdit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetChangeRequests");

            migrationBuilder.AddColumn<int>(
                name: "ApprovedBy",
                table: "AssetModel",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedOn",
                table: "AssetModel",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ErpUpdatedAt",
                table: "AssetModel",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsErpUpdate",
                table: "AssetModel",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PreviousBranchCode",
                table: "AssetModel",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ValuesUpdatedAt",
                table: "AssetModel",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ValuesUpdatedBy",
                table: "AssetModel",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WorkflowReason",
                table: "AssetModel",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WorkflowRequesterId",
                table: "AssetModel",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "WorkflowStartedAt",
                table: "AssetModel",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WorkflowStatus",
                table: "AssetModel",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "ApprovedOn",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "ErpUpdatedAt",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "NeedsErpUpdate",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "PreviousBranchCode",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "ValuesUpdatedAt",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "ValuesUpdatedBy",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "WorkflowReason",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "WorkflowRequesterId",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "WorkflowStartedAt",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "WorkflowStatus",
                table: "AssetModel");

            migrationBuilder.CreateTable(
                name: "AssetChangeRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssetModelId = table.Column<int>(type: "int", nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    AppliedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedBy = table.Column<int>(type: "int", nullable: true),
                    ApprovedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AssetId = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    AssetName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Barcode = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Classification = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    ExpectedDeliveryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Location = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Make = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ModelYear = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    OldValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RoomNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SerialNum = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    WorkerCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetChangeRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssetChangeRequests_AssetModel_AssetModelId",
                        column: x => x.AssetModelId,
                        principalTable: "AssetModel",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AssetChangeRequests_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetChangeRequests_AssetModelId_Status",
                table: "AssetChangeRequests",
                columns: new[] { "AssetModelId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetChangeRequests_TenantId",
                table: "AssetChangeRequests",
                column: "TenantId");
        }
    }
}
