using LoqaHR.Access.Enum;

namespace LoqaHR.Services.Settings
{
    /// <summary>How a setting is edited and validated.</summary>
    public enum SettingKind
    {
        Bool,
        Int,
        Text,
        Url,
        Select,
        TimeZone,

        /// <summary>A time of day, HH:mm (24 h), in the company's time zone.</summary>
        Time,

        /// <summary>Write-only: the screens only learn whether it is set.</summary>
        Secret,
    }

    /// <summary>One company setting: its key, group, type and the default used until the company changes it.</summary>
    public sealed record SettingDefinition(
        string Key,
        string Group,
        SettingKind Kind,
        string Default,
        int? Min = null,
        int? Max = null,
        string[]? Options = null,
        int MaxLength = 500,
        bool CanGenerate = false)
    {
        public bool IsSecret => Kind == SettingKind.Secret;
    }

    /// <summary>
    /// Every per-company setting. Values live in the ApplicationSettings table (one row per changed key, per company);
    /// the defaults below apply until a company saves its own value. Keys are stable: the screens and the
    /// translations use them.
    /// </summary>
    public static class TenantSettingsCatalog
    {
        public const string General = "general";
        public const string Attendance = "attendance";
        public const string Workflow = "workflow";
        public const string Employee = "employee";
        public const string Recruitment = "recruitment";
        public const string Erp = "erp";
        public const string RecruitmentErp = "recruitmentErp";
        public const string Nitaqat = "nitaqat";
        public const string Ai = "ai";

        public static readonly string[] Groups = { General, Attendance, Workflow, Employee, Recruitment, Ai, Nitaqat, Erp, RecruitmentErp };

        public static class Keys
        {
            // general
            public const string WebUrl = "General.WebUrl";
            public const string ApiBaseUrl = "General.ApiBaseUrl";
            public const string TimeZone = "General.TimeZone";

            // attendance
            public const string AllowAdminAttendance = "Attendance.AllowAdminAttendance";
            public const string CorrectionMaxDays = "Attendance.CorrectionMaxDays";
            public const string OvertimeMaxPastDays = "Attendance.OvertimeMaxPastDays";
            public const string OvertimeMaxAheadDays = "Attendance.OvertimeMaxAheadDays";
            public const string RotationHorizonDays = "Attendance.RotationHorizonDays";
            public const string RotationMaxBackDays = "Attendance.RotationMaxBackDays";
            /// <summary>The daily attendance e-mail to the managers (yesterday's team attendance).</summary>
            public const string DailyEmailEnabled = "Attendance.DailyEmailEnabled";
            public const string DailyEmailTime = "Attendance.DailyEmailTime";
            /// <summary>Direct: each manager gets his direct reports; AllLevels: everyone under him.</summary>
            public const string DailyEmailScope = "Attendance.DailyEmailScope";
            /// <summary>Who receives the company-wide daily attendance report (e-mails, comma separated; empty = not sent).</summary>
            public const string HrDailyEmailRecipients = "Attendance.HrDailyEmailRecipients";

            // approvals
            public const string EmailNotifications = "Workflow.EmailNotifications";
            public const string ReminderAfterHours = "Workflow.ReminderAfterHours";
            public const string DefaultSlaHours = "Workflow.DefaultSlaHours";
            public const string MaxEscalations = "Workflow.MaxEscalations";

            // employee records
            public const string MaxProbationDays = "Employee.MaxProbationDays";
            public const string ContractAlertDays = "Employee.ContractAlertDays";
            public const string ProbationAlertDays = "Employee.ProbationAlertDays";
            public const string ClearanceRequiresHandover = "Employee.ClearanceRequiresHandover";
            public const string PipScoreThreshold = "Employee.PipScoreThreshold";
            public const string ErRecurrenceDays = "Employee.ErRecurrenceDays";
            public const string ErAppealDays = "Employee.ErAppealDays";
            public const string ErPenaltyValidityDays = "Employee.ErPenaltyValidityDays";
            public const string ErMaxMonthlyDeductionDays = "Employee.ErMaxMonthlyDeductionDays";
            public const string ErPolicyReminderDays = "Employee.ErPolicyReminderDays";
            public const string NitaqatPlatinum = "Nitaqat.Platinum";
            public const string NitaqatHighGreen = "Nitaqat.HighGreen";
            public const string NitaqatMidGreen = "Nitaqat.MidGreen";
            public const string NitaqatLowGreen = "Nitaqat.LowGreen";
            public const string NitaqatFullSalary = "Nitaqat.FullCountSalary";
            public const string NitaqatHalfBelow = "Nitaqat.HalfCountBelow";
            public const string NitaqatDisabledWeight = "Nitaqat.DisabledWeight";
            public const string NitaqatCountGcc = "Nitaqat.CountGcc";

            // AI recruitment assistant: the company's own provider and key
            public const string AiEnabled = "Ai.Enabled";
            public const string AiProvider = "Ai.Provider";
            public const string AiApiKey = "Ai.ApiKey";
            public const string AiModel = "Ai.Model";
            public const string AiAzureEndpoint = "Ai.AzureEndpoint";
            public const string AiAzureDeployment = "Ai.AzureDeployment";
            public const string AiAzureApiVersion = "Ai.AzureApiVersion";
            public const string AiMaskContacts = "Ai.MaskContacts";
            public const string AiMonthlyLimit = "Ai.MonthlyLimit";

            // recruitment
            public const string OnboardingEscalationDays = "Recruitment.OnboardingEscalationDays";
            public const string RetentionMonths = "Recruitment.RetentionMonths";
            public static string StageSla(ApplicationStage stage) => $"Recruitment.Sla.{stage}";

            // ERP (Dynamics 365): requests sent to the ERP (letters, leaves, bank installations…)
            public const string ErpBaseUrl = "Erp.BaseUrl";
            public const string ErpSubUrl = "Erp.SubUrl";
            public const string ErpDataAreaId = "Erp.DataAreaId";
            public const string ErpApplicationId = "Erp.ApplicationId";
            public const string ErpClientSecret = "Erp.ClientSecret";
            public const string ErpAuthority = "Erp.Authority";

            // ERP: new hires from recruitment
            public const string HiresMode = "RecruitmentErp.Mode";
            public const string HiresPushUrl = "RecruitmentErp.PushUrl";
            public const string HiresAuthHeaderName = "RecruitmentErp.AuthHeaderName";
            public const string HiresAuthHeaderValue = "RecruitmentErp.AuthHeaderValue";
            public const string HiresMaxAttempts = "RecruitmentErp.MaxAttempts";
            public const string HiresTimeoutSeconds = "RecruitmentErp.TimeoutSeconds";
            public const string HiresPullApiKey = "RecruitmentErp.PullApiKey";
        }

        /// <summary>Target days per application stage (recruitment SLA report).</summary>
        public static readonly IReadOnlyDictionary<ApplicationStage, int> DefaultStageSla = new Dictionary<ApplicationStage, int>
        {
            [ApplicationStage.New] = 3, [ApplicationStage.CvScreening] = 3, [ApplicationStage.UnderReview] = 5, [ApplicationStage.Shortlisted] = 5,
            [ApplicationStage.HrInterview] = 7, [ApplicationStage.TechnicalInterview] = 7, [ApplicationStage.Assessment] = 7, [ApplicationStage.FinalInterview] = 7,
            [ApplicationStage.Selected] = 5, [ApplicationStage.OfferPreparation] = 3, [ApplicationStage.OfferSent] = 7, [ApplicationStage.OfferAccepted] = 30,
        };

        public static readonly IReadOnlyList<SettingDefinition> All = Build();

        private static readonly Dictionary<string, SettingDefinition> ByKey =
            All.ToDictionary(d => d.Key, StringComparer.OrdinalIgnoreCase);

        public static SettingDefinition? Find(string? key) =>
            key != null && ByKey.TryGetValue(key, out var d) ? d : null;

        private static List<SettingDefinition> Build()
        {
            var list = new List<SettingDefinition>
            {
                new(Keys.WebUrl, General, SettingKind.Url, ""),
                new(Keys.ApiBaseUrl, General, SettingKind.Url, ""),
                new(Keys.TimeZone, General, SettingKind.TimeZone, "UTC"),

                new(Keys.AllowAdminAttendance, Attendance, SettingKind.Bool, "false"),
                new(Keys.CorrectionMaxDays, Attendance, SettingKind.Int, "30", 1, 365),
                new(Keys.OvertimeMaxPastDays, Attendance, SettingKind.Int, "30", 0, 365),
                new(Keys.OvertimeMaxAheadDays, Attendance, SettingKind.Int, "60", 0, 365),
                new(Keys.RotationHorizonDays, Attendance, SettingKind.Int, "42", 7, 120),
                new(Keys.RotationMaxBackDays, Attendance, SettingKind.Int, "31", 0, 365),
                new(Keys.DailyEmailEnabled, Attendance, SettingKind.Bool, "true"),
                new(Keys.DailyEmailTime, Attendance, SettingKind.Time, "08:00", MaxLength: 5),
                new(Keys.DailyEmailScope, Attendance, SettingKind.Select, "Direct", Options: new[] { "Direct", "AllLevels" }),
                new(Keys.HrDailyEmailRecipients, Attendance, SettingKind.Text, "", MaxLength: 1000),

                new(Keys.EmailNotifications, Workflow, SettingKind.Bool, "true"),
                new(Keys.ReminderAfterHours, Workflow, SettingKind.Int, "24", 1, 720),
                new(Keys.DefaultSlaHours, Workflow, SettingKind.Int, "0", 0, 720),
                new(Keys.MaxEscalations, Workflow, SettingKind.Int, "2", 0, 10),

                new(Keys.MaxProbationDays, Employee, SettingKind.Int, "180", 1, 365),
                new(Keys.ContractAlertDays, Employee, SettingKind.Int, "60", 1, 365),
                new(Keys.ProbationAlertDays, Employee, SettingKind.Int, "14", 1, 90),
                new(Keys.ClearanceRequiresHandover, Employee, SettingKind.Bool, "true"),
                new(Keys.PipScoreThreshold, Employee, SettingKind.Int, "60", 1, 100),
                new(Keys.ErRecurrenceDays, Employee, SettingKind.Int, "180", 30, 730),
                new(Keys.ErAppealDays, Employee, SettingKind.Int, "15", 1, 60),
                new(Keys.ErPenaltyValidityDays, Employee, SettingKind.Int, "180", 30, 730),
                new(Keys.ErMaxMonthlyDeductionDays, Employee, SettingKind.Int, "5", 1, 30),
                new(Keys.ErPolicyReminderDays, Employee, SettingKind.Int, "3", 1, 30),
                // Nitaqat: the band limits depend on the company's activity and size (Qiwa): 0 = not set
                new(Keys.NitaqatPlatinum, Nitaqat, SettingKind.Int, "0", 0, 100),
                new(Keys.NitaqatHighGreen, Nitaqat, SettingKind.Int, "0", 0, 100),
                new(Keys.NitaqatMidGreen, Nitaqat, SettingKind.Int, "0", 0, 100),
                new(Keys.NitaqatLowGreen, Nitaqat, SettingKind.Int, "0", 0, 100),
                new(Keys.NitaqatFullSalary, Nitaqat, SettingKind.Int, "4000", 0, 100000),
                new(Keys.NitaqatHalfBelow, Nitaqat, SettingKind.Bool, "true"),
                new(Keys.NitaqatDisabledWeight, Nitaqat, SettingKind.Int, "4", 1, 10),
                new(Keys.NitaqatCountGcc, Nitaqat, SettingKind.Bool, "false"),

                // AI recruitment assistant (off until the company enters its own key)
                new(Keys.AiEnabled, Ai, SettingKind.Bool, "false"),
                new(Keys.AiProvider, Ai, SettingKind.Select, "Anthropic", Options: new[] { "Anthropic", "OpenAI", "AzureOpenAI" }),
                new(Keys.AiApiKey, Ai, SettingKind.Secret, "", MaxLength: 500),
                new(Keys.AiModel, Ai, SettingKind.Text, "", MaxLength: 100),
                new(Keys.AiAzureEndpoint, Ai, SettingKind.Url, ""),
                new(Keys.AiAzureDeployment, Ai, SettingKind.Text, "", MaxLength: 100),
                new(Keys.AiAzureApiVersion, Ai, SettingKind.Text, "2024-10-21", MaxLength: 30),
                new(Keys.AiMaskContacts, Ai, SettingKind.Bool, "true"),
                new(Keys.AiMonthlyLimit, Ai, SettingKind.Int, "500", 0, 100000),

                new(Keys.OnboardingEscalationDays, Recruitment, SettingKind.Int, "2", 0, 60),
                new(Keys.RetentionMonths, Recruitment, SettingKind.Int, "24", 1, 120),
            };
            foreach (var (stage, days) in DefaultStageSla)
                list.Add(new(Keys.StageSla(stage), Recruitment, SettingKind.Int, days.ToString(), 1, 365));

            list.AddRange(new SettingDefinition[]
            {
                new(Keys.ErpBaseUrl, Erp, SettingKind.Url, ""),
                new(Keys.ErpSubUrl, Erp, SettingKind.Text, "api/services", MaxLength: 200),
                new(Keys.ErpDataAreaId, Erp, SettingKind.Text, "", MaxLength: 20),
                new(Keys.ErpApplicationId, Erp, SettingKind.Text, "", MaxLength: 200),
                new(Keys.ErpClientSecret, Erp, SettingKind.Secret, "", MaxLength: 1000),
                new(Keys.ErpAuthority, Erp, SettingKind.Url, ""),

                new(Keys.HiresMode, RecruitmentErp, SettingKind.Select, "None", Options: new[] { "None", "Pull", "Push", "Both" }),
                new(Keys.HiresPushUrl, RecruitmentErp, SettingKind.Url, ""),
                new(Keys.HiresAuthHeaderName, RecruitmentErp, SettingKind.Text, "", MaxLength: 100),
                new(Keys.HiresAuthHeaderValue, RecruitmentErp, SettingKind.Secret, "", MaxLength: 2000),
                new(Keys.HiresMaxAttempts, RecruitmentErp, SettingKind.Int, "6", 1, 20),
                new(Keys.HiresTimeoutSeconds, RecruitmentErp, SettingKind.Int, "30", 5, 300),
                new(Keys.HiresPullApiKey, RecruitmentErp, SettingKind.Secret, "", MaxLength: 200, CanGenerate: true),
            });
            return list;
        }

        /// <summary>
        /// Where each setting used to live in appsettings.json. Read once per company by
        /// LegacySettingsImporter (API project) so moving to the database changes nothing; the sections can then be
        /// removed from appsettings.json.
        /// </summary>
        public static readonly IReadOnlyList<(string ConfigPath, string Key)> LegacyConfig = BuildLegacy();

        private static List<(string, string)> BuildLegacy()
        {
            var map = new List<(string, string)>
            {
                ("App:WebUrl", Keys.WebUrl),
                ("Recruitment:PortalBaseUrl", Keys.WebUrl),
                ("Recruitment:ApiBaseUrl", Keys.ApiBaseUrl),
                ("Recruitment:TimeZone", Keys.TimeZone),
                ("AttendanceOptions:AllowAdminAttendance", Keys.AllowAdminAttendance),
                ("Attendance:CorrectionMaxDays", Keys.CorrectionMaxDays),
                ("Attendance:OvertimeMaxPastDays", Keys.OvertimeMaxPastDays),
                ("Attendance:OvertimeMaxAheadDays", Keys.OvertimeMaxAheadDays),
                ("Attendance:RotationHorizonDays", Keys.RotationHorizonDays),
                ("Attendance:RotationMaxBackDays", Keys.RotationMaxBackDays),
                ("Workflow:EmailNotifications", Keys.EmailNotifications),
                ("Workflow:ReminderAfterHours", Keys.ReminderAfterHours),
                ("Workflow:DefaultSlaHours", Keys.DefaultSlaHours),
                ("Workflow:MaxEscalations", Keys.MaxEscalations),
                ("Employee:MaxProbationDays", Keys.MaxProbationDays),
                ("Employee:ContractAlertDays", Keys.ContractAlertDays),
                ("Employee:ProbationAlertDays", Keys.ProbationAlertDays),
                ("Employee:ClearanceRequiresHandover", Keys.ClearanceRequiresHandover),
                ("Recruitment:OnboardingEscalationDays", Keys.OnboardingEscalationDays),
                ("Recruitment:RetentionMonths", Keys.RetentionMonths),
                ("ERPEndPointConfig:BaseURL", Keys.ErpBaseUrl),
                ("ERPEndPointConfig:SubURL", Keys.ErpSubUrl),
                ("ERPEndPointConfig:DataAreaId", Keys.ErpDataAreaId),
                ("ERPEndPointConfig:ApplicationId", Keys.ErpApplicationId),
                ("ERPEndPointConfig:ClientSecret", Keys.ErpClientSecret),
                ("ERPEndPointConfig:Authority", Keys.ErpAuthority),
                ("Recruitment:Erp:Mode", Keys.HiresMode),
                ("Recruitment:Erp:PushUrl", Keys.HiresPushUrl),
                ("Recruitment:Erp:AuthHeaderName", Keys.HiresAuthHeaderName),
                ("Recruitment:Erp:AuthHeaderValue", Keys.HiresAuthHeaderValue),
                ("Recruitment:Erp:MaxAttempts", Keys.HiresMaxAttempts),
                ("Recruitment:Erp:TimeoutSeconds", Keys.HiresTimeoutSeconds),
            };
            foreach (var stage in DefaultStageSla.Keys)
                map.Add(($"Recruitment:SlaDays:{stage}", Keys.StageSla(stage)));
            return map;
        }
    }
}
