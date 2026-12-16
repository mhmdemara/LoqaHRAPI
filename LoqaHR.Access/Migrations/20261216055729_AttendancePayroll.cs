using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class AttendancePayroll : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttendancePayCodes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Rate = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    MonthDays = table.Column<int>(type: "int", nullable: false),
                    MaxDaysPerMonth = table.Column<decimal>(type: "decimal(6,2)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendancePayCodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendancePayCodes_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendancePayrollRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RunNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    GeneratedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GeneratedBy = table.Column<int>(type: "int", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedBy = table.Column<int>(type: "int", nullable: true),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SentBy = table.Column<int>(type: "int", nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendancePayrollRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendancePayrollRuns_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendancePayCodeLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PayCodeId = table.Column<int>(type: "int", nullable: false),
                    SalaryCodeId = table.Column<int>(type: "int", nullable: false),
                    Percent = table.Column<decimal>(type: "decimal(6,2)", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendancePayCodeLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendancePayCodeLines_AttendancePayCodes_PayCodeId",
                        column: x => x.PayCodeId,
                        principalTable: "AttendancePayCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendancePayCodeLines_SalaryCodes_SalaryCodeId",
                        column: x => x.SalaryCodeId,
                        principalTable: "SalaryCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendancePayCodeLines_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendancePayRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EventType = table.Column<int>(type: "int", nullable: false),
                    FromMinutes = table.Column<int>(type: "int", nullable: false),
                    ToMinutes = table.Column<int>(type: "int", nullable: true),
                    PayCodeId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendancePayRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendancePayRules_AttendancePayCodes_PayCodeId",
                        column: x => x.PayCodeId,
                        principalTable: "AttendancePayCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendancePayRules_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendancePayrollLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RunId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    WorkerCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PayCodeId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Occurrences = table.Column<int>(type: "int", nullable: false),
                    Days = table.Column<decimal>(type: "decimal(8,2)", nullable: false),
                    Minutes = table.Column<int>(type: "int", nullable: false),
                    DayValue = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CalculatedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsAdjusted = table.Column<bool>(type: "bit", nullable: false),
                    IsExcluded = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ErpStatus = table.Column<int>(type: "int", nullable: false),
                    ErpTransactionCodeId = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ErpMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendancePayrollLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendancePayrollLines_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendancePayrollLines_AttendancePayCodes_PayCodeId",
                        column: x => x.PayCodeId,
                        principalTable: "AttendancePayCodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendancePayrollLines_AttendancePayrollRuns_RunId",
                        column: x => x.RunId,
                        principalTable: "AttendancePayrollRuns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendancePayrollLines_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendancePayRuleSteps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RuleId = table.Column<int>(type: "int", nullable: false),
                    Occurrence = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<decimal>(type: "decimal(8,2)", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendancePayRuleSteps", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendancePayRuleSteps_AttendancePayRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "AttendancePayRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendancePayRuleSteps_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendancePayrollEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LineId = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EventType = table.Column<int>(type: "int", nullable: false),
                    RuleId = table.Column<int>(type: "int", nullable: true),
                    RuleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EventMinutes = table.Column<int>(type: "int", nullable: false),
                    ScheduledMinutes = table.Column<int>(type: "int", nullable: false),
                    Occurrence = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<decimal>(type: "decimal(8,2)", nullable: false),
                    Days = table.Column<decimal>(type: "decimal(8,2)", nullable: false),
                    Minutes = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_AttendancePayrollEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendancePayrollEvents_AttendancePayrollLines_LineId",
                        column: x => x.LineId,
                        principalTable: "AttendancePayrollLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendancePayrollEvents_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayCodeLines_PayCodeId_SalaryCodeId",
                table: "AttendancePayCodeLines",
                columns: new[] { "PayCodeId", "SalaryCodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayCodeLines_SalaryCodeId",
                table: "AttendancePayCodeLines",
                column: "SalaryCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayCodeLines_TenantId",
                table: "AttendancePayCodeLines",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayCodes_TenantId_Code",
                table: "AttendancePayCodes",
                columns: new[] { "TenantId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayrollEvents_LineId",
                table: "AttendancePayrollEvents",
                column: "LineId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayrollEvents_TenantId",
                table: "AttendancePayrollEvents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayrollLines_PayCodeId",
                table: "AttendancePayrollLines",
                column: "PayCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayrollLines_RunId_UserId_PayCodeId",
                table: "AttendancePayrollLines",
                columns: new[] { "RunId", "UserId", "PayCodeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayrollLines_TenantId",
                table: "AttendancePayrollLines",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayrollLines_UserId",
                table: "AttendancePayrollLines",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayrollRuns_TenantId_Year_Month",
                table: "AttendancePayrollRuns",
                columns: new[] { "TenantId", "Year", "Month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayRules_PayCodeId",
                table: "AttendancePayRules",
                column: "PayCodeId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayRules_TenantId_EventType_IsActive",
                table: "AttendancePayRules",
                columns: new[] { "TenantId", "EventType", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayRuleSteps_RuleId_Occurrence",
                table: "AttendancePayRuleSteps",
                columns: new[] { "RuleId", "Occurrence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendancePayRuleSteps_TenantId",
                table: "AttendancePayRuleSteps",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendancePayCodeLines");

            migrationBuilder.DropTable(
                name: "AttendancePayrollEvents");

            migrationBuilder.DropTable(
                name: "AttendancePayRuleSteps");

            migrationBuilder.DropTable(
                name: "AttendancePayrollLines");

            migrationBuilder.DropTable(
                name: "AttendancePayRules");

            migrationBuilder.DropTable(
                name: "AttendancePayrollRuns");

            migrationBuilder.DropTable(
                name: "AttendancePayCodes");
        }
    }
}
