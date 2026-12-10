using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class ContractLeaveTypeRecruitmentSalary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LeaveTypeId",
                table: "EmployeeContracts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecruitmentSalaryLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfferVersionId = table.Column<int>(type: "int", nullable: true),
                    HiringRecordId = table.Column<int>(type: "int", nullable: true),
                    SalaryCodeId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsBasic = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecruitmentSalaryLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecruitmentSalaryLines_HiringRecords_HiringRecordId",
                        column: x => x.HiringRecordId,
                        principalTable: "HiringRecords",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecruitmentSalaryLines_JobOfferVersions_OfferVersionId",
                        column: x => x.OfferVersionId,
                        principalTable: "JobOfferVersions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecruitmentSalaryLines_SalaryCodes_SalaryCodeId",
                        column: x => x.SalaryCodeId,
                        principalTable: "SalaryCodes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecruitmentSalaryLines_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeContracts_LeaveTypeId",
                table: "EmployeeContracts",
                column: "LeaveTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_RecruitmentSalaryLines_HiringRecordId",
                table: "RecruitmentSalaryLines",
                column: "HiringRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_RecruitmentSalaryLines_OfferVersionId",
                table: "RecruitmentSalaryLines",
                column: "OfferVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_RecruitmentSalaryLines_SalaryCodeId",
                table: "RecruitmentSalaryLines",
                column: "SalaryCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_RecruitmentSalaryLines_TenantId",
                table: "RecruitmentSalaryLines",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeeContracts_LeaveTypes_LeaveTypeId",
                table: "EmployeeContracts",
                column: "LeaveTypeId",
                principalTable: "LeaveTypes",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeeContracts_LeaveTypes_LeaveTypeId",
                table: "EmployeeContracts");

            migrationBuilder.DropTable(
                name: "RecruitmentSalaryLines");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeContracts_LeaveTypeId",
                table: "EmployeeContracts");

            migrationBuilder.DropColumn(
                name: "LeaveTypeId",
                table: "EmployeeContracts");
        }
    }
}
