using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class _03112026_1027 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            /*migrationBuilder.DropIndex(
                name: "IX_WorkflowSteps_WorkflowTypeId",
                table: "WorkflowSteps");

            migrationBuilder.DropIndex(
                name: "IX_TravelRequest_TenantId",
                table: "TravelRequest");

            migrationBuilder.DropIndex(
                name: "IX_TravelRequest_UserId",
                table: "TravelRequest");

            migrationBuilder.DropIndex(
                name: "IX_TransferWorker_TenantId",
                table: "TransferWorker");

            migrationBuilder.DropIndex(
                name: "IX_TransferWorker_UserId",
                table: "TransferWorker");

            migrationBuilder.DropIndex(
                name: "IX_TrainingRequest_TenantId",
                table: "TrainingRequest");

            migrationBuilder.DropIndex(
                name: "IX_TrainingRequest_UserId",
                table: "TrainingRequest");

            migrationBuilder.DropIndex(
                name: "IX_Trackings_AttendanceId",
                table: "Trackings");

            migrationBuilder.DropIndex(
                name: "IX_Trackings_EmployeeId",
                table: "Trackings");

            migrationBuilder.DropIndex(
                name: "IX_Schedules_EmployeeId",
                table: "Schedules");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleLines_ScheduleId",
                table: "ScheduleLines");

            migrationBuilder.DropIndex(
                name: "IX_SalaryCertificate_TenantId",
                table: "SalaryCertificate");

            migrationBuilder.DropIndex(
                name: "IX_SalaryCertificate_UserId",
                table: "SalaryCertificate");

            migrationBuilder.DropIndex(
                name: "IX_ResignationRequest_TenantId",
                table: "ResignationRequest");

            migrationBuilder.DropIndex(
                name: "IX_ResignationRequest_UserId",
                table: "ResignationRequest");

            migrationBuilder.DropIndex(
                name: "IX_ResetPassword_UserId",
                table: "ResetPassword");

            migrationBuilder.DropIndex(
                name: "IX_Relatives_TenantId",
                table: "Relatives");

            migrationBuilder.DropIndex(
                name: "IX_Relatives_UserId",
                table: "Relatives");

            migrationBuilder.DropIndex(
                name: "IX_PermissionRequest_TenantId",
                table: "PermissionRequest");

            migrationBuilder.DropIndex(
                name: "IX_PermissionRequest_UserId",
                table: "PermissionRequest");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_ToUserId",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_MZYExitVisa_TenantId",
                table: "MZYExitVisa");

            migrationBuilder.DropIndex(
                name: "IX_MZYExitVisa_UserId",
                table: "MZYExitVisa");

            migrationBuilder.DropIndex(
                name: "IX_MZYClearance_TenantId",
                table: "MZYClearance");

            migrationBuilder.DropIndex(
                name: "IX_MZYClearance_UserId",
                table: "MZYClearance");

            migrationBuilder.DropIndex(
                name: "IX_LoanRequests_TenantId",
                table: "LoanRequests");

            migrationBuilder.DropIndex(
                name: "IX_LoanRequests_UserId",
                table: "LoanRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveTracker_UserId",
                table: "LeaveTracker");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_TenantId",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_UserId",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_Holidays_TenantId",
                table: "Holidays");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseRequests_TenantId",
                table: "ExpenseRequests");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseRequests_UserId",
                table: "ExpenseRequests");

            migrationBuilder.DropIndex(
                name: "IX_BankInstallation_TenantId",
                table: "BankInstallation");

            migrationBuilder.DropIndex(
                name: "IX_BankInstallation_UserId",
                table: "BankInstallation");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_EmployeeId",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_TenantId",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_TenantId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationSettings_TenantId",
                table: "ApplicationSettings");*/

            migrationBuilder.AlterColumn<string>(
                name: "TargetEntity",
                table: "WorkflowTypes",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "WorkflowTypes",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "WorkflowTypes",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "WorkflowTypes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tenant",
                table: "WorkflowTypes",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                table: "WorkflowTypes",
                type: "int",
                nullable: false,
                defaultValue: 1);
            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                table: "WorkflowSteps",
                type: "int",
                nullable: false,
                defaultValue: 1);
            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                table: "WorkflowStepInstances",
                type: "int",
                nullable: false,
                defaultValue: 1);
            migrationBuilder.AddColumn<int>(
                name: "TenantId",
                table: "WorkflowInstances",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "WorkflowTypes",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "WorkflowTypes",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "WorkflowSteps",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "WorkflowSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tenant",
                table: "WorkflowSteps",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "WorkflowSteps",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "WorkflowSteps",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "WorkflowStepInstances",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "WorkflowStepInstances",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tenant",
                table: "WorkflowStepInstances",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "WorkflowStepInstances",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "WorkflowStepInstances",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TargetEntity",
                table: "WorkflowInstances",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "WorkflowInstances",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "CreatedBy",
                table: "WorkflowInstances",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tenant",
                table: "WorkflowInstances",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "WorkflowInstances",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "UpdatedBy",
                table: "WorkflowInstances",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "RefreshToken",
                table: "RefreshTokenTbl",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "AspNetUsers",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DepartmentCode",
                table: "AspNetUsers",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BusinessUnitCode",
                table: "AspNetUsers",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTypes_TargetEntity_IsActive",
                table: "WorkflowTypes",
                columns: new[] { "TargetEntity", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTypes_TenantId",
                table: "WorkflowTypes",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowSteps_TenantId",
                table: "WorkflowSteps",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowSteps_WorkflowTypeId_Version_StepOrder",
                table: "WorkflowSteps",
                columns: new[] { "WorkflowTypeId", "Version", "StepOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStepInstances_TenantId",
                table: "WorkflowStepInstances",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowInstances_TargetEntity_TargetEntityId",
                table: "WorkflowInstances",
                columns: new[] { "TargetEntity", "TargetEntityId" })
                .Annotation("SqlServer:Include", new[] { "Status", "WorkflowTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowInstances_TenantId",
                table: "WorkflowInstances",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_UserDevices_DeviceId",
                table: "UserDevices",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_TravelRequest_IsIntegrated_Status",
                table: "TravelRequest",
                columns: new[] { "IsIntegrated", "Status" },
                filter: "[IsIntegrated] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TravelRequest_TenantId_CreatedAt",
                table: "TravelRequest",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_TravelRequest_UserId_CreatedAt",
                table: "TravelRequest",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_TransferWorker_TenantId_CreatedAt",
                table: "TransferWorker",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_TransferWorker_UserId_CreatedAt",
                table: "TransferWorker",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_TrainingRequest_TenantId_CreatedAt",
                table: "TrainingRequest",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_TrainingRequest_UserId_CreatedAt",
                table: "TrainingRequest",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Trackings_AttendanceId_Type",
                table: "Trackings",
                columns: new[] { "AttendanceId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_Trackings_EmployeeId_CreatedAt",
                table: "Trackings",
                columns: new[] { "EmployeeId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_EmployeeId_FromDate_ToDate",
                table: "Schedules",
                columns: new[] { "EmployeeId", "FromDate", "ToDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleLines_ScheduleId_DayOfWeekID",
                table: "ScheduleLines",
                columns: new[] { "ScheduleId", "DayOfWeekID" });

            migrationBuilder.CreateIndex(
                name: "IX_SalaryReport_IsIntegrated",
                table: "SalaryReport",
                column: "IsIntegrated",
                filter: "[IsIntegrated] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryModel_WorkerCodeID_SalaryCodeID",
                table: "SalaryModel",
                columns: new[] { "WorkerCodeID", "SalaryCodeID" });

            migrationBuilder.CreateIndex(
                name: "IX_SalaryCertificate_Integrated",
                table: "SalaryCertificate",
                column: "Integrated",
                filter: "[Integrated] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryCertificate_TenantId_CreatedAt",
                table: "SalaryCertificate",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_SalaryCertificate_UserId_CreatedAt",
                table: "SalaryCertificate",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_ResignationRequest_TenantId_CreatedAt",
                table: "ResignationRequest",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_ResignationRequest_UserId_CreatedAt",
                table: "ResignationRequest",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_ResetPassword_UserId_CreatedAt",
                table: "ResetPassword",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Relatives_TenantId_CreatedAt",
                table: "Relatives",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Relatives_UserId_CreatedAt",
                table: "Relatives",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokenTbl_RefreshToken",
                table: "RefreshTokenTbl",
                column: "RefreshToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionRequest_TenantId_CreatedAt",
                table: "PermissionRequest",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_PermissionRequest_UserId_CreatedAt",
                table: "PermissionRequest",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ToUserId_IsViewed_CreatedAt",
                table: "Notifications",
                columns: new[] { "ToUserId", "IsViewed", "CreatedAt" },
                descending: new[] { false, false, true });

            migrationBuilder.CreateIndex(
                name: "IX_MZYExitVisa_TenantId_CreatedAt",
                table: "MZYExitVisa",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_MZYExitVisa_UserId_CreatedAt",
                table: "MZYExitVisa",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_MZYClearance_IsIntegrated_WorkflowState",
                table: "MZYClearance",
                columns: new[] { "IsIntegrated", "WorkflowState" },
                filter: "[IsIntegrated] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_MZYClearance_TenantId_CreatedAt",
                table: "MZYClearance",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_MZYClearance_UserId_CreatedAt",
                table: "MZYClearance",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_LoanRequests_TenantId_CreatedAt",
                table: "LoanRequests",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_LoanRequests_UserId_CreatedAt",
                table: "LoanRequests",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveTracker_UserId_LeaveTypeId_TransDate",
                table: "LeaveTracker",
                columns: new[] { "UserId", "LeaveTypeId", "TransDate" })
                .Annotation("SqlServer:Include", new[] { "Days", "IsOpeningBalance" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_IsIntegrated",
                table: "LeaveRequests",
                column: "IsIntegrated",
                filter: "[IsIntegrated] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_TenantId_FromDate",
                table: "LeaveRequests",
                columns: new[] { "TenantId", "FromDate" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_UserId_FromDate",
                table: "LeaveRequests",
                columns: new[] { "UserId", "FromDate" },
                descending: new[] { false, true })
                .Annotation("SqlServer:Include", new[] { "ToDate", "Status", "LeaveTypeId" });

            migrationBuilder.CreateIndex(
                name: "IX_Holidays_TenantId_Date",
                table: "Holidays",
                columns: new[] { "TenantId", "Date" });

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseRequests_TenantId_CreatedAt",
                table: "ExpenseRequests",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseRequests_UserId_CreatedAt",
                table: "ExpenseRequests",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentRequests_RequestedBy_CreatedAt",
                table: "DocumentRequests",
                columns: new[] { "RequestedBy", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Branches_ERPCode",
                table: "Branches",
                column: "ERPCode");

            migrationBuilder.CreateIndex(
                name: "IX_BankInstallation_IsIntegrated_WorkflowState",
                table: "BankInstallation",
                columns: new[] { "IsIntegrated", "WorkflowState" },
                filter: "[IsIntegrated] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_BankInstallation_TenantId_CreatedAt",
                table: "BankInstallation",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_BankInstallation_UserId_CreatedAt",
                table: "BankInstallation",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_EmployeeId_CheckInTime",
                table: "Attendances",
                columns: new[] { "EmployeeId", "CheckInTime" },
                descending: new[] { false, true })
                .Annotation("SqlServer:Include", new[] { "CheckOutTime", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_EmployeeId_CreatedAt",
                table: "Attendances",
                columns: new[] { "EmployeeId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_TenantId_CreatedAt",
                table: "Attendances",
                columns: new[] { "TenantId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_Email",
                table: "AspNetUsers",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_PhoneNumber",
                table: "AspNetUsers",
                column: "PhoneNumber");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_TenantId_Status",
                table: "AspNetUsers",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_UniqueId",
                table: "AspNetUsers",
                column: "UniqueId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSettings_TenantId_Key",
                table: "ApplicationSettings",
                columns: new[] { "TenantId", "Key" });

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowInstances_Tenants_TenantId",
                table: "WorkflowInstances",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowStepInstances_Tenants_TenantId",
                table: "WorkflowStepInstances",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowSteps_Tenants_TenantId",
                table: "WorkflowSteps",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkflowTypes_Tenants_TenantId",
                table: "WorkflowTypes",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowInstances_Tenants_TenantId",
                table: "WorkflowInstances");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowStepInstances_Tenants_TenantId",
                table: "WorkflowStepInstances");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowSteps_Tenants_TenantId",
                table: "WorkflowSteps");

            migrationBuilder.DropForeignKey(
                name: "FK_WorkflowTypes_Tenants_TenantId",
                table: "WorkflowTypes");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowTypes_TargetEntity_IsActive",
                table: "WorkflowTypes");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowTypes_TenantId",
                table: "WorkflowTypes");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowSteps_TenantId",
                table: "WorkflowSteps");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowSteps_WorkflowTypeId_Version_StepOrder",
                table: "WorkflowSteps");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowStepInstances_TenantId",
                table: "WorkflowStepInstances");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowInstances_TargetEntity_TargetEntityId",
                table: "WorkflowInstances");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowInstances_TenantId",
                table: "WorkflowInstances");

            migrationBuilder.DropIndex(
                name: "IX_UserDevices_DeviceId",
                table: "UserDevices");

            migrationBuilder.DropIndex(
                name: "IX_TravelRequest_IsIntegrated_Status",
                table: "TravelRequest");

            migrationBuilder.DropIndex(
                name: "IX_TravelRequest_TenantId_CreatedAt",
                table: "TravelRequest");

            migrationBuilder.DropIndex(
                name: "IX_TravelRequest_UserId_CreatedAt",
                table: "TravelRequest");

            migrationBuilder.DropIndex(
                name: "IX_TransferWorker_TenantId_CreatedAt",
                table: "TransferWorker");

            migrationBuilder.DropIndex(
                name: "IX_TransferWorker_UserId_CreatedAt",
                table: "TransferWorker");

            migrationBuilder.DropIndex(
                name: "IX_TrainingRequest_TenantId_CreatedAt",
                table: "TrainingRequest");

            migrationBuilder.DropIndex(
                name: "IX_TrainingRequest_UserId_CreatedAt",
                table: "TrainingRequest");

            migrationBuilder.DropIndex(
                name: "IX_Trackings_AttendanceId_Type",
                table: "Trackings");

            migrationBuilder.DropIndex(
                name: "IX_Trackings_EmployeeId_CreatedAt",
                table: "Trackings");

            migrationBuilder.DropIndex(
                name: "IX_Schedules_EmployeeId_FromDate_ToDate",
                table: "Schedules");

            migrationBuilder.DropIndex(
                name: "IX_ScheduleLines_ScheduleId_DayOfWeekID",
                table: "ScheduleLines");

            migrationBuilder.DropIndex(
                name: "IX_SalaryReport_IsIntegrated",
                table: "SalaryReport");

            migrationBuilder.DropIndex(
                name: "IX_SalaryModel_WorkerCodeID_SalaryCodeID",
                table: "SalaryModel");

            migrationBuilder.DropIndex(
                name: "IX_SalaryCertificate_Integrated",
                table: "SalaryCertificate");

            migrationBuilder.DropIndex(
                name: "IX_SalaryCertificate_TenantId_CreatedAt",
                table: "SalaryCertificate");

            migrationBuilder.DropIndex(
                name: "IX_SalaryCertificate_UserId_CreatedAt",
                table: "SalaryCertificate");

            migrationBuilder.DropIndex(
                name: "IX_ResignationRequest_TenantId_CreatedAt",
                table: "ResignationRequest");

            migrationBuilder.DropIndex(
                name: "IX_ResignationRequest_UserId_CreatedAt",
                table: "ResignationRequest");

            migrationBuilder.DropIndex(
                name: "IX_ResetPassword_UserId_CreatedAt",
                table: "ResetPassword");

            migrationBuilder.DropIndex(
                name: "IX_Relatives_TenantId_CreatedAt",
                table: "Relatives");

            migrationBuilder.DropIndex(
                name: "IX_Relatives_UserId_CreatedAt",
                table: "Relatives");

            migrationBuilder.DropIndex(
                name: "IX_RefreshTokenTbl_RefreshToken",
                table: "RefreshTokenTbl");

            migrationBuilder.DropIndex(
                name: "IX_PermissionRequest_TenantId_CreatedAt",
                table: "PermissionRequest");

            migrationBuilder.DropIndex(
                name: "IX_PermissionRequest_UserId_CreatedAt",
                table: "PermissionRequest");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_ToUserId_IsViewed_CreatedAt",
                table: "Notifications");

            migrationBuilder.DropIndex(
                name: "IX_MZYExitVisa_TenantId_CreatedAt",
                table: "MZYExitVisa");

            migrationBuilder.DropIndex(
                name: "IX_MZYExitVisa_UserId_CreatedAt",
                table: "MZYExitVisa");

            migrationBuilder.DropIndex(
                name: "IX_MZYClearance_IsIntegrated_WorkflowState",
                table: "MZYClearance");

            migrationBuilder.DropIndex(
                name: "IX_MZYClearance_TenantId_CreatedAt",
                table: "MZYClearance");

            migrationBuilder.DropIndex(
                name: "IX_MZYClearance_UserId_CreatedAt",
                table: "MZYClearance");

            migrationBuilder.DropIndex(
                name: "IX_LoanRequests_TenantId_CreatedAt",
                table: "LoanRequests");

            migrationBuilder.DropIndex(
                name: "IX_LoanRequests_UserId_CreatedAt",
                table: "LoanRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveTracker_UserId_LeaveTypeId_TransDate",
                table: "LeaveTracker");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_IsIntegrated",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_TenantId_FromDate",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_UserId_FromDate",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_Holidays_TenantId_Date",
                table: "Holidays");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseRequests_TenantId_CreatedAt",
                table: "ExpenseRequests");

            migrationBuilder.DropIndex(
                name: "IX_ExpenseRequests_UserId_CreatedAt",
                table: "ExpenseRequests");

            migrationBuilder.DropIndex(
                name: "IX_DocumentRequests_RequestedBy_CreatedAt",
                table: "DocumentRequests");

            migrationBuilder.DropIndex(
                name: "IX_Branches_ERPCode",
                table: "Branches");

            migrationBuilder.DropIndex(
                name: "IX_BankInstallation_IsIntegrated_WorkflowState",
                table: "BankInstallation");

            migrationBuilder.DropIndex(
                name: "IX_BankInstallation_TenantId_CreatedAt",
                table: "BankInstallation");

            migrationBuilder.DropIndex(
                name: "IX_BankInstallation_UserId_CreatedAt",
                table: "BankInstallation");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_EmployeeId_CheckInTime",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_EmployeeId_CreatedAt",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_TenantId_CreatedAt",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_Email",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_PhoneNumber",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_TenantId_Status",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_UniqueId",
                table: "AspNetUsers");

            migrationBuilder.DropIndex(
                name: "IX_ApplicationSettings_TenantId_Key",
                table: "ApplicationSettings");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "WorkflowTypes");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "WorkflowTypes");

            migrationBuilder.DropColumn(
                name: "Tenant",
                table: "WorkflowTypes");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "WorkflowTypes");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "WorkflowTypes");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "WorkflowTypes");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "WorkflowSteps");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "WorkflowSteps");

            migrationBuilder.DropColumn(
                name: "Tenant",
                table: "WorkflowSteps");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "WorkflowSteps");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "WorkflowSteps");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "WorkflowSteps");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "Tenant",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "WorkflowInstances");

            migrationBuilder.DropColumn(
                name: "CreatedBy",
                table: "WorkflowInstances");

            migrationBuilder.DropColumn(
                name: "Tenant",
                table: "WorkflowInstances");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "WorkflowInstances");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "WorkflowInstances");

            migrationBuilder.DropColumn(
                name: "UpdatedBy",
                table: "WorkflowInstances");

            migrationBuilder.AlterColumn<string>(
                name: "TargetEntity",
                table: "WorkflowTypes",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "WorkflowTypes",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<string>(
                name: "TargetEntity",
                table: "WorkflowInstances",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120);

            migrationBuilder.AlterColumn<string>(
                name: "RefreshToken",
                table: "RefreshTokenTbl",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128);

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DepartmentCode",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "BusinessUnitCode",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(120)",
                oldMaxLength: 120,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowSteps_WorkflowTypeId",
                table: "WorkflowSteps",
                column: "WorkflowTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_TravelRequest_TenantId",
                table: "TravelRequest",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TravelRequest_UserId",
                table: "TravelRequest",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferWorker_TenantId",
                table: "TransferWorker",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferWorker_UserId",
                table: "TransferWorker",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingRequest_TenantId",
                table: "TrainingRequest",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TrainingRequest_UserId",
                table: "TrainingRequest",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Trackings_AttendanceId",
                table: "Trackings",
                column: "AttendanceId");

            migrationBuilder.CreateIndex(
                name: "IX_Trackings_EmployeeId",
                table: "Trackings",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Schedules_EmployeeId",
                table: "Schedules",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleLines_ScheduleId",
                table: "ScheduleLines",
                column: "ScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryCertificate_TenantId",
                table: "SalaryCertificate",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SalaryCertificate_UserId",
                table: "SalaryCertificate",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ResignationRequest_TenantId",
                table: "ResignationRequest",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ResignationRequest_UserId",
                table: "ResignationRequest",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_ResetPassword_UserId",
                table: "ResetPassword",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Relatives_TenantId",
                table: "Relatives",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Relatives_UserId",
                table: "Relatives",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PermissionRequest_TenantId",
                table: "PermissionRequest",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PermissionRequest_UserId",
                table: "PermissionRequest",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ToUserId",
                table: "Notifications",
                column: "ToUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MZYExitVisa_TenantId",
                table: "MZYExitVisa",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MZYExitVisa_UserId",
                table: "MZYExitVisa",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_MZYClearance_TenantId",
                table: "MZYClearance",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_MZYClearance_UserId",
                table: "MZYClearance",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanRequests_TenantId",
                table: "LoanRequests",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_LoanRequests_UserId",
                table: "LoanRequests",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveTracker_UserId",
                table: "LeaveTracker",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_TenantId",
                table: "LeaveRequests",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_UserId",
                table: "LeaveRequests",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Holidays_TenantId",
                table: "Holidays",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseRequests_TenantId",
                table: "ExpenseRequests",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseRequests_UserId",
                table: "ExpenseRequests",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BankInstallation_TenantId",
                table: "BankInstallation",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BankInstallation_UserId",
                table: "BankInstallation",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_EmployeeId",
                table: "Attendances",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_TenantId",
                table: "Attendances",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_TenantId",
                table: "AspNetUsers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ApplicationSettings_TenantId",
                table: "ApplicationSettings",
                column: "TenantId");
        }
    }
}
