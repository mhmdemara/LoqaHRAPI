using CorePush.Google;
using CorePush.Interfaces;
using LoqaHR.ERPBasicCofig.Interfaces;
using LoqaHR.ERPBasicCofig.Services;
using LoqaHR.ERPIntegration.Interfaces;
using LoqaHR.ERPIntegration.Services;
using LoqaHR.Core.Restriction;
using LoqaHR.Core.SASettings;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Core.Services.Push;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Core.Settings;
using LoqaHR.Core.SharedModels;
using LoqaHR.Core.SMS;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Tenant;
using LoqaHR.Services.Announcement;
using LoqaHR.Services.Asset;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Auth;
using LoqaHR.Services.BankInstallation;
using LoqaHR.Services.Blogs;
using LoqaHR.Services.Branch;
using LoqaHR.Services.RequestTypes;
using LoqaHR.Services.Organization;
using LoqaHR.Services.Audit;
using LoqaHR.Services.Clearance;
using LoqaHR.Services.Client;
using LoqaHR.Services.Customers;
using LoqaHR.Services.Dashboard;
using LoqaHR.Services.Device;
using LoqaHR.Services.EmailSender;
using LoqaHR.Services.Employee;
using LoqaHR.Services.Evaluation360;
using LoqaHR.Services.ExitVisa;
using LoqaHR.Services.Expense;
using LoqaHR.Services.ImportData;
using LoqaHR.Services.JWT;
using LoqaHR.Services.Leave;
using LoqaHR.Services.LeaveJours;
using LoqaHR.Services.Loan;
using LoqaHR.Services.Logger;
using LoqaHR.Services.MobileAppSetup;
using LoqaHR.Services.Notification;
using LoqaHR.Services.Permission;
using LoqaHR.Services.Recruitment;
using LoqaHR.Services.Relatives;
using LoqaHR.Services.Resignation;
using LoqaHR.Services.ReviewBalances;
using LoqaHR.Services.Salaries;
using LoqaHR.Services.SalaryCertificate;
using LoqaHR.Services.Schedule;
using LoqaHR.Services.Settings;
using LoqaHR.Services.Tenant;
using LoqaHR.Services.TimeKeeper;
using LoqaHR.Services.Todo;
using LoqaHR.Services.Training;
using LoqaHR.Services.TransferWorker;
using LoqaHR.Services.Travel;
using LoqaHR.Services.Visit;
using LoqaHR.Services.WorkerBank;
using LoqaHR.Services.WorkerCertificate;
using LoqaHR.Services.WorkerCourses;
using LoqaHR.Services.WorkerEducation;
using LoqaHR.Services.WorkerExperience;
using LoqaHR.Services.WorkerSkills;
using LoqaHR.Services.Workflow;
using ESSWebPortal.Core.SuperAdmin;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;

namespace LoqaHRAPI.Extensions
{
    public static class ServiceExtensions
    {

        public static void ConfigureFCM(this IServiceCollection services, IConfiguration config)
        {
            var section = config.GetSection("FcmSettings");
            var settings = new FcmSettings();
            section.Bind(settings);
            services.AddHttpClient<FcmSender>();

            services.AddSingleton(settings);

        }
        public static void ConfigureCors(this IServiceCollection services)
        {
            services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy",
                    builder => builder.AllowAnyOrigin()
                    .AllowAnyMethod()
                    .AllowAnyHeader());
            });
        }

        public static void ConfigureTwilio(this IServiceCollection services, IConfiguration config)
        {
            var twilioSection = config.GetSection("Twilio");
            var twilioSettings = new TwilioSettings();
            twilioSection.Bind(twilioSettings);
            services.AddSingleton(twilioSettings);
        }

        public static void ConfigureIISIntegration(this IServiceCollection services)
        {
            services.Configure<IISOptions>(options =>
            {

            });
        }

        public static void ConfigureLoggerService(this IServiceCollection services)
        {
            services.AddSingleton<ILoggerManager, LoggerManager>();
        }

        public static void ConfigureMSSqlContext(this IServiceCollection services, IConfiguration config)
        {
            var connectionString = config.GetConnectionString("Default");

            services.AddDbContext<AppDbContext>(opt =>
            {
                opt.UseSqlServer(connectionString + ";TrustServerCertificate=True",
                    x =>
                    {
                        x.MigrationsAssembly(
               typeof(AppDbContext).Assembly.GetName().Name!);

                        x.EnableRetryOnFailure();
                    });
            });
        }

        public static void ConfigureMySqlContext(this IServiceCollection services, IConfiguration config)
        {
            var connectionString = config.GetConnectionString("MySqlConnection");

            services.AddDbContext<AppDbContext>(opt =>
            {
                opt.UseMySQL(connectionString);
            });
        }
        public static void ConfigureRepository(this IServiceCollection services)
        {
            services.AddScoped<JWTManager>();
            services.AddTransient<IAuthentication, AuthenticationRepo>();
            services.AddTransient<IScheduleManager, ScheduleRepo>();
            services.AddTransient<IDevice, DeviceRepo>();
            services.AddTransient<IUser, UserRepo>();
            services.AddTransient<ILeave, LeaveRepo>();
            services.AddTransient<ITraining, TrainingRepo>();
            services.AddTransient<IExitVisa, ExitVisaRepo>();

            services.AddTransient<ILeaveJourSrvs, LeaveJourSrvs>();

            services.AddTransient<IFcmSender, FcmSenderRepo>();
            services.AddTransient<IRelatives, RelativesRepo>();
            services.AddTransient<IResignation, ResignationRepo>();
            services.AddTransient<IReviewBalances, ReviewBalancesRepo>();
            services.AddTransient<IWorkerSkills, WorkerSkillsRepo>();
            services.AddTransient<IWorkerCourses, WorkerCoursesRepo>();
            services.AddTransient<IWorkerEducation, WorkerEducationRepo>();
            services.AddTransient<IWorkerCertificate, WorkerCertificateRepo>();
            services.AddTransient<IWorkerExperience, WorkerExperienceRepo>();
            services.AddTransient<ILoan, LoanRepo>();
            services.AddTransient<IPermission, PermissionRepo>();
            services.AddTransient<IExpense, ExpenseService>();
            services.AddTransient<IClient, ClientService>();
            services.AddTransient<ISMS, SMSService>();
            services.AddTransient<ISettings, SettingsService>();

            // per-company settings (ApplicationSettings table, defaults in TenantSettingsCatalog)
            services.AddMemoryCache();
            services.AddSingleton<ISecretProtector, SecretProtector>();
            services.AddScoped<CompanySetupService>();
            services.AddScoped<ITenantSettings, TenantSettings>();
            services.AddScoped<IERPConfigProvider, TenantErpConfigProvider>();
            services.AddHostedService<LegacySettingsImporter>();   // one-time copy of the old appsettings values
            services.AddTransient<ITodo, TodoRepo>();
            services.AddTransient<IBankInstallation, BankInstallationRepo>();
            services.AddTransient<IWorkerBank, WorkerBankRepo>();
            services.AddTransient<ITransferWorker, TransferWorkerRepo>();
            services.AddTransient<IPermissionType, PermissionTypeRepo>();
            services.AddTransient<ILeaveType, LeaveTypeRepo>();
            services.AddTransient<ITravelType, TravelTypeRepo>();
            services.AddTransient<ITrainingType, TrainingTypeRepo>();
            services.AddTransient<IResignationType, ResignationTypeRepo>();
            services.AddTransient<ILoanType, LoanTypeRepo>();
            services.AddTransient<IExpenseType, ExpenseTypeRepo>();
            services.AddScoped<IOrganizationService, OrganizationService>();
            services.AddScoped<IAuditLogService, AuditLogService>();
            // Phase 1: time & attendance
            services.AddScoped<LoqaHR.Services.Attendance.WorkCalendar>();
            services.AddScoped<LoqaHR.Services.Attendance.IAttendanceCorrectionService, LoqaHR.Services.Attendance.AttendanceCorrectionService>();
            services.AddScoped<LoqaHR.Services.Attendance.IOvertimeRequestService, LoqaHR.Services.Attendance.OvertimeRequestService>();
            services.AddScoped<LoqaHR.Services.Attendance.ITimesheetService, LoqaHR.Services.Attendance.TimesheetService>();
            services.AddScoped<LoqaHR.Services.Attendance.IShiftRotationService, LoqaHR.Services.Attendance.ShiftRotationService>();
            services.AddScoped<LoqaHR.Services.Attendance.IAttendancePayrollService, LoqaHR.Services.Attendance.AttendancePayrollService>();
            services.AddScoped<LoqaHR.Services.Workflow.IWorkflowSlaService, LoqaHR.Services.Workflow.WorkflowSlaService>();
            // Phase 1: employee lifecycle
            services.AddScoped<LoqaHR.Services.Employee.IEmployeeDocumentType, LoqaHR.Services.Employee.EmployeeDocumentTypeRepo>();
            services.AddScoped<LoqaHR.Services.Employee.ISalaryCode, LoqaHR.Services.Employee.SalaryCodeRepo>();
            services.AddScoped<LoqaHR.Services.Employee.IEmployeeSalary, LoqaHR.Services.Employee.EmployeeSalaryService>();
            services.AddScoped<LoqaHR.Services.Employee.IContractImport, LoqaHR.Services.Employee.ContractImportService>();

            // performance (phase 2): competencies, goals, check-ins, PIP, IDP
            services.AddScoped<LoqaHR.Services.Performance.PerformanceCore>();
            services.AddScoped<LoqaHR.Services.Performance.ICompetencyFramework, LoqaHR.Services.Performance.CompetencyFrameworkService>();
            services.AddScoped<LoqaHR.Services.Performance.IGoalService, LoqaHR.Services.Performance.GoalService>();
            services.AddScoped<LoqaHR.Services.Performance.ICheckInService, LoqaHR.Services.Performance.CheckInService>();
            services.AddScoped<LoqaHR.Services.Performance.IPipService, LoqaHR.Services.Performance.PipService>();
            services.AddScoped<LoqaHR.Services.Performance.IIdpService, LoqaHR.Services.Performance.IdpService>();
            services.AddScoped<LoqaHR.Services.Performance.IPerformanceDashboard, LoqaHR.Services.Performance.PerformanceDashboardService>();

            // learning & development (phase 2)
            services.AddScoped<LoqaHR.Services.Learning.ILearningService, LoqaHR.Services.Learning.LearningService>();
            services.AddScoped<LoqaHR.Services.Learning.ILearningPlanService, LoqaHR.Services.Learning.LearningPlanService>();
            services.AddScoped<LoqaHR.Services.Learning.ILearningRecordService, LoqaHR.Services.Learning.LearningRecordService>();
            services.AddScoped<LoqaHR.Services.Learning.LearningWorkflow>();
            services.AddScoped<IWorkflowDecisionHandler>(sp => sp.GetRequiredService<LoqaHR.Services.Learning.LearningWorkflow>());
            services.AddScoped<IWorkflowRequestDetailsProvider>(sp => sp.GetRequiredService<LoqaHR.Services.Learning.LearningWorkflow>());
            services.AddScoped<IWorkflowDecisionHandler, LoqaHR.Services.Learning.TrainingRequestRecordHandler>();
            services.AddScoped<LoqaHR.Services.Talent.ITalentReviewService, LoqaHR.Services.Talent.TalentReviewService>();
            services.AddScoped<LoqaHR.Services.Talent.ISuccessionService, LoqaHR.Services.Talent.SuccessionService>();
            services.AddScoped<LoqaHR.Services.Talent.ICareerService, LoqaHR.Services.Talent.CareerService>();
            services.AddScoped<LoqaHR.Services.EmployeeRelations.ErCore>();
            services.AddScoped<LoqaHR.Services.EmployeeRelations.IErSetupService, LoqaHR.Services.EmployeeRelations.ErSetupService>();
            services.AddScoped<LoqaHR.Services.EmployeeRelations.IErCaseService, LoqaHR.Services.EmployeeRelations.ErCaseService>();
            services.AddScoped<LoqaHR.Services.EmployeeRelations.IErPenaltyService, LoqaHR.Services.EmployeeRelations.ErPenaltyService>();
            services.AddScoped<LoqaHR.Services.EmployeeRelations.IErComplaintService, LoqaHR.Services.EmployeeRelations.ErComplaintService>();
            services.AddScoped<LoqaHR.Services.EmployeeRelations.IErPolicyService, LoqaHR.Services.EmployeeRelations.ErPolicyService>();
            services.AddScoped<LoqaHR.Services.Reports.WorkforceData>();
            services.AddScoped<LoqaHR.Services.Reports.IReportService, LoqaHR.Services.Reports.ReportService>();
            services.AddScoped<LoqaHR.Services.Reports.IReportBuilderService, LoqaHR.Services.Reports.ReportBuilderService>();
            services.AddScoped<LoqaHR.Services.Reports.IBiFeedService, LoqaHR.Services.Reports.BiFeedService>();
            services.AddHttpClient<LoqaHR.Services.Ai.IAiClient, LoqaHR.Services.Ai.AiClient>();
            services.AddScoped<LoqaHR.Services.Ai.IAiRecruitmentService, LoqaHR.Services.Ai.AiRecruitmentService>();
            services.AddScoped<LoqaHR.Services.EmployeeRelations.IErLetterService, LoqaHR.Services.EmployeeRelations.ErLetterService>();
            services.AddHostedService<TrainingRecordBackfill>();   // one-time: approved training requests into the learning record
            services.AddHostedService<ContractSalaryLinesMigrator>();   // one-time move of the old contract salary columns to salary lines
            services.AddHostedService<RecruitmentSalaryLinesMigrator>();   // one-time salary lines for existing offers and hires
            services.AddScoped<LoqaHR.Services.Employee.IProbationCriterion, LoqaHR.Services.Employee.ProbationCriterionRepo>();
            services.AddScoped<LoqaHR.Services.Employee.IEmployeeRecordsService, LoqaHR.Services.Employee.EmployeeRecordsService>();
            services.AddScoped<LoqaHR.Services.Employee.IProbationService, LoqaHR.Services.Employee.ProbationService>();
            services.AddScoped<LoqaHR.Services.Employee.ProbationWorkflow>();
            services.AddScoped<IWorkflowDecisionHandler>(sp => sp.GetRequiredService<LoqaHR.Services.Employee.ProbationWorkflow>());
            services.AddScoped<IWorkflowRequestDetailsProvider>(sp => sp.GetRequiredService<LoqaHR.Services.Employee.ProbationWorkflow>());
            services.AddScoped<LoqaHR.Services.Employee.IEmployeeActionService, LoqaHR.Services.Employee.EmployeeActionService>();
            services.AddScoped<LoqaHR.Services.Employee.IExitService, LoqaHR.Services.Employee.ExitService>();
            services.AddScoped<LoqaHR.Services.Employee.IProvisioningService, LoqaHR.Services.Employee.ProvisioningService>();
            services.AddScoped<LoqaHR.Services.Employee.EmployeeActionWorkflow>();
            services.AddScoped<IWorkflowDecisionHandler>(sp => sp.GetRequiredService<LoqaHR.Services.Employee.EmployeeActionWorkflow>());
            services.AddScoped<IWorkflowRequestDetailsProvider>(sp => sp.GetRequiredService<LoqaHR.Services.Employee.EmployeeActionWorkflow>());
            services.AddScoped<LoqaHR.Services.Employee.ProvisioningWorkflow>();
            services.AddScoped<IWorkflowDecisionHandler>(sp => sp.GetRequiredService<LoqaHR.Services.Employee.ProvisioningWorkflow>());
            services.AddScoped<IWorkflowRequestDetailsProvider>(sp => sp.GetRequiredService<LoqaHR.Services.Employee.ProvisioningWorkflow>());
            services.AddScoped<LoqaHR.Services.Attendance.AttendanceWorkflow>();
            services.AddScoped<IWorkflowDecisionHandler>(sp => sp.GetRequiredService<LoqaHR.Services.Attendance.AttendanceWorkflow>());
            services.AddScoped<IWorkflowRequestDetailsProvider>(sp => sp.GetRequiredService<LoqaHR.Services.Attendance.AttendanceWorkflow>());
            services.AddTransient<IAppEmailSender, AppEmailSender>();
            services.AddTransient<IAnnouncementService, AnnouncementService>();
       
            services.AddTransient<ITenantService, TenantServiceRepo>();
            
            services.AddTransient<ISalaries, SalariesRepo>();
            services.AddTransient<IImportService, ImportService>();

            services.AddTransient<IMobileAppSetup, MobileAppSetupRepo>();

            services.AddTransient<ITimeKeeper, TimeKeeperRepo>();

            services.AddTransient<ISalaryCertificate, SalaryCertificateRepo>();
            services.AddTransient<ITravel, TravelRepo>();
            services.AddTransient<IERPClient, ERPClient>();
            services.AddTransient<IERPAuthenticate, ERPAuthenticate>();
            services.AddTransient<IERPSrvs, ERPSrvs>();

            //services.AddTransient<ILoqaHR.Services, LoqaHR.Services>();
            services.AddTransient<IVisit, VisitService>();
            services.AddTransient<IClearance, ClearanceRepo>();

            services.AddTransient<INotification, NotificationService>();
            services.AddSingleton<IPush, PushService>();
            //services.AddTransient<LoqaHR.Core.Services.PushNotification.IPushNewNotification, PushNotificationService>();
            services.AddTransient<IPushNotification, NotificationRepo>();
             
            services.AddTransient<IDbSettings, DbSettingsService>();
            services.AddSingleton<ITenant, TenantService>();
            services.AddTransient<IRestriction, RestrictionService>();

            services.AddTransient<IEmployeeService, EmployeeService>();
            services.AddTransient<ICustomerService, CustomerService>();
          
            // Branch
            services.AddScoped<IBranchService, BranchService>();

            services.AddScoped<IAttendanceValidator, AttendanceValidator>();
            services.AddScoped<LoqaHR.Services.Dashboard.MyTeamTodayService>();

           
            // workflow services
            services.AddScoped<IWorkflowEngineService, WorkflowEngineService>();
            services.AddScoped<IApprovalService, ApprovalService>();
            services.AddScoped<IWorkflowTypeService, WorkflowTypeService>();
            services.AddScoped<IWorkflowDelegationService, WorkflowDelegationService>();

            services.AddScoped<IBlogService, BlogService>();

            services.AddTransient<IDbSettings, DbSettingsService>();
            services.AddTransient<ISASettings, SASettingsService>();


            services.AddScoped<IEvaluation360Setup, Evaluation360SetupRepo>();
            services.AddScoped<IEvaluation360Cycle, Evaluation360CycleRepo>();
            services.AddScoped<IEvaluation360Rater, Evaluation360RaterRepo>();
            services.AddScoped<IEvaluation360Report, Evaluation360ReportRepo>();

            #region Recruitment

            services.AddScoped<RecruitmentCore>();
            services.AddScoped<IManpowerPlanRepo, ManpowerPlanRepo>();
            services.AddScoped<IRequisitionRepo, RequisitionRepo>();
            services.AddScoped<IJobOpeningRepo, JobOpeningRepo>();
            services.AddScoped<ICandidateRepo, CandidateRepo>();
            services.AddScoped<IApplicationRepo, ApplicationRepo>();
            services.AddScoped<IRecruitmentDocumentsRepo, RecruitmentDocumentsRepo>();
            services.AddScoped<IPortalRepo, PortalRepo>();
            services.AddScoped<IRecruitmentFileService, RecruitmentFileService>();
            services.AddSingleton<ICandidateTokenService, CandidateTokenService>();
            // requisitions in the approvals inbox (ApprovalService "default:" branch)
            services.AddScoped<IWorkflowRequestDetailsProvider, RequisitionWorkflowDetails>();

            services.AddScoped<IAssetService, AssetService>();
            // assets in the approvals inbox (workflow "Assets": new asset / branch change) + D365 outbox
            services.AddScoped<LoqaHR.Services.Asset.AssetWorkflow>();
            services.AddScoped<IWorkflowDecisionHandler>(sp => sp.GetRequiredService<LoqaHR.Services.Asset.AssetWorkflow>());
            services.AddScoped<IWorkflowRequestDetailsProvider>(sp => sp.GetRequiredService<LoqaHR.Services.Asset.AssetWorkflow>());
            services.AddScoped<IWorkflowDecisionHandler, LoqaHR.Services.Integration.ErpOutboxDecisionHandler>();
            services.AddScoped<LoqaHR.Services.Integration.IErpOutboxService, LoqaHR.Services.Integration.ErpOutboxService>();


            // batch 2: screening, interviews, assessments, selection, offers
            services.AddScoped<IScreeningRepo, ScreeningRepo>();
            services.AddScoped<IInterviewRepo, InterviewRepo>();
            services.AddScoped<IAssessmentRepo, AssessmentRepo>();
            services.AddScoped<ISelectionRepo, SelectionRepo>();
            services.AddScoped<IOfferRepo, OfferRepo>();
            services.AddScoped<RecruitmentMessaging>();
            services.AddScoped<IWorkflowRequestDetailsProvider, SelectionWorkflowDetails>();      // recommendations + offers in the inbox
            services.AddScoped<IWorkflowDecisionHandler, RecruitmentDecisionHandler>();          // follow-up of the approvals
            // recruitment settings (time zone, links, ERP, SLA…) are per company: RecruitmentMessaging.Settings

            // batch 3: pre-employment, hiring + ERP, onboarding, talent pool, message templates, reports, background jobs
            services.AddScoped<PreEmploymentRepo>();
            services.AddScoped<IPreEmploymentRepo>(sp => sp.GetRequiredService<PreEmploymentRepo>());
            services.AddScoped<OnboardingRepo>();
            services.AddScoped<IOnboardingRepo>(sp => sp.GetRequiredService<OnboardingRepo>());
            services.AddScoped<HiringRepo>();
            services.AddScoped<IHiringRepo>(sp => sp.GetRequiredService<HiringRepo>());
            services.AddScoped<ITalentPoolRepo, TalentPoolRepo>();
            services.AddScoped<IMessageTemplateRepo, MessageTemplateRepo>();
            services.AddScoped<IReportsRepo, ReportsRepo>();
            services.AddScoped<RecruitmentJobs>();
            services.AddHttpClient<IErpClient, HttpErpClient>();                     // push mode (company setting RecruitmentErp.Mode = Push / Both)
            services.AddHostedService<RecruitmentJobsHostedService>();

            services.AddSingleton(sp =>
            {
                var env = sp.GetRequiredService<Microsoft.AspNetCore.Hosting.IWebHostEnvironment>();
                var cfg = sp.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
                var folder = cfg["Recruitment:FilesFolder"];
                return new RecruitmentFileOptions
                {
                    RootFolder = string.IsNullOrWhiteSpace(folder) ? System.IO.Path.Combine(env.ContentRootPath, "App_Data", "RecruitmentFiles") : folder,
                    MaxBytes = long.TryParse(cfg["Recruitment:MaxFileBytes"], out var max) && max > 0 ? max : 5 * 1024 * 1024
                };
            });
            #endregion
        }

        public static void ConfigureIdentity(this IServiceCollection services)
        {
            services.AddIdentity<AppUser, AppRole>(opt =>
            {
                opt.Password.RequiredLength = 6;
                opt.Password.RequireNonAlphanumeric = false;
                opt.Password.RequireUppercase = false;
                opt.Password.RequireLowercase = false;
                opt.SignIn.RequireConfirmedAccount = false;
            }).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();

        }

        public static void ConfigureSignalR(this IServiceCollection services)
        {
            services.AddSignalR();
            services.AddResponseCompression(options =>
            {
                options.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(new[] { "application/octet-stream" });
            });
        }

    }
}
