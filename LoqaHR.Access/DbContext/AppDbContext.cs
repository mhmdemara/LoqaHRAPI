using LoqaHR.Access.Enum;
using LoqaHR.Access.Helper;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Assets;
using LoqaHR.Access.Models.Audit;
using LoqaHR.Access.Models.BackgroundJobs;
using LoqaHR.Access.Models.Organization;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Access.Models.Talent;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Access.Models.Reports;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.Blogs;
using LoqaHR.Access.Models.Chat;
using LoqaHR.Access.Models.Customers;
using LoqaHR.Access.Models.Evaluation360;
using LoqaHR.Access.Models.HRModels;
using LoqaHR.Access.Models.Leave;
using LoqaHR.Access.Models.LeaveJour;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Access.Models.WorkFlow;
using LoqaHR.Access.Tenant;
using LoqaHR.Access.Tenant.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Access.DbContext
{
    public class AppDbContext : IdentityDbContext<AppUser, AppRole, int>
    {
        private int? tenantId;

        /// <summary>New rows whose CreatedAt was set on purpose (e.g. an attendance day added by a correction): SaveChanges keeps it.</summary>
        private readonly HashSet<object> _keepCreatedAt = new(ReferenceEqualityComparer.Instance);

        /// <summary>Keep the CreatedAt of this new row instead of stamping "now" (rows dated in the past).</summary>
        public void KeepCreatedAt(object entity) => _keepCreatedAt.Add(entity);
        private readonly ITenant? _tenantGetter;

        /// <summary>The company of this context (null when there is none, e.g. an anonymous call).</summary>
        public int? CurrentTenantId => tenantId;
        protected readonly IHttpContextAccessor httpContext;

        public AppDbContext( DbContextOptions<AppDbContext> options, ITenant? tenantGetter, IHttpContextAccessor? httpContextAccessor)
    : base(options)
        {
            _tenantGetter = tenantGetter;
            tenantId = tenantGetter?.SetDefualtTenant();
            httpContext = httpContextAccessor ?? new HttpContextAccessor();
        }


        #region Models
        //tenants
        public DbSet<PushTokenModel>? PushTokens { get; set; }

        public DbSet<OrderModel> Orders { get; set; }

        public DbSet<TenantModel> Tenants { get; set; }

        public DbSet<PlanModel> Plans { get; set; }

        public DbSet<TenantSubscriptionModel> TenantSubscriptions { get; set; }

        //Settings
        public DbSet<SettingsModel> AppSettings { get; set; }
        public DbSet<ApplicationSetting> ApplicationSettings { get; set; }

        public DbSet<SASettingsModel> SASettings { get; set; }

        public DbSet<AzureConfigurationModel> AzureConfiguration { get; set; }

        //Expenses
        public DbSet<ExpenseTypeModel> ExpenseTypes { get; set; }
        public DbSet<ExpenseRequestModel> ExpenseRequests { get; set; }

        //Document
        public DbSet<DocumentTypeModel>? DocumentTypes { get; set; }
        public DbSet<DocumentRequestModel>? DocumentRequests { get; set; }

        //Attedance
        public DbSet<AttendanceModel>? Attendances { get; set; }
        public DbSet<TrackingModel>? Trackings { get; set; }

       
        public DbSet<AttendanceRule>? AttendanceRule { get; set; }
       // public DbSet<AttendanceModel>? Attendances { get; set; }


        public DbSet<VisitModel>? Visits { get; set; }

        //Leave
        public DbSet<LeaveTypeModel>? LeaveTypes { get; set; }
        public DbSet<LeaveRequestModel>? LeaveRequests { get; set; }

        public DbSet<PermissionTypeModel>? PermissionType { get; set; }
        public DbSet<PermissionRequestModel>? PermissionRequest { get; set; }

        public DbSet<TimeKeeperModel>? TimeKeeper { get; set; }

        public DbSet<SalaryCertificateModel>? SalaryCertificate { get; set; }

        public DbSet<SalaryReportModel>? SalaryReport { get; set; }


        public virtual DbSet<BlogPage> BlogPage { get; set; }
        public DbSet<LetterTypeModel>? LetterType { get; set; }

        //Training
        public DbSet<TrainingTypeModel>? TrainingType { get; set; }
        public DbSet<TrainingRequestModel>? TrainingRequest { get; set; }

        //Loan
        public DbSet<LoanTypeModel>? LoanType { get; set; }
        public DbSet<LoanRequestModel>? LoanRequests { get; set; }


        //Resignation
        public DbSet<ResignationTypeModel>? ResignationType { get; set; }
        public DbSet<ResignationRequestModel>? ResignationRequest { get; set; }

        //Travel
        public DbSet<TravelTypeModel>? TravelType { get; set; }
        public DbSet<TravelRequestModel>? TravelRequest { get; set; }


        //Customer Payment
        public DbSet<CustomerReceipts>? CustomerReceipts { get; set; }
        public DbSet<MethodOfPayment>? MethodOfPayment { get; set; }


        //Travel
        public DbSet<HRMWorkerSkillsModel>? HRMWorkerSkills { get; set; }
        public DbSet<RatingLevelModel>? HRMRatingLevel { get; set; }

        public DbSet<VisaExitRequestModel>? MZYExitVisa { get; set; }

        public DbSet<ClearanceRequestModel>? MZYClearance { get; set; }

        public DbSet<LeaveTracker>? LeaveTracker { get; set; }

        public DbSet<LeaveJour>? LeaveJour { get; set; }

        public DbSet<LeaveJourLines>? LeaveJourLines { get; set; }

        public DbSet<TodoModel>? TodoModel { get; set; }

        public DbSet<BankInstallationModel>? BankInstallation { get; set; }

        public DbSet<WorkerBankModel>? WorkerBank { get; set; }

        public DbSet<TransferWorkerModel>? TransferWorker { get; set; }
        public DbSet<RelativesRequestModel>? Relatives { get; set; }
        public DbSet<HRMSkillsModel>? HRMSkills { get; set; }

        public DbSet<AnnouncementModel>? AnnouncementTbl { get; set; }
        
        //Worker Courses
        public DbSet<HRMWorkerCoursesModel>? HRMWorkerCourses { get; set; }
        public DbSet<HRMCoursesModel>? HRMCourses { get; set; }

        //Worker Certificate
        public DbSet<HRMWorkerCertificateModel>? HRMWorkerCertificate { get; set; }
        public DbSet<HRMCertificateTypeModel>? HRMCertificateType { get; set; }

        public DbSet<HR_SalaryModel>? SalaryModel { get; set; }
        public DbSet<HR_SalaryDetailsModel>? SalaryDetailsModel { get; set; }
        //Notifications
        public DbSet<NotificationModel>? Notifications { get; set; }

        //Worker Experience
        public DbSet<HRMWorkerExperienceModel>? HRMWorkerExperience { get; set; }

        //Schedule & Client
        public DbSet<ScheduleModel>? Schedules { get; set; }

        public DbSet<ScheduleLinesModel>? ScheduleLines { get; set; }
        public DbSet<ClientModel>? Clients { get; set; }

        //Schedule & Client
        public DbSet<HRMWorkerEducationModel>? HRMWorkerEducation { get; set; }
        public DbSet<HRMEducationLevelModel>? HRMEducationLevel { get; set; }

        //Account
        public DbSet<ResetPasswordModel>? ResetPassword { get; set; }

        //Chats
        public DbSet<TeamModel> Teams { get; set; }

        public DbSet<ChatStatusModel> ChatStatus { get; set; }

        public DbSet<ChatModel> Chats { get; set; }

        //Device
        public DbSet<UserDeviceModel>? UserDevices { get; set; }

        //Other
        public DbSet<HolidayModel> Holidays { get; set; }

        // Organization structure
        public DbSet<DepartmentModel> Departments { get; set; }
        public DbSet<BusinessUnitModel> BusinessUnits { get; set; }
        public DbSet<JobPositionModel> JobPositions { get; set; }

        // Audit trail (written by SaveChanges, see AuditTrail)
        public DbSet<AuditLogEntry> AuditLogs { get; set; }

        // Background jobs (outbox + recurring schedule)
        public DbSet<BackgroundJob> BackgroundJobs { get; set; }
        public DbSet<RecurringJob> RecurringJobs { get; set; }

        // Time & attendance (phase 1)
        public DbSet<AttendanceCorrectionRequestModel> AttendanceCorrections { get; set; }
        public DbSet<OvertimeRequestModel> OvertimeRequests { get; set; }
        public DbSet<TimesheetPeriodModel> TimesheetPeriods { get; set; }
        public DbSet<ShiftTemplateModel> ShiftTemplates { get; set; }
        public DbSet<ShiftRotationModel> ShiftRotations { get; set; }
        public DbSet<ShiftRotationDayModel> ShiftRotationDays { get; set; }
        public DbSet<ShiftAssignmentModel> ShiftAssignments { get; set; }

        // Attendance deductions / additions to payroll
        public DbSet<AttendancePayCodeModel> AttendancePayCodes { get; set; }
        public DbSet<AttendancePayCodeLineModel> AttendancePayCodeLines { get; set; }
        public DbSet<AttendancePayRuleModel> AttendancePayRules { get; set; }
        public DbSet<AttendancePayRuleStepModel> AttendancePayRuleSteps { get; set; }
        public DbSet<AttendancePayrollRunModel> AttendancePayrollRuns { get; set; }
        public DbSet<AttendancePayrollLineModel> AttendancePayrollLines { get; set; }
        public DbSet<AttendancePayrollEventModel> AttendancePayrollEvents { get; set; }

        // employee lifecycle
        public DbSet<EmployeeDocumentTypeModel> EmployeeDocumentTypes { get; set; }
        public DbSet<EmployeeDocumentModel> EmployeeDocuments { get; set; }
        public DbSet<EmployeeContractModel> EmployeeContracts { get; set; }
        public DbSet<SalaryCodeModel> SalaryCodes { get; set; }
        public DbSet<EmployeeContractSalaryLineModel> EmployeeContractSalaryLines { get; set; }
        public DbSet<ProbationCriterionModel> ProbationCriteria { get; set; }
        public DbSet<ProbationModel> Probations { get; set; }
        public DbSet<ProbationEvaluationModel> ProbationEvaluations { get; set; }
        public DbSet<ProbationScoreModel> ProbationScores { get; set; }

        // performance: competencies, goals, PIP, IDP
        public DbSet<CompetencyLevelModel> CompetencyLevels { get; set; }
        public DbSet<JobCompetencyModel> JobCompetencies { get; set; }
        public DbSet<EmployeeCompetencyModel> EmployeeCompetencies { get; set; }
        public DbSet<GoalCycleModel> GoalCycles { get; set; }
        public DbSet<GoalPlanModel> GoalPlans { get; set; }
        public DbSet<GoalModel> Goals { get; set; }
        public DbSet<GoalUpdateModel> GoalUpdates { get; set; }
        public DbSet<CheckInModel> CheckIns { get; set; }
        public DbSet<PipModel> Pips { get; set; }
        public DbSet<PipObjectiveModel> PipObjectives { get; set; }
        public DbSet<PipReviewModel> PipReviews { get; set; }
        public DbSet<IdpModel> Idps { get; set; }
        public DbSet<IdpItemModel> IdpItems { get; set; }

        // learning & development
        public DbSet<CourseModel> Courses { get; set; }
        public DbSet<CourseCompetencyModel> CourseCompetencies { get; set; }
        public DbSet<CourseSessionModel> CourseSessions { get; set; }
        public DbSet<EnrollmentModel> Enrollments { get; set; }
        public DbSet<LearningRecordModel> LearningRecords { get; set; }
        public DbSet<LearningPlanModel> LearningPlans { get; set; }
        public DbSet<LearningPlanCourseModel> LearningPlanCourses { get; set; }
        public DbSet<LearningPlanTargetModel> LearningPlanTargets { get; set; }

        // talent management
        public DbSet<TalentReviewModel> TalentReviews { get; set; }
        public DbSet<TalentReviewEntryModel> TalentReviewEntries { get; set; }
        public DbSet<CriticalPositionModel> CriticalPositions { get; set; }
        public DbSet<SuccessorModel> Successors { get; set; }
        public DbSet<CareerPathModel> CareerPaths { get; set; }

        // employee relations
        public DbSet<ViolationModel> Violations { get; set; }
        public DbSet<ViolationPenaltyStepModel> ViolationPenaltySteps { get; set; }
        public DbSet<ErCaseModel> ErCases { get; set; }
        public DbSet<ErSessionModel> ErSessions { get; set; }
        public DbSet<ErPenaltyModel> ErPenalties { get; set; }
        public DbSet<ErAppealModel> ErAppeals { get; set; }
        public DbSet<ErComplaintModel> ErComplaints { get; set; }
        public DbSet<ErPolicyModel> ErPolicies { get; set; }
        public DbSet<ErPolicyAckModel> ErPolicyAcks { get; set; }
        public DbSet<ErPolicyReminderModel> ErPolicyReminders { get; set; }
        public DbSet<ErLetterTemplateModel> ErLetterTemplates { get; set; }
        public DbSet<ErLetterModel> ErLetters { get; set; }
        public DbSet<ErSignatureModel> ErSignatures { get; set; }
        public DbSet<ErSignCodeModel> ErSignCodes { get; set; }

        // reports
        public DbSet<ReportDefinitionModel> ReportDefinitions { get; set; }
        public DbSet<BiFeedKeyModel> BiFeedKeys { get; set; }
        public DbSet<AiScreeningModel> AiScreenings { get; set; }
        public DbSet<AiOutputModel> AiOutputs { get; set; }
        public DbSet<AiUsageModel> AiUsage { get; set; }
        public DbSet<EmployeeActionRequestModel> EmployeeActions { get; set; }
        public DbSet<ExitInterviewModel> ExitInterviews { get; set; }
        public DbSet<HandoverTaskModel> HandoverTasks { get; set; }
        public DbSet<ProvisioningRequestModel> ProvisioningRequests { get; set; }
        public DbSet<ProvisioningItemModel> ProvisioningItems { get; set; }

        // branches
        public DbSet<BranchModel> Branches { get; set; }

        public DbSet<UserBranchsModel> UserBranches { get; set; }

        #region Workflow
        public DbSet<WorkflowType> WorkflowTypes { get; set; }
        public DbSet<WorkflowStep> WorkflowSteps { get; set; }
        public DbSet<WorkflowInstance> WorkflowInstances { get; set; }
        public DbSet<WorkflowStepInstance> WorkflowStepInstances { get; set; }

        public DbSet<WorkflowDelegation> WorkflowDelegations { get; set; }

        #endregion
        public DbSet<EmailConfigModel> EmailConfig { get; set; }

        public DbSet<RefreshTokenModel> RefreshTokenTbl { get; set; }

        #region Evaluation 
        public DbSet<EvalCompetencyModel> EvalCompetencies { get; set; }
        public DbSet<EvalQuestionModel> EvalQuestions { get; set; }
        public DbSet<EvalTemplateModel> EvalTemplates { get; set; }
        public DbSet<EvalTemplateJobModel> EvalTemplateJobs { get; set; }
        public DbSet<EvalTemplateQuestionModel> EvalTemplateQuestions { get; set; }
        public DbSet<EvalTemplateRaterRuleModel> EvalTemplateRaterRules { get; set; }
        public DbSet<EvalCycleModel> EvalCycles { get; set; }
        public DbSet<EvalParticipantModel> EvalParticipants { get; set; }
        public DbSet<EvalAssignmentModel> EvalAssignments { get; set; }
        public DbSet<EvalAnswerModel> EvalAnswers { get; set; }
        #endregion

        #region Recruitment Tables
        public DbSet<ManpowerPlanModel> ManpowerPlans { get; set; }
        public DbSet<ManpowerPlanLineModel> ManpowerPlanLines { get; set; }
        public DbSet<JobRequisitionModel> JobRequisitions { get; set; }
        public DbSet<JobOpeningModel> JobOpenings { get; set; }
        public DbSet<JobOpeningChannelModel> JobOpeningChannels { get; set; }
        public DbSet<CandidateModel> Candidates { get; set; }
        public DbSet<CandidateEducationModel> CandidateEducations { get; set; }
        public DbSet<CandidateExperienceModel> CandidateExperiences { get; set; }
        public DbSet<CandidateSkillModel> CandidateSkills { get; set; }
        public DbSet<JobApplicationModel> JobApplications { get; set; }
        public DbSet<JobApplicationNoteModel> JobApplicationNotes { get; set; }
        public DbSet<RecruitmentFileModel> RecruitmentFiles { get; set; }
        public DbSet<RecruitmentAuditModel> RecruitmentAudit { get; set; }
        public DbSet<RecruitmentSequenceModel> RecruitmentSequences { get; set; }
        public DbSet<CandidateLoginCodeModel> CandidateLoginCodes { get; set; }
        // batch 2
        public DbSet<ScreeningTemplateModel> ScreeningTemplates { get; set; }
        public DbSet<ScreeningCriterionModel> ScreeningCriteria { get; set; }
        public DbSet<ApplicationScreeningModel> ApplicationScreenings { get; set; }
        public DbSet<ApplicationScreeningScoreModel> ApplicationScreeningScores { get; set; }
        public DbSet<InterviewModel> Interviews { get; set; }
        public DbSet<InterviewPanelMemberModel> InterviewPanelMembers { get; set; }
        public DbSet<InterviewEvaluationModel> InterviewEvaluations { get; set; }
        public DbSet<AssessmentModel> Assessments { get; set; }
        public DbSet<HiringRecommendationModel> HiringRecommendations { get; set; }
        public DbSet<HiringRecommendationBackupModel> HiringRecommendationBackups { get; set; }
        public DbSet<OfferTemplateModel> OfferTemplates { get; set; }
        public DbSet<JobOfferModel> JobOffers { get; set; }
        public DbSet<JobOfferVersionModel> JobOfferVersions { get; set; }

        // batch 3
        public DbSet<PreEmploymentTemplateModel> PreEmploymentTemplates { get; set; }
        public DbSet<PreEmploymentTemplateItemModel> PreEmploymentTemplateItems { get; set; }
        public DbSet<PreEmploymentItemModel> PreEmploymentItems { get; set; }
        public DbSet<HiringRecordModel> HiringRecords { get; set; }
        public DbSet<RecruitmentSalaryLineModel> RecruitmentSalaryLines { get; set; }
        public DbSet<HiringSyncLogModel> HiringSyncLogs { get; set; }
        public DbSet<OnboardingTaskTemplateModel> OnboardingTaskTemplates { get; set; }
        public DbSet<OnboardingPartyAssigneeModel> OnboardingPartyAssignees { get; set; }
        public DbSet<OnboardingPlanModel> OnboardingPlans { get; set; }
        public DbSet<OnboardingTaskModel> OnboardingTasks { get; set; }
        public DbSet<CandidateTagModel> CandidateTags { get; set; }
        public DbSet<CandidateContactLogModel> CandidateContactLogs { get; set; }
        public DbSet<RecruitmentMessageTemplateModel> RecruitmentMessageTemplates { get; set; }



        #endregion


        #endregion

        public DbSet<AssetModel> AssetModel { get; set; }
        public DbSet<AssetChangeRequestModel> AssetChangeRequests { get; set; }
        public DbSet<LoqaHR.Access.Models.Integration.ErpOutboxModel> ErpOutbox { get; set; }
        

        public int GetUserID()
        {
            try
            {
                var userID = httpContext.HttpContext.User.Claims.FirstOrDefault(x => x.Type == "id")?.Value ?? string.Empty;
                return Convert.ToInt32(userID);
            }
            catch
            {
                return 0;
            }
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<ApplicationSetting>().HasIndex(b => b.Key);


            builder.Entity<WorkflowStep>()
               .HasOne(s => s.WorkflowType)
               .WithMany(w => w.Steps)
               .HasForeignKey(s => s.WorkflowTypeId)
               .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<WorkflowInstance>()
                .HasOne(i => i.WorkflowType)
                .WithMany()
                .HasForeignKey(i => i.WorkflowTypeId)
                .OnDelete(DeleteBehavior.Restrict);


            builder.Entity<WorkflowInstance>()
              .HasMany(w => w.Steps)
              .WithOne(s => s.WorkflowInstance)
              .HasForeignKey(s => s.WorkflowInstanceId)
              .OnDelete(DeleteBehavior.Cascade);



            builder.Entity<WorkflowStepInstance>()
                .HasOne(s => s.WorkflowInstance)
                .WithMany(i => i.Steps)
                .HasForeignKey(s => s.WorkflowInstanceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<WorkflowStepInstance>()
                .HasOne(s => s.Step)
                .WithMany()
                .HasForeignKey(s => s.StepId)
                .OnDelete(DeleteBehavior.Restrict);

            /*builder.Entity<AppUser>()
                   .HasMany(u => u.Branches)
                   .WithMany(b => b.User)
                   .UsingEntity(j => j.ToTable("UserBranches")); // Set table name if you want
            */
            builder.Entity<UserBranchsModel>(entity =>
            {
                entity.ToTable("UserBranches");

                entity.HasKey(x => new { x.UserId, x.BranchId });

                entity.HasOne(x => x.User)
                      .WithMany(x => x.UserBranches)
                      .HasForeignKey(x => x.UserId);

                entity.HasOne(x => x.Branch)
                      .WithMany(x => x.UserBranches)
                      .HasForeignKey(x => x.BranchId);

                entity.Property(x => x.CreatedAt)
                      .HasDefaultValueSql("GETDATE()");
            });


            builder.Entity<AttendanceModel>()
                    .HasOne(e => e.Employee) // reference
                    .WithMany(e => e.Attendances) // collection
                    .OnDelete(DeleteBehavior.NoAction);

            builder.Entity<SettingsModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<ExpenseTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<ExpenseRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<DocumentTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<DocumentRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<AttendanceModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<TrackingModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<VisitModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<LeaveTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<PermissionTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);


            builder.Entity<TimeKeeperModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<SalaryCertificateModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<LetterTypeModel>()
               .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<PermissionRequestModel>()
               .HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<LeaveRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);


            builder.Entity<HRMWorkerCertificateModel>()
               .HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<HRMCertificateTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);



            builder.Entity<LoanTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<LoanRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);


            builder.Entity<ResignationTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<ResignationRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<HRMWorkerEducationModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<HRMEducationLevelModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);



            builder.Entity<HRMWorkerSkillsModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<RatingLevelModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<HRMSkillsModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);


            builder.Entity<AttendanceRule>()
                .HasQueryFilter(x => x.TenantId == tenantId);



            builder.Entity<HRMWorkerCoursesModel>()
                    .HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<HRMCoursesModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);


            builder.Entity<TrainingTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<TrainingRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<VisaExitRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<RelativesRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<TravelTypeModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<TravelRequestModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<AnnouncementModel>()
              .HasQueryFilter(x => x.TenantId == tenantId);


            builder.Entity<NotificationModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<ScheduleModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<AppUser>().HasQueryFilter(x => (x.TenantId == tenantId || tenantId == null)); //&& x.Status == UserStatus.Active); 

            builder.Entity<ScheduleLinesModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<ClientModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            //builder.Entity<ResetPasswordModel>()
            //  .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<TeamModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<ChatStatusModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<ChatModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<UserDeviceModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<HolidayModel>()
                .HasQueryFilter(x => x.TenantId == tenantId);


            builder.Entity<CustomerReceipts>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<MethodOfPayment>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<LeaveTracker>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<LeaveJour>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<LeaveJourLines>()
                .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<TodoModel>()
               .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<BankInstallationModel>()
             .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<VisaExitRequestModel>()
               .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<ClearanceRequestModel>()
               .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<WorkerBankModel>()
               .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<TransferWorkerModel>()
              .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<EmailConfigModel>()
              .HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<AssetModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AssetChangeRequestModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<LoqaHR.Access.Models.Integration.ErpOutboxModel>().HasQueryFilter(x => x.TenantId == tenantId);
            

            builder.Entity<WorkflowInstance>().HasQueryFilter(x => (int?)x.TenantId == tenantId);

            builder.Entity<WorkflowType>().HasQueryFilter(x => (int?)x.TenantId == tenantId);

            builder.Entity<WorkflowStepInstance>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<WorkflowStep>().HasQueryFilter(x => (int?)x.TenantId == tenantId);

              



            builder.Entity<HR_SalaryModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<SalaryReportModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<BranchModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<UserBranchsModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<HRMWorkerExperienceModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<ApplicationSetting>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<DimensionModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<PushTokenModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);



            #region Workflow
            builder.Entity<WorkflowDelegation>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<WorkflowDelegation>().HasIndex(x => new { x.DelegateUserId, x.IsActive, x.FromDate, x.ToDate });
            builder.Entity<WorkflowDelegation>().HasIndex(x => new { x.DelegatorUserId, x.IsActive });
            builder.Entity<WorkflowStepInstance>().HasIndex(x => new { x.Status, x.AssignedToUserId });
            builder.Entity<WorkflowStepInstance>().HasIndex(x => new { x.Status, x.AssignedRole });
            #endregion

            #region Recruitment QueryFilter
            // 3) OnModelCreating - next to the other HasQueryFilter lines,
            //    BEFORE the foreach that sets DeleteBehavior on all foreign keys.

            // --- Recruitment: tenant filters (same pattern as the existing tables) ---
            builder.Entity<ManpowerPlanModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<ManpowerPlanLineModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<JobRequisitionModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<JobOpeningModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<JobOpeningChannelModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<CandidateModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<CandidateEducationModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<CandidateExperienceModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<CandidateSkillModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<JobApplicationModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<JobApplicationNoteModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<RecruitmentFileModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<RecruitmentAuditModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<RecruitmentSequenceModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<CandidateLoginCodeModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            // batch 2
            builder.Entity<ScreeningTemplateModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<ScreeningCriterionModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<ApplicationScreeningModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<ApplicationScreeningScoreModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<InterviewModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<InterviewPanelMemberModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<InterviewEvaluationModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<AssessmentModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<HiringRecommendationModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<HiringRecommendationBackupModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<OfferTemplateModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<JobOfferModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<JobOfferVersionModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);

            #endregion
            #region Recruitment relations

            // --- Recruitment: relations ---
            builder.Entity<ManpowerPlanLineModel>().HasOne(x => x.Plan).WithMany(x => x.Lines).HasForeignKey(x => x.PlanId);
            builder.Entity<JobOpeningModel>().HasOne(x => x.Requisition).WithMany().HasForeignKey(x => x.RequisitionId);
            builder.Entity<JobOpeningChannelModel>().HasOne(x => x.JobOpening).WithMany(x => x.Channels).HasForeignKey(x => x.JobOpeningId);
            builder.Entity<CandidateEducationModel>().HasOne(x => x.Candidate).WithMany(x => x.Educations).HasForeignKey(x => x.CandidateId);
            builder.Entity<CandidateExperienceModel>().HasOne(x => x.Candidate).WithMany(x => x.Experiences).HasForeignKey(x => x.CandidateId);
            builder.Entity<CandidateSkillModel>().HasOne(x => x.Candidate).WithMany(x => x.Skills).HasForeignKey(x => x.CandidateId);
            builder.Entity<JobApplicationModel>().HasOne(x => x.Candidate).WithMany(x => x.Applications).HasForeignKey(x => x.CandidateId);
            builder.Entity<JobApplicationModel>().HasOne(x => x.JobOpening).WithMany().HasForeignKey(x => x.JobOpeningId);
            builder.Entity<JobApplicationNoteModel>().HasOne(x => x.Application).WithMany(x => x.Notes).HasForeignKey(x => x.ApplicationId);
            // batch 2
            builder.Entity<ScreeningCriterionModel>().HasOne(x => x.Template).WithMany(x => x.Criteria).HasForeignKey(x => x.TemplateId);
            builder.Entity<ApplicationScreeningModel>().HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId);
            builder.Entity<ApplicationScreeningScoreModel>().HasOne(x => x.Screening).WithMany(x => x.Scores).HasForeignKey(x => x.ScreeningId);
            builder.Entity<InterviewModel>().HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId);
            builder.Entity<InterviewPanelMemberModel>().HasOne(x => x.Interview).WithMany(x => x.Panel).HasForeignKey(x => x.InterviewId);
            builder.Entity<InterviewEvaluationModel>().HasOne(x => x.Interview).WithMany(x => x.Evaluations).HasForeignKey(x => x.InterviewId);
            builder.Entity<AssessmentModel>().HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId);
            builder.Entity<HiringRecommendationModel>().HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId);
            builder.Entity<HiringRecommendationBackupModel>().HasOne(x => x.Recommendation).WithMany(x => x.Backups).HasForeignKey(x => x.RecommendationId);
            builder.Entity<JobOfferModel>().HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId);
            builder.Entity<JobOfferVersionModel>().HasOne(x => x.Offer).WithMany(x => x.Versions).HasForeignKey(x => x.OfferId);


            // batch 3
            builder.Entity<PreEmploymentTemplateItemModel>().HasOne(x => x.Template).WithMany(x => x.Items).HasForeignKey(x => x.TemplateId);
            builder.Entity<PreEmploymentItemModel>().HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId);
            builder.Entity<HiringRecordModel>().HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId);
            builder.Entity<HiringSyncLogModel>().HasOne(x => x.HiringRecord).WithMany().HasForeignKey(x => x.HiringRecordId);
            builder.Entity<OnboardingPlanModel>().HasOne(x => x.HiringRecord).WithMany().HasForeignKey(x => x.HiringRecordId);
            builder.Entity<OnboardingTaskModel>().HasOne(x => x.Plan).WithMany(x => x.Tasks).HasForeignKey(x => x.PlanId);
            builder.Entity<CandidateTagModel>().HasOne(x => x.Candidate).WithMany().HasForeignKey(x => x.CandidateId);
            builder.Entity<CandidateContactLogModel>().HasOne(x => x.Candidate).WithMany().HasForeignKey(x => x.CandidateId);

            #endregion

            #region Recruitment Indexs

            // --- Recruitment: unique rules + indexes ---
            builder.Entity<ManpowerPlanModel>().HasIndex(x => new { x.TenantId, x.PlanNumber }).IsUnique();
            builder.Entity<ManpowerPlanLineModel>().HasIndex(x => new { x.PlanId, x.DepartmentCode, x.JobTitle });
            builder.Entity<JobRequisitionModel>().HasIndex(x => new { x.TenantId, x.RequisitionNumber }).IsUnique();
            builder.Entity<JobRequisitionModel>().HasIndex(x => new { x.TenantId, x.Status, x.CreatedAt });
            builder.Entity<JobRequisitionModel>().HasIndex(x => new { x.TenantId, x.DepartmentCode, x.JobTitle, x.Status });
            builder.Entity<JobRequisitionModel>().HasIndex(x => new { x.HiringManagerId, x.Status });
            builder.Entity<JobRequisitionModel>().HasIndex(x => x.ReplacedEmployeeId);
            builder.Entity<JobOpeningModel>().HasIndex(x => new { x.TenantId, x.ReferenceNumber }).IsUnique();
            builder.Entity<JobOpeningModel>().HasIndex(x => new { x.TenantId, x.Status, x.IsPublic, x.CloseDate });
            builder.Entity<JobOpeningModel>().HasIndex(x => new { x.RecruiterId, x.Status });
            builder.Entity<JobOpeningModel>().HasIndex(x => new { x.HiringManagerId, x.Status });
            builder.Entity<CandidateModel>().HasIndex(x => new { x.TenantId, x.Email }).IsUnique();       // one profile per person (BR-06)
            builder.Entity<CandidateModel>().HasIndex(x => new { x.TenantId, x.Mobile });                  // duplicate detection
            builder.Entity<CandidateModel>().HasIndex(x => new { x.TenantId, x.CandidateNumber }).IsUnique();
            builder.Entity<JobApplicationModel>().HasIndex(x => new { x.JobOpeningId, x.CandidateId }).IsUnique(); // BR-05
            builder.Entity<JobApplicationModel>().HasIndex(x => new { x.TenantId, x.ApplicationNumber }).IsUnique();
            builder.Entity<JobApplicationModel>().HasIndex(x => new { x.JobOpeningId, x.Stage });
            builder.Entity<RecruitmentFileModel>().HasIndex(x => new { x.Entity, x.EntityId });
            builder.Entity<RecruitmentAuditModel>().HasIndex(x => new { x.Entity, x.EntityId, x.CreatedAt });
            builder.Entity<RecruitmentSequenceModel>().HasIndex(x => new { x.TenantId, x.Prefix, x.Year }).IsUnique();
            builder.Entity<CandidateLoginCodeModel>().HasIndex(x => new { x.TenantId, x.Email, x.CreatedAt });
            // batch 2
            builder.Entity<ApplicationScreeningModel>().HasIndex(x => x.ApplicationId).IsUnique();                         // one screening per application
            builder.Entity<InterviewModel>().HasIndex(x => new { x.ApplicationId, x.ScheduledAt });
            builder.Entity<InterviewModel>().HasIndex(x => new { x.TenantId, x.Status, x.ScheduledAt });
            builder.Entity<InterviewPanelMemberModel>().HasIndex(x => new { x.InterviewId, x.UserId }).IsUnique();
            builder.Entity<InterviewPanelMemberModel>().HasIndex(x => x.UserId);                                         // "my interviews"
            builder.Entity<InterviewEvaluationModel>().HasIndex(x => new { x.InterviewId, x.EvaluatorId }).IsUnique();   // one evaluation per member
            builder.Entity<HiringRecommendationModel>().HasIndex(x => new { x.TenantId, x.RecommendationNumber }).IsUnique();
            builder.Entity<HiringRecommendationModel>().HasIndex(x => new { x.JobOpeningId, x.Status });
            builder.Entity<JobOfferModel>().HasIndex(x => new { x.TenantId, x.OfferNumber }).IsUnique();
            builder.Entity<JobOfferModel>().HasIndex(x => new { x.TenantId, x.Status });
            builder.Entity<JobOfferModel>().HasIndex(x => x.CandidateId);
            builder.Entity<JobOfferVersionModel>().HasIndex(x => new { x.OfferId, x.VersionNo }).IsUnique();

            // batch 3
            builder.Entity<PreEmploymentItemModel>().HasIndex(x => new { x.ApplicationId, x.Status });
            builder.Entity<PreEmploymentItemModel>().HasIndex(x => new { x.TenantId, x.Status, x.ExpiryDate });                 // expiry job
            builder.Entity<RecruitmentSalaryLineModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<RecruitmentSalaryLineModel>().HasOne(x => x.OfferVersion).WithMany().HasForeignKey(x => x.OfferVersionId).OnDelete(DeleteBehavior.ClientCascade);   // no DB cascade: two paths from applications
            builder.Entity<RecruitmentSalaryLineModel>().HasOne(x => x.HiringRecord).WithMany().HasForeignKey(x => x.HiringRecordId).OnDelete(DeleteBehavior.ClientCascade);
            builder.Entity<RecruitmentSalaryLineModel>().HasOne(x => x.SalaryCode).WithMany().HasForeignKey(x => x.SalaryCodeId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<RecruitmentSalaryLineModel>().HasIndex(x => x.OfferVersionId);
            builder.Entity<RecruitmentSalaryLineModel>().HasIndex(x => x.HiringRecordId);
            builder.Entity<HiringRecordModel>().HasIndex(x => x.ApplicationId).IsUnique();                                       // one hire per application
            builder.Entity<HiringRecordModel>().HasIndex(x => x.IdempotencyKey).IsUnique();                                      // BR-13
            builder.Entity<HiringRecordModel>().HasIndex(x => new { x.TenantId, x.HireNumber }).IsUnique();
            builder.Entity<HiringRecordModel>().HasIndex(x => new { x.TenantId, x.Status, x.NextAttemptAt });                    // ERP queue
            builder.Entity<HiringRecordModel>().HasIndex(x => new { x.TenantId, x.NationalId });                                 // duplicate check
            builder.Entity<HiringSyncLogModel>().HasIndex(x => new { x.HiringRecordId, x.CreatedAt });
            builder.Entity<OnboardingPartyAssigneeModel>().HasIndex(x => new { x.TenantId, x.Party, x.BranchId });
            builder.Entity<OnboardingPlanModel>().HasIndex(x => x.HiringRecordId).IsUnique();
            builder.Entity<OnboardingPlanModel>().HasIndex(x => new { x.TenantId, x.Status });
            builder.Entity<OnboardingTaskModel>().HasIndex(x => new { x.AssigneeId, x.Status, x.DueDate });                      // "my tasks"
            builder.Entity<OnboardingTaskModel>().HasIndex(x => new { x.TenantId, x.Status, x.DueDate });                        // overdue job
            builder.Entity<CandidateTagModel>().HasIndex(x => new { x.CandidateId, x.Tag }).IsUnique();
            builder.Entity<CandidateTagModel>().HasIndex(x => new { x.TenantId, x.Tag });
            builder.Entity<CandidateContactLogModel>().HasIndex(x => new { x.CandidateId, x.ContactedAt });
            builder.Entity<RecruitmentMessageTemplateModel>().HasIndex(x => new { x.TenantId, x.EventKey }).IsUnique();

            #endregion
            builder.Entity<AssetModel>().HasIndex(x => new { x.TenantId, x.AssetId }).IsUnique();

            builder.Entity<AssetModel>().HasIndex(x => new { x.DepartmentCode, x.BusinessUnitCode });
            builder.Entity<AssetModel>().HasIndex(x => new { x.TenantId, x.WorkerCode });
            builder.Entity<AssetChangeRequestModel>().HasOne(x => x.Asset).WithMany().HasForeignKey(x => x.AssetModelId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<AssetChangeRequestModel>().HasIndex(x => new { x.AssetModelId, x.Status });
            builder.Entity<LoqaHR.Access.Models.Integration.ErpOutboxModel>().HasIndex(x => new { x.TenantId, x.TargetEntity, x.EntityId }).IsUnique();
            builder.Entity<LoqaHR.Access.Models.Integration.ErpOutboxModel>().HasIndex(x => new { x.Status, x.NextAttemptAt });
            #region Tables Index
            builder.Entity<AppUser>().Property(x => x.PhoneNumber).HasMaxLength(20); // login: UserName / Email / UniqueId / PhoneNumber
            builder.Entity<WorkflowInstance>().Property(x => x.TargetEntity).HasMaxLength(120); // workflow lookup of every request (TargetEntity + TargetEntityId)
            builder.Entity<WorkflowType>().Property(x => x.TargetEntity).HasMaxLength(120); // start of every workflow
            builder.Entity<RefreshTokenModel>().Property(x => x.RefreshToken).HasMaxLength(128); // refresh token lookup (today a Guid = 36 chars)

            builder.Entity<AppUser>().HasIndex(x => new { x.TenantId, x.Status });  // global query filter on every AppUser query (TenantId + Status = 0)
            builder.Entity<AppUser>().HasIndex(x => x.UniqueId);  // login + search by employee code
            builder.Entity<AppUser>().HasIndex(x => x.Email);  // login compares Email (the Identity index is on NormalizedEmail)
            builder.Entity<AppUser>().HasIndex(x => x.PhoneNumber);  // login / reset password by phone
            builder.Entity<RefreshTokenModel>().HasIndex(x => x.RefreshToken).IsUnique();  // GetRefreshTokenAsync on every token refresh
            builder.Entity<ResetPasswordModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // OTP of today for a user
            builder.Entity<UserDeviceModel>().HasIndex(x => x.DeviceId);  // device lookup
            builder.Entity<WorkflowType>().HasIndex(x => new { x.TargetEntity, x.IsActive });  // StartWorkflowAsync: active type of a request kind
            builder.Entity<WorkflowInstance>().HasIndex(x => new { x.TargetEntity, x.TargetEntityId }).IncludeProperties(x => new { x.Status, x.WorkflowTypeId });  // workflow of a request (every request list / details page)
            builder.Entity<WorkflowStep>().HasIndex(x => new { x.WorkflowTypeId, x.Version, x.StepOrder });  // steps of the active version, ordered
            builder.Entity<AttendanceModel>().HasIndex(x => new { x.EmployeeId, x.CheckInTime }).IsDescending(false, true).IncludeProperties(x => new { x.CheckOutTime, x.Status });  // today / month attendance of an employee
            builder.Entity<AttendanceModel>().HasIndex(x => new { x.EmployeeId, x.CreatedAt }).IsDescending(false, true);  // queries on CreatedAt (after rewriting .Date to a range)
            builder.Entity<AttendanceModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR attendance reports by day
            builder.Entity<TrackingModel>().HasIndex(x => new { x.EmployeeId, x.CreatedAt }).IsDescending(false, true);  // tracking history of an employee
            builder.Entity<TrackingModel>().HasIndex(x => new { x.AttendanceId, x.Type });  // punches of an attendance
            builder.Entity<ScheduleModel>().HasIndex(x => new { x.EmployeeId, x.FromDate, x.ToDate });  // active schedule of an employee
            builder.Entity<ScheduleLinesModel>().HasIndex(x => new { x.ScheduleId, x.DayOfWeekID });  // shift of a weekday
            builder.Entity<HolidayModel>().HasIndex(x => new { x.TenantId, x.Date });  // holidays inside a leave period
            builder.Entity<LeaveRequestModel>().HasIndex(x => new { x.UserId, x.FromDate }).IsDescending(false, true).IncludeProperties(x => new { x.ToDate, x.Status, x.LeaveTypeId });  // my leaves (ordered by FromDate) + overlap check
            builder.Entity<LeaveRequestModel>().HasIndex(x => new { x.TenantId, x.FromDate }).IsDescending(false, true);  // HR list ordered by FromDate
            builder.Entity<LeaveTracker>().HasIndex(x => new { x.UserId, x.LeaveTypeId, x.TransDate }).IncludeProperties(x => new { x.Days, x.IsOpeningBalance });  // leave balance
            builder.Entity<NotificationModel>().HasIndex(x => new { x.ToUserId, x.IsViewed, x.CreatedAt }).IsDescending(false, false, true);  // my notifications / unread count
            builder.Entity<LeaveRequestModel>().HasIndex(x => x.IsIntegrated).HasFilter("[IsIntegrated] = 0");  // ERP sync job
            builder.Entity<TravelRequestModel>().HasIndex(x => new { x.IsIntegrated, x.Status }).HasFilter("[IsIntegrated] = 0");  // ERP sync job
            builder.Entity<BankInstallationModel>().HasIndex(x => new { x.IsIntegrated, x.WorkflowState }).HasFilter("[IsIntegrated] = 0");  // ERP sync job
            builder.Entity<ClearanceRequestModel>().HasIndex(x => new { x.IsIntegrated, x.WorkflowState }).HasFilter("[IsIntegrated] = 0");  // ERP sync job
            builder.Entity<SalaryCertificateModel>().HasIndex(x => x.Integrated).HasFilter("[Integrated] = 0");  // ERP sync job
            builder.Entity<SalaryReportModel>().HasIndex(x => x.IsIntegrated).HasFilter("[IsIntegrated] = 0");  // ERP sync job
            builder.Entity<HR_SalaryModel>().HasIndex(x => new { x.WorkerCodeID, x.SalaryCodeID });  // salary of an employee
            builder.Entity<BranchModel>().HasIndex(x => x.ERPCode);  // branch by ERP code
            builder.Entity<ApplicationSetting>().HasIndex(x => new { x.TenantId, x.Key });  // setting of the tenant (replaces the Key-only index)
            builder.Entity<PermissionRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<PermissionRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<TrainingRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<TrainingRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<TravelRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<TravelRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<ResignationRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<ResignationRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<ClearanceRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<ClearanceRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<VisaExitRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<VisaExitRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<LoanRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<LoanRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<ExpenseRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<ExpenseRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<BankInstallationModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<BankInstallationModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<RelativesRequestModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<RelativesRequestModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<TransferWorkerModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<TransferWorkerModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<SalaryCertificateModel>().HasIndex(x => new { x.UserId, x.CreatedAt }).IsDescending(false, true);  // my requests (newest first)
            builder.Entity<SalaryCertificateModel>().HasIndex(x => new { x.TenantId, x.CreatedAt }).IsDescending(false, true);  // HR list of the tenant (newest first)
            builder.Entity<DocumentRequestModel>().HasIndex(x => new { x.RequestedBy, x.CreatedAt }).IsDescending(false, true);  // my document requests
            #endregion
            #region Evaluation 
            builder.Entity<EvalCompetencyModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalQuestionModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalTemplateModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalTemplateJobModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalTemplateQuestionModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalTemplateRaterRuleModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalCycleModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalParticipantModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalAssignmentModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<EvalAnswerModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            // batch 3
            builder.Entity<PreEmploymentTemplateModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<PreEmploymentTemplateItemModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<PreEmploymentItemModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<HiringRecordModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<HiringSyncLogModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<OnboardingTaskTemplateModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<OnboardingPartyAssigneeModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<OnboardingPlanModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<OnboardingTaskModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<CandidateTagModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<CandidateContactLogModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            builder.Entity<RecruitmentMessageTemplateModel>().HasQueryFilter(x => (int?)x.TenantId == tenantId);
            #endregion

            builder.Entity<EvalQuestionModel>() .HasOne(x => x.Competency).WithMany(x => x.Questions).HasForeignKey(x => x.CompetencyId);

            builder.Entity<EvalTemplateJobModel>()
                .HasOne(x => x.Template).WithMany(x => x.Jobs).HasForeignKey(x => x.TemplateId);
            builder.Entity<EvalTemplateJobModel>().HasIndex(x => new { x.TenantId, x.JobName });

            builder.Entity<EvalTemplateQuestionModel>()
                .HasOne(x => x.Template).WithMany(x => x.Questions).HasForeignKey(x => x.TemplateId);
            builder.Entity<EvalTemplateQuestionModel>().HasIndex(x => new { x.TemplateId, x.QuestionId }).IsUnique();

            builder.Entity<EvalTemplateRaterRuleModel>()
                .HasOne(x => x.Template).WithMany(x => x.RaterRules).HasForeignKey(x => x.TemplateId);

            builder.Entity<EvalParticipantModel>()
                .HasOne(x => x.Cycle).WithMany(x => x.Participants).HasForeignKey(x => x.CycleId);
            builder.Entity<EvalParticipantModel>().HasIndex(x => new { x.CycleId, x.EmployeeId }).IsUnique();

            builder.Entity<EvalAssignmentModel>()
                .HasOne(x => x.Participant).WithMany(x => x.Assignments).HasForeignKey(x => x.ParticipantId);
            builder.Entity<EvalAssignmentModel>().HasIndex(x => new { x.ParticipantId, x.RaterId }).IsUnique();
            builder.Entity<EvalAssignmentModel>().HasIndex(x => new { x.RaterId, x.Status });

            builder.Entity<EvalAnswerModel>()
                .HasOne(x => x.Assignment).WithMany(x => x.Answers).HasForeignKey(x => x.AssignmentId);
            builder.Entity<EvalAnswerModel>().HasIndex(x => new { x.AssignmentId, x.QuestionId }).IsUnique();

            builder.Entity<TenantSubscriptionModel>()
                .HasOne(x => x.Plan)
                .WithMany(x => x.TenantSubscriptions)
                .OnDelete(DeleteBehavior.Restrict);
            foreach (var relationship in builder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            {
                relationship.DeleteBehavior = DeleteBehavior.NoAction;
            }

            // ---- Organization structure (codes unique per company)
            builder.Entity<DepartmentModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<DepartmentModel>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            builder.Entity<DepartmentModel>().HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId).OnDelete(DeleteBehavior.NoAction);
            builder.Entity<DepartmentModel>().HasOne(x => x.BusinessUnit).WithMany().HasForeignKey(x => x.BusinessUnitId).OnDelete(DeleteBehavior.NoAction);
            builder.Entity<BusinessUnitModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<BusinessUnitModel>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            builder.Entity<JobPositionModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<JobPositionModel>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            builder.Entity<JobPositionModel>().HasOne(x => x.Department).WithMany().HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.NoAction);
            builder.Entity<JobPositionModel>().HasOne(x => x.ReportsTo).WithMany().HasForeignKey(x => x.ReportsToId).OnDelete(DeleteBehavior.NoAction);

            // ---- Audit trail: a company sees its own rows
            builder.Entity<AuditLogEntry>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AuditLogEntry>().HasIndex(x => new { x.TenantId, x.CreatedAt });
            builder.Entity<AuditLogEntry>().HasIndex(x => new { x.EntityName, x.EntityId });
            builder.Entity<AuditLogEntry>().HasIndex(x => x.UserId);

            // ---- Time & attendance (phase 1)
            builder.Entity<AttendanceCorrectionRequestModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AttendanceCorrectionRequestModel>().HasIndex(x => new { x.UserId, x.AttendanceDate });
            builder.Entity<AttendanceCorrectionRequestModel>().HasOne(x => x.AppliedAttendance).WithMany().HasForeignKey(x => x.AppliedAttendanceId).OnDelete(DeleteBehavior.NoAction);
            builder.Entity<OvertimeRequestModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<OvertimeRequestModel>().HasIndex(x => new { x.UserId, x.WorkDate });
            builder.Entity<TimesheetPeriodModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<TimesheetPeriodModel>().HasIndex(x => new { x.TenantId, x.UserId, x.Year, x.Month }).IsUnique();

            // attendance deductions / additions to payroll
            builder.Entity<AttendancePayCodeModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AttendancePayCodeModel>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            builder.Entity<AttendancePayCodeLineModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AttendancePayCodeLineModel>().HasOne(x => x.PayCode).WithMany(p => p.Lines).HasForeignKey(x => x.PayCodeId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<AttendancePayCodeLineModel>().HasOne(x => x.SalaryCode).WithMany().HasForeignKey(x => x.SalaryCodeId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<AttendancePayCodeLineModel>().HasIndex(x => new { x.PayCodeId, x.SalaryCodeId }).IsUnique();
            builder.Entity<AttendancePayRuleModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AttendancePayRuleModel>().HasOne(x => x.PayCode).WithMany().HasForeignKey(x => x.PayCodeId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<AttendancePayRuleModel>().HasIndex(x => new { x.TenantId, x.EventType, x.IsActive });
            builder.Entity<AttendancePayRuleStepModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AttendancePayRuleStepModel>().HasOne(x => x.Rule).WithMany(r => r.Steps).HasForeignKey(x => x.RuleId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<AttendancePayRuleStepModel>().HasIndex(x => new { x.RuleId, x.Occurrence }).IsUnique();
            builder.Entity<AttendancePayrollRunModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AttendancePayrollRunModel>().HasIndex(x => new { x.TenantId, x.Year, x.Month }).IsUnique();
            builder.Entity<AttendancePayrollLineModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AttendancePayrollLineModel>().HasOne(x => x.Run).WithMany(r => r.Lines).HasForeignKey(x => x.RunId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<AttendancePayrollLineModel>().HasOne(x => x.PayCode).WithMany().HasForeignKey(x => x.PayCodeId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<AttendancePayrollLineModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
            builder.Entity<AttendancePayrollLineModel>().HasIndex(x => new { x.RunId, x.UserId, x.PayCodeId }).IsUnique();
            builder.Entity<AttendancePayrollEventModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AttendancePayrollEventModel>().HasOne(x => x.Line).WithMany(l => l.Events).HasForeignKey(x => x.LineId).OnDelete(DeleteBehavior.Cascade);

            // shift rotations
            builder.Entity<ShiftTemplateModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ShiftRotationModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ShiftRotationDayModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ShiftAssignmentModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ShiftRotationDayModel>().HasOne(x => x.Rotation).WithMany(r => r.Days).HasForeignKey(x => x.RotationId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ShiftRotationDayModel>().HasOne(x => x.ShiftTemplate).WithMany().HasForeignKey(x => x.ShiftTemplateId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ShiftRotationDayModel>().HasIndex(x => new { x.RotationId, x.DayIndex }).IsUnique();
            builder.Entity<ShiftAssignmentModel>().HasOne(x => x.Rotation).WithMany().HasForeignKey(x => x.RotationId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ShiftAssignmentModel>().HasIndex(x => new { x.UserId, x.StartDate });
            builder.Entity<ScheduleModel>().HasIndex(x => x.ShiftAssignmentId);
            builder.Entity<WorkflowStepInstance>().HasIndex(x => new { x.Status, x.DueAt });

            // employee lifecycle
            builder.Entity<EmployeeDocumentTypeModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<EmployeeDocumentModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<EmployeeContractModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ProbationCriterionModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ProbationModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ProbationEvaluationModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ProbationScoreModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<EmployeeDocumentModel>().HasOne(x => x.DocumentType).WithMany().HasForeignKey(x => x.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<EmployeeDocumentModel>().HasIndex(x => new { x.UserId, x.DocumentTypeId });
            builder.Entity<EmployeeDocumentModel>().HasIndex(x => x.ExpiryDate);
            builder.Entity<EmployeeContractModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<EmployeeContractModel>().HasIndex(x => x.EndDate);
            builder.Entity<SalaryCodeModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<SalaryCodeModel>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            builder.Entity<EmployeeContractSalaryLineModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<EmployeeContractSalaryLineModel>().HasOne(x => x.Contract).WithMany(c => c.SalaryLines).HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<EmployeeContractSalaryLineModel>().HasOne(x => x.SalaryCode).WithMany().HasForeignKey(x => x.SalaryCodeId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<EmployeeContractSalaryLineModel>().HasIndex(x => new { x.ContractId, x.SalaryCodeId }).IsUnique();
            builder.Entity<ProbationModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<ProbationEvaluationModel>().HasOne(x => x.Probation).WithMany(p => p.Evaluations).HasForeignKey(x => x.ProbationId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ProbationScoreModel>().HasOne(x => x.Evaluation).WithMany(e => e.Scores).HasForeignKey(x => x.EvaluationId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<EmployeeActionRequestModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ExitInterviewModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<HandoverTaskModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ProvisioningRequestModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ProvisioningItemModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<EmployeeActionRequestModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<EmployeeActionRequestModel>().HasIndex(x => new { x.Status, x.AppliedAt, x.EffectiveDate });
            builder.Entity<ExitInterviewModel>().HasIndex(x => new { x.Source, x.SourceId }).IsUnique();
            builder.Entity<HandoverTaskModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<ProvisioningItemModel>().HasOne(x => x.Request).WithMany(r => r.Items).HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ProvisioningItemModel>().HasIndex(x => new { x.Party, x.Status });

            // performance: competencies, goals, PIP, IDP (users: no cascade, a user is deactivated, not deleted)
            builder.Entity<CompetencyLevelModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<JobCompetencyModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<EmployeeCompetencyModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<GoalCycleModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<GoalPlanModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<GoalModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<GoalUpdateModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<CheckInModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<PipModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<PipObjectiveModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<PipReviewModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<IdpModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<IdpItemModel>().HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<CompetencyLevelModel>().HasOne(x => x.Competency).WithMany().HasForeignKey(x => x.CompetencyId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<CompetencyLevelModel>().HasIndex(x => new { x.CompetencyId, x.Level }).IsUnique();
            builder.Entity<JobCompetencyModel>().HasOne(x => x.JobPosition).WithMany().HasForeignKey(x => x.JobPositionId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<JobCompetencyModel>().HasOne(x => x.Competency).WithMany().HasForeignKey(x => x.CompetencyId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<JobCompetencyModel>().HasIndex(x => new { x.JobPositionId, x.CompetencyId }).IsUnique();
            builder.Entity<EmployeeCompetencyModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<EmployeeCompetencyModel>().HasOne(x => x.Competency).WithMany().HasForeignKey(x => x.CompetencyId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<EmployeeCompetencyModel>().HasIndex(x => new { x.UserId, x.CompetencyId }).IsUnique();

            builder.Entity<GoalCycleModel>().HasIndex(x => new { x.TenantId, x.Status });
            builder.Entity<GoalPlanModel>().HasOne(x => x.Cycle).WithMany().HasForeignKey(x => x.CycleId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<GoalPlanModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<GoalPlanModel>().HasIndex(x => new { x.CycleId, x.UserId }).IsUnique();
            builder.Entity<GoalPlanModel>().HasIndex(x => new { x.ManagerId, x.Status });
            builder.Entity<GoalModel>().HasOne(x => x.Cycle).WithMany().HasForeignKey(x => x.CycleId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<GoalModel>().HasOne(x => x.Plan).WithMany(p => p.Goals).HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<GoalModel>().HasOne(x => x.ParentGoal).WithMany().HasForeignKey(x => x.ParentGoalId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<GoalModel>().HasIndex(x => new { x.CycleId, x.Level });
            builder.Entity<GoalUpdateModel>().HasOne(x => x.Goal).WithMany(g => g.Updates).HasForeignKey(x => x.GoalId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<CheckInModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CheckInModel>().HasOne(x => x.Goal).WithMany().HasForeignKey(x => x.GoalId).OnDelete(DeleteBehavior.SetNull);
            builder.Entity<CheckInModel>().HasIndex(x => new { x.UserId, x.MeetingDate });
            builder.Entity<CheckInModel>().HasIndex(x => new { x.ManagerId, x.MeetingDate });

            builder.Entity<PipModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<PipModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<PipModel>().HasIndex(x => new { x.ManagerId, x.Status });
            builder.Entity<PipObjectiveModel>().HasOne(x => x.Pip).WithMany(p => p.Objectives).HasForeignKey(x => x.PipId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<PipReviewModel>().HasOne(x => x.Pip).WithMany(p => p.Reviews).HasForeignKey(x => x.PipId).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<IdpModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<IdpModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<IdpModel>().HasIndex(x => new { x.ManagerId, x.Status });
            builder.Entity<IdpItemModel>().HasOne(x => x.Idp).WithMany(p => p.Items).HasForeignKey(x => x.IdpId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<IdpItemModel>().HasOne(x => x.Competency).WithMany().HasForeignKey(x => x.CompetencyId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<IdpItemModel>().HasOne(x => x.Course).WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);

            // learning & development
            builder.Entity<CourseModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<CourseCompetencyModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<CourseSessionModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<EnrollmentModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<LearningRecordModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<LearningPlanModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<LearningPlanCourseModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<LearningPlanTargetModel>().HasQueryFilter(x => x.TenantId == tenantId);

            builder.Entity<CourseModel>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            builder.Entity<CourseModel>().HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.SetNull);
            builder.Entity<CourseCompetencyModel>().HasOne(x => x.Course).WithMany(c => c.Competencies).HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<CourseCompetencyModel>().HasOne(x => x.Competency).WithMany().HasForeignKey(x => x.CompetencyId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CourseCompetencyModel>().HasIndex(x => new { x.CourseId, x.CompetencyId }).IsUnique();
            builder.Entity<CourseSessionModel>().HasOne(x => x.Course).WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CourseSessionModel>().HasIndex(x => new { x.CourseId, x.StartDate });
            builder.Entity<EnrollmentModel>().HasOne(x => x.Course).WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<EnrollmentModel>().HasOne(x => x.Session).WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<EnrollmentModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<EnrollmentModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<EnrollmentModel>().HasIndex(x => new { x.SessionId, x.Status });
            builder.Entity<EnrollmentModel>().HasIndex(x => new { x.CourseId, x.Status });
            builder.Entity<LearningRecordModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<LearningRecordModel>().HasOne(x => x.Course).WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.SetNull);
            builder.Entity<LearningRecordModel>().HasIndex(x => new { x.UserId, x.CompletedOn });
            builder.Entity<LearningRecordModel>().HasIndex(x => x.EnrollmentId);
            builder.Entity<LearningRecordModel>().HasIndex(x => x.TrainingRequestId);
            builder.Entity<LearningPlanCourseModel>().HasOne(x => x.Plan).WithMany(p => p.Courses).HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<LearningPlanCourseModel>().HasOne(x => x.Course).WithMany().HasForeignKey(x => x.CourseId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<LearningPlanCourseModel>().HasIndex(x => new { x.PlanId, x.CourseId }).IsUnique();
            builder.Entity<LearningPlanTargetModel>().HasOne(x => x.Plan).WithMany(p => p.Targets).HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);

            // talent management
            builder.Entity<TalentReviewModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<TalentReviewEntryModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<CriticalPositionModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<SuccessorModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<CareerPathModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<TalentReviewEntryModel>().HasOne(x => x.Review).WithMany(r => r.Entries).HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<TalentReviewEntryModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<TalentReviewEntryModel>().HasIndex(x => new { x.ReviewId, x.UserId }).IsUnique();
            builder.Entity<TalentReviewEntryModel>().HasIndex(x => new { x.UserId, x.ReviewId });
            builder.Entity<TalentReviewEntryModel>().HasIndex(x => new { x.ManagerId, x.ReviewId });
            builder.Entity<CriticalPositionModel>().HasOne(x => x.JobPosition).WithMany().HasForeignKey(x => x.JobPositionId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CriticalPositionModel>().HasIndex(x => x.JobPositionId);
            builder.Entity<SuccessorModel>().HasOne(x => x.Position).WithMany(p => p.Successors).HasForeignKey(x => x.PositionId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<SuccessorModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<SuccessorModel>().HasIndex(x => new { x.PositionId, x.UserId }).IsUnique();
            builder.Entity<CareerPathModel>().HasOne(x => x.FromJobPosition).WithMany().HasForeignKey(x => x.FromJobPositionId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CareerPathModel>().HasOne(x => x.ToJobPosition).WithMany().HasForeignKey(x => x.ToJobPositionId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CareerPathModel>().HasIndex(x => new { x.FromJobPositionId, x.ToJobPositionId }).IsUnique();

            // employee relations
            builder.Entity<ViolationModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ViolationPenaltyStepModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErCaseModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErSessionModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErPenaltyModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErAppealModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErComplaintModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErPolicyModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErPolicyAckModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErPolicyReminderModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErLetterTemplateModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErLetterModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErSignatureModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ErSignCodeModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ViolationModel>().HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
            builder.Entity<ViolationPenaltyStepModel>().HasOne(x => x.Violation).WithMany(v => v.Steps).HasForeignKey(x => x.ViolationId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ViolationPenaltyStepModel>().HasIndex(x => new { x.ViolationId, x.Occurrence }).IsUnique();
            builder.Entity<ErCaseModel>().HasIndex(x => new { x.TenantId, x.CaseNumber }).IsUnique();
            builder.Entity<ErCaseModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<ErCaseModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ErCaseModel>().HasOne(x => x.Violation).WithMany().HasForeignKey(x => x.ViolationId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ErSessionModel>().HasOne(x => x.Case).WithMany(c => c.Sessions).HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ErPenaltyModel>().HasIndex(x => new { x.TenantId, x.PenaltyNumber }).IsUnique();
            builder.Entity<ErPenaltyModel>().HasIndex(x => new { x.UserId, x.ViolationId, x.EffectiveDate });
            builder.Entity<ErPenaltyModel>().HasIndex(x => new { x.PayrollStatus, x.PayrollPeriod });
            builder.Entity<ErPenaltyModel>().HasOne(x => x.Case).WithMany().HasForeignKey(x => x.CaseId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ErPenaltyModel>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ErPenaltyModel>().HasOne(x => x.Violation).WithMany().HasForeignKey(x => x.ViolationId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ErAppealModel>().HasOne(x => x.Penalty).WithMany().HasForeignKey(x => x.PenaltyId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ErAppealModel>().HasIndex(x => new { x.PenaltyId, x.Status });
            builder.Entity<ErComplaintModel>().HasIndex(x => new { x.TenantId, x.ComplaintNumber }).IsUnique();
            builder.Entity<ErComplaintModel>().HasIndex(x => new { x.UserId, x.Status });
            builder.Entity<ErPolicyAckModel>().HasOne(x => x.Policy).WithMany().HasForeignKey(x => x.PolicyId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ErPolicyAckModel>().HasIndex(x => new { x.PolicyId, x.Version, x.UserId }).IsUnique();
            builder.Entity<ErPolicyReminderModel>().HasIndex(x => new { x.PolicyId, x.Version, x.UserId }).IsUnique();
            builder.Entity<ErLetterModel>().HasIndex(x => new { x.TenantId, x.LetterNumber }).IsUnique();
            builder.Entity<ErLetterModel>().HasIndex(x => new { x.UserId, x.IssuedAt });
            builder.Entity<ErSignatureModel>().HasIndex(x => new { x.DocumentType, x.DocumentId, x.UserId });
            builder.Entity<ErSignCodeModel>().HasIndex(x => new { x.UserId, x.DocumentType, x.DocumentId, x.CreatedAt });

            // reports
            builder.Entity<ReportDefinitionModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<BiFeedKeyModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<ReportDefinitionModel>().HasIndex(x => new { x.TenantId, x.OwnerId });
            builder.Entity<BiFeedKeyModel>().HasIndex(x => x.KeyHash).IsUnique();
            // phase 3: AI recruitment assistant
            builder.Entity<AiScreeningModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AiOutputModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AiUsageModel>().HasQueryFilter(x => x.TenantId == tenantId);
            builder.Entity<AiScreeningModel>().HasOne(x => x.Application).WithMany().HasForeignKey(x => x.ApplicationId);
            builder.Entity<AiScreeningModel>().HasIndex(x => new { x.TenantId, x.JobOpeningId });
            builder.Entity<AiScreeningModel>().HasIndex(x => x.ApplicationId);
            builder.Entity<AiOutputModel>().HasIndex(x => new { x.TenantId, x.Feature, x.ApplicationId });
            builder.Entity<AiUsageModel>().HasIndex(x => new { x.TenantId, x.CreatedAt });

            // ---- Background jobs (platform level: no company filter)
            builder.ConfigureBackgroundJobs();

            base.OnModelCreating(builder);
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder builder)
        {

            builder.Properties<DateOnly>()
                .HaveConversion<DateOnlyConverter>()
                .HaveColumnType("date");

            builder.Properties<TimeOnly>()
                .HaveConversion<TimeOnlyConverter>()
                .HaveColumnType("date");
            // .HaveColumnType("time(7)");


            base.ConfigureConventions(builder);

        }

        public override int SaveChanges()
        {
            var entries = ChangeTracker
                .Entries<BaseModel>()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified).ToList();

            if (!entries.Any())
                return SaveWithAudit();

            int userId = GetUserID();
            DateTime transactionTime = DateTime.UtcNow;

            foreach (var entry in entries)
            {
                var entity = entry.Entity;

                if (tenantId != entity.TenantId)
                    tenantId = _tenantGetter?.SetDefualtTenant(entity.TenantId);

                if (entry.State == EntityState.Added)
                {
                    if (tenantId.HasValue && tenantId.Value != 0)
                    {
                        entity.TenantId = tenantId.Value;
                    }
                    if (userId != 0)
                    {
                        entity.CreatedBy = userId;
                        entity.UpdatedBy = userId;
                    }

                    if (!_keepCreatedAt.Contains(entity))
                        entity.CreatedAt = transactionTime;
                    entity.UpdatedAt = transactionTime;
                }
                else if (entry.State == EntityState.Modified)
                {
                    if (userId != 0)
                        entity.UpdatedBy = userId;

                    entity.UpdatedAt = transactionTime;

                    // Protect original values
                    entry.Property(x => x.TenantId).IsModified = false;
                    entry.Property(x => x.CreatedBy).IsModified = false;
                    entry.Property(x => x.CreatedAt).IsModified = false;
                }
            }

            return SaveWithAudit();
        }

        public override Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            var entries = ChangeTracker.Entries<BaseModel>()
                .Where(e => e.State == EntityState.Added ||
                            e.State == EntityState.Modified).ToList();

            if (!entries.Any())
                return SaveWithAuditAsync(cancellationToken);

            int userId = GetUserID();
            DateTime transactionTime = DateTime.UtcNow;

            foreach (var entry in entries)
            {
                var entity = entry.Entity;
                if (tenantId != entity.TenantId)
                    tenantId = _tenantGetter?.SetDefualtTenant(entity.TenantId);

                if (entry.State == EntityState.Added)
                {
                    if (tenantId.HasValue && tenantId.Value != 0 && entity.TenantId == 0)
                    {
                        entity.TenantId = tenantId.Value;
                    }
                    if (userId != 0)
                    {
                        entity.CreatedBy = userId;
                        entity.UpdatedBy = userId;
                    }

                    if (!_keepCreatedAt.Contains(entity))
                        entity.CreatedAt = transactionTime;
                    entity.UpdatedAt = transactionTime;
                }
                else if (entry.State == EntityState.Modified)
                {
                    if (userId != 0)
                        entity.UpdatedBy = userId;

                    entity.UpdatedAt = transactionTime;

                    // Protect original values
                    entry.Property(x => x.TenantId).IsModified = false;
                    entry.Property(x => x.CreatedBy).IsModified = false;
                    entry.Property(x => x.CreatedAt).IsModified = false;
                }
            }

            return SaveWithAuditAsync(cancellationToken);
        }

        #region Audit trail

        /// <summary>Saves, then writes one AuditLogs row per changed entity (who, what, old/new values).</summary>
        private int SaveWithAudit()
        {
            var pending = AuditTrail.Collect(ChangeTracker, AuditActor());
            var result = base.SaveChanges();
            _keepCreatedAt.Clear();
            if (pending.Count > 0)
            {
                var logs = AuditTrail.Complete(pending);
                try
                {
                    AuditLogs.AddRange(logs);
                    base.SaveChanges();
                }
                catch
                {
                    // the business change is already saved: never fail the request because of its audit row
                    foreach (var log in logs) Entry(log).State = EntityState.Detached;
                }
            }
            return result;
        }

        private async Task<int> SaveWithAuditAsync(CancellationToken cancellationToken)
        {
            var pending = AuditTrail.Collect(ChangeTracker, AuditActor());
            var result = await base.SaveChangesAsync(cancellationToken);
            _keepCreatedAt.Clear();
            if (pending.Count > 0)
            {
                var logs = AuditTrail.Complete(pending);
                try
                {
                    AuditLogs.AddRange(logs);
                    await base.SaveChangesAsync(cancellationToken);
                }
                catch
                {
                    foreach (var log in logs) Entry(log).State = EntityState.Detached;
                }
            }
            return result;
        }

        private AuditTrail.Actor AuditActor()
        {
            var http = httpContext.HttpContext;
            if (http == null) return new AuditTrail.Actor(null, "system", null, null);
            var user = http.User;
            var userId = GetUserID();
            var name = user?.Identity?.Name
                ?? user?.Claims.FirstOrDefault(c => c.Type == "username" || c.Type == "email" || c.Type == "name")?.Value;
            var forwarded = http.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            var ip = !string.IsNullOrWhiteSpace(forwarded) ? forwarded.Split(',')[0].Trim() : http.Connection.RemoteIpAddress?.ToString();
            return new AuditTrail.Actor(userId == 0 ? null : userId, name, ip, http.Request.Path.Value);
        }

        #endregion
    }

}
