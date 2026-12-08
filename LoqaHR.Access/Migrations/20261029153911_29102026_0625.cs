using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoqaHR.Access.Migrations
{
    /// <inheritdoc />
    public partial class _29102026_0625 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ActionByUserId",
                table: "WorkflowStepInstances",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DelegationId",
                table: "WorkflowStepInstances",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OnBehalfOfUserId",
                table: "WorkflowStepInstances",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EvalCompetencies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NameAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_EvalCompetencies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalCompetencies_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalCycles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RatingScale = table.Column<int>(type: "int", nullable: false),
                    MinRatersToShow = table.Column<int>(type: "int", nullable: false),
                    ShowResultsToEmployee = table.Column<bool>(type: "bit", nullable: false),
                    LaunchedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvalCycles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalCycles_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalTemplates",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_EvalTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalTemplates_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "WorkflowDelegations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DelegatorUserId = table.Column<int>(type: "int", nullable: false),
                    DelegateUserId = table.Column<int>(type: "int", nullable: false),
                    FromDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ToDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TargetEntity = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IncludeRoleTasks = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedBy = table.Column<int>(type: "int", nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowDelegations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowDelegations_AspNetUsers_DelegateUserId",
                        column: x => x.DelegateUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_WorkflowDelegations_AspNetUsers_DelegatorUserId",
                        column: x => x.DelegatorUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_WorkflowDelegations_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalQuestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompetencyId = table.Column<int>(type: "int", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TextAr = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    QuestionType = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_EvalQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalQuestions_EvalCompetencies_CompetencyId",
                        column: x => x.CompetencyId,
                        principalTable: "EvalCompetencies",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalQuestions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalParticipants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CycleId = table.Column<int>(type: "int", nullable: false),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    ManagerId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    FinalScore = table.Column<decimal>(type: "decimal(6,2)", nullable: true),
                    CalculatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvalParticipants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalParticipants_AspNetUsers_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalParticipants_EvalCycles_CycleId",
                        column: x => x.CycleId,
                        principalTable: "EvalCycles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalParticipants_EvalTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "EvalTemplates",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalParticipants_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalTemplateJobs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    JobName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvalTemplateJobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalTemplateJobs_EvalTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "EvalTemplates",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalTemplateJobs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalTemplateRaterRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    RaterType = table.Column<int>(type: "int", nullable: false),
                    Weight = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    MinRaters = table.Column<int>(type: "int", nullable: false),
                    MaxRaters = table.Column<int>(type: "int", nullable: false),
                    PeerScope = table.Column<int>(type: "int", nullable: true),
                    RaterJobNames = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvalTemplateRaterRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalTemplateRaterRules_EvalTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "EvalTemplates",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalTemplateRaterRules_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalTemplateQuestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TemplateId = table.Column<int>(type: "int", nullable: false),
                    QuestionId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvalTemplateQuestions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalTemplateQuestions_EvalQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "EvalQuestions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalTemplateQuestions_EvalTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalTable: "EvalTemplates",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalTemplateQuestions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParticipantId = table.Column<int>(type: "int", nullable: false),
                    RaterId = table.Column<int>(type: "int", nullable: false),
                    RaterType = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    OverallComment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SubmittedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsManual = table.Column<bool>(type: "bit", nullable: false),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvalAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalAssignments_AspNetUsers_RaterId",
                        column: x => x.RaterId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalAssignments_EvalParticipants_ParticipantId",
                        column: x => x.ParticipantId,
                        principalTable: "EvalParticipants",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalAssignments_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "EvalAnswers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssignmentId = table.Column<int>(type: "int", nullable: false),
                    QuestionId = table.Column<int>(type: "int", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: true),
                    Comment = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Tenant = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvalAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvalAnswers_EvalAssignments_AssignmentId",
                        column: x => x.AssignmentId,
                        principalTable: "EvalAssignments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalAnswers_EvalQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "EvalQuestions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_EvalAnswers_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStepInstances_Status_AssignedRole",
                table: "WorkflowStepInstances",
                columns: new[] { "Status", "AssignedRole" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStepInstances_Status_AssignedToUserId",
                table: "WorkflowStepInstances",
                columns: new[] { "Status", "AssignedToUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_EvalAnswers_AssignmentId_QuestionId",
                table: "EvalAnswers",
                columns: new[] { "AssignmentId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvalAnswers_QuestionId",
                table: "EvalAnswers",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalAnswers_TenantId",
                table: "EvalAnswers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalAssignments_ParticipantId_RaterId",
                table: "EvalAssignments",
                columns: new[] { "ParticipantId", "RaterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvalAssignments_RaterId_Status",
                table: "EvalAssignments",
                columns: new[] { "RaterId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_EvalAssignments_TenantId",
                table: "EvalAssignments",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalCompetencies_TenantId",
                table: "EvalCompetencies",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalCycles_TenantId",
                table: "EvalCycles",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalParticipants_CycleId_EmployeeId",
                table: "EvalParticipants",
                columns: new[] { "CycleId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvalParticipants_EmployeeId",
                table: "EvalParticipants",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalParticipants_TemplateId",
                table: "EvalParticipants",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalParticipants_TenantId",
                table: "EvalParticipants",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalQuestions_CompetencyId",
                table: "EvalQuestions",
                column: "CompetencyId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalQuestions_TenantId",
                table: "EvalQuestions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalTemplateJobs_TemplateId",
                table: "EvalTemplateJobs",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalTemplateJobs_TenantId_JobName",
                table: "EvalTemplateJobs",
                columns: new[] { "TenantId", "JobName" });

            migrationBuilder.CreateIndex(
                name: "IX_EvalTemplateQuestions_QuestionId",
                table: "EvalTemplateQuestions",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalTemplateQuestions_TemplateId_QuestionId",
                table: "EvalTemplateQuestions",
                columns: new[] { "TemplateId", "QuestionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvalTemplateQuestions_TenantId",
                table: "EvalTemplateQuestions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalTemplateRaterRules_TemplateId",
                table: "EvalTemplateRaterRules",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalTemplateRaterRules_TenantId",
                table: "EvalTemplateRaterRules",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_EvalTemplates_TenantId",
                table: "EvalTemplates",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowDelegations_DelegateUserId_IsActive_FromDate_ToDate",
                table: "WorkflowDelegations",
                columns: new[] { "DelegateUserId", "IsActive", "FromDate", "ToDate" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowDelegations_DelegatorUserId_IsActive",
                table: "WorkflowDelegations",
                columns: new[] { "DelegatorUserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowDelegations_TenantId",
                table: "WorkflowDelegations",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvalAnswers");

            migrationBuilder.DropTable(
                name: "EvalTemplateJobs");

            migrationBuilder.DropTable(
                name: "EvalTemplateQuestions");

            migrationBuilder.DropTable(
                name: "EvalTemplateRaterRules");

            migrationBuilder.DropTable(
                name: "WorkflowDelegations");

            migrationBuilder.DropTable(
                name: "EvalAssignments");

            migrationBuilder.DropTable(
                name: "EvalQuestions");

            migrationBuilder.DropTable(
                name: "EvalParticipants");

            migrationBuilder.DropTable(
                name: "EvalCompetencies");

            migrationBuilder.DropTable(
                name: "EvalCycles");

            migrationBuilder.DropTable(
                name: "EvalTemplates");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowStepInstances_Status_AssignedRole",
                table: "WorkflowStepInstances");

            migrationBuilder.DropIndex(
                name: "IX_WorkflowStepInstances_Status_AssignedToUserId",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "ActionByUserId",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "DelegationId",
                table: "WorkflowStepInstances");

            migrationBuilder.DropColumn(
                name: "OnBehalfOfUserId",
                table: "WorkflowStepInstances");
        }
    }
}
