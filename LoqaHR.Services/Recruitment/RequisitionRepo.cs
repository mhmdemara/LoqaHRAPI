using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

public interface IRequisitionRepo
{
    Task<ResponseDTO> GetList(int userId, RequisitionFilterDto filter);
    Task<ResponseDTO> Get(int userId, int id);

    /// <summary>Preview of the plan / budget check while filling the form.</summary>
    Task<ResponseDTO> CheckBudget(int userId, SaveRequisitionDto model);

    Task<ResponseDTO> Save(int userId, SaveRequisitionDto model);
    Task<ResponseDTO> Submit(int userId, int id);
    Task<ResponseDTO> Cancel(int userId, int id, string? reason);
    Task<ResponseDTO> Close(int userId, int id, string? reason);
    Task<ResponseDTO> Delete(int userId, int id);

    /// <summary>Who can create requisitions: recruitment team or a manager (has at least one subordinate).</summary>
    Task<bool> CanCreateAsync(int userId);
}

/// <summary>
/// Job requisitions (hiring requests). Approval goes through the existing workflow engine
/// (TargetEntity "JobRequisitions"); the engine updates Status through WorkflowEntityRegistry.
/// "Return for modification" = reject -> the requester edits -> submits again (new workflow instance).
/// </summary>
public class RequisitionRepo : IRequisitionRepo
{
    public const string WorkflowEntity = "JobRequisitions";

    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;
    private readonly IManpowerPlanRepo _plans;
    private readonly IWorkflowEngineService _workflow;

    public RequisitionRepo(RecruitmentCore core, IManpowerPlanRepo plans, IWorkflowEngineService workflow)
    {
        _core = core;
        _db = core.Db;
        _plans = plans;
        _workflow = workflow;
    }

    // ------------------------------------------------------------------ access

    public async Task<bool> CanCreateAsync(int userId)
    {
        var scope = await _core.ScopeAsync(userId);
        return scope.IsTeam || await _db.Users.AnyAsync(u => u.ParentId == userId);
    }

    private IQueryable<JobRequisitionModel> Visible(RecruitmentScope scope)
    {
        var q = _db.JobRequisitions.AsQueryable();
        if (scope.IsTeam) return q;
        int me = scope.UserId;
        return q.Where(r => r.CreatedBy == me || r.HiringManagerId == me || r.ReportingToId == me);
    }

    private static bool IsOwner(RecruitmentScope s, JobRequisitionModel r) =>
        r.CreatedBy == s.UserId || r.HiringManagerId == s.UserId;

    // ------------------------------------------------------------------ queries

    public async Task<ResponseDTO> GetList(int userId, RequisitionFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        var q = Visible(scope);

        if (f.Mine) q = q.Where(r => r.CreatedBy == userId || r.HiringManagerId == userId);
        if (f.Status.HasValue) q = q.Where(r => r.Status == f.Status.Value);
        if (!string.IsNullOrWhiteSpace(f.DepartmentCode)) q = q.Where(r => r.DepartmentCode == f.DepartmentCode);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(r => r.RequisitionNumber.Contains(s) || r.JobTitle.Contains(s) || r.DepartmentCode.Contains(s));
        }
        if (f.OpenForOpenings)
        {
            q = q.Where(r => r.Status == RequisitionStatus.Approved
                             && r.Vacancies > (_db.JobOpenings.Where(o => o.RequisitionId == r.Id && o.Status != JobOpeningStatus.Cancelled)
                                                  .Sum(o => (int?)o.Vacancies) ?? 0));
        }

        int total = await q.CountAsync();
        int size = Math.Clamp(f.PageSize, 1, 200);
        int page = Math.Max(f.PageIndex, 1);
        var rows = await q.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip((page - 1) * size).Take(size).ToListAsync();

        var ids = rows.Select(r => r.Id).ToList();
        var used = await OpeningVacanciesAsync(ids);
        var names = await _core.UserNamesAsync(rows.SelectMany(r => new[] { r.HiringManagerId, r.CreatedBy }));
        var branches = await _core.BranchNamesAsync(rows.Select(r => r.BranchId));

        var list = rows.Select(r => new RequisitionListDto
        {
            Id = r.Id,
            RequisitionNumber = r.RequisitionNumber,
            Status = r.Status,
            RequestType = r.RequestType,
            JobTitle = r.JobTitle,
            DepartmentCode = r.DepartmentCode,
            DepartmentName = RecruitmentCore.DepartmentName(r.DepartmentCode),
            BranchName = RecruitmentCore.Name(branches, r.BranchId),
            Vacancies = r.Vacancies,
            FilledCount = r.FilledCount,
            VacanciesWithoutOpening = Math.Max(r.Vacancies - used.GetValueOrDefault(r.Id), 0),
            BudgetStatus = r.BudgetStatus,
            IsBudgetException = r.IsBudgetException,
            HiringManagerName = RecruitmentCore.Name(names, r.HiringManagerId),
            CreatedByName = RecruitmentCore.Name(names, r.CreatedBy),
            CreatedAt = r.CreatedAt,
            SubmittedAt = r.SubmittedAt,
            ExpectedJoiningDate = r.ExpectedJoiningDate
        }).ToList();

        return ResponseDTO.SuccessPaginatedRes(list, total, page, size);
    }

    public async Task<ResponseDTO> Get(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var r = await Visible(scope).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null)
        {
            // approvers see the request through the approvals inbox
            bool approver = await _db.WorkflowStepInstances.AnyAsync(s => s.WorkflowInstance.TargetEntity == WorkflowEntity
                                                                         && s.WorkflowInstance.TargetEntityId == id
                                                                         && (s.AssignedToUserId == userId || s.ActionByUserId == userId));
            if (approver) r = await _db.JobRequisitions.FirstOrDefaultAsync(x => x.Id == id);
        }
        if (r == null) return ResponseDTO.Error("Requisition not found");

        var names = await _core.UserNamesAsync(new[] { r.HiringManagerId, r.ReportingToId, r.ReplacedEmployeeId, r.CreatedBy });
        var branches = await _core.BranchNamesAsync(new[] { r.BranchId });
        var used = await OpeningVacanciesAsync(new List<int> { r.Id });

        var openings = await _db.JobOpenings.Where(o => o.RequisitionId == r.Id).OrderBy(o => o.Id).ToListAsync();
        var oNames = await _core.UserNamesAsync(openings.Select(o => o.RecruiterId));

        var dto = new RequisitionDto
        {
            RequisitionNumber = r.RequisitionNumber,
            Status = r.Status,
            BranchName = RecruitmentCore.Name(branches, r.BranchId),
            DepartmentName = RecruitmentCore.DepartmentName(r.DepartmentCode),
            HiringManagerName = RecruitmentCore.Name(names, r.HiringManagerId),
            ReportingToName = RecruitmentCore.Name(names, r.ReportingToId),
            ReplacedEmployeeName = RecruitmentCore.Name(names, r.ReplacedEmployeeId),
            EstimatedCost = r.EstimatedCost,
            BudgetStatus = r.BudgetStatus,
            IsBudgetException = r.IsBudgetException,
            FilledCount = r.FilledCount,
            VacanciesWithoutOpening = Math.Max(r.Vacancies - used.GetValueOrDefault(r.Id), 0),
            CreatedBy = r.CreatedBy ?? 0,
            CreatedByName = RecruitmentCore.Name(names, r.CreatedBy),
            CreatedAt = r.CreatedAt,
            SubmittedAt = r.SubmittedAt,
            ApprovedAt = r.ApprovedAt,
            LastDecisionReason = r.LastDecisionReason,
            WorkflowInstanceId = r.WorkflowInstanceId,
            WorkflowSteps = await _core.WorkflowStepsAsync(r.WorkflowInstanceId),
            History = await _core.HistoryAsync(RecruitmentEntity.Requisition, r.Id),
            Files = await _db.RecruitmentFiles.Where(f => f.Entity == RecruitmentEntity.Requisition && f.EntityId == r.Id && !f.IsDeleted)
                .Select(f => new RecFileDto { Id = f.Id, Category = f.Category, FileName = f.FileName, ContentType = f.ContentType, SizeBytes = f.SizeBytes, UploadedAt = f.CreatedAt })
                .ToListAsync(),
            Openings = openings.Select(o => new JobOpeningListDto
            {
                Id = o.Id,
                ReferenceNumber = o.ReferenceNumber,
                Title = o.Title,
                TitleAr = o.TitleAr,
                Status = o.Status,
                RequisitionNumber = r.RequisitionNumber,
                DepartmentCode = o.DepartmentCode,
                DepartmentName = RecruitmentCore.DepartmentName(o.DepartmentCode),
                EmploymentType = o.EmploymentType,
                Vacancies = o.Vacancies,
                HiredCount = o.HiredCount,
                RecruiterName = RecruitmentCore.Name(oNames, o.RecruiterId),
                PublishDate = o.PublishDate,
                CloseDate = o.CloseDate,
                IsPublic = o.IsPublic
            }).ToList()
        };
        CopyToDto(r, dto);

        if (r.Status is RequisitionStatus.Draft or RequisitionStatus.Rejected)
            dto.BudgetCheck = await _plans.CheckAsync(r);

        bool owner = IsOwner(scope, r);
        bool editable = r.Status is RequisitionStatus.Draft or RequisitionStatus.Rejected;
        dto.CanEdit = editable && (owner || scope.IsHrAdmin);
        dto.CanSubmit = dto.CanEdit;
        dto.CanCancel = (owner || scope.IsHrAdmin) && r.Status is RequisitionStatus.Draft or RequisitionStatus.Rejected or RequisitionStatus.PendingApproval
                        || scope.IsHrAdmin && r.Status == RequisitionStatus.Approved;
        dto.CanClose = scope.IsHrAdmin && r.Status == RequisitionStatus.Approved;
        dto.CanCreateOpening = scope.IsTeam && r.Status == RequisitionStatus.Approved && dto.VacanciesWithoutOpening > 0;
        return ResponseDTO.Succeeded("Done", dto);
    }

    public async Task<ResponseDTO> CheckBudget(int userId, SaveRequisitionDto model)
    {
        var tmp = new JobRequisitionModel { Id = model.Id };
        CopyFromDto(model, tmp);
        return ResponseDTO.Succeeded("Done", await _plans.CheckAsync(tmp));
    }

    // ------------------------------------------------------------------ save

    public async Task<ResponseDTO> Save(int userId, SaveRequisitionDto model)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam && !await _db.Users.AnyAsync(u => u.ParentId == userId))
            return ResponseDTO.Error("Only managers and the recruitment team can create job requisitions");

        var errors = ValidateDraft(model);
        if (errors.Count > 0) return ResponseDTO.ErrorData("Invalid requisition", errors);

        JobRequisitionModel? r;
        bool isNew = model.Id == 0;
        if (isNew)
        {
            r = new JobRequisitionModel { CreatedBy = userId, CreatedAt = DateTime.UtcNow, Status = RequisitionStatus.Draft };
            r.RequisitionNumber = await _core.NextNumberAsync("REQ", _core.TenantId);
            _db.JobRequisitions.Add(r);
        }
        else
        {
            r = await Visible(scope).FirstOrDefaultAsync(x => x.Id == model.Id);
            if (r == null) return ResponseDTO.Error("Requisition not found");
            if (r.Status is not (RequisitionStatus.Draft or RequisitionStatus.Rejected))
                return ResponseDTO.Error("Only a draft or rejected requisition can be changed");
            if (!IsOwner(scope, r) && !scope.IsHrAdmin)
                return ResponseDTO.Error("You can not change this requisition");
        }

        CopyFromDto(model, r);
        if (!r.HiringManagerId.HasValue && isNew && !scope.IsTeam) r.HiringManagerId = userId;
        r.UpdatedBy = userId;
        r.UpdatedAt = DateTime.UtcNow;

        var check = await _plans.CheckAsync(r);
        ApplyCheck(r, check);

        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Requisition, r.Id, isNew ? "Created" : "Updated", userId, to: r.Status.ToString());
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", new { r.Id, r.RequisitionNumber, BudgetCheck = check });
    }

    // ------------------------------------------------------------------ submit

    public async Task<ResponseDTO> Submit(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var r = await Visible(scope).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ResponseDTO.Error("Requisition not found");
        if (r.Status is not (RequisitionStatus.Draft or RequisitionStatus.Rejected))
            return ResponseDTO.Error("Only a draft or rejected requisition can be submitted");
        if (!IsOwner(scope, r) && !scope.IsHrAdmin)
            return ResponseDTO.Error("You can not submit this requisition");

        // BR-03: all required data before approval
        var errors = ValidateForSubmit(r);
        if (errors.Count > 0) return ResponseDTO.ErrorData("Complete the requisition before submitting", errors);

        // replacement of the same employee requested twice
        if (r.ReplacedEmployeeId.HasValue)
        {
            var dup = await _db.JobRequisitions.FirstOrDefaultAsync(x => x.Id != r.Id && x.ReplacedEmployeeId == r.ReplacedEmployeeId
                                                                          && (x.Status == RequisitionStatus.PendingApproval || x.Status == RequisitionStatus.Approved || x.Status == RequisitionStatus.Filled));
            if (dup != null)
            {
                if (!scope.IsHrAdmin)
                    return ResponseDTO.Error($"A replacement for this employee already exists ({dup.RequisitionNumber})");
                _core.Audit(RecruitmentEntity.Requisition, r.Id, "DuplicateReplacementOverride", userId, reason: dup.RequisitionNumber);
            }
        }

        // BR-02: headcount / budget. Over the plan = blocked unless it is sent as an exception.
        var check = await _plans.CheckAsync(r);
        ApplyCheck(r, check);
        if (check.NeedsException)
        {
            if (string.IsNullOrWhiteSpace(r.ExceptionJustification))
                return ResponseDTO.ErrorData("The requisition is over the approved plan / budget. Add an exception justification to send it as an exception request.", check);
            r.IsBudgetException = true;   // workflow conditions can add an extra approval step on this field
        }
        else
        {
            r.IsBudgetException = false;
        }

        var previous = r.Status;
        r.Status = RequisitionStatus.PendingApproval;
        r.SubmittedAt = DateTime.UtcNow;
        r.LastDecisionReason = null;
        r.UpdatedBy = userId;
        r.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var res = await _workflow.StartWorkflowAsync(WorkflowEntity, r.Id, userId, null);
        if (!res.IsSuccess)
        {
            r.Status = previous;
            r.SubmittedAt = null;
            await _db.SaveChangesAsync();
            return res;
        }
        if (res.Data is WorkflowInstanceDto wi) r.WorkflowInstanceId = wi.Id;

        // the engine may have approved it already (no approver step) -> keep its status
        _core.Audit(RecruitmentEntity.Requisition, r.Id, previous == RequisitionStatus.Rejected ? "Resubmitted" : "Submitted", userId,
            previous.ToString(), r.Status.ToString(), r.IsBudgetException ? r.ExceptionJustification : null);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Submitted for approval", new { r.Id, r.Status, r.IsBudgetException });
    }

    // ------------------------------------------------------------------ cancel / close / delete

    public async Task<ResponseDTO> Cancel(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");   // BR-14
        var scope = await _core.ScopeAsync(userId);
        var r = await Visible(scope).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ResponseDTO.Error("Requisition not found");

        var from = r.Status;
        switch (r.Status)
        {
            case RequisitionStatus.Draft:
            case RequisitionStatus.Rejected:
            case RequisitionStatus.PendingApproval:
                if (!IsOwner(scope, r) && !scope.IsHrAdmin) return ResponseDTO.Error("You can not cancel this requisition");
                break;
            case RequisitionStatus.Approved:
                if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can cancel an approved requisition");
                if (await _db.JobOpenings.AnyAsync(o => o.RequisitionId == id && o.Status != JobOpeningStatus.Cancelled && o.Status != JobOpeningStatus.Closed))
                    return ResponseDTO.Error("Close or cancel the job openings of this requisition first");
                break;
            default:
                return ResponseDTO.Error($"A {r.Status} requisition can not be cancelled");
        }

        if (from == RequisitionStatus.PendingApproval)
        {
            var res = await _workflow.CancelWorkflowAsync(WorkflowEntity, id, userId, reason);
            if (!res.IsSuccess) return res;
        }
        r.Status = RequisitionStatus.Cancelled;
        r.LastDecisionReason = RecruitmentCore.Trim(reason, 1000);
        r.UpdatedBy = userId;
        r.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.Requisition, id, "Cancelled", userId, from.ToString(), "Cancelled", reason);
        await _db.SaveChangesAsync();

        if (r.CreatedBy.HasValue && r.CreatedBy != userId)
            await _core.NotifyAsync(r.CreatedBy, $"Job requisition {r.RequisitionNumber} was cancelled: {reason}");
        return ResponseDTO.Succeeded("Requisition cancelled");
    }

    public async Task<ResponseDTO> Close(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can close a requisition");
        var r = await _db.JobRequisitions.FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ResponseDTO.Error("Requisition not found");
        if (r.Status != RequisitionStatus.Approved) return ResponseDTO.Error("Only an approved requisition can be closed");
        if (await _db.JobOpenings.AnyAsync(o => o.RequisitionId == id && (o.Status == JobOpeningStatus.Published || o.Status == JobOpeningStatus.OnHold || o.Status == JobOpeningStatus.Approved || o.Status == JobOpeningStatus.Draft)))
            return ResponseDTO.Error("Close or cancel the job openings of this requisition first");

        r.Status = RequisitionStatus.Closed;
        r.LastDecisionReason = RecruitmentCore.Trim(reason, 1000);
        r.UpdatedBy = userId;
        r.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.Requisition, id, "Closed", userId, "Approved", "Closed", reason);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Requisition closed");
    }

    public async Task<ResponseDTO> Delete(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var r = await Visible(scope).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ResponseDTO.Error("Requisition not found");
        if (r.Status != RequisitionStatus.Draft || r.SubmittedAt.HasValue)
            return ResponseDTO.Error("Only a draft that was never submitted can be deleted (use cancel)");
        if (!IsOwner(scope, r) && !scope.IsHrAdmin) return ResponseDTO.Error("You can not delete this requisition");
        _db.JobRequisitions.Remove(r);
        _core.Audit(RecruitmentEntity.Requisition, id, "Deleted", userId, "Draft");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Vacancies already given to openings (not cancelled), per requisition.</summary>
    private async Task<Dictionary<int, int>> OpeningVacanciesAsync(List<int> ids)
    {
        if (ids.Count == 0) return new Dictionary<int, int>();
        var rows = await _db.JobOpenings.Where(o => o.RequisitionId.HasValue && ids.Contains(o.RequisitionId.Value) && o.Status != JobOpeningStatus.Cancelled)
            .Select(o => new { RequisitionId = o.RequisitionId!.Value, o.Vacancies })
            .ToListAsync();
        return rows.GroupBy(x => x.RequisitionId).ToDictionary(g => g.Key, g => g.Sum(x => x.Vacancies));
    }

    private static void ApplyCheck(JobRequisitionModel r, RequisitionBudgetCheckDto check)
    {
        r.PlanLineId = check.PlanLineId;
        r.BudgetStatus = check.Status;
        r.EstimatedCost = check.RequestedCost;
    }

    private static void CopyFromDto(SaveRequisitionDto m, JobRequisitionModel r)
    {
        r.RequestType = m.RequestType;
        r.EmploymentType = m.EmploymentType;
        r.BranchId = m.BranchId;
        r.DepartmentCode = (m.DepartmentCode ?? "").Trim();
        r.Section = RecruitmentCore.Trim(m.Section, 100);
        r.JobTitle = (m.JobTitle ?? "").Trim();
        r.Grade = RecruitmentCore.Trim(m.Grade, 30);
        r.HiringManagerId = m.HiringManagerId;
        r.ReportingToId = m.ReportingToId;
        r.Vacancies = m.Vacancies;
        bool replacement = m.RequestType is RequisitionType.Replacement or RequisitionType.TemporaryReplacement;
        r.ReplacedEmployeeId = replacement ? m.ReplacedEmployeeId : null;
        r.ReplacementReason = replacement ? RecruitmentCore.Trim(m.ReplacementReason, 500) : null;
        r.ExpectedJoiningDate = m.ExpectedJoiningDate?.Date;
        r.WorkLocation = RecruitmentCore.Trim(m.WorkLocation, 150);
        r.WorkingSchedule = RecruitmentCore.Trim(m.WorkingSchedule, 150);
        r.JobDescription = RecruitmentCore.Trim(m.JobDescription, 4000);
        r.Responsibilities = RecruitmentCore.Trim(m.Responsibilities, 4000);
        r.Qualifications = RecruitmentCore.Trim(m.Qualifications, 2000);
        r.MinExperienceYears = m.MinExperienceYears;
        r.Experience = RecruitmentCore.Trim(m.Experience, 1000);
        r.Skills = RecruitmentCore.Trim(m.Skills, 1000);
        r.Certifications = RecruitmentCore.Trim(m.Certifications, 1000);
        r.Languages = RecruitmentCore.Trim(m.Languages, 300);
        r.SalaryFrom = m.SalaryFrom;
        r.SalaryTo = m.SalaryTo;
        r.Allowances = m.Allowances;
        r.CostCenter = RecruitmentCore.Trim(m.CostCenter, 50);
        r.ExceptionJustification = RecruitmentCore.Trim(m.ExceptionJustification, 1000);
    }

    private static void CopyToDto(JobRequisitionModel r, RequisitionDto d)
    {
        d.Id = r.Id;
        d.RequestType = r.RequestType;
        d.EmploymentType = r.EmploymentType;
        d.BranchId = r.BranchId;
        d.DepartmentCode = r.DepartmentCode;
        d.Section = r.Section;
        d.JobTitle = r.JobTitle;
        d.Grade = r.Grade;
        d.HiringManagerId = r.HiringManagerId;
        d.ReportingToId = r.ReportingToId;
        d.Vacancies = r.Vacancies;
        d.ReplacedEmployeeId = r.ReplacedEmployeeId;
        d.ReplacementReason = r.ReplacementReason;
        d.ExpectedJoiningDate = r.ExpectedJoiningDate;
        d.WorkLocation = r.WorkLocation;
        d.WorkingSchedule = r.WorkingSchedule;
        d.JobDescription = r.JobDescription;
        d.Responsibilities = r.Responsibilities;
        d.Qualifications = r.Qualifications;
        d.MinExperienceYears = r.MinExperienceYears;
        d.Experience = r.Experience;
        d.Skills = r.Skills;
        d.Certifications = r.Certifications;
        d.Languages = r.Languages;
        d.SalaryFrom = r.SalaryFrom;
        d.SalaryTo = r.SalaryTo;
        d.Allowances = r.Allowances;
        d.CostCenter = r.CostCenter;
        d.ExceptionJustification = r.ExceptionJustification;
    }

    /// <summary>Minimum to save a draft.</summary>
    private static List<string> ValidateDraft(SaveRequisitionDto m)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(m.DepartmentCode)) e.Add("Department is required");
        if (string.IsNullOrWhiteSpace(m.JobTitle)) e.Add("Job title is required");
        if (m.Vacancies < 1 || m.Vacancies > 500) e.Add("Number of vacancies must be between 1 and 500");
        if (m.SalaryFrom < 0 || m.SalaryTo < 0 || m.Allowances < 0) e.Add("Amounts can not be negative");
        if (m.SalaryFrom.HasValue && m.SalaryTo.HasValue && m.SalaryFrom > m.SalaryTo) e.Add("Salary from must be less than salary to");
        if (m.MinExperienceYears is < 0 or > 60) e.Add("Experience years is not valid");
        return e;
    }

    /// <summary>BR-03: what must be filled before the requisition goes to approval.</summary>
    private static List<string> ValidateForSubmit(JobRequisitionModel r)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(r.DepartmentCode)) e.Add("Department is required");
        if (string.IsNullOrWhiteSpace(r.JobTitle)) e.Add("Job title is required");
        if (r.Vacancies < 1) e.Add("Number of vacancies is required");
        if (!r.HiringManagerId.HasValue) e.Add("Hiring manager is required");
        if (!r.ExpectedJoiningDate.HasValue) e.Add("Expected joining date is required");
        else if (r.ExpectedJoiningDate.Value.Date < DateTime.UtcNow.Date) e.Add("Expected joining date can not be in the past");
        if (string.IsNullOrWhiteSpace(r.JobDescription) && string.IsNullOrWhiteSpace(r.Responsibilities))
            e.Add("Job description or responsibilities are required");
        if (r.RequestType is RequisitionType.Replacement or RequisitionType.TemporaryReplacement)
        {
            if (!r.ReplacedEmployeeId.HasValue) e.Add("The replaced employee is required for a replacement");
            if (string.IsNullOrWhiteSpace(r.ReplacementReason)) e.Add("The replacement reason is required");
            if (r.ReplacedEmployeeId.HasValue && r.Vacancies != 1) e.Add("A replacement is for one vacancy");
        }
        if (!r.SalaryFrom.HasValue && !r.SalaryTo.HasValue) e.Add("Salary range is required");
        return e;
    }
}

/// <summary>Describes job requisitions in the approvals inbox (ApprovalService default branch).</summary>
public class RequisitionWorkflowDetails : IWorkflowRequestDetailsProvider
{
    private readonly RecruitmentCore _core;

    public RequisitionWorkflowDetails(RecruitmentCore core) => _core = core;

    public bool Handles(string targetEntity) => targetEntity == RequisitionRepo.WorkflowEntity;

    public async Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId)
    {
        var r = await _core.Db.JobRequisitions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == entityId);
        if (r == null) return null;
        var names = await _core.UserNamesAsync(new[] { r.CreatedBy, r.HiringManagerId, r.ReplacedEmployeeId });
        var branches = await _core.BranchNamesAsync(new[] { r.BranchId });

        var lines = new List<string>
        {
            $"Requisition {r.RequisitionNumber}",
            $"Job title {r.JobTitle}",
            $"Department {r.DepartmentCode}",
            $"Vacancies {r.Vacancies}",
            $"Type {r.RequestType}",
        };
        if (r.BranchId.HasValue) lines.Add($"Branch {RecruitmentCore.Name(branches, r.BranchId)}");
        if (r.HiringManagerId.HasValue) lines.Add($"Hiring manager {RecruitmentCore.Name(names, r.HiringManagerId)}");
        if (r.ReplacedEmployeeId.HasValue) lines.Add($"Replacement of {RecruitmentCore.Name(names, r.ReplacedEmployeeId)}");
        if (r.ExpectedJoiningDate.HasValue) lines.Add($"Expected joining {r.ExpectedJoiningDate:yyyy-MM-dd}");
        if (r.SalaryFrom.HasValue || r.SalaryTo.HasValue) lines.Add($"Salary {r.SalaryFrom:0.##} - {r.SalaryTo:0.##}");
        lines.Add($"Estimated yearly cost {r.EstimatedCost:0.##}");
        lines.Add($"Plan check {r.BudgetStatus}");
        if (r.IsBudgetException) lines.Add($"EXCEPTION: {r.ExceptionJustification}");

        return new RequestDataDTO
        {
            Status = r.Status.ToString(),
            TransDate = r.SubmittedAt ?? r.CreatedAt,
            RequestType = "Job requisition",
            Title = $"Job requisition {r.RequisitionNumber} - {r.JobTitle}",
            UserName = RecruitmentCore.Name(names, r.CreatedBy) ?? "",
            RequestInfo = string.Join(Environment.NewLine, lines)
        };
    }
}
