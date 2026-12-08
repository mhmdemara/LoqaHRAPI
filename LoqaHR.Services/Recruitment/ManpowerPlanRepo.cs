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

public interface IManpowerPlanRepo
{
    Task<ResponseDTO> GetPlans(int? fiscalYear);
    Task<ResponseDTO> GetPlan(int id);
    Task<ResponseDTO> SavePlan(int userId, SaveManpowerPlanDto model);
    Task<ResponseDTO> Activate(int userId, int id);
    Task<ResponseDTO> Close(int userId, int id, string? reason);
    Task<ResponseDTO> Delete(int userId, int id);

    /// <summary>Headcount / budget check of a requisition against the active plan (BR-02).</summary>
    Task<RequisitionBudgetCheckDto> CheckAsync(JobRequisitionModel requisition);
}

/// <summary>Manpower planning (HR). Current headcount is read live from AspNetUsers.</summary>
public class ManpowerPlanRepo : IManpowerPlanRepo
{
    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;

    public ManpowerPlanRepo(RecruitmentCore core)
    {
        _core = core;
        _db = core.Db;
    }

    // ------------------------------------------------------------------ queries

    public async Task<ResponseDTO> GetPlans(int? fiscalYear)
    {
        var q = _db.ManpowerPlans.Include(p => p.Lines).AsQueryable();
        if (fiscalYear.HasValue) q = q.Where(p => p.FiscalYear == fiscalYear.Value);
        var plans = await q.OrderByDescending(p => p.FiscalYear).ThenByDescending(p => p.Id).ToListAsync();
        return ResponseDTO.Succeeded("Done", plans.Select(p => new ManpowerPlanListDto
        {
            Id = p.Id,
            PlanNumber = p.PlanNumber,
            FiscalYear = p.FiscalYear,
            Title = p.Title,
            Status = p.Status,
            LinesCount = p.Lines.Count,
            ApprovedHeadcount = p.Lines.Sum(l => l.ApprovedHeadcount),
            Budget = p.Lines.Sum(l => l.Budget)
        }).ToList());
    }

    public async Task<ResponseDTO> GetPlan(int id)
    {
        var p = await _db.ManpowerPlans.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return ResponseDTO.Error("Plan not found");

        var branches = await _core.BranchNamesAsync(p.Lines.Select(l => l.BranchId));
        var lines = new List<ManpowerPlanLineDto>();
        foreach (var l in p.Lines.OrderBy(l => l.DepartmentCode).ThenBy(l => l.JobTitle))
        {
            var dto = ToDto(l, branches);
            await FillUsageAsync(dto, l, excludeRequisitionId: null);
            lines.Add(dto);
        }

        var files = await _db.RecruitmentFiles.Where(f => f.Entity == RecruitmentEntity.ManpowerPlan && f.EntityId == id && !f.IsDeleted)
            .Select(f => new RecFileDto { Id = f.Id, Category = f.Category, FileName = f.FileName, ContentType = f.ContentType, SizeBytes = f.SizeBytes, UploadedAt = f.CreatedAt })
            .ToListAsync();

        return ResponseDTO.Succeeded("Done", new ManpowerPlanDto
        {
            Id = p.Id,
            PlanNumber = p.PlanNumber,
            FiscalYear = p.FiscalYear,
            Title = p.Title,
            Status = p.Status,
            Justification = p.Justification,
            ActivatedAt = p.ActivatedAt,
            LinesCount = lines.Count,
            ApprovedHeadcount = lines.Sum(l => l.ApprovedHeadcount),
            Budget = lines.Sum(l => l.Budget),
            Lines = lines,
            Files = files
        });
    }

    // ------------------------------------------------------------------ save / status

    public async Task<ResponseDTO> SavePlan(int userId, SaveManpowerPlanDto model)
    {
        var errors = Validate(model);
        if (errors.Count > 0) return ResponseDTO.ErrorData("Invalid plan", errors);

        ManpowerPlanModel? plan;
        bool isNew = model.Id == 0;
        if (isNew)
        {
            plan = new ManpowerPlanModel { CreatedBy = userId, CreatedAt = DateTime.UtcNow, Status = ManpowerPlanStatus.Draft };
            plan.PlanNumber = await _core.NextNumberAsync("MPP", _core.TenantId, model.FiscalYear, 3);
            _db.ManpowerPlans.Add(plan);
        }
        else
        {
            plan = await _db.ManpowerPlans.Include(p => p.Lines).FirstOrDefaultAsync(p => p.Id == model.Id);
            if (plan == null) return ResponseDTO.Error("Plan not found");
            if (plan.Status == ManpowerPlanStatus.Closed) return ResponseDTO.Error("A closed plan can not be changed");
        }

        plan.FiscalYear = model.FiscalYear;
        plan.Title = model.Title.Trim();
        plan.Justification = RecruitmentCore.Trim(model.Justification, 2000);
        plan.UpdatedBy = userId;
        plan.UpdatedAt = DateTime.UtcNow;

        // lines: update by id, add new, remove missing (only when no requisition uses them)
        var keep = model.Lines.Where(l => l.Id > 0).Select(l => l.Id).ToHashSet();
        foreach (var old in plan.Lines.Where(l => !keep.Contains(l.Id)).ToList())
        {
            if (await _db.JobRequisitions.AnyAsync(r => r.PlanLineId == old.Id))
                return ResponseDTO.Error($"The line {old.JobTitle} / {old.DepartmentCode} is used by requisitions and can not be removed");
            plan.Lines.Remove(old);
            _db.ManpowerPlanLines.Remove(old);
        }
        foreach (var dto in model.Lines)
        {
            var line = dto.Id > 0 ? plan.Lines.FirstOrDefault(l => l.Id == dto.Id) : null;
            if (line == null)
            {
                line = new ManpowerPlanLineModel { CreatedBy = userId, CreatedAt = DateTime.UtcNow, Plan = plan };
                plan.Lines.Add(line);
                if (!isNew) _db.ManpowerPlanLines.Add(line);
            }
            line.BranchId = dto.BranchId;
            line.DepartmentCode = dto.DepartmentCode.Trim();
            line.Section = RecruitmentCore.Trim(dto.Section, 100);
            line.JobTitle = dto.JobTitle.Trim();
            line.Grade = RecruitmentCore.Trim(dto.Grade, 30);
            line.ApprovedHeadcount = dto.ApprovedHeadcount;
            line.PlannedHires = dto.PlannedHires;
            line.Budget = dto.Budget;
            line.CostCenter = RecruitmentCore.Trim(dto.CostCenter, 50);
            line.NeedReason = dto.NeedReason;
            line.Notes = RecruitmentCore.Trim(dto.Notes, 500);
            line.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.ManpowerPlan, plan.Id, isNew ? "Created" : "Updated", userId, to: plan.Status.ToString());
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", plan.Id);
    }

    public async Task<ResponseDTO> Activate(int userId, int id)
    {
        var plan = await _db.ManpowerPlans.Include(p => p.Lines).FirstOrDefaultAsync(p => p.Id == id);
        if (plan == null) return ResponseDTO.Error("Plan not found");
        if (plan.Status != ManpowerPlanStatus.Draft) return ResponseDTO.Error("Only a draft plan can be activated");
        if (plan.Lines.Count == 0) return ResponseDTO.Error("Add at least one line before activating the plan");

        // the same department + job + branch can be in one active plan of a year only
        var others = await _db.ManpowerPlanLines.Include(l => l.Plan)
            .Where(l => l.PlanId != id && l.Plan!.Status == ManpowerPlanStatus.Active && l.Plan.FiscalYear == plan.FiscalYear)
            .ToListAsync();
        var clash = plan.Lines.FirstOrDefault(l => others.Any(o => SameLine(o, l)));
        if (clash != null)
            return ResponseDTO.Error($"{clash.JobTitle} / {clash.DepartmentCode} is already in another active plan of {plan.FiscalYear}");

        plan.Status = ManpowerPlanStatus.Active;
        plan.ActivatedAt = DateTime.UtcNow;
        plan.ActivatedBy = userId;
        _core.Audit(RecruitmentEntity.ManpowerPlan, id, "Activated", userId, "Draft", "Active");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Plan activated");
    }

    public async Task<ResponseDTO> Close(int userId, int id, string? reason)
    {
        var plan = await _db.ManpowerPlans.FirstOrDefaultAsync(p => p.Id == id);
        if (plan == null) return ResponseDTO.Error("Plan not found");
        if (plan.Status == ManpowerPlanStatus.Closed) return ResponseDTO.Error("The plan is already closed");
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var from = plan.Status.ToString();
        plan.Status = ManpowerPlanStatus.Closed;
        _core.Audit(RecruitmentEntity.ManpowerPlan, id, "Closed", userId, from, "Closed", reason);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Plan closed");
    }

    public async Task<ResponseDTO> Delete(int userId, int id)
    {
        var plan = await _db.ManpowerPlans.Include(p => p.Lines).FirstOrDefaultAsync(p => p.Id == id);
        if (plan == null) return ResponseDTO.Error("Plan not found");
        if (plan.Status != ManpowerPlanStatus.Draft) return ResponseDTO.Error("Only a draft plan can be deleted");
        _db.ManpowerPlanLines.RemoveRange(plan.Lines);
        _db.ManpowerPlans.Remove(plan);
        _core.Audit(RecruitmentEntity.ManpowerPlan, id, "Deleted", userId, "Draft");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }

    // ------------------------------------------------------------------ BR-02 check

    public async Task<RequisitionBudgetCheckDto> CheckAsync(JobRequisitionModel r)
    {
        int year = (r.ExpectedJoiningDate ?? DateTime.UtcNow).Year;
        var lines = await _db.ManpowerPlanLines.Include(l => l.Plan)
            .Where(l => l.Plan!.Status == ManpowerPlanStatus.Active && l.Plan.FiscalYear == year)
            .ToListAsync();

        var requestedCost = EstimatedCost(r);
        if (lines.Count == 0)
            return new RequisitionBudgetCheckDto { Status = BudgetCheckStatus.NoPlan, RequestedCost = requestedCost };

        // branch specific line first, then the "all branches" line
        var line = lines.FirstOrDefault(l => Same(l.DepartmentCode, r.DepartmentCode) && Same(l.JobTitle, r.JobTitle) && l.BranchId.HasValue && l.BranchId == r.BranchId)
                   ?? lines.FirstOrDefault(l => Same(l.DepartmentCode, r.DepartmentCode) && Same(l.JobTitle, r.JobTitle) && !l.BranchId.HasValue);

        if (line == null)
        {
            // an active plan exists for the year but this job is not in it -> unplanned position
            return new RequisitionBudgetCheckDto
            {
                Status = IsReplacement(r) ? BudgetCheckStatus.NoPlan : BudgetCheckStatus.OverHeadcount,
                RequestedCost = requestedCost
            };
        }

        var usage = new ManpowerPlanLineDto();
        await FillUsageAsync(usage, line, excludeRequisitionId: r.Id == 0 ? null : r.Id);
        var check = new RequisitionBudgetCheckDto
        {
            PlanLineId = line.Id,
            PlanNumber = line.Plan?.PlanNumber,
            ApprovedHeadcount = line.ApprovedHeadcount,
            CurrentHeadcount = usage.CurrentHeadcount,
            CommittedVacancies = usage.CommittedVacancies,
            Available = usage.Available,
            Budget = line.Budget,
            CommittedCost = usage.CommittedCost,
            AvailableBudget = usage.AvailableBudget,
            RequestedCost = requestedCost
        };

        // a replacement does not increase the headcount nor the hiring budget (the replaced employee leaves:
        // his salary pays the new one)
        bool overHeadcount = !IsReplacement(r) && r.Vacancies > usage.Available;
        bool overBudget = !IsReplacement(r) && line.Budget > 0 && requestedCost > usage.AvailableBudget;
        check.Status = overHeadcount && overBudget ? BudgetCheckStatus.OverHeadcountAndBudget
            : overHeadcount ? BudgetCheckStatus.OverHeadcount
            : overBudget ? BudgetCheckStatus.OverBudget
            : BudgetCheckStatus.WithinPlan;
        return check;
    }

    public static decimal EstimatedCost(JobRequisitionModel r)
    {
        decimal monthly = (r.SalaryTo ?? r.SalaryFrom ?? 0) + (r.Allowances ?? 0);
        return Math.Round(monthly * 12 * Math.Max(r.Vacancies, 0), 2);
    }

    private static bool IsReplacement(JobRequisitionModel r) =>
        r.RequestType is RequisitionType.Replacement or RequisitionType.TemporaryReplacement;

    // ------------------------------------------------------------------ helpers

    private async Task FillUsageAsync(ManpowerPlanLineDto dto, ManpowerPlanLineModel line, int? excludeRequisitionId)
    {
        var users = _db.Users.Where(u => u.DepartmentCode == line.DepartmentCode && u.JobName == line.JobTitle);
        if (line.BranchId.HasValue)
        {
            int b = line.BranchId.Value;
            var inBranch = _db.UserBranches.Where(ub => ub.BranchId == b).Select(ub => ub.UserId);
            users = users.Where(u => inBranch.Contains(u.Id));
        }
        dto.CurrentHeadcount = await users.CountAsync();

        var open = await _db.JobRequisitions
            .Where(r => r.PlanLineId == line.Id
                        && (r.Status == RequisitionStatus.PendingApproval || r.Status == RequisitionStatus.Approved)
                        && (!excludeRequisitionId.HasValue || r.Id != excludeRequisitionId.Value))
            .Select(r => new { r.Vacancies, r.FilledCount, r.EstimatedCost, r.RequestType })
            .ToListAsync();
        var growth = open.Where(r => r.RequestType != RequisitionType.Replacement && r.RequestType != RequisitionType.TemporaryReplacement).ToList();
        dto.CommittedVacancies = growth.Sum(r => Math.Max(r.Vacancies - r.FilledCount, 0));
        dto.CommittedCost = growth.Sum(r => r.EstimatedCost);
        dto.Gap = line.ApprovedHeadcount - dto.CurrentHeadcount;
        dto.Available = Math.Max(line.ApprovedHeadcount - dto.CurrentHeadcount - dto.CommittedVacancies, 0);
        dto.AvailableBudget = Math.Max(line.Budget - dto.CommittedCost, 0);
    }

    private static ManpowerPlanLineDto ToDto(ManpowerPlanLineModel l, Dictionary<int, string> branches) => new()
    {
        Id = l.Id,
        BranchId = l.BranchId,
        BranchName = RecruitmentCore.Name(branches, l.BranchId),
        DepartmentCode = l.DepartmentCode,
        DepartmentName = RecruitmentCore.DepartmentName(l.DepartmentCode),
        Section = l.Section,
        JobTitle = l.JobTitle,
        Grade = l.Grade,
        ApprovedHeadcount = l.ApprovedHeadcount,
        PlannedHires = l.PlannedHires,
        Budget = l.Budget,
        CostCenter = l.CostCenter,
        NeedReason = l.NeedReason,
        Notes = l.Notes
    };

    private static List<string> Validate(SaveManpowerPlanDto m)
    {
        var e = new List<string>();
        if (m.FiscalYear < 2000 || m.FiscalYear > 2100) e.Add("Fiscal year is not valid");
        if (string.IsNullOrWhiteSpace(m.Title)) e.Add("Title is required");
        for (int i = 0; i < m.Lines.Count; i++)
        {
            var l = m.Lines[i];
            string n = $"Line {i + 1}: ";
            if (string.IsNullOrWhiteSpace(l.DepartmentCode)) e.Add(n + "department is required");
            if (string.IsNullOrWhiteSpace(l.JobTitle)) e.Add(n + "job title is required");
            if (l.ApprovedHeadcount < 0 || l.PlannedHires < 0 || l.Budget < 0) e.Add(n + "numbers can not be negative");
        }
        var dup = m.Lines.GroupBy(l => (Norm(l.DepartmentCode).ToUpperInvariant(), Norm(l.JobTitle).ToUpperInvariant(), l.BranchId)).FirstOrDefault(g => g.Count() > 1);
        if (dup != null) e.Add($"{dup.Key.Item2} / {dup.Key.Item1} is repeated in the plan");
        return e;
    }

    private static bool SameLine(ManpowerPlanLineModel a, ManpowerPlanLineModel b) =>
        Same(a.DepartmentCode, b.DepartmentCode) && Same(a.JobTitle, b.JobTitle) && a.BranchId == b.BranchId;

    private static bool Same(string? a, string? b) => string.Equals(Norm(a), Norm(b), StringComparison.OrdinalIgnoreCase);

    private static string Norm(string? s) => (s ?? "").Trim();
}
