using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Recruitment;

/// <summary>What the current employee can see / do in the recruitment module.</summary>
public sealed class RecruitmentScope
{
    public int UserId { get; init; }
    public List<string> Roles { get; init; } = new();

    /// <summary>admin / superadmin / hr: everything of the tenant.</summary>
    public bool IsHrAdmin { get; init; }

    /// <summary>recruiter role: the openings assigned to him (or not assigned yet) and their candidates.</summary>
    public bool IsRecruiter { get; init; }

    /// <summary>HR or recruiter ("recruitment team").</summary>
    public bool IsTeam => IsHrAdmin || IsRecruiter;
}

/// <summary>
/// Shared plumbing of the recruitment services: roles / scope, names of users and branches,
/// running numbers, audit trail and notifications. Reuses the existing tables and services
/// (AspNetUsers, AspNetRoles, Branches, IPushNotification).
/// </summary>
public class RecruitmentCore
{
    public const string RecruiterRole = "recruiter";
    public static readonly string[] HrRoles = { "admin", "superadmin", "hr" };

    /// <summary>NotiTypeEnum.Recruitment = 33 (add it to NotiTypeEnum, see ServiceExtensions snippet).</summary>
    public const NotiTypeEnum NotificationType = (NotiTypeEnum)33;
    private const string NotificationTitle = "Recruitment";

    private readonly AppDbContext _db;
    private readonly ITenant _tenant;
    private readonly IPushNotification _push;
    private readonly ILogger<RecruitmentCore>? _logger;

    public RecruitmentCore(AppDbContext db, ITenant tenant, IPushNotification push, ILogger<RecruitmentCore>? logger = null)
    {
        _db = db;
        _tenant = tenant;
        _push = push;
        _logger = logger;
    }

    public AppDbContext Db => _db;

    /// <summary>Tenant of the current request (the API middleware defaults to 1 when the header is missing).</summary>
    public int TenantId => _tenant.SetDefualtTenant();// ?? 1;

    // ------------------------------------------------------------------ scope

    public async Task<RecruitmentScope> ScopeAsync(int userId)
    {
        var roles = await WorkflowAccess.GetUserRolesAsync(_db, userId);
        bool hr = roles.Any(r => HrRoles.Contains(r, StringComparer.OrdinalIgnoreCase));
        bool recruiter = roles.Any(r => string.Equals(r, RecruiterRole, StringComparison.OrdinalIgnoreCase));
        return new RecruitmentScope { UserId = userId, Roles = roles, IsHrAdmin = hr, IsRecruiter = recruiter };
    }

    /// <summary>Openings the user can see.</summary>
    public IQueryable<JobOpeningModel> VisibleOpenings(RecruitmentScope scope)
    {
        var q = _db.JobOpenings.AsQueryable();
        if (scope.IsHrAdmin) return q;
        if (scope.IsRecruiter)
            return q.Where(o => o.RecruiterId == null || o.RecruiterId == scope.UserId || o.HiringManagerId == scope.UserId);
        return q.Where(o => o.HiringManagerId == scope.UserId);
    }

    /// <summary>Applications the user can see (through the openings he can see).</summary>
    public IQueryable<JobApplicationModel> VisibleApplications(RecruitmentScope scope)
    {
        var openings = VisibleOpenings(scope).Select(o => o.Id);
        if (scope.IsTeam) return _db.JobApplications.Where(a => openings.Contains(a.JobOpeningId));
        // batch 2: interview panel members see the applications they interview (read only)
        int me = scope.UserId;
        var interviewed = _db.InterviewPanelMembers.Where(p => p.UserId == me).Select(p => p.Interview!.ApplicationId);
        return _db.JobApplications.Where(a => openings.Contains(a.JobOpeningId) || interviewed.Contains(a.Id));
    }

    /// <summary>
    /// Stage change done by the system (interview scheduled, offer sent...) or by a user, always in the history (BR-07).
    /// OnHold keeps the previous stage. Does not save.
    /// </summary>
    public void SetStage(JobApplicationModel a, ApplicationStage to, int? userId, string? reason = null, int? candidateId = null, string action = "StageChanged")
    {
        if (a.Stage == to) return;
        var from = a.Stage;
        if (to == ApplicationStage.OnHold) a.PreviousStage = from;
        else if (from == ApplicationStage.OnHold) a.PreviousStage = null;
        a.Stage = to;
        a.StageChangedAt = DateTime.UtcNow;
        a.LastStageReason = Trim(reason, 1000);
        if (to == ApplicationStage.Withdrawn) a.WithdrawnAt = DateTime.UtcNow;
        a.UpdatedBy = userId;
        a.UpdatedAt = DateTime.UtcNow;
        Audit(RecruitmentEntity.Application, a.Id, action, userId, from.ToString(), to.ToString(), reason, candidateId, tenantId: a.TenantId);
    }

    /// <summary>Moves forward only (pipeline order), e.g. scheduling a technical interview from "Shortlisted".</summary>
    public void AdvanceStage(JobApplicationModel a, ApplicationStage to, int? userId, string reason)
    {
        int cur = Array.IndexOf(ApplicationStages.Pipeline, a.Stage);
        int target = Array.IndexOf(ApplicationStages.Pipeline, to);
        if (cur >= 0 && target > cur) SetStage(a, to, userId, reason);
    }

    /// <summary>Recruitment team, or the recruiter of the opening.</summary>
    public static bool CanManageOpening(RecruitmentScope scope, JobOpeningModel o) =>
        scope.IsHrAdmin || (scope.IsRecruiter && (o.RecruiterId == null || o.RecruiterId == scope.UserId));

    // ------------------------------------------------------------------ names

    public async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int?> ids)
    {
        var list = ids.Where(i => i.HasValue && i.Value > 0).Select(i => i!.Value).Distinct().ToList();
        if (list.Count == 0) return new Dictionary<int, string>();
        // IgnoreQueryFilters: names of inactive employees stay visible in the history
        var rows = await _db.Users.IgnoreQueryFilters()
            .Where(u => list.Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName })
            .ToListAsync();
        return rows.ToDictionary(u => u.Id, u => !string.IsNullOrWhiteSpace(u.LastName) ? u.LastName! : u.FirstName ?? "");
    }

    public async Task<Dictionary<int, string>> BranchNamesAsync(IEnumerable<int?> ids, int? tenantId = null)
    {
        var list = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
        if (list.Count == 0) return new Dictionary<int, string>();
        var q = _db.Branches.IgnoreQueryFilters().Where(b => list.Contains(b.Id));
        if (tenantId.HasValue) q = q.Where(b => b.TenantId == tenantId.Value);
        return (await q.Select(b => new { b.Id, b.Name }).ToListAsync()).ToDictionary(b => b.Id, b => b.Name);
    }

    /// <summary>
    /// The current system has no departments master table: departments are the codes used in
    /// AspNetUsers.DepartmentCode. The code is also the display name.
    /// </summary>
    public static string? DepartmentName(string? code) => string.IsNullOrWhiteSpace(code) ? null : code;

    public static string? Name(Dictionary<int, string> names, int? id) =>
        id.HasValue && names.TryGetValue(id.Value, out var n) ? n : null;

    // ------------------------------------------------------------------ lookups

    public async Task<RecLookupsDto> LookupsAsync()
    {
        var branches = await _db.Branches.Select(b => new LookupItemDto { Value = b.Id.ToString(), Name = b.Name }).ToListAsync();

        var userDepts = await _db.Users.Where(u => u.DepartmentCode != null && u.DepartmentCode != "").Select(u => u.DepartmentCode!).Distinct().ToListAsync();
        var planDepts = await _db.ManpowerPlanLines.Select(l => l.DepartmentCode).Distinct().ToListAsync();
        var depts = userDepts.Concat(planDepts).Where(d => !string.IsNullOrWhiteSpace(d)).Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(d => d).Select(d => new LookupItemDto { Value = d, Name = DepartmentName(d)! }).ToList();

        var userJobs = await _db.Users.Where(u => u.JobName != null && u.JobName != "").Select(u => u.JobName!).Distinct().ToListAsync();
        var planJobs = await _db.ManpowerPlanLines.Select(l => l.JobTitle).Distinct().ToListAsync();
        var jobs = userJobs.Concat(planJobs).Where(j => !string.IsNullOrWhiteSpace(j)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(j => j).ToList();

        var recruiterIds = await (from ur in _db.UserRoles
                                  join r in _db.Roles on ur.RoleId equals r.Id
                                  where r.Name == RecruiterRole || r.Name == "hr"
                                  select ur.UserId).Distinct().ToListAsync();
        var recruiters = await _db.Users.Where(u => recruiterIds.Contains(u.Id))
            .Select(u => new UserLookupDto { Id = u.Id, Name = u.LastName != null && u.LastName != "" ? u.LastName : u.FirstName, JobName = u.JobName, DepartmentCode = u.DepartmentCode })
            .ToListAsync();

        return new RecLookupsDto { Branches = branches, Departments = depts, JobTitles = jobs, Recruiters = recruiters.OrderBy(r => r.Name).ToList() };
    }

    public async Task<List<UserLookupDto>> SearchUsersAsync(string? search, int take = 20)
    {
        var q = _db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(u => (u.FirstName != null && u.FirstName.Contains(s)) || (u.LastName != null && u.LastName.Contains(s)) || (u.UniqueId != null && u.UniqueId.Contains(s)));
        }
        return await q.OrderBy(u => u.LastName).Take(take)
            .Select(u => new UserLookupDto { Id = u.Id, Name = u.LastName != null && u.LastName != "" ? u.LastName : u.FirstName, JobName = u.JobName, DepartmentCode = u.DepartmentCode })
            .ToListAsync();
    }

    // ------------------------------------------------------------------ running numbers

    /// <summary>
    /// Next number of a series (REQ-2026-0001). The unique indexes (TenantId, Prefix, Year) and
    /// (TenantId, Number) make a rare concurrent duplicate fail instead of saving it twice.
    /// </summary>
    public async Task<string> NextNumberAsync(string prefix, int tenantId, int? year = null, int digits = 4)
    {
        int y = year ?? DateTime.UtcNow.Year;
        var seq = await _db.RecruitmentSequences.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Prefix == prefix && s.Year == y);
        if (seq == null)
        {
            seq = new RecruitmentSequenceModel { Prefix = prefix, Year = y, LastValue = 0, TenantId = tenantId, CreatedAt = DateTime.UtcNow };
            _db.RecruitmentSequences.Add(seq);
        }
        seq.LastValue++;
        seq.UpdatedAt = DateTime.UtcNow;
        return $"{prefix}-{y}-{seq.LastValue.ToString().PadLeft(digits, '0')}";
    }

    // ------------------------------------------------------------------ audit

    public void Audit(RecruitmentEntity entity, int entityId, string action, int? userId, string? from = null, string? to = null,
        string? reason = null, int? candidateId = null, string? details = null, int? tenantId = null)
    {
        var row = new RecruitmentAuditModel
        {
            Entity = entity,
            EntityId = entityId,
            Action = action,
            FromStatus = from,
            ToStatus = to,
            Reason = Trim(reason, 1000),
            CandidateId = candidateId,
            Details = Trim(details, 4000),
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };
        if (tenantId.HasValue) row.TenantId = tenantId.Value;
        _db.RecruitmentAudit.Add(row);
    }

    /// <summary>Audit for records that are added in the same SaveChanges (Id not known yet).</summary>
    public void AuditLater(RecruitmentEntity entity, Func<int> entityId, string action, int? userId, string? to = null,
        string? reason = null, int? candidateId = null, int? tenantId = null)
    {
        _pendingAudits.Add(() => Audit(entity, entityId(), action, userId, null, to, reason, candidateId, null, tenantId));
    }

    private readonly List<Action> _pendingAudits = new();

    /// <summary>Writes the audits registered with AuditLater (call after the first SaveChanges).</summary>
    public async Task FlushPendingAuditsAsync()
    {
        if (_pendingAudits.Count == 0) return;
        foreach (var a in _pendingAudits) a();
        _pendingAudits.Clear();
        await _db.SaveChangesAsync();
    }

    public async Task<List<RecAuditDto>> HistoryAsync(RecruitmentEntity entity, int entityId)
    {
        var rows = await _db.RecruitmentAudit
            .Where(a => a.Entity == entity && a.EntityId == entityId)
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .ToListAsync();
        var names = await UserNamesAsync(rows.Select(r => r.CreatedBy));
        return rows.Select(r => new RecAuditDto
        {
            Action = r.Action,
            FromStatus = r.FromStatus,
            ToStatus = r.ToStatus,
            Reason = r.Reason,
            ByName = r.CandidateId.HasValue ? null : Name(names, r.CreatedBy),
            ByCandidate = r.CandidateId.HasValue,
            At = r.CreatedAt
        }).ToList();
    }

    // ------------------------------------------------------------------ workflow view

    public async Task<List<WorkflowStepViewDto>> WorkflowStepsAsync(int? workflowInstanceId)
    {
        if (!workflowInstanceId.HasValue) return new List<WorkflowStepViewDto>();
        var steps = await _db.WorkflowStepInstances
            .Where(s => s.WorkflowInstanceId == workflowInstanceId.Value)
            .OrderBy(s => s.Id)
            .ToListAsync();
        var stepIds = steps.Select(x => x.StepId).Distinct().ToList();
        var stepOrders = (await _db.WorkflowSteps.IgnoreQueryFilters().Where(s => stepIds.Contains(s.Id)).Select(s => new { s.Id, s.StepOrder }).ToListAsync())
            .ToDictionary(s => s.Id, s => s.StepOrder);
        var names = await UserNamesAsync(steps.SelectMany(s => new[] { s.AssignedToUserId, s.ActionByUserId, s.OnBehalfOfUserId }));
        return steps.Select(s => new WorkflowStepViewDto
        {
            StepOrder = stepOrders.TryGetValue(s.StepId, out var o) ? o : 0,
            Status = s.Status.ToString(),
            AssignedTo = s.AssignedToUserId.HasValue ? Name(names, s.AssignedToUserId) : s.AssignedRole,
            ActionBy = Name(names, s.ActionByUserId),
            OnBehalfOf = Name(names, s.OnBehalfOfUserId),
            Comment = s.Comment,
            ActionDate = s.ActionDate
        }).ToList();
    }

    // ------------------------------------------------------------------ notifications

    public async Task NotifyAsync(int? userId, string message)
    {
        if (!userId.HasValue || userId.Value <= 0) return;
        try
        {
            await _push.SendPushToUser(userId.Value, message, NotificationTitle, NotificationType);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Recruitment notification to {User} failed", userId);
        }
    }

    public async Task NotifyRoleAsync(string role, string message)
    {
        var ids = await (from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id where r.Name == role select ur.UserId).Distinct().ToListAsync();
        foreach (var id in ids) await NotifyAsync(id, message);
    }

    // ------------------------------------------------------------------ helpers

    public static string? Trim(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        return s.Length <= max ? s : s[..max];
    }
}
