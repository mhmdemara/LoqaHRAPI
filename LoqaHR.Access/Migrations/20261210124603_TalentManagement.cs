using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class TalentManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CareerPaths",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FromJobPositionId = table.Column<int>(type: "int", nullable: false),
                    ToJobPositionId = table.Column<int>(type: "int", nullable: false),
                    MoveType = table.Column<int>(type: "int", nullable: false),
                    TypicalYears = table.Column<decimal>(type: "decimal(4,1)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CareerPaths", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CareerPaths_JobPositions_FromJobPositionId",
                        column: x => x.FromJobPositionId,
                        principalTable: "JobPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CareerPaths_JobPositions_ToJobPositionId",
                        column: x => x.ToJobPositionId,
                        principalTable: "JobPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CareerPaths_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CriticalPositions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobPositionId = table.Column<int>(type: "int", nullable: false),
                    IncumbentUserId = table.Column<int>(type: "int", nullable: true),
                    Criticality = table.Column<int>(type: "int", nullable: false),
                    VacancyRisk = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_CriticalPositions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CriticalPositions_JobPositions_JobPositionId",
                        column: x => x.JobPositionId,
                        principalTable: "JobPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CriticalPositions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TalentReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DepartmentCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    GoalCycleId = table.Column<int>(type: "int", nullable: true),
                    EvalCycleId = table.Column<int>(type: "int", nullable: true),
                    LowThreshold = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    HighThreshold = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TalentReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TalentReviews_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Successors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PositionId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Readiness = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    NominatedBy = table.Column<int>(type: "int", nullable: false),
                    ApprovedBy = table.Column<int>(type: "int", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Successors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Successors_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Successors_CriticalPositions_PositionId",
                        column: x => x.PositionId,
                        principalTable: "CriticalPositions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Successors_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TalentReviewEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReviewId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    ManagerId = table.Column<int>(type: "int", nullable: true),
                    PerformanceScore = table.Column<decimal>(type: "decimal(5,2)", nullable: true),
                    ManagerPerformance = table.Column<int>(type: "int", nullable: true),
                    ManagerPotential = table.Column<int>(type: "int", nullable: true),
                    ManagerNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ManagerSubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FinalPerformance = table.Column<int>(type: "int", nullable: true),
                    FinalPotential = table.Column<int>(type: "int", nullable: true),
                    CalibrationNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RiskOfLoss = table.Column<int>(type: "int", nullable: true),
                    ImpactOfLoss = table.Column<int>(type: "int", nullable: true),
                    IsKeyTalent = table.Column<bool>(type: "bit", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TalentReviewEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TalentReviewEntries_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TalentReviewEntries_TalentReviews_ReviewId",
                        column: x => x.ReviewId,
                        principalTable: "TalentReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TalentReviewEntries_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CareerPaths_FromJobPositionId_ToJobPositionId",
                table: "CareerPaths",
                columns: new[] { "FromJobPositionId", "ToJobPositionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CareerPaths_TenantId",
                table: "CareerPaths",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CareerPaths_ToJobPositionId",
                table: "CareerPaths",
                column: "ToJobPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_CriticalPositions_JobPositionId",
                table: "CriticalPositions",
                column: "JobPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_CriticalPositions_TenantId",
                table: "CriticalPositions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Successors_PositionId_UserId",
                table: "Successors",
                columns: new[] { "PositionId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Successors_TenantId",
                table: "Successors",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Successors_UserId",
                table: "Successors",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TalentReviewEntries_ManagerId_ReviewId",
                table: "TalentReviewEntries",
                columns: new[] { "ManagerId", "ReviewId" });

            migrationBuilder.CreateIndex(
                name: "IX_TalentReviewEntries_ReviewId_UserId",
                table: "TalentReviewEntries",
                columns: new[] { "ReviewId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TalentReviewEntries_TenantId",
                table: "TalentReviewEntries",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TalentReviewEntries_UserId_ReviewId",
                table: "TalentReviewEntries",
                columns: new[] { "UserId", "ReviewId" });

            migrationBuilder.CreateIndex(
                name: "IX_TalentReviews_TenantId",
                table: "TalentReviews",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CareerPaths");

            migrationBuilder.DropTable(
                name: "Successors");

            migrationBuilder.DropTable(
                name: "TalentReviewEntries");

            migrationBuilder.DropTable(
                name: "CriticalPositions");

            migrationBuilder.DropTable(
                name: "TalentReviews");
        }
    }
}
