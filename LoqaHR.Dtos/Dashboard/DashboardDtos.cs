namespace LoqaHR.Dtos.Dashboard
{
    // ---------------------------------------------------------------- shared
    /// <summary>one bar / slice: key = stable id (enum name or entity id), label = display text</summary>
    public class NamedValue
    {
        public string Key { get; set; }
        public string Label { get; set; }
        public decimal Value { get; set; }
    }

    /// <summary>one point of a time series; Period = "yyyy-MM" (months) or "yyyy-MM-dd" (days)</summary>
    public class SeriesPoint
    {
        public string Period { get; set; }
        public Dictionary<string, decimal> Values { get; set; } = new();
    }

    public class PeriodDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
    }

    // ===================================================== company (HR) dashboard
    public class CompanyDashboardDto
    {
        public PeriodDto Period { get; set; }
        public DateTime GeneratedAt { get; set; }

        public WorkforceKpis Workforce { get; set; }
        public TodayKpis Today { get; set; }
        public ApprovalKpis Approvals { get; set; }

        /// <summary>requests created in the period, per type, with status split</summary>
        public List<RequestTypeStats> Requests { get; set; }
        /// <summary>last 12 months, Values keyed by request type (leave, permission, ...)</summary>
        public List<SeriesPoint> RequestsTrend { get; set; }

        /// <summary>last 30 days, Values: present (distinct employees checked in)</summary>
        public List<SeriesPoint> AttendanceTrend { get; set; }
        /// <summary>approved leave days in the period by leave type</summary>
        public List<NamedValue> LeaveDaysByType { get; set; }
        public List<UpcomingLeave> UpcomingLeaves { get; set; }

        public List<NamedValue> HeadcountByTeam { get; set; }
        public List<NamedValue> HeadcountByGender { get; set; }

        public RecruitmentKpis Recruitment { get; set; }
        public EvaluationKpis Evaluation { get; set; }
        public MoneyKpis Money { get; set; }
    }

    public class WorkforceKpis
    {
        public int ActiveEmployees { get; set; }
        public int Joiners { get; set; }
        public int Leavers { get; set; }
        /// <summary>leavers / average headcount in the period, %</summary>
        public decimal TurnoverRate { get; set; }
        public int ActiveEmployeesPrevious { get; set; }
    }

    public class TodayKpis
    {
        public DateTime Date { get; set; }
        public bool IsHoliday { get; set; }
        public int Present { get; set; }
        public int CheckedOut { get; set; }
        public int OnLeave { get; set; }
        /// <summary>active - present - on leave (not "absent": shifts may start later)</summary>
        public int NotCheckedIn { get; set; }
        public int OnPermission { get; set; }
    }

    public class ApprovalKpis
    {
        public int Pending { get; set; }
        public int PendingOverThreeDays { get; set; }
        public decimal OldestPendingDays { get; set; }
        /// <summary>pending workflow steps grouped by workflow type</summary>
        public List<NamedValue> PendingByType { get; set; }
        /// <summary>approved / decided requests in the period, %</summary>
        public decimal ApprovalRate { get; set; }
    }

    public class RequestTypeStats
    {
        /// <summary>leave | permission | travel | training | loan | expense | resignation | document | exitVisa | clearance | salaryCertificate</summary>
        public string Type { get; set; }
        public int Total { get; set; }
        public int Pending { get; set; }
        public int Approved { get; set; }
        public int Rejected { get; set; }
        public int Cancelled { get; set; }
        /// <summary>false for request tables without a status column (counts only)</summary>
        public bool HasStatus { get; set; } = true;
    }

    public class UpcomingLeave
    {
        public int UserId { get; set; }
        public string EmployeeName { get; set; }
        public string LeaveType { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public int Days { get; set; }
    }

    public class RecruitmentKpis
    {
        public int OpenJobs { get; set; }
        public int OpenVacancies { get; set; }
        public int Applications { get; set; }
        public int Hires { get; set; }
        /// <summary>applications received in the period by current stage (funnel order)</summary>
        public List<NamedValue> ByStage { get; set; }
        public List<NamedValue> BySource { get; set; }
    }

    public class EvaluationKpis
    {
        public int? CycleId { get; set; }
        public string CycleName { get; set; }
        public string CycleStatus { get; set; }
        public DateTime? EndDate { get; set; }
        public int Participants { get; set; }
        public int AssignmentsTotal { get; set; }
        public int AssignmentsSubmitted { get; set; }
        public decimal CompletionRate { get; set; }
    }

    public class MoneyKpis
    {
        public decimal LoansApproved { get; set; }
        public decimal ExpensesApproved { get; set; }
        public decimal ExpensesPending { get; set; }
    }

    // ===================================================== platform (superadmin) dashboard
    public class PlatformDashboardDto
    {
        public PeriodDto Period { get; set; }
        public DateTime GeneratedAt { get; set; }

        public int Companies { get; set; }
        public int ActiveCompanies { get; set; }
        public int TrialCompanies { get; set; }
        public int ExpiredCompanies { get; set; }
        public int NewCompanies { get; set; }
        public int NewCompaniesPrevious { get; set; }

        /// <summary>monthly recurring revenue of paid, unexpired subscriptions (yearly price / 12)</summary>
        public decimal Mrr { get; set; }
        public decimal Revenue { get; set; }
        public decimal RevenuePrevious { get; set; }
        /// <summary>trial companies that became Active, % of trials started in the last 12 months</summary>
        public decimal TrialConversionRate { get; set; }

        public int TotalEmployees { get; set; }
        public int ActiveUsersToday { get; set; }

        /// <summary>last 12 months: Values { signups, revenue }</summary>
        public List<SeriesPoint> Monthly { get; set; }
        public List<NamedValue> ByStatus { get; set; }
        public List<NamedValue> ByPlan { get; set; }

        public List<CompanyRow> TrialsEndingSoon { get; set; }
        public List<CompanyRow> RecentSignups { get; set; }
        public List<CompanyRow> TopCompanies { get; set; }
    }

    public class CompanyRow
    {
        public int TenantId { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Plan { get; set; }
        public string Status { get; set; }
        public int Employees { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? SubscriptionEnds { get; set; }
    }
}
