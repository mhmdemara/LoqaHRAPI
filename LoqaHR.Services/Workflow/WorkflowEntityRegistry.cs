using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Assets;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Access.Models.WorkerRequestsModel;

namespace LoqaHR.Services.Workflow;

/// <summary>
/// One place that knows every entity that runs through the workflow:
///   - its CLR type (to load it for conditions),
///   - a display name,
///   - how to write the final Approved / Rejected status back to it.
/// To put a new request type under workflow: add one line here and call StartWorkflowAsync("Name", id, userId, null).
/// </summary>
public static class WorkflowEntityRegistry
{
    public sealed class Entry
    {
        public string Name { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public Type ModelType { get; init; } = typeof(object);
        public Action<object, RequestStatus, int?, DateTime> ApplyStatus { get; init; } = (_, _, _, _) => { };
    }

    private static readonly Dictionary<string, Entry> Entries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["LeaveRequests"] = E<LeaveRequestModel>("LeaveRequests", "Leave request", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["ResignationRequests"] = E<ResignationRequestModel>("ResignationRequests", "Resignation request", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["LoanRequests"] = E<LoanRequestModel>("LoanRequests", "Loan request", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        // FIX: was always set to Approved, even on reject
        ["BankInstallationRequests"] = E<BankInstallationModel>("BankInstallationRequests", "Bank installation request", (m, s, by, on) => { m.WorkflowState = ToWorkflowState(s); m.ApprovedBy = by; m.ApprovedOn = on; }),
        // FIX: status was never updated
        ["PermissionRequests"] = E<PermissionRequestModel>("PermissionRequests", "Permission request", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["VisaExitRequests"] = E<VisaExitRequestModel>("VisaExitRequests", "Exit / re-entry visa request", (m, s, by, on) => { m.WorkflowState = ToWorkflowState(s); m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["ClearanceRequests"] = E<ClearanceRequestModel>("ClearanceRequests", "Clearance request", (m, s, by, on) => { m.WorkflowState = ToWorkflowState(s); m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["TravelRequests"] = E<TravelRequestModel>("TravelRequests", "Travel request", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["TransferRequest"] = E<TransferWorkerModel>("TransferRequest", "Transfer request", (m, s, by, on) => { m.WorkflowState = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["ExpenseRequests"] = E<ExpenseRequestModel>("ExpenseRequests", "Expense request", (m, s, by, on) => { m.Status = s; m.Approvedby = by; m.ApprovedOn = on; }),
        // FIX: was missing -> final approval of training requests was never saved
        // Phase 1: time & attendance (the attendance record / approved minutes are written by AttendanceWorkflow)
        ["AttendanceCorrections"] = E<AttendanceCorrectionRequestModel>("AttendanceCorrections", "Attendance correction", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["OvertimeRequests"] = E<OvertimeRequestModel>("OvertimeRequests", "Overtime / on-call request", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        // employee lifecycle (the decision is applied to the probation by ProbationWorkflow)
        ["ProbationEvaluations"] = E<ProbationEvaluationModel>("ProbationEvaluations", "Probation evaluation", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["EmployeeActions"] = E<EmployeeActionRequestModel>("EmployeeActions", "Promotion / termination / rehire", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["ProvisioningRequests"] = E<ProvisioningRequestModel>("ProvisioningRequests", "Provisioning request", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        // learning & development: a self-request to join a course session (the seat is handled by LearningWorkflow)
        ["TrainingEnrollments"] = E<EnrollmentModel>("TrainingEnrollments", "Training enrollment", (m, s, by, on) =>
        {
            if (m.Status != EnrollmentStatus.PendingApproval) return;
            m.Status = s switch
            {
                RequestStatus.Approved => EnrollmentStatus.Enrolled,
                RequestStatus.Rejected => EnrollmentStatus.Rejected,
                RequestStatus.Cancelled => EnrollmentStatus.Cancelled,
                _ => EnrollmentStatus.PendingApproval
            };
            if (s == RequestStatus.Approved) { m.ApprovedBy = by; m.ApprovedOn = on; }
        }),
        // fixed assets: approval of a new asset, and again when its branch changes (edits of the values are applied directly)
        ["Assets"] = E<AssetModel>("Assets", "Asset", (m, s, by, on) => { m.WorkflowStatus = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        ["TrainingRequests"] = E<TrainingRequestModel>("TrainingRequests", "Training request", (m, s, by, on) => { m.Status = s; m.ApprovedBy = by; m.ApprovedOn = on; }),
        // FIX: was missing (model has no status column, only ApprovedBy / ApprovedOn)
        ["RelativesRequests"] = E<RelativesRequestModel>("RelativesRequests", "Relatives request", (m, s, by, on) => { m.ApprovedBy = by; m.ApprovedOn = on; }),
        // NEW: recruitment
        ["JobRequisitions"] = E<JobRequisitionModel>("JobRequisitions", "Job requisition", (m, s, by, on) =>
        {
            m.Status = s switch
            {
                RequestStatus.Approved => RequisitionStatus.Approved,
                RequestStatus.Rejected => RequisitionStatus.Rejected,
                RequestStatus.Cancelled => RequisitionStatus.Cancelled,
                _ => RequisitionStatus.PendingApproval
            };
            if (s == RequestStatus.Approved) { m.ApprovedAt = on; m.ApprovedBy = by; }
        }),
        // NEW: recruitment batch 2 (the application / offer follow-up is done by the IWorkflowDecisionHandler)
        ["HiringRecommendations"] = E<HiringRecommendationModel>("HiringRecommendations", "Hiring recommendation", (m, s, by, on) =>
        {
            m.Status = s switch
            {
                RequestStatus.Approved => HiringRecommendationStatus.Approved,
                RequestStatus.Rejected => HiringRecommendationStatus.Rejected,
                RequestStatus.Cancelled => HiringRecommendationStatus.Cancelled,
                _ => HiringRecommendationStatus.PendingApproval
            };
            if (s == RequestStatus.Approved) { m.ApprovedAt = on; m.ApprovedBy = by; }
        }),
        ["JobOffers"] = E<JobOfferVersionModel>("JobOffers", "Job offer", (m, s, by, on) =>
        {
            m.Status = s switch
            {
                RequestStatus.Approved => OfferVersionStatus.Approved,
                RequestStatus.Rejected => OfferVersionStatus.Rejected,
                RequestStatus.Cancelled => OfferVersionStatus.Draft,
                _ => OfferVersionStatus.PendingApproval
            };
            if (s == RequestStatus.Approved) { m.ApprovedAt = on; m.ApprovedBy = by; }
        }),
    };

    public static IReadOnlyCollection<Entry> All => Entries.Values;

    public static Entry? Find(string? name) => name != null && Entries.TryGetValue(name, out var e) ? e : null;

    public static string DisplayName(string? name) => Find(name)?.DisplayName ?? name ?? "Request";

    // ------------------------------------------------------------------ condition fields

    public sealed class FieldInfo
    {
        public string Name { get; init; } = string.Empty;
        /// <summary>number | text | date | bool | enum</summary>
        public string Type { get; init; } = "text";
        public List<string>? Options { get; init; }
    }

    private static readonly HashSet<string> HiddenFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id", "Tenant", "TenantId", "CreatedBy", "UpdatedBy", "UpdatedAt", "ApprovedBy", "ApprovedOn", "Approvedby",
        "UserId", "IsIntegrated", "IsCanceledIntegrated", "Document", "ImgUrl", "Status", "WorkflowState",
        "EOSTransCodeId", "CodeId", "VacationCodeId",
        // recruitment (technical columns)
        "RequisitionNumber", "WorkflowInstanceId", "FilledCount", "SubmittedAt", "ApprovedAt", "PlanLineId", "LastDecisionReason",
        "ReplacedEmployeeId", "ReportingToId", "HiringManagerId",
        // recruitment batch 2
        "RecommendationNumber", "ApplicationId", "JobOpeningId", "OfferId", "ReportingManagerId", "LetterHtmlEn", "LetterHtmlAr",
        // time & attendance
        "AttendanceId", "AppliedAttendanceId", "OriginalCheckIn", "OriginalCheckOut",
        "ProbationId", "EvaluatorId", "AppliedAt", "OldManagerId", "NewManagerId",
        // fixed assets
        "LastChangeRequestId", "NeedsErpUpdate", "ValuesUpdatedAt", "ValuesUpdatedBy", "ErpUpdatedAt", "WorkflowStatus",
        "WorkflowRequesterId", "WorkflowStartedAt", "BranchSelfServicID", "Department", "WorkerResponsible",
        "Justification", "HrRecommendation", "HiringManagerRecommendation", "Benefits", "NegotiationNote", "ChangeReason", "WorkingHours",
    };

    /// <summary>Requester (AppUser) fields usable as Requester.X</summary>
    private static readonly string[] RequesterFields =
    {
        nameof(AppUser.JobName), nameof(AppUser.Designation), nameof(AppUser.DepartmentCode), nameof(AppUser.BusinessUnitCode),
        nameof(AppUser.Gender), nameof(AppUser.TeamId), nameof(AppUser.ParentId), nameof(AppUser.BaseSalary),
        nameof(AppUser.DateOfJoining), nameof(AppUser.UniqueId),
    };

    public static List<FieldInfo> ConditionFields(string targetEntity)
    {
        var list = new List<FieldInfo>();
        var entry = Find(targetEntity);
        if (entry != null)
        {
            list.AddRange(entry.ModelType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0 && !HiddenFields.Contains(p.Name) && IsScalar(p.PropertyType))
                .Select(p => Describe(p.Name, p.PropertyType)));
        }

        list.AddRange(RequesterFields
            .Select(n => typeof(AppUser).GetProperty(n))
            .Where(p => p != null)
            .Select(p => Describe("Requester." + p!.Name, p.PropertyType)));
        list.Add(new FieldInfo { Name = "Requester.YearsOfService", Type = "number" });
        list.Add(new FieldInfo { Name = "Requester.Roles", Type = "text" });
        return list.OrderBy(f => f.Name.StartsWith("Requester.") ? 1 : 0).ThenBy(f => f.Name).ToList();
    }

    /// <summary>Values available to the condition at runtime.</summary>
    public static Dictionary<string, object?> BuildConditionValues(object? entity, AppUser? requester, IEnumerable<string>? requesterRoles)
    {
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (entity != null)
        {
            foreach (var p in entity.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (!p.CanRead || p.GetIndexParameters().Length > 0 || !IsScalar(p.PropertyType)) continue;
                try { values[p.Name] = p.GetValue(entity); } catch { /* computed property failed (e.g. divide by zero) */ }
            }
        }

        foreach (var n in RequesterFields)
            values["Requester." + n] = requester == null ? null : typeof(AppUser).GetProperty(n)?.GetValue(requester);

        values["Requester.YearsOfService"] = requester?.DateOfJoining == null
            ? null
            : Math.Round((decimal)(DateTime.Today - requester.DateOfJoining.Value.Date).TotalDays / 365.25m, 2);
        values["Requester.Roles"] = requesterRoles == null ? "" : "," + string.Join(",", requesterRoles) + ",";
        return values;
    }

    /// <summary>Loads the request with its reference navigations (computed properties like LeaveRequestModel.TotalDays need LeaveType).</summary>
    public static async System.Threading.Tasks.Task<object?> LoadEntityAsync(LoqaHR.Access.DbContext.AppDbContext db, string? targetEntity, int id)
    {
        var entry = Find(targetEntity);
        if (entry == null) return null;
        var entity = await db.FindAsync(entry.ModelType, id);
        if (entity == null) return null;
        foreach (var reference in db.Entry(entity).References)
        {
            if (!reference.IsLoaded)
            {
                try { await reference.LoadAsync(); } catch { /* optional navigation */ }
            }
        }
        return entity;
    }

    // ------------------------------------------------------------------ helpers

    private static Entry E<T>(string name, string display, Action<T, RequestStatus, int?, DateTime> apply) where T : class => new()
    {
        Name = name,
        DisplayName = display,
        ModelType = typeof(T),
        ApplyStatus = (o, s, by, on) => apply((T)o, s, by, on)
    };

    private static WorkflowState ToWorkflowState(RequestStatus s) => s switch
    {
        RequestStatus.Approved => WorkflowState.Approved,
        RequestStatus.Rejected => WorkflowState.Rejected,
        RequestStatus.Cancelled => WorkflowState.Canceled,
        _ => WorkflowState.PendingApproval
    };

    private static bool IsScalar(Type t)
    {
        t = Nullable.GetUnderlyingType(t) ?? t;
        return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t == typeof(DateTime)
               || t == typeof(TimeSpan) || t == typeof(DateOnly) || t == typeof(TimeOnly);
    }

    private static FieldInfo Describe(string name, Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        if (t.IsEnum) return new FieldInfo { Name = name, Type = "enum", Options = System.Enum.GetNames(t).ToList() };
        if (t == typeof(bool)) return new FieldInfo { Name = name, Type = "bool" };
        if (t == typeof(DateTime) || t == typeof(DateOnly)) return new FieldInfo { Name = name, Type = "date" };
        if (t == typeof(string)) return new FieldInfo { Name = name, Type = "text" };
        return new FieldInfo { Name = name, Type = "number" };   // numbers, TimeSpan (hours)
    }
}
