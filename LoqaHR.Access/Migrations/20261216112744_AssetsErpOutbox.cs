using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class AssetsErpOutbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ERPCode",
                table: "ResignationType",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ERPCode",
                table: "LoanType",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Classification",
                table: "AssetModel",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClassificationName",
                table: "AssetModel",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ExpectedDeliveryDate",
                table: "AssetModel",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LastChangeRequestId",
                table: "AssetModel",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Priority",
                table: "AssetModel",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "WorkerCode",
                table: "AssetModel",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AssetChangeRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssetModelId = table.Column<int>(type: "int", nullable: false),
                    AssetId = table.Column<string>(type: "nvarchar(25)", maxLength: 25, nullable: false),
                    AssetName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    RoomNumber = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Barcode = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SerialNum = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Make = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Model = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    ModelYear = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    WorkerCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Classification = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    ExpectedDeliveryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OldValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ApprovedBy = table.Column<int>(type: "int", nullable: true),
                    ApprovedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AppliedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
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

            migrationBuilder.CreateTable(
                name: "ErpOutbox",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TargetEntity = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    EntityId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    NextAttemptAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ErpReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastPayload = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ErpOutbox", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ErpOutbox_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetModel_TenantId_WorkerCode",
                table: "AssetModel",
                columns: new[] { "TenantId", "WorkerCode" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetChangeRequests_AssetModelId_Status",
                table: "AssetChangeRequests",
                columns: new[] { "AssetModelId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AssetChangeRequests_TenantId",
                table: "AssetChangeRequests",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ErpOutbox_Status_NextAttemptAt",
                table: "ErpOutbox",
                columns: new[] { "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ErpOutbox_TenantId_TargetEntity_EntityId",
                table: "ErpOutbox",
                columns: new[] { "TenantId", "TargetEntity", "EntityId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetChangeRequests");

            migrationBuilder.DropTable(
                name: "ErpOutbox");

            migrationBuilder.DropIndex(
                name: "IX_AssetModel_TenantId_WorkerCode",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "ERPCode",
                table: "ResignationType");

            migrationBuilder.DropColumn(
                name: "ERPCode",
                table: "LoanType");

            migrationBuilder.DropColumn(
                name: "Classification",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "ClassificationName",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "ExpectedDeliveryDate",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "LastChangeRequestId",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "Priority",
                table: "AssetModel");

            migrationBuilder.DropColumn(
                name: "WorkerCode",
                table: "AssetModel");
        }
    }
}
