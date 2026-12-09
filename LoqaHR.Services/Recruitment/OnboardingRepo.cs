using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

public interface IOnboardingRepo
{
    Task<ResponseDTO> GetTaskTemplates();
    Task<ResponseDTO> SaveTaskTemplate(int userId, OnboardingTaskTemplateDto m);
    Task<ResponseDTO> DeleteTaskTemplate(int userId, int id);
    Task<ResponseDTO> GetAssignees();
    Task<ResponseDTO> SaveAssignees(int userId, List<PartyAssigneeDto> list);
    Task<ResponseDTO> GetPlans(int userId, OnboardingFilterDto f);
    Task<ResponseDTO> GetPlan(int userId, int id);
    Task<ResponseDTO> MyTasks(int userId, string? filter);
    Task<ResponseDTO> UpdateTask(int userId, int taskId, UpdateTaskDto m);
    Task<ResponseDTO> ReassignTask(int userId, int taskId, int assigneeId);
    Task<ResponseDTO> AddTask(int userId, AddTaskDto m);
    Task<ResponseDTO> ConfirmJoining(int userId, int planId, ConfirmJoiningDto m);
    Task<ResponseDTO> ManagerConfirm(int userId, int planId);
    Task<ResponseDTO> CancelPlan(int userId, int planId, string? reason);
    Task<ResponseDTO> PortalGet(CandidateIdentity me);
    Task<ResponseDTO> PortalConfirm(CandidateIdentity me, int planId);
}

/// <summary>
/// Section 15: the plan is created when the employee is created (hiring completed). Tasks come from the
/// templates (company / branch / department / job title), each one goes to the responsible employee of its party
/// (HR, IT, Administration, Finance, Security) or to the direct manager. Overdue tasks are reminded every day and
/// escalated after the company setting Recruitment.OnboardingEscalationDays. The plan closes (BR-18) when the
/// mandatory tasks are done and HR (actual joining date) + the manager confirmed.
/// </summary>
public class OnboardingRepo : IOnboardingRepo
{
    private readonly RecruitmentCore _core;
    private readonly RecruitmentMessaging _msg;
    private AppDbContext _db => _core.Db;

    public OnboardingRepo(RecruitmentCore core, RecruitmentMessaging msg)
    {
        _core = core;
        _msg = msg;
    }

    private static readonly OnboardingTaskStatus[] Closed = { OnboardingTaskStatus.Completed, OnboardingTaskStatus.Rejected };

    // ------------------------------------------------------------------ setup (HR)

    public async Task<ResponseDTO> GetTaskTemplates()
    {
        await EnsureDefaultsAsync(_core.TenantId);
        var rows = await _db.OnboardingTaskTemplates.OrderBy(t => t.Party).ThenBy(t => t.SortOrder).ThenBy(t => t.DueDaysFromJoining).ToListAsync();
        return ResponseDTO.Succeeded("Done", rows.Select(t => new OnboardingTaskTemplateDto
        {
            Id = t.Id, Name = t.Name, NameAr = t.NameAr, Description = t.Description, Party = t.Party, Category = t.Category, Priority = t.Priority, DueDaysFromJoining = t.DueDaysFromJoining,
            IsMandatory = t.IsMandatory, BranchId = t.BranchId, DepartmentCode = t.DepartmentCode, JobTitle = t.JobTitle, IsActive = t.IsActive, SortOrder = t.SortOrder
        }).ToList());
    }

    public async Task<ResponseDTO> SaveTaskTemplate(int userId, OnboardingTaskTemplateDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR changes the onboarding templates");
        if (string.IsNullOrWhiteSpace(m.Name)) return ResponseDTO.Error("Name is required");
        if (m.DueDaysFromJoining is < -60 or > 180) return ResponseDTO.Error("The due day must be between -60 and 180 days from joining");
        OnboardingTaskTemplateModel t;
        if (m.Id == 0)
        {
            t = new OnboardingTaskTemplateModel { CreatedBy = userId, CreatedAt = DateTime.UtcNow };
            _db.OnboardingTaskTemplates.Add(t);
        }
        else
        {
            var found = await _db.OnboardingTaskTemplates.FirstOrDefaultAsync(x => x.Id == m.Id);
            if (found == null) return ResponseDTO.Error("Template not found");
            t = found;
        }
        t.Name = RecruitmentCore.Trim(m.Name, 200)!;
        t.NameAr = RecruitmentCore.Trim(m.NameAr, 200);
        t.Description = RecruitmentCore.Trim(m.Description, 1000);
        t.Party = m.Party;
        t.Category = Enum.IsDefined(m.Category) ? m.Category : OnboardingTaskCategory.General;
        t.Priority = m.Priority;
        t.DueDaysFromJoining = m.DueDaysFromJoining;
        t.IsMandatory = m.IsMandatory;
        t.BranchId = m.BranchId;
        t.DepartmentCode = RecruitmentCore.Trim(m.DepartmentCode, 50);
        t.JobTitle = RecruitmentCore.Trim(m.JobTitle, 150);
        t.IsActive = m.IsActive;
        t.SortOrder = m.SortOrder;
        t.UpdatedBy = userId;
        t.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Setup, t.Id, m.Id == 0 ? "OnboardingTemplateCreated" : "OnboardingTemplateUpdated", userId, details: t.Name);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", t.Id);
    }

    public async Task<ResponseDTO> DeleteTaskTemplate(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR changes the onboarding templates");
        var t = await _db.OnboardingTaskTemplates.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return ResponseDTO.Error("Template not found");
        if (await _db.OnboardingTasks.AnyAsync(x => x.TemplateId == id))
        {
            t.IsActive = false;
            t.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("The template is used: it was deactivated");
        }
        _db.OnboardingTaskTemplates.Remove(t);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }

    public async Task EnsureDefaultsAsync(int tenantId)
    {
        if (await _db.OnboardingTaskTemplates.IgnoreQueryFilters().AnyAsync(t => t.TenantId == tenantId)) return;
        var now = DateTime.UtcNow;
        int n = 1;
        void Add(OnboardingParty p, string en, string ar, int days, bool mandatory = true, TaskPriority pr = TaskPriority.Normal,
                 OnboardingTaskCategory category = OnboardingTaskCategory.General) =>
            _db.OnboardingTaskTemplates.Add(new OnboardingTaskTemplateModel
            {
                Party = p, Category = category, Name = en, NameAr = ar, DueDaysFromJoining = days, IsMandatory = mandatory, Priority = pr, IsActive = true, SortOrder = n++,
                TenantId = tenantId, CreatedAt = now, UpdatedAt = now
            });
        Add(OnboardingParty.Hr, "Sign the employment contract", "توقيع عقد العمل", 0, true, TaskPriority.High);
        Add(OnboardingParty.Hr, "Open the employee file", "فتح ملف الموظف", 0);
        Add(OnboardingParty.Hr, "Policies and orientation session", "التعريف بالسياسات والجلسة التعريفية", 2, true, TaskPriority.Normal, OnboardingTaskCategory.Orientation);
        Add(OnboardingParty.It, "Create the e-mail account", "إنشاء البريد الإلكتروني", -2, true, TaskPriority.High, OnboardingTaskCategory.Provisioning);
        Add(OnboardingParty.It, "Prepare the laptop / device", "تجهيز الجهاز", -1, true, TaskPriority.Normal, OnboardingTaskCategory.Provisioning);
        Add(OnboardingParty.It, "System access and permissions", "الحسابات والصلاحيات على الأنظمة", 0, true, TaskPriority.Normal, OnboardingTaskCategory.Provisioning);
        Add(OnboardingParty.Administration, "Desk, badge and equipment", "المكتب والبطاقة والتجهيزات", -1, true, TaskPriority.Normal, OnboardingTaskCategory.Provisioning);
        Add(OnboardingParty.Finance, "Check bank and payroll data", "مراجعة بيانات البنك والرواتب", 5);
        Add(OnboardingParty.HiringManager, "Responsibilities and 30/60/90-day plan", "تحديد المسؤوليات وخطة أول 30/60/90 يومًا", 7, true, TaskPriority.Normal, OnboardingTaskCategory.Orientation);
        Add(OnboardingParty.Security, "Building access permit", "تصريح الدخول", -1, false, TaskPriority.Normal, OnboardingTaskCategory.Provisioning);
        await _db.SaveChangesAsync();
    }

    public async Task<ResponseDTO> GetAssignees()
    {
        var rows = await _db.OnboardingPartyAssignees.OrderBy(a => a.Party).ThenBy(a => a.BranchId).ToListAsync();
        var names = await _core.UserNamesAsync(rows.Select(r => (int?)r.UserId));
        var branches = await _core.BranchNamesAsync(rows.Select(r => r.BranchId));
        return ResponseDTO.Succeeded("Done", rows.Select(r => new PartyAssigneeDto
        {
            Id = r.Id, Party = r.Party, UserId = r.UserId, UserName = RecruitmentCore.Name(names, r.UserId), BranchId = r.BranchId, BranchName = RecruitmentCore.Name(branches, r.BranchId)
        }).ToList());
    }

    public async Task<ResponseDTO> SaveAssignees(int userId, List<PartyAssigneeDto> list)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR sets the responsible employees");
        if (list.Any(x => x.Party is OnboardingParty.HiringManager or OnboardingParty.Employee)) return ResponseDTO.Error("The manager and the employee are known from the hire");
        if (list.Any(x => x.UserId <= 0)) return ResponseDTO.Error("Choose an employee on every line");
        if (list.GroupBy(x => new { x.Party, x.BranchId }).Any(g => g.Count() > 1)) return ResponseDTO.Error("One responsible employee per party and branch");
        var ids = list.Select(x => x.UserId).Distinct().ToList();
        if (await _db.Users.CountAsync(u => ids.Contains(u.Id)) != ids.Count) return ResponseDTO.Error("Employee not found");
        _db.OnboardingPartyAssignees.RemoveRange(await _db.OnboardingPartyAssignees.ToListAsync());
        foreach (var x in list)
            _db.OnboardingPartyAssignees.Add(new OnboardingPartyAssigneeModel { Party = x.Party, UserId = x.UserId, BranchId = x.BranchId, CreatedBy = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        _core.Audit(RecruitmentEntity.Setup, 0, "OnboardingAssigneesUpdated", userId, details: list.Count + " line(s)");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved");
    }

    // ------------------------------------------------------------------ plan creation

    /// <summary>Called when the hire is completed (works without a request tenant: explicit TenantId). Idempotent.</summary>
    public async Task<int> CreatePlanAsync(HiringRecordModel h)
    {
        int tenantId = h.TenantId;
        var existing = await _db.OnboardingPlans.IgnoreQueryFilters().FirstOrDefaultAsync(p => p.HiringRecordId == h.Id && p.TenantId == tenantId);
        if (existing != null) return existing.Id;
        await EnsureDefaultsAsync(tenantId);
        var opening = await _db.JobOpenings.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == h.JobOpeningId);
        var now = DateTime.UtcNow;
        var plan = new OnboardingPlanModel
        {
            HiringRecordId = h.Id, ApplicationId = h.ApplicationId, CandidateId = h.CandidateId, EmployeeName = h.FullName, EmployeeNumber = h.EmployeeNumber,
            JobTitle = h.JobTitle, DepartmentCode = h.DepartmentCode, BranchId = h.BranchId, ManagerId = h.ManagerId ?? opening?.HiringManagerId,
            JoiningDate = h.JoiningDate, Status = OnboardingPlanStatus.InProgress, TenantId = tenantId, CreatedAt = now, UpdatedAt = now
        };
        var templates = (await _db.OnboardingTaskTemplates.IgnoreQueryFilters().Where(t => t.TenantId == tenantId && t.IsActive).ToListAsync())
            .Where(t => (t.BranchId == null || t.BranchId == h.BranchId)
                        && (t.DepartmentCode == null || string.Equals(t.DepartmentCode, h.DepartmentCode, StringComparison.OrdinalIgnoreCase))
                        && (t.JobTitle == null || string.Equals(t.JobTitle, h.JobTitle, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(t => t.DueDaysFromJoining).ThenBy(t => t.SortOrder).ToList();
        var assignees = await _db.OnboardingPartyAssignees.IgnoreQueryFilters().Where(a => a.TenantId == tenantId).ToListAsync();
        int n = 1;
        foreach (var t in templates)
            plan.Tasks.Add(new OnboardingTaskModel
            {
                Plan = plan, TemplateId = t.Id, Name = t.Name, NameAr = t.NameAr, Description = t.Description, Party = t.Party, Category = t.Category, Priority = t.Priority, IsMandatory = t.IsMandatory,
                AssigneeId = Assignee(t.Party, plan, h, assignees), DueDate = h.JoiningDate.Date.AddDays(t.DueDaysFromJoining), SortOrder = n++,
                TenantId = tenantId, CreatedAt = now, UpdatedAt = now
            });
        _db.OnboardingPlans.Add(plan);
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.OnboardingPlan, plan.Id, "Created", null, to: "InProgress", details: $"{plan.Tasks.Count} task(s)", tenantId: tenantId);
        await _db.SaveChangesAsync();
        foreach (var task in plan.Tasks.Where(t => t.AssigneeId.HasValue)) await NotifyAssignedAsync(task, plan);
        return plan.Id;
    }

    private static int? Assignee(OnboardingParty party, OnboardingPlanModel plan, HiringRecordModel h, List<OnboardingPartyAssigneeModel> list) => party switch
    {
        OnboardingParty.HiringManager => plan.ManagerId,
        OnboardingParty.Employee => h.EmployeeUserId,
        _ => list.FirstOrDefault(a => a.Party == party && a.BranchId == h.BranchId && h.BranchId != null)?.UserId
             ?? list.FirstOrDefault(a => a.Party == party && a.BranchId == null)?.UserId
    };

    private async Task NotifyAssignedAsync(OnboardingTaskModel t, OnboardingPlanModel plan)
    {
        if (!t.AssigneeId.HasValue) return;
        await _core.NotifyAsync(t.AssigneeId, $"Onboarding task: {t.Name} for {plan.EmployeeName} (due {t.DueDate:dd/MM/yyyy})");
        var email = await _db.Users.IgnoreQueryFilters().Where(u => u.Id == t.AssigneeId).Select(u => u.Email).FirstOrDefaultAsync();
        var url = _msg.AppUrl("recruitment/my-onboarding-tasks");
        await _msg.SendEventAsync(_db, plan.TenantId, RecruitmentTemplates.OnboardingTaskAssigned, email, new MessageValues()
            .Set("EmployeeName", plan.EmployeeName).Set("JobTitle", plan.JobTitle).Set("TaskName", t.Name, t.NameAr ?? t.Name).Set("DueDate", t.DueDate.ToString("dd/MM/yyyy"))
            .Html("TasksButtonHtml", RecruitmentMessaging.Button(url, "My onboarding tasks"), RecruitmentMessaging.Button(url, "مهام الانضمام")));
    }

    // ------------------------------------------------------------------ read

    /// <summary>HR / recruitment team see all plans; managers see the plans of their new employees.</summary>
    private async Task<IQueryable<OnboardingPlanModel>> VisiblePlans(RecruitmentScope scope)
    {
        if (scope.IsTeam)
        {
            if (scope.IsHrAdmin) return _db.OnboardingPlans;
            var apps = _core.VisibleApplications(scope).Select(a => a.Id);
            return _db.OnboardingPlans.Where(p => apps.Contains(p.ApplicationId));
        }
        int me = scope.UserId;
        await Task.CompletedTask;
        return _db.OnboardingPlans.Where(p => p.ManagerId == me);
    }

    public async Task<ResponseDTO> GetPlans(int userId, OnboardingFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        var q = (await VisiblePlans(scope)).Include(p => p.Tasks).AsQueryable();
        if (f.Status.HasValue) q = q.Where(p => p.Status == f.Status.Value);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(p => p.EmployeeName.Contains(s) || p.JobTitle.Contains(s) || (p.EmployeeNumber != null && p.EmployeeNumber.Contains(s)));
        }
        var today = DateTime.UtcNow.Date;
        var rows = await q.OrderBy(p => p.Status).ThenBy(p => p.JoiningDate).ToListAsync();
        if (f.OverdueOnly) rows = rows.Where(p => p.Tasks.Any(t => !Closed.Contains(t.Status) && t.DueDate < today)).ToList();
        int total = rows.Count;
        var page = rows.Skip((Math.Max(f.PageIndex, 1) - 1) * f.PageSize).Take(f.PageSize).ToList();
        var names = await _core.UserNamesAsync(page.Select(p => p.ManagerId));
        return ResponseDTO.SuccessPaginatedRes(page.Select(p => FillList(new OnboardingPlanListDto(), p, names)).ToList(), total, f.PageIndex, f.PageSize);
    }

    private static T FillList<T>(T d, OnboardingPlanModel p, Dictionary<int, string> names) where T : OnboardingPlanListDto
    {
        var today = DateTime.UtcNow.Date;
        var active = p.Tasks.Where(t => t.Status != OnboardingTaskStatus.Rejected).ToList();
        d.Id = p.Id;
        d.ApplicationId = p.ApplicationId;
        d.EmployeeName = p.EmployeeName;
        d.EmployeeNumber = p.EmployeeNumber;
        d.JobTitle = p.JobTitle;
        d.DepartmentCode = p.DepartmentCode;
        d.JoiningDate = p.JoiningDate;
        d.ActualJoiningDate = p.ActualJoiningDate;
        d.Status = p.Status;
        d.TasksTotal = active.Count;
        d.TasksDone = active.Count(t => t.Status == OnboardingTaskStatus.Completed);
        d.Overdue = p.Status == OnboardingPlanStatus.InProgress ? p.Tasks.Count(t => !Closed.Contains(t.Status) && t.DueDate < today) : 0;
        d.Progress = active.Count == 0 ? 100 : Math.Round(100m * d.TasksDone / active.Count, 0);
        d.ManagerName = RecruitmentCore.Name(names, p.ManagerId);
        return d;
    }

    public async Task<ResponseDTO> GetPlan(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var p = await (await VisiblePlans(scope)).Include(x => x.Tasks).FirstOrDefaultAsync(x => x.Id == id);
        // task owners open the plan of their task (read only)
        p ??= await _db.OnboardingPlans.Include(x => x.Tasks).FirstOrDefaultAsync(x => x.Id == id && x.Tasks.Any(t => t.AssigneeId == userId));
        if (p == null) return ResponseDTO.Error("Onboarding plan not found");
        return ResponseDTO.Succeeded("Done", await PlanDto(p, scope));
    }

    private async Task<OnboardingPlanDto> PlanDto(OnboardingPlanModel p, RecruitmentScope scope)
    {
        var names = await _core.UserNamesAsync(p.Tasks.SelectMany(t => new[] { t.AssigneeId, t.CompletedBy }).Concat(new[] { p.ManagerId, p.ManagerConfirmedBy, p.HrConfirmedBy }));
        var branches = await _core.BranchNamesAsync(new[] { p.BranchId });
        bool manage = scope.IsTeam && p.Status == OnboardingPlanStatus.InProgress;
        var d = FillList(new OnboardingPlanDto(), p, names);
        d.HiringRecordId = p.HiringRecordId;
        d.BranchId = p.BranchId;
        d.BranchName = RecruitmentCore.Name(branches, p.BranchId);
        d.ManagerId = p.ManagerId;
        d.EmployeeConfirmedAt = p.EmployeeConfirmedAt;
        d.ManagerConfirmedAt = p.ManagerConfirmedAt;
        d.ManagerConfirmedByName = RecruitmentCore.Name(names, p.ManagerConfirmedBy);
        d.HrConfirmedAt = p.HrConfirmedAt;
        d.HrConfirmedByName = RecruitmentCore.Name(names, p.HrConfirmedBy);
        d.CompletedAt = p.CompletedAt;
        d.Missing = Missing(p);
        d.CanManage = manage;
        d.CanManagerConfirm = p.Status == OnboardingPlanStatus.InProgress && !p.ManagerConfirmedAt.HasValue && (p.ManagerId == scope.UserId || scope.IsHrAdmin) && p.ActualJoiningDate.HasValue;
        foreach (var t in p.Tasks.OrderBy(t => t.DueDate).ThenBy(t => t.SortOrder)) d.Tasks.Add(await TaskDto(t, p, scope, names));
        d.History = await _core.HistoryAsync(RecruitmentEntity.OnboardingPlan, p.Id);
        return d;
    }

    private async Task<OnboardingTaskDto> TaskDto(OnboardingTaskModel t, OnboardingPlanModel p, RecruitmentScope scope, Dictionary<int, string> names, bool files = true) => new()
    {
        Id = t.Id, PlanId = t.PlanId, Name = t.Name, NameAr = t.NameAr, Description = t.Description, Party = t.Party, Category = t.Category, AssigneeId = t.AssigneeId,
        AssigneeName = RecruitmentCore.Name(names, t.AssigneeId), DueDate = t.DueDate, Priority = t.Priority, IsMandatory = t.IsMandatory, Status = t.Status,
        Comment = t.Comment, CompletedAt = t.CompletedAt, CompletedByName = RecruitmentCore.Name(names, t.CompletedBy),
        IsOverdue = p.Status == OnboardingPlanStatus.InProgress && !Closed.Contains(t.Status) && t.DueDate < DateTime.UtcNow.Date,
        CanUpdate = p.Status == OnboardingPlanStatus.InProgress && CanUpdate(scope, t, p),
        EmployeeName = p.EmployeeName, JobTitle = p.JobTitle, JoiningDate = p.ActualJoiningDate ?? p.JoiningDate,
        Files = files ? await FilesAsync(t.Id) : new()
    };

    private async Task<List<RecFileDto>> FilesAsync(int taskId) =>
        (await _db.RecruitmentFiles.Where(f => f.Entity == RecruitmentEntity.OnboardingTask && f.EntityId == taskId && !f.IsDeleted).OrderByDescending(f => f.Id).ToListAsync())
        .Select(RecFiles.ToDto).ToList();

    private static bool CanUpdate(RecruitmentScope scope, OnboardingTaskModel t, OnboardingPlanModel p) =>
        scope.IsHrAdmin || t.AssigneeId == scope.UserId || (t.Party == OnboardingParty.HiringManager && p.ManagerId == scope.UserId);

    private static List<string> Missing(OnboardingPlanModel p)
    {
        var m = p.Tasks.Where(t => t.IsMandatory && t.Status != OnboardingTaskStatus.Completed).OrderBy(t => t.DueDate).Select(t => "Task: " + t.Name).ToList();
        if (!p.ActualJoiningDate.HasValue || !p.HrConfirmedAt.HasValue) m.Add("HR confirmation of the actual joining date");
        if (!p.ManagerConfirmedAt.HasValue) m.Add("Direct manager confirmation");
        return m;
    }

    public async Task<ResponseDTO> MyTasks(int userId, string? filter)
    {
        var today = DateTime.UtcNow.Date;
        var q = _db.OnboardingTasks.Include(t => t.Plan).Where(t => t.Plan!.Status == OnboardingPlanStatus.InProgress || filter == "all")
            .Where(t => t.AssigneeId == userId || (t.Party == OnboardingParty.HiringManager && t.AssigneeId == null && t.Plan!.ManagerId == userId));
        q = (filter ?? "open").ToLowerInvariant() switch
        {
            "overdue" => q.Where(t => t.Status != OnboardingTaskStatus.Completed && t.Status != OnboardingTaskStatus.Rejected && t.DueDate < today),
            "all" => q,
            _ => q.Where(t => t.Status != OnboardingTaskStatus.Completed && t.Status != OnboardingTaskStatus.Rejected)
        };
        var rows = await q.OrderBy(t => t.DueDate).Take(300).ToListAsync();
        var scope = await _core.ScopeAsync(userId);
        var names = await _core.UserNamesAsync(rows.SelectMany(t => new[] { t.AssigneeId, t.CompletedBy }));
        var list = new List<OnboardingTaskDto>();
        foreach (var t in rows) list.Add(await TaskDto(t, t.Plan!, scope, names, files: false));
        return ResponseDTO.Succeeded("Done", list);
    }

    // ------------------------------------------------------------------ actions

    public async Task<ResponseDTO> UpdateTask(int userId, int taskId, UpdateTaskDto m)
    {
        var t = await _db.OnboardingTasks.Include(x => x.Plan).ThenInclude(p => p!.Tasks).FirstOrDefaultAsync(x => x.Id == taskId);
        if (t?.Plan == null) return ResponseDTO.Error("Task not found");
        var scope = await _core.ScopeAsync(userId);
        if (!CanUpdate(scope, t, t.Plan)) return ResponseDTO.Error("This task is not assigned to you");
        if (t.Plan.Status != OnboardingPlanStatus.InProgress) return ResponseDTO.Error("The onboarding plan is closed");
        if (m.Status is OnboardingTaskStatus.OnHold or OnboardingTaskStatus.Rejected && string.IsNullOrWhiteSpace(m.Comment))
            return ResponseDTO.Error("A comment is required");   // BR-14
        if (m.Status == OnboardingTaskStatus.Rejected && t.IsMandatory && !scope.IsHrAdmin)
            return ResponseDTO.Error("Only HR can reject a mandatory task");
        var from = t.Status;
        t.Status = m.Status;
        if (!string.IsNullOrWhiteSpace(m.Comment)) t.Comment = RecruitmentCore.Trim(m.Comment, 2000);
        t.CompletedAt = m.Status == OnboardingTaskStatus.Completed ? DateTime.UtcNow : null;
        t.CompletedBy = m.Status == OnboardingTaskStatus.Completed ? userId : null;
        t.UpdatedBy = userId;
        t.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.OnboardingPlan, t.PlanId, "TaskUpdated", userId, from.ToString(), m.Status.ToString(), m.Comment, details: t.Name);
        await _db.SaveChangesAsync();
        bool closed = await TryCompleteAsync(t.Plan, userId);
        return ResponseDTO.Succeeded("Saved", new { PlanCompleted = closed });
    }

    public async Task<ResponseDTO> ReassignTask(int userId, int taskId, int assigneeId)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only HR reassigns onboarding tasks");
        var t = await _db.OnboardingTasks.Include(x => x.Plan).FirstOrDefaultAsync(x => x.Id == taskId);
        if (t?.Plan == null) return ResponseDTO.Error("Task not found");
        if (t.Plan.Status != OnboardingPlanStatus.InProgress) return ResponseDTO.Error("The onboarding plan is closed");
        if (!await _db.Users.AnyAsync(u => u.Id == assigneeId)) return ResponseDTO.Error("Employee not found");
        var before = t.AssigneeId;
        t.AssigneeId = assigneeId;
        t.LastReminderAt = null;
        t.EscalatedAt = null;
        t.UpdatedBy = userId;
        t.UpdatedAt = DateTime.UtcNow;
        var names = await _core.UserNamesAsync(new int?[] { before, assigneeId });
        _core.Audit(RecruitmentEntity.OnboardingPlan, t.PlanId, "TaskReassigned", userId, RecruitmentCore.Name(names, before), RecruitmentCore.Name(names, assigneeId), details: t.Name);
        await _db.SaveChangesAsync();
        await NotifyAssignedAsync(t, t.Plan);
        return ResponseDTO.Succeeded("Reassigned");
    }

    public async Task<ResponseDTO> AddTask(int userId, AddTaskDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only HR adds onboarding tasks");
        var p = await _db.OnboardingPlans.FirstOrDefaultAsync(x => x.Id == m.PlanId);
        if (p == null) return ResponseDTO.Error("Onboarding plan not found");
        if (p.Status != OnboardingPlanStatus.InProgress) return ResponseDTO.Error("The onboarding plan is closed");
        if (string.IsNullOrWhiteSpace(m.Name)) return ResponseDTO.Error("Name is required");
        var assignee = m.AssigneeId ?? (m.Party == OnboardingParty.HiringManager ? p.ManagerId : null);
        var t = new OnboardingTaskModel
        {
            PlanId = p.Id, Name = RecruitmentCore.Trim(m.Name, 200)!, NameAr = RecruitmentCore.Trim(m.NameAr, 200), Description = RecruitmentCore.Trim(m.Description, 1000),
            Party = m.Party, Category = Enum.IsDefined(m.Category) ? m.Category : OnboardingTaskCategory.General,
            Priority = m.Priority, IsMandatory = m.IsMandatory, AssigneeId = assignee,
            DueDate = (m.DueDate ?? p.JoiningDate.AddDays(m.DueDaysFromJoining)).Date, SortOrder = 100, CreatedBy = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.OnboardingTasks.Add(t);
        _core.Audit(RecruitmentEntity.OnboardingPlan, p.Id, "TaskAdded", userId, details: t.Name);
        await _db.SaveChangesAsync();
        await NotifyAssignedAsync(t, p);
        return ResponseDTO.Succeeded("Added", t.Id);
    }

    public async Task<ResponseDTO> ConfirmJoining(int userId, int planId, ConfirmJoiningDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("HR confirms the joining");
        var p = await _db.OnboardingPlans.Include(x => x.Tasks).FirstOrDefaultAsync(x => x.Id == planId);
        if (p == null) return ResponseDTO.Error("Onboarding plan not found");
        if (p.Status != OnboardingPlanStatus.InProgress) return ResponseDTO.Error("The onboarding plan is closed");
        if (!m.ActualJoiningDate.HasValue) return ResponseDTO.Error("The actual joining date is required");
        var d = m.ActualJoiningDate.Value.Date;
        if (d > DateTime.UtcNow.Date) return ResponseDTO.Error("The joining date can not be in the future");
        if (d < p.JoiningDate.Date.AddDays(-30)) return ResponseDTO.Error("The joining date is not valid");
        p.ActualJoiningDate = d;
        p.HrConfirmedAt = DateTime.UtcNow;
        p.HrConfirmedBy = userId;
        p.UpdatedAt = DateTime.UtcNow;
        var h = await _db.HiringRecords.FirstOrDefaultAsync(x => x.Id == p.HiringRecordId);
        if (h != null) h.ActualJoiningDate = d;
        _core.Audit(RecruitmentEntity.OnboardingPlan, p.Id, "JoiningConfirmed", userId, to: d.ToString("yyyy-MM-dd"));
        await _db.SaveChangesAsync();
        if (!p.ManagerConfirmedAt.HasValue) await _core.NotifyAsync(p.ManagerId, $"{p.EmployeeName} joined on {d:dd/MM/yyyy}: please confirm in the onboarding plan");
        await TryCompleteAsync(p, userId);
        return ResponseDTO.Succeeded("Joining confirmed");
    }

    public async Task<ResponseDTO> ManagerConfirm(int userId, int planId)
    {
        var scope = await _core.ScopeAsync(userId);
        var p = await _db.OnboardingPlans.Include(x => x.Tasks).FirstOrDefaultAsync(x => x.Id == planId);
        if (p == null || !(p.ManagerId == userId || scope.IsHrAdmin)) return ResponseDTO.Error("Onboarding plan not found");
        if (p.Status != OnboardingPlanStatus.InProgress) return ResponseDTO.Error("The onboarding plan is closed");
        if (!p.ActualJoiningDate.HasValue) return ResponseDTO.Error("HR has to confirm the actual joining date first");
        if (p.ManagerConfirmedAt.HasValue) return ResponseDTO.Error("Already confirmed");
        p.ManagerConfirmedAt = DateTime.UtcNow;
        p.ManagerConfirmedBy = userId;
        p.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.OnboardingPlan, p.Id, "ManagerConfirmed", userId, details: p.ManagerId == userId ? null : "on behalf of the manager");
        await _db.SaveChangesAsync();
        await TryCompleteAsync(p, userId);
        return ResponseDTO.Succeeded("Confirmed");
    }

    public async Task<ResponseDTO> CancelPlan(int userId, int planId, string? reason)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR cancels an onboarding plan");
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var p = await _db.OnboardingPlans.FirstOrDefaultAsync(x => x.Id == planId);
        if (p == null) return ResponseDTO.Error("Onboarding plan not found");
        if (p.Status != OnboardingPlanStatus.InProgress) return ResponseDTO.Error("The onboarding plan is closed");
        p.Status = OnboardingPlanStatus.Cancelled;
        p.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.OnboardingPlan, p.Id, "Cancelled", userId, "InProgress", "Cancelled", reason);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Cancelled");
    }

    /// <summary>BR-18: closes the plan when mandatory tasks are done and HR + manager confirmed.</summary>
    private async Task<bool> TryCompleteAsync(OnboardingPlanModel p, int? userId)
    {
        if (p.Status != OnboardingPlanStatus.InProgress || Missing(p).Count > 0) return false;
        p.Status = OnboardingPlanStatus.Completed;
        p.CompletedAt = DateTime.UtcNow;
        p.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.OnboardingPlan, p.Id, "Completed", userId, "InProgress", "Completed", tenantId: p.TenantId);
        await _db.SaveChangesAsync();
        var recruiter = await _db.JobApplications.IgnoreQueryFilters().Where(a => a.Id == p.ApplicationId).Select(a => a.JobOpening!.RecruiterId).FirstOrDefaultAsync();
        await _core.NotifyAsync(recruiter, $"Onboarding of {p.EmployeeName} completed");
        return true;
    }

    // ------------------------------------------------------------------ portal (new employee)

    public async Task<ResponseDTO> PortalGet(CandidateIdentity me)
    {
        var plans = await _db.OnboardingPlans.IgnoreQueryFilters().Include(p => p.Tasks)
            .Where(p => p.CandidateId == me.CandidateId && p.TenantId == me.TenantId && p.Status != OnboardingPlanStatus.Cancelled)
            .OrderByDescending(p => p.Id).ToListAsync();
        var scope = new RecruitmentScope { UserId = -1 };
        var list = new List<PortalOnboardingDto>();
        foreach (var p in plans)
        {
            var d = new PortalOnboardingDto
            {
                PlanId = p.Id, JobTitle = p.JobTitle, JoiningDate = p.JoiningDate, ActualJoiningDate = p.ActualJoiningDate, Status = p.Status,
                EmployeeConfirmedAt = p.EmployeeConfirmedAt, CanConfirm = p.Status == OnboardingPlanStatus.InProgress && !p.EmployeeConfirmedAt.HasValue && DateTime.UtcNow.Date >= p.JoiningDate.Date.AddDays(-1)
            };
            foreach (var t in p.Tasks.Where(t => t.Party == OnboardingParty.Employee).OrderBy(t => t.DueDate)) d.MyTasks.Add(await TaskDto(t, p, scope, new(), files: false));
            list.Add(d);
        }
        return ResponseDTO.Succeeded("Done", list);
    }

    /// <summary>The new employee confirms he joined (recorded, informative: HR + manager close the plan).</summary>
    public async Task<ResponseDTO> PortalConfirm(CandidateIdentity me, int planId)
    {
        var p = await _db.OnboardingPlans.IgnoreQueryFilters().Include(x => x.Tasks).FirstOrDefaultAsync(x => x.Id == planId && x.CandidateId == me.CandidateId && x.TenantId == me.TenantId);
        if (p == null) return ResponseDTO.Error("Not found");
        if (p.Status != OnboardingPlanStatus.InProgress || p.EmployeeConfirmedAt.HasValue) return ResponseDTO.Error("Already confirmed");
        if (DateTime.UtcNow.Date < p.JoiningDate.Date.AddDays(-1)) return ResponseDTO.Error("You can confirm on your joining day");
        p.EmployeeConfirmedAt = DateTime.UtcNow;
        p.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.OnboardingPlan, p.Id, "EmployeeConfirmed", null, candidateId: me.CandidateId, tenantId: p.TenantId);
        await _db.SaveChangesAsync();
        var recruiter = await _db.JobApplications.IgnoreQueryFilters().Where(a => a.Id == p.ApplicationId).Select(a => a.JobOpening!.RecruiterId).FirstOrDefaultAsync();
        await _core.NotifyAsync(recruiter, $"{p.EmployeeName} confirmed joining: please confirm the actual joining date");
        return ResponseDTO.Succeeded("Thank you, your joining is confirmed");
    }

    // ------------------------------------------------------------------ background job

    /// <summary>Daily reminder of overdue tasks to the assignee, escalation to HR + manager after N days.</summary>
    public async Task<(int reminded, int escalated)> RemindOverdueAsync(DateTime now)
    {
        var today = now.Date;
        var tasks = await _db.OnboardingTasks.IgnoreQueryFilters().Include(t => t.Plan)
            .Where(t => t.Plan!.Status == OnboardingPlanStatus.InProgress && t.Status != OnboardingTaskStatus.Completed && t.Status != OnboardingTaskStatus.Rejected
                        && t.Status != OnboardingTaskStatus.OnHold && t.DueDate < today)
            .ToListAsync();
        int reminded = 0, escalated = 0;
        foreach (var t in tasks)
        {
            // every company has its own escalation delay and web address
            using var _ = _msg.ForTenant(t.TenantId);
            int escalateAfter = Math.Max(0, _msg.Settings.OnboardingEscalationDays);
            var url = _msg.AppUrl("recruitment/my-onboarding-tasks");
            var p = t.Plan!;
            if (t.AssigneeId.HasValue && (!t.LastReminderAt.HasValue || t.LastReminderAt.Value.Date < today))
            {
                t.LastReminderAt = now;
                reminded++;
                await _core.NotifyAsync(t.AssigneeId, $"Overdue onboarding task: {t.Name} ({p.EmployeeName})");
                var email = await _db.Users.IgnoreQueryFilters().Where(u => u.Id == t.AssigneeId).Select(u => u.Email).FirstOrDefaultAsync();
                await _msg.SendEventAsync(_db, t.TenantId, RecruitmentTemplates.OnboardingTaskOverdue, email, new MessageValues()
                    .Set("EmployeeName", p.EmployeeName).Set("JobTitle", p.JobTitle).Set("TaskName", t.Name, t.NameAr ?? t.Name).Set("DueDate", t.DueDate.ToString("dd/MM/yyyy"))
                    .Html("TasksButtonHtml", RecruitmentMessaging.Button(url, "My onboarding tasks"), RecruitmentMessaging.Button(url, "مهام الانضمام")));
            }
            if (!t.EscalatedAt.HasValue && t.DueDate.Date.AddDays(escalateAfter) < today)
            {
                t.EscalatedAt = now;
                escalated++;
                string msg = $"ESCALATION: onboarding task \"{t.Name}\" of {p.EmployeeName} is late since {t.DueDate:dd/MM/yyyy}" + (t.AssigneeId.HasValue ? "" : " (no responsible employee)");
                var hrIds = await (from ur in _db.UserRoles join r in _db.Roles on ur.RoleId equals r.Id
                                   join u in _db.Users.IgnoreQueryFilters() on ur.UserId equals u.Id
                                   where r.Name == "hr" && u.TenantId == t.TenantId select ur.UserId).Distinct().ToListAsync();
                foreach (var id in hrIds.Append(p.ManagerId ?? 0).Where(x => x > 0 && x != t.AssigneeId).Distinct()) await _core.NotifyAsync(id, msg);
                _core.Audit(RecruitmentEntity.OnboardingPlan, p.Id, "TaskEscalated", null, details: t.Name, tenantId: t.TenantId);
            }
        }
        if (tasks.Count > 0) await _db.SaveChangesAsync();
        return (reminded, escalated);
    }
}
