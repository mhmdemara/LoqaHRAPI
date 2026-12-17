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
            // ---- data, before the change table goes away (hand-written)
            // 1. approvals still waiting for an asset change request: cancelled (the change table is removed)
            migrationBuilder.Sql(@"
UPDATE s SET s.Status = 12, s.ActionDate = SYSUTCDATETIME(), s.Comment = N'Cancelled: asset edits no longer need approval'
FROM WorkflowStepInstances s JOIN WorkflowInstances i ON i.Id = s.WorkflowInstanceId
WHERE i.TargetEntity = N'AssetChangeRequests' AND i.Status = 2 AND s.Status = 2;
UPDATE WorkflowInstances SET Status = 12 WHERE TargetEntity = N'AssetChangeRequests' AND Status = 2;");

            // 2. the tenant's asset workflow (steps / conditions) is kept for the new asset workflow Assets
            migrationBuilder.Sql(@"
UPDATE WorkflowTypes SET TargetEntity = N'Assets',
       Name = CASE WHEN Name LIKE N'Asset change%' THEN N'Asset' ELSE Name END
WHERE TargetEntity = N'AssetChangeRequests'
  AND NOT EXISTS (SELECT 1 FROM WorkflowTypes t2 WHERE t2.TenantId = WorkflowTypes.TenantId AND t2.TargetEntity = N'Assets');");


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

            // 3. approved changes not sent to D365 yet: the values are already on the asset -> flag + one outbox row per asset
            migrationBuilder.Sql(@"
UPDATE a SET a.NeedsErpUpdate = 1, a.LastChangeRequestId = r.Id
FROM AssetModel a
JOIN AssetChangeRequests r ON r.AssetModelId = a.Id
JOIN ErpOutbox o ON o.TargetEntity = N'AssetChangeRequests' AND o.EntityId = r.Id AND o.TenantId = r.TenantId
WHERE o.Status <> 1;

WITH x AS (
    SELECT o.Id, r.AssetModelId,
           ROW_NUMBER() OVER (PARTITION BY o.TenantId, r.AssetModelId ORDER BY r.Id DESC) AS rn
    FROM ErpOutbox o JOIN AssetChangeRequests r ON r.Id = o.EntityId AND r.TenantId = o.TenantId
    WHERE o.TargetEntity = N'AssetChangeRequests' AND o.Status <> 1)
UPDATE o SET o.TargetEntity = N'Assets', o.EntityId = x.AssetModelId, o.Status = 0, o.Attempts = 0, o.NextAttemptAt = SYSUTCDATETIME()
FROM ErpOutbox o JOIN x ON x.Id = o.Id WHERE x.rn = 1;

DELETE FROM ErpOutbox WHERE TargetEntity = N'AssetChangeRequests';");

            migrationBuilder.DropTable(
                name: "AssetChangeRequests");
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
