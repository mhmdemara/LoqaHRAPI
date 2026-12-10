using LoqaHR.Services.Employee;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

public interface IOfferRepo
{
    Task<ResponseDTO> GetTemplates();
    Task<ResponseDTO> SaveTemplate(int userId, OfferTemplateDto model);
    Task<ResponseDTO> DeleteTemplate(int userId, int id);

    Task<ResponseDTO> GetList(int userId, OfferFilterDto filter);
    Task<ResponseDTO> Get(int userId, int id);
    Task<ResponseDTO> Create(int userId, CreateOfferDto model);
    Task<ResponseDTO> Save(int userId, SaveOfferDto model);
    Task<ResponseDTO> Submit(int userId, int id);
    Task<ResponseDTO> Send(int userId, int id);
    Task<ResponseDTO> Revise(int userId, int id, string? reason);
    Task<ResponseDTO> Withdraw(int userId, int id, string? reason);
    Task<ResponseDTO> Letter(int userId, int id, string? lang, int? versionNo);

    // careers portal
    Task<ResponseDTO> PortalGet(CandidateIdentity me, int id);
    Task<ResponseDTO> PortalRespond(CandidateIdentity me, int id, OfferResponseDto model, string? ip, string? userAgent);

    /// <summary>Marks Sent / Viewed offers past their expiry date as Expired (BR-11). Does not save.</summary>
    Task<bool> ExpireIfNeededAsync(JobOfferModel offer);
}

/// <summary>
/// Job offers (section 12). Draft -> workflow ("JobOffers", per version) -> Approved -> Sent -> Viewed ->
/// Accepted / Rejected / Negotiation (-> new version) / Expired / Withdrawn.
/// No offer without an approved hiring recommendation (BR-09); an approved version is never changed (BR-10).
/// </summary>
public class OfferRepo : IOfferRepo
{
    public const string WorkflowEntity = "JobOffers";
    public static readonly OfferStatus[] ActiveStatuses = { OfferStatus.Draft, OfferStatus.PendingApproval, OfferStatus.Approved, OfferStatus.Sent, OfferStatus.Viewed, OfferStatus.Negotiation };
    public static readonly OfferStatus[] CandidateVisible = { OfferStatus.Sent, OfferStatus.Viewed, OfferStatus.Accepted, OfferStatus.Rejected, OfferStatus.Negotiation, OfferStatus.Expired };

    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;
    private readonly IWorkflowEngineService _workflow;
    private readonly RecruitmentMessaging _msg;
    private readonly PreEmploymentRepo? _pre;

    public OfferRepo(RecruitmentCore core, IWorkflowEngineService workflow, RecruitmentMessaging msg, PreEmploymentRepo? pre = null)
    {
        _core = core;
        _db = core.Db;
        _workflow = workflow;
        _msg = msg;
        _pre = pre;
    }

    // ------------------------------------------------------------------ templates (HR)

    public async Task<ResponseDTO> GetTemplates()
    {
        await OfferLetter.EnsureDefaultTemplateAsync(_db, _core.TenantId);
        var list = await _db.OfferTemplates.OrderByDescending(t => t.IsDefault).ThenBy(t => t.Name).ToListAsync();
        return ResponseDTO.Succeeded("Done", list.Select(t => new OfferTemplateDto { Id = t.Id, Name = t.Name, BodyEn = t.BodyEn, BodyAr = t.BodyAr, IsDefault = t.IsDefault, IsActive = t.IsActive }).ToList());
    }

    public async Task<ResponseDTO> SaveTemplate(int userId, OfferTemplateDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can change offer templates");
        if (string.IsNullOrWhiteSpace(m.Name) || string.IsNullOrWhiteSpace(m.BodyEn) || string.IsNullOrWhiteSpace(m.BodyAr))
            return ResponseDTO.Error("Name, English and Arabic texts are required");
        if (m.BodyEn.Length > 30000 || m.BodyAr.Length > 30000) return ResponseDTO.Error("The template is too long");
        OfferTemplateModel? t;
        if (m.Id == 0)
        {
            t = new OfferTemplateModel { TenantId = _core.TenantId, CreatedBy = userId, CreatedAt = DateTime.UtcNow };
            _db.OfferTemplates.Add(t);
        }
        else
        {
            t = await _db.OfferTemplates.FirstOrDefaultAsync(x => x.Id == m.Id);
            if (t == null) return ResponseDTO.Error("Template not found");
        }
        t.Name = m.Name.Trim();
        t.BodyEn = OfferLetter.Clean(m.BodyEn);
        t.BodyAr = OfferLetter.Clean(m.BodyAr);
        t.IsActive = m.IsActive || m.IsDefault;
        t.UpdatedBy = userId;
        t.UpdatedAt = DateTime.UtcNow;
        if (m.IsDefault)
        {
            foreach (var o in await _db.OfferTemplates.Where(x => x.IsDefault && x.Id != t.Id).ToListAsync()) o.IsDefault = false;
            t.IsDefault = true;
        }
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Setup, t.Id, m.Id == 0 ? "OfferTemplateCreated" : "OfferTemplateUpdated", userId, details: t.Name);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", t.Id);
    }

    public async Task<ResponseDTO> DeleteTemplate(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can change offer templates");
        var t = await _db.OfferTemplates.FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return ResponseDTO.Error("Template not found");
        if (t.IsDefault) return ResponseDTO.Error("The default template can not be deleted");
        if (await _db.JobOffers.AnyAsync(o => o.TemplateId == id)) { t.IsActive = false; await _db.SaveChangesAsync(); return ResponseDTO.Succeeded("The template is used: it was deactivated"); }
        _db.OfferTemplates.Remove(t);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }

    // ------------------------------------------------------------------ queries

    private IQueryable<JobOfferModel> Visible(RecruitmentScope scope)
    {
        var apps = _core.VisibleApplications(scope).Select(a => a.Id);
        return _db.JobOffers.Where(o => apps.Contains(o.ApplicationId));
    }

    public async Task<ResponseDTO> GetList(int userId, OfferFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        var q = Visible(scope).Include(o => o.Versions).Include(o => o.Application).ThenInclude(a => a!.Candidate).AsQueryable();
        if (f.Status.HasValue) q = q.Where(o => o.Status == f.Status.Value);
        if (f.JobOpeningId.HasValue) q = q.Where(o => o.JobOpeningId == f.JobOpeningId.Value);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(o => o.OfferNumber.Contains(s) || o.Application!.Candidate!.FullName.Contains(s));
        }
        int total = await q.CountAsync();
        int size = Math.Clamp(f.PageSize, 1, 200);
        int page = Math.Max(f.PageIndex, 1);
        var rows = await q.OrderByDescending(o => o.Id).Skip((page - 1) * size).Take(size).ToListAsync();
        bool changed = false;
        foreach (var o in rows) changed |= await ExpireIfNeededAsync(o);
        if (changed) await _db.SaveChangesAsync();
        var jobs = await JobsAsync(rows.Select(r => r.JobOpeningId));
        return ResponseDTO.SuccessPaginatedRes(rows.Select(o => FillList(new OfferListDto(), o, jobs)).ToList(), total, page, size);
    }

    private async Task<Dictionary<int, (string Ref, string Title, string? TitleAr)>> JobsAsync(IEnumerable<int> ids)
    {
        var l = ids.Distinct().ToList();
        return (await _db.JobOpenings.IgnoreQueryFilters().Where(o => l.Contains(o.Id)).Select(o => new { o.Id, o.ReferenceNumber, o.Title, o.TitleAr }).ToListAsync())
            .ToDictionary(o => o.Id, o => (o.ReferenceNumber, o.Title, o.TitleAr));
    }

    private static T FillList<T>(T d, JobOfferModel o, Dictionary<int, (string Ref, string Title, string? TitleAr)> jobs) where T : OfferListDto
    {
        var v = Current(o);
        d.Id = o.Id;
        d.OfferNumber = o.OfferNumber;
        d.ApplicationId = o.ApplicationId;
        d.CandidateName = o.Application?.Candidate?.FullName;
        d.JobReference = jobs.TryGetValue(o.JobOpeningId, out var j) ? j.Ref : null;
        d.JobTitle = v?.JobTitle ?? j.Title;
        d.Status = o.Status;
        d.CurrentVersionNo = o.CurrentVersionNo;
        d.GrossSalary = v?.GrossSalary ?? 0;
        d.JoiningDate = v?.JoiningDate;
        d.ExpiryDate = v?.ExpiryDate;
        d.SentAt = o.SentAt;
        d.RespondedAt = o.RespondedAt;
        d.CreatedAt = o.CreatedAt;
        return d;
    }

    public static JobOfferVersionModel? Current(JobOfferModel o) => o.Versions.FirstOrDefault(v => v.VersionNo == o.CurrentVersionNo);

    /// <summary>Last approved version (what the candidate sees).</summary>
    public static JobOfferVersionModel? LastApproved(JobOfferModel o) =>
        o.Versions.Where(v => v.Status == OfferVersionStatus.Approved).OrderByDescending(v => v.VersionNo).FirstOrDefault();

    private Task<JobOfferModel?> Load(int id) =>
        _db.JobOffers.Include(o => o.Versions).Include(o => o.Application).ThenInclude(a => a!.JobOpening).FirstOrDefaultAsync(o => o.Id == id);

    public async Task<ResponseDTO> Get(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var o = await Load(id);
        bool approver = o != null && await _db.WorkflowStepInstances.AnyAsync(s => s.WorkflowInstance.TargetEntity == WorkflowEntity
                                                                                && o.Versions.Select(v => v.Id).Contains(s.WorkflowInstance.TargetEntityId)
                                                                                && (s.AssignedToUserId == userId || s.ActionByUserId == userId));
        if (o == null || (!approver && !await Visible(scope).AnyAsync(x => x.Id == id))) return ResponseDTO.Error("Offer not found");
        if (await ExpireIfNeededAsync(o)) await _db.SaveChangesAsync();

        var cand = await _db.Candidates.Where(c => c.Id == o.CandidateId).Select(c => new { c.FullName, c.Email }).FirstOrDefaultAsync();
        var jobs = await JobsAsync(new[] { o.JobOpeningId });
        var d = FillList(new OfferDto(), o, jobs);
        d.CandidateName = cand?.FullName;
        d.CandidateEmail = cand?.Email;
        d.CandidateId = o.CandidateId;
        d.JobOpeningId = o.JobOpeningId;
        d.RecommendationId = o.RecommendationId;
        d.TemplateId = o.TemplateId;
        d.ViewedAt = o.ViewedAt;
        d.AcceptedName = o.AcceptedName;
        d.AcceptedIp = o.AcceptedIp;
        d.ResponseReason = o.ResponseReason;
        var names = await _core.UserNamesAsync(o.Versions.SelectMany(v => new[] { v.ReportingManagerId, v.CreatedBy }));
        var branches = await _core.BranchNamesAsync(o.Versions.Select(v => v.BranchId));
        foreach (var v in o.Versions.OrderByDescending(v => v.VersionNo))
            d.Versions.Add(await ToDto(v, names, branches, withSteps: v.VersionNo == o.CurrentVersionNo));
        d.Current = d.Versions.FirstOrDefault(v => v.VersionNo == o.CurrentVersionNo) ?? new OfferVersionDto();
        d.History = await _core.HistoryAsync(RecruitmentEntity.Offer, o.Id);
        d.Files = await _db.RecruitmentFiles.Where(f => f.Entity == RecruitmentEntity.Offer && f.EntityId == o.Id && !f.IsDeleted)
            .Select(f => new RecFileDto { Id = f.Id, Category = f.Category, FileName = f.FileName, ContentType = f.ContentType, SizeBytes = f.SizeBytes, UploadedAt = f.CreatedAt }).ToListAsync();

        bool manage = scope.IsTeam && o.Application?.JobOpening != null && RecruitmentCore.CanManageOpening(scope, o.Application.JobOpening);
        var cur = Current(o);
        d.CanEdit = manage && cur != null && cur.Status is OfferVersionStatus.Draft or OfferVersionStatus.Rejected && ActiveStatuses.Contains(o.Status);
        d.CanSubmit = d.CanEdit;
        d.CanSend = manage && cur?.Status == OfferVersionStatus.Approved && o.Status == OfferStatus.Approved;
        d.CanRevise = manage && cur?.Status == OfferVersionStatus.Approved && o.Status is OfferStatus.Approved or OfferStatus.Sent or OfferStatus.Viewed or OfferStatus.Negotiation;
        d.CanWithdraw = manage && ActiveStatuses.Contains(o.Status);
        return ResponseDTO.Succeeded("Done", d);
    }

    private async Task<OfferVersionDto> ToDto(JobOfferVersionModel v, Dictionary<int, string> names, Dictionary<int, string> branches, bool withSteps) => new()
    {
        Id = v.Id, VersionNo = v.VersionNo, Status = v.Status, BranchId = v.BranchId, BranchName = RecruitmentCore.Name(branches, v.BranchId),
        DepartmentCode = v.DepartmentCode, JobTitle = v.JobTitle, Grade = v.Grade, ReportingManagerId = v.ReportingManagerId,
        ReportingManagerName = RecruitmentCore.Name(names, v.ReportingManagerId), EmploymentType = v.EmploymentType, WorkLocation = v.WorkLocation,
        JoiningDate = v.JoiningDate, BasicSalary = v.BasicSalary, HousingAllowance = v.HousingAllowance, TransportationAllowance = v.TransportationAllowance,
        OtherAllowances = v.OtherAllowances, GrossSalary = v.GrossSalary, Benefits = v.Benefits, ProbationMonths = v.ProbationMonths,
        ContractDurationMonths = v.ContractDurationMonths, WorkingHours = v.WorkingHours, ExpiryDate = v.ExpiryDate, ChangeReason = v.ChangeReason,
        IsAboveRange = v.IsAboveRange, CandidateRequestedSalary = v.CandidateRequestedSalary, NegotiationNote = v.NegotiationNote,
        CreatedAt = v.CreatedAt, CreatedByName = RecruitmentCore.Name(names, v.CreatedBy), SubmittedAt = v.SubmittedAt, ApprovedAt = v.ApprovedAt,
        WorkflowSteps = withSteps ? await _core.WorkflowStepsAsync(v.WorkflowInstanceId) : new List<WorkflowStepViewDto>(),
        Lines = RecruitmentSalary.ToDtos(await LinesAsync(v))
    };

    /// <summary>Salary lines of a version; a version saved before salary codes gets them from its fixed amounts (not saved).</summary>
    private async Task<List<RecruitmentSalaryLineModel>> LinesAsync(JobOfferVersionModel v)
    {
        var lines = v.Id == 0 ? new List<RecruitmentSalaryLineModel>() : await RecruitmentSalary.OfVersionAsync(_db, v.Id);
        return lines.Count > 0 ? lines
            : await RecruitmentSalary.FromAmountsAsync(_db, v.TenantId, v.BasicSalary, v.HousingAllowance, v.TransportationAllowance, v.OtherAllowances);
    }

    // ------------------------------------------------------------------ create / save

    public async Task<ResponseDTO> Create(int userId, CreateOfferDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        var r = await _db.HiringRecommendations.FirstOrDefaultAsync(x => x.Id == m.RecommendationId);
        if (r == null) return ResponseDTO.Error("Recommendation not found");
        var a = await _db.JobApplications.Include(x => x.JobOpening).ThenInclude(o => o!.Requisition).FirstOrDefaultAsync(x => x.Id == r.ApplicationId);
        if (a == null || !scope.IsTeam || !RecruitmentCore.CanManageOpening(scope, a.JobOpening!)) return ResponseDTO.Error("You can not manage this job opening");
        // BR-09: the selection must be approved first
        if (r.Status != HiringRecommendationStatus.Approved) return ResponseDTO.Error("The hiring recommendation is not approved yet");
        if (a.Stage != ApplicationStage.Selected) return ResponseDTO.Error($"The application is {a.Stage}");
        if (await _db.JobOffers.AnyAsync(x => x.ApplicationId == a.Id && ActiveStatuses.Contains(x.Status) || x.ApplicationId == a.Id && x.Status == OfferStatus.Accepted))
            return ResponseDTO.Error("An offer already exists for this candidate");

        await SalaryCodeRepo.EnsureDefaultsAsync(_db, a.TenantId);
        var o = a.JobOpening!;
        var req = o.Requisition;
        var tpl = m.TemplateId.HasValue ? await _db.OfferTemplates.FirstOrDefaultAsync(t => t.Id == m.TemplateId && t.IsActive) : null;
        tpl ??= await OfferLetter.EnsureDefaultTemplateAsync(_db, a.TenantId);
        var now = DateTime.UtcNow;
        var offer = new JobOfferModel
        {
            OfferNumber = await _core.NextNumberAsync("OFR", a.TenantId), ApplicationId = a.Id, CandidateId = a.CandidateId, JobOpeningId = o.Id,
            RecommendationId = r.Id, TemplateId = tpl.Id, Status = OfferStatus.Draft, CurrentVersionNo = 1, TenantId = a.TenantId, CreatedBy = userId, CreatedAt = now
        };
        var v = new JobOfferVersionModel
        {
            Offer = offer, VersionNo = 1, Status = OfferVersionStatus.Draft, BranchId = o.BranchId ?? req?.BranchId, DepartmentCode = o.DepartmentCode,
            JobTitle = o.JobTitle, Grade = req?.Grade, ReportingManagerId = req?.ReportingToId ?? o.HiringManagerId, EmploymentType = o.EmploymentType,
            WorkLocation = o.WorkLocation ?? req?.WorkLocation, JoiningDate = r.ProposedJoiningDate ?? req?.ExpectedJoiningDate,
            BasicSalary = r.ProposedSalary ?? req?.SalaryFrom ?? 0, OtherAllowances = req?.Allowances ?? 0, ProbationMonths = 3,
            WorkingHours = req?.WorkingSchedule, ExpiryDate = now.Date.AddDays(7), TenantId = a.TenantId, CreatedBy = userId, CreatedAt = now, UpdatedAt = now
        };
        var lines = await RecruitmentSalary.FromAmountsAsync(_db, a.TenantId, v.BasicSalary, 0, 0, v.OtherAllowances);
        foreach (var l in lines) { l.OfferVersion = v; _db.RecruitmentSalaryLines.Add(l); }
        RecruitmentSalary.Apply(v, lines);
        Compute(v, req, o);
        offer.Versions.Add(v);
        _db.JobOffers.Add(offer);
        _core.SetStage(a, ApplicationStage.OfferPreparation, userId, "Offer " + offer.OfferNumber);
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Offer, offer.Id, "Created", userId, to: "Draft", tenantId: offer.TenantId);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Offer created", offer.Id);
    }

    private static void Compute(JobOfferVersionModel v, JobRequisitionModel? req, JobOpeningModel o)
    {
        v.GrossSalary = v.BasicSalary + v.HousingAllowance + v.TransportationAllowance + v.OtherAllowances;
        var maxBasic = req?.SalaryTo ?? o.SalaryTo;
        var maxGross = maxBasic.HasValue ? maxBasic.Value + (req?.Allowances ?? 0) : (decimal?)null;
        v.IsAboveRange = maxGross.HasValue && v.GrossSalary > maxGross.Value;
    }

    public async Task<ResponseDTO> Save(int userId, SaveOfferDto m)
    {
        var (o, err) = await Managed(userId, m.OfferId);
        if (o == null) return err!;
        var v = Current(o)!;
        if (v.Status is not (OfferVersionStatus.Draft or OfferVersionStatus.Rejected) || !ActiveStatuses.Contains(o.Status))
            return ResponseDTO.Error("This version is approved or in approval: create a new version to change it");
        var t = m.Terms;
        var e = Validate(t, submit: false);
        var oldLines = await RecruitmentSalary.OfVersionAsync(_db, v.Id);
        var lines = t.SalaryLines != null
            ? await RecruitmentSalary.BuildAsync(_db, v.TenantId, t.SalaryLines, oldLines.Select(l => l.SalaryCodeId).ToList(), e)
            : await RecruitmentSalary.FromAmountsAsync(_db, v.TenantId, t.BasicSalary, t.HousingAllowance, t.TransportationAllowance, t.OtherAllowances);
        if (e.Count > 0) return ResponseDTO.ErrorData("Invalid offer", e);
        if (m.TemplateId.HasValue && await _db.OfferTemplates.AnyAsync(x => x.Id == m.TemplateId && x.IsActive)) o.TemplateId = m.TemplateId;

        v.BranchId = t.BranchId;
        v.DepartmentCode = (t.DepartmentCode ?? "").Trim();
        v.JobTitle = (t.JobTitle ?? "").Trim();
        v.Grade = RecruitmentCore.Trim(t.Grade, 30);
        v.ReportingManagerId = t.ReportingManagerId;
        v.EmploymentType = t.EmploymentType;
        v.WorkLocation = RecruitmentCore.Trim(t.WorkLocation, 150);
        v.JoiningDate = t.JoiningDate?.Date;
        _db.RecruitmentSalaryLines.RemoveRange(oldLines);
        foreach (var l in lines) { l.OfferVersionId = v.Id; _db.RecruitmentSalaryLines.Add(l); }
        RecruitmentSalary.Apply(v, lines);
        v.Benefits = RecruitmentCore.Trim(t.Benefits, 2000);
        v.ProbationMonths = t.ProbationMonths;
        v.ContractDurationMonths = t.ContractDurationMonths;
        v.WorkingHours = RecruitmentCore.Trim(t.WorkingHours, 150);
        v.ExpiryDate = t.ExpiryDate?.Date;
        if (v.VersionNo > 1) v.ChangeReason = RecruitmentCore.Trim(t.ChangeReason, 1000) ?? v.ChangeReason;
        var opening = o.Application!.JobOpening!;
        var req = opening.RequisitionId.HasValue ? await _db.JobRequisitions.FirstOrDefaultAsync(x => x.Id == opening.RequisitionId) : null;
        Compute(v, req, opening);
        v.UpdatedBy = userId;
        v.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.Offer, o.Id, "Updated", userId, details: $"v{v.VersionNo} gross {v.GrossSalary:0.##}");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", new { v.GrossSalary, v.IsAboveRange });
    }

    private static List<string> Validate(OfferVersionInputDto t, bool submit)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(t.JobTitle)) e.Add("Job title is required");
        if (string.IsNullOrWhiteSpace(t.DepartmentCode)) e.Add("Department is required");
        if (t.BasicSalary < 0 || t.HousingAllowance < 0 || t.TransportationAllowance < 0 || t.OtherAllowances < 0) e.Add("Amounts can not be negative");
        if (t.ProbationMonths is < 0 or > 12) e.Add("Probation period is not valid");
        if (t.ContractDurationMonths is < 0 or > 120) e.Add("Contract duration is not valid");
        if (submit)
        {
            if (t.BasicSalary <= 0) e.Add("Basic salary is required");
            if (!t.JoiningDate.HasValue || t.JoiningDate.Value.Date < DateTime.UtcNow.Date) e.Add("The joining date must be today or later");
            if (!t.ExpiryDate.HasValue || t.ExpiryDate.Value.Date < DateTime.UtcNow.Date) e.Add("The offer expiry date must be today or later");
            if (t.JoiningDate.HasValue && t.ExpiryDate.HasValue && t.ExpiryDate > t.JoiningDate) e.Add("The offer must expire before the joining date");
        }
        return e;
    }

    private static OfferVersionInputDto Input(JobOfferVersionModel v) => new()
    {
        BranchId = v.BranchId, DepartmentCode = v.DepartmentCode, JobTitle = v.JobTitle, Grade = v.Grade, ReportingManagerId = v.ReportingManagerId,
        EmploymentType = v.EmploymentType, WorkLocation = v.WorkLocation, JoiningDate = v.JoiningDate, BasicSalary = v.BasicSalary,
        HousingAllowance = v.HousingAllowance, TransportationAllowance = v.TransportationAllowance, OtherAllowances = v.OtherAllowances,
        Benefits = v.Benefits, ProbationMonths = v.ProbationMonths, ContractDurationMonths = v.ContractDurationMonths, WorkingHours = v.WorkingHours,
        ExpiryDate = v.ExpiryDate, ChangeReason = v.ChangeReason
    };

    // ------------------------------------------------------------------ approval / send / revise / withdraw

    public async Task<ResponseDTO> Submit(int userId, int id)
    {
        var (o, err) = await Managed(userId, id);
        if (o == null) return err!;
        var v = Current(o)!;
        if (v.Status is not (OfferVersionStatus.Draft or OfferVersionStatus.Rejected)) return ResponseDTO.Error("This version is already in approval or approved");
        if (!ActiveStatuses.Contains(o.Status)) return ResponseDTO.Error($"The offer is {o.Status}");
        var e = Validate(Input(v), submit: true);
        if (v.VersionNo > 1 && string.IsNullOrWhiteSpace(v.ChangeReason)) e.Add("The reason of the new version is required");
        if (e.Count > 0) return ResponseDTO.ErrorData("The offer is not complete", e);

        var prevV = v.Status;
        var prevO = o.Status;
        v.Status = OfferVersionStatus.PendingApproval;
        v.SubmittedAt = DateTime.UtcNow;
        o.Status = OfferStatus.PendingApproval;
        await _db.SaveChangesAsync();
        var res = await _workflow.StartWorkflowAsync(WorkflowEntity, v.Id, userId, null);
        if (!res.IsSuccess)
        {
            v.Status = prevV;
            v.SubmittedAt = null;
            o.Status = prevO;
            await _db.SaveChangesAsync();
            return res;
        }
        if (res.Data is LoqaHR.Dtos.Workflow.WorkflowInstanceDto wi) v.WorkflowInstanceId = wi.Id;
        _core.Audit(RecruitmentEntity.Offer, o.Id, "Submitted", userId, prevO.ToString(), o.Status.ToString(), details: $"v{v.VersionNo}");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Sent for approval", new { o.Status });
    }

    public async Task<ResponseDTO> Send(int userId, int id)
    {
        var (o, err) = await Managed(userId, id);
        if (o == null) return err!;
        var v = Current(o)!;
        if (v.Status != OfferVersionStatus.Approved || o.Status != OfferStatus.Approved) return ResponseDTO.Error("Only an approved offer can be sent");
        if (v.ExpiryDate.HasValue && v.ExpiryDate.Value.Date < DateTime.UtcNow.Date) return ResponseDTO.Error("The expiry date is passed: create a new version");
        var a = o.Application!;
        if (ApplicationStages.IsClosed(a.Stage)) return ResponseDTO.Error($"The application is {a.Stage}");

        o.Status = OfferStatus.Sent;
        o.SentAt = DateTime.UtcNow;
        o.ViewedAt = null;
        o.RespondedAt = null;
        o.ResponseReason = null;
        o.UpdatedBy = userId;
        _core.SetStage(a, ApplicationStage.OfferSent, userId, $"Offer {o.OfferNumber} v{v.VersionNo}");
        _core.Audit(RecruitmentEntity.Offer, o.Id, "Sent", userId, "Approved", "Sent", details: $"v{v.VersionNo}");
        await _db.SaveChangesAsync();

        var c = await _db.Candidates.FirstOrDefaultAsync(x => x.Id == o.CandidateId);
        var code = (await _db.Tenants.IgnoreQueryFilters().Where(t => t.Id == o.TenantId).Select(t => t.NormalizedName).FirstOrDefaultAsync() ?? "").ToLowerInvariant();
        var url = _msg.PortalUrl(code, $"offers/{o.Id}", o.TenantId);
        if (c != null)
            await _msg.SendEventAsync(_db, o.TenantId, RecruitmentTemplates.OfferSent, c.Email, new MessageValues()
                .Set("CandidateName", c.FullName).Set("JobTitle", v.JobTitle).Set("OfferNumber", o.OfferNumber)
                .Set("ExpiryDate", v.ExpiryDate?.ToString("dd/MM/yyyy") ?? "-")
                .Html("OfferButtonHtml", RecruitmentMessaging.Button(url, "View the offer"), RecruitmentMessaging.Button(url, "عرض العرض")));
        return ResponseDTO.Succeeded("Offer sent to the candidate");
    }

    public async Task<ResponseDTO> Revise(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var (o, err) = await Managed(userId, id);
        if (o == null) return err!;
        var v = Current(o)!;
        if (v.Status != OfferVersionStatus.Approved || o.Status is not (OfferStatus.Approved or OfferStatus.Sent or OfferStatus.Viewed or OfferStatus.Negotiation))
            return ResponseDTO.Error("Only an approved offer can get a new version");
        var now = DateTime.UtcNow;
        var nv = new JobOfferVersionModel
        {
            Offer = o, OfferId = o.Id, VersionNo = v.VersionNo + 1, Status = OfferVersionStatus.Draft, BranchId = v.BranchId, DepartmentCode = v.DepartmentCode,
            JobTitle = v.JobTitle, Grade = v.Grade, ReportingManagerId = v.ReportingManagerId, EmploymentType = v.EmploymentType, WorkLocation = v.WorkLocation,
            JoiningDate = v.JoiningDate, BasicSalary = v.BasicSalary, HousingAllowance = v.HousingAllowance, TransportationAllowance = v.TransportationAllowance,
            OtherAllowances = v.OtherAllowances, GrossSalary = v.GrossSalary, IsAboveRange = v.IsAboveRange, Benefits = v.Benefits, ProbationMonths = v.ProbationMonths,
            ContractDurationMonths = v.ContractDurationMonths, WorkingHours = v.WorkingHours,
            ExpiryDate = v.ExpiryDate.HasValue && v.ExpiryDate.Value.Date >= now.Date ? v.ExpiryDate : now.Date.AddDays(7),
            ChangeReason = RecruitmentCore.Trim(reason, 1000),
            CandidateRequestedSalary = o.Status == OfferStatus.Negotiation ? o.NegotiationRequestedSalary : null,
            NegotiationNote = o.Status == OfferStatus.Negotiation ? o.ResponseReason : null,
            TenantId = o.TenantId, CreatedBy = userId, CreatedAt = now, UpdatedAt = now
        };
        o.Versions.Add(nv);
        _db.JobOfferVersions.Add(nv);
        foreach (var l in await LinesAsync(v)) { var c = RecruitmentSalary.Copy(l); c.OfferVersion = nv; _db.RecruitmentSalaryLines.Add(c); }
        var from = o.Status;
        o.CurrentVersionNo = nv.VersionNo;
        o.Status = OfferStatus.Draft;   // the candidate can not answer until the new version is approved and sent
        o.UpdatedBy = userId;
        if (o.Application!.Stage == ApplicationStage.OfferSent) _core.SetStage(o.Application, ApplicationStage.OfferPreparation, userId, "New offer version: " + reason);
        _core.Audit(RecruitmentEntity.Offer, o.Id, "NewVersion", userId, from.ToString(), "Draft", reason, details: $"v{nv.VersionNo}");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("New version created", nv.VersionNo);
    }

    public async Task<ResponseDTO> Withdraw(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var (o, err) = await Managed(userId, id);
        if (o == null) return err!;
        if (!ActiveStatuses.Contains(o.Status)) return ResponseDTO.Error($"The offer is {o.Status}");
        var v = Current(o)!;
        if (v.Status == OfferVersionStatus.PendingApproval)
        {
            var res = await _workflow.CancelWorkflowAsync(WorkflowEntity, v.Id, userId, reason);
            if (!res.IsSuccess) return res;
        }
        var from = o.Status;
        bool candidateKnew = o.SentAt.HasValue;
        o.Status = OfferStatus.Withdrawn;
        o.ResponseReason = RecruitmentCore.Trim(reason, 1000);
        o.UpdatedBy = userId;
        var a = o.Application!;
        if (!ApplicationStages.IsClosed(a.Stage)) _core.SetStage(a, ApplicationStage.Selected, userId, "Offer withdrawn: " + reason);
        _core.Audit(RecruitmentEntity.Offer, o.Id, "Withdrawn", userId, from.ToString(), "Withdrawn", reason);
        await _db.SaveChangesAsync();
        if (candidateKnew)
        {
            var c = await _db.Candidates.FirstOrDefaultAsync(x => x.Id == o.CandidateId);
            if (c != null)
                await _msg.SendEventAsync(_db, o.TenantId, RecruitmentTemplates.OfferWithdrawn, c.Email, new MessageValues()
                    .Set("CandidateName", c.FullName).Set("JobTitle", v.JobTitle).Set("OfferNumber", o.OfferNumber));
        }
        return ResponseDTO.Succeeded("Offer withdrawn");
    }

    public async Task<ResponseDTO> Letter(int userId, int id, string? lang, int? versionNo)
    {
        var scope = await _core.ScopeAsync(userId);
        var o = await Load(id);
        if (o == null || !await Visible(scope).AnyAsync(x => x.Id == id)) return ResponseDTO.Error("Offer not found");
        var v = versionNo.HasValue ? o.Versions.FirstOrDefault(x => x.VersionNo == versionNo) : Current(o);
        if (v == null) return ResponseDTO.Error("Version not found");
        bool ar = string.Equals(lang, "ar", StringComparison.OrdinalIgnoreCase);
        if (v.Status is OfferVersionStatus.Approved or OfferVersionStatus.Superseded && (ar ? v.LetterHtmlAr : v.LetterHtmlEn) != null)
            return ResponseDTO.Succeeded("Done", new OfferLetterDto { Language = ar ? "ar" : "en", Html = (ar ? v.LetterHtmlAr : v.LetterHtmlEn)!, IsSnapshot = true });
        var (en, arHtml) = await OfferLetter.RenderAsync(_db, o, v);
        return ResponseDTO.Succeeded("Done", new OfferLetterDto { Language = ar ? "ar" : "en", Html = ar ? arHtml : en });
    }

    private async Task<(JobOfferModel?, ResponseDTO?)> Managed(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var o = await Load(id);
        if (o == null || !scope.IsTeam || o.Application?.JobOpening == null || !RecruitmentCore.CanManageOpening(scope, o.Application.JobOpening))
            return (null, ResponseDTO.Error("Offer not found"));
        if (await ExpireIfNeededAsync(o)) await _db.SaveChangesAsync();
        return (o, null);
    }

    public async Task<bool> ExpireIfNeededAsync(JobOfferModel o)
    {
        if (o.Status is not (OfferStatus.Sent or OfferStatus.Viewed)) return false;
        if (o.Versions.Count == 0) o.Versions = await _db.JobOfferVersions.IgnoreQueryFilters().Where(v => v.OfferId == o.Id).ToListAsync();
        var v = Current(o);
        if (v?.ExpiryDate == null || v.ExpiryDate.Value.Date >= DateTime.UtcNow.Date) return false;
        o.Status = OfferStatus.Expired;
        var a = o.Application ?? await _db.JobApplications.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == o.ApplicationId);
        if (a != null && a.Stage == ApplicationStage.OfferSent) _core.SetStage(a, ApplicationStage.Selected, null, "Offer expired");
        _core.Audit(RecruitmentEntity.Offer, o.Id, "Expired", null, "Sent", "Expired", tenantId: o.TenantId);
        await _core.NotifyAsync(o.CreatedBy, $"Offer {o.OfferNumber} expired without an answer");
        return true;
    }

    // ------------------------------------------------------------------ careers portal

    private async Task<JobOfferModel?> MineAsync(CandidateIdentity me, int id)
    {
        var o = await _db.JobOffers.IgnoreQueryFilters().Include(x => x.Versions).Include(x => x.Application)
            .FirstOrDefaultAsync(x => x.Id == id && x.TenantId == me.TenantId && x.CandidateId == me.CandidateId);
        return o != null && (CandidateVisible.Contains(o.Status) || (o.Status == OfferStatus.Withdrawn && o.SentAt.HasValue)) ? o : null;
    }

    public async Task<ResponseDTO> PortalGet(CandidateIdentity me, int id)
    {
        var o = await MineAsync(me, id);
        if (o == null) return ResponseDTO.Error("Offer not found");
        bool changed = await ExpireIfNeededAsync(o);
        if (o.Status == OfferStatus.Sent)
        {
            o.Status = OfferStatus.Viewed;
            o.ViewedAt = DateTime.UtcNow;
            _core.Audit(RecruitmentEntity.Offer, o.Id, "Viewed", null, "Sent", "Viewed", candidateId: me.CandidateId, tenantId: o.TenantId);
            changed = true;
        }
        if (changed) await _db.SaveChangesAsync();
        var v = LastApproved(o);
        if (v == null) return ResponseDTO.Error("Offer not found");
        var job = await _db.JobOpenings.IgnoreQueryFilters().Where(x => x.Id == o.JobOpeningId).Select(x => new { x.Title, x.TitleAr }).FirstOrDefaultAsync();
        var name = await _db.Candidates.IgnoreQueryFilters().Where(c => c.Id == o.CandidateId).Select(c => c.FullName).FirstOrDefaultAsync();
        return ResponseDTO.Succeeded("Done", new PortalOfferDto
        {
            Id = o.Id, OfferNumber = o.OfferNumber, JobTitle = v.JobTitle, JobTitleAr = job?.TitleAr, Status = o.Status, VersionNo = v.VersionNo,
            SentAt = o.SentAt, ExpiryDate = v.ExpiryDate, JoiningDate = v.JoiningDate, BasicSalary = v.BasicSalary, HousingAllowance = v.HousingAllowance,
            TransportationAllowance = v.TransportationAllowance, OtherAllowances = v.OtherAllowances, GrossSalary = v.GrossSalary,
            LetterHtmlEn = v.LetterHtmlEn, LetterHtmlAr = v.LetterHtmlAr, CandidateName = name, RespondedAt = o.RespondedAt,
            CanRespond = o.Status is OfferStatus.Sent or OfferStatus.Viewed,
            SalaryLines = RecruitmentSalary.ToDtos(await LinesAsync(v))
        });
    }

    public async Task<ResponseDTO> PortalRespond(CandidateIdentity me, int id, OfferResponseDto m, string? ip, string? userAgent)
    {
        var o = await MineAsync(me, id);
        if (o == null) return ResponseDTO.Error("Offer not found");
        if (await ExpireIfNeededAsync(o)) { await _db.SaveChangesAsync(); return ResponseDTO.Error("This offer has expired"); }   // BR-11
        if (o.Status is not (OfferStatus.Sent or OfferStatus.Viewed)) return ResponseDTO.Error("This offer can not be answered any more");
        var v = Current(o);
        if (v == null || v.Status != OfferVersionStatus.Approved) return ResponseDTO.Error("This offer can not be answered any more");
        var cand = await _db.Candidates.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.Id == me.CandidateId);
        var a = o.Application!;
        var now = DateTime.UtcNow;
        var from = o.Status;
        string action = (m.Action ?? "").Trim().ToLowerInvariant();
        string notify;
        switch (action)
        {
            case "accept":
                if (!m.Confirm) return ResponseDTO.Error("Please confirm that you accept the offer");
                if (!SameName(m.FullName, cand?.FullName)) return ResponseDTO.Error("Type your full name exactly as in your profile to sign the acceptance");
                o.Status = OfferStatus.Accepted;
                o.AcceptedName = RecruitmentCore.Trim(m.FullName, 150);
                o.AcceptedIp = RecruitmentCore.Trim(ip, 60);
                o.AcceptedUserAgent = RecruitmentCore.Trim(userAgent, 300);
                _core.SetStage(a, ApplicationStage.OfferAccepted, null, $"Offer {o.OfferNumber} accepted", me.CandidateId);
                notify = $"{cand?.FullName} ACCEPTED the offer {o.OfferNumber}";
                break;
            case "reject":
                if (string.IsNullOrWhiteSpace(m.Reason)) return ResponseDTO.Error("Please tell us the reason");
                o.Status = OfferStatus.Rejected;
                _core.SetStage(a, ApplicationStage.Withdrawn, null, "Offer declined: " + m.Reason, me.CandidateId);
                notify = $"{cand?.FullName} declined the offer {o.OfferNumber}";
                break;
            case "negotiate":
                if (string.IsNullOrWhiteSpace(m.Reason)) return ResponseDTO.Error("Please explain your request");
                if (m.RequestedSalary is <= 0) return ResponseDTO.Error("The requested salary is not valid");
                o.Status = OfferStatus.Negotiation;
                o.NegotiationRequestedSalary = m.RequestedSalary;
                notify = $"{cand?.FullName} asks to negotiate the offer {o.OfferNumber}" + (m.RequestedSalary.HasValue ? $" (requested {m.RequestedSalary:0.##})" : "");
                break;
            default:
                return ResponseDTO.Error("Unknown answer");
        }
        o.RespondedAt = now;
        o.ResponseReason = RecruitmentCore.Trim(m.Reason, 1000);
        o.UpdatedAt = now;
        _core.Audit(RecruitmentEntity.Offer, o.Id, "Candidate" + o.Status, null, from.ToString(), o.Status.ToString(), m.Reason, me.CandidateId,
            details: action == "accept" ? $"signed \"{o.AcceptedName}\" ip {o.AcceptedIp}" : m.RequestedSalary?.ToString(), tenantId: o.TenantId);
        await _db.SaveChangesAsync();

        var job = await _db.JobOpenings.IgnoreQueryFilters().Where(x => x.Id == o.JobOpeningId).Select(x => new { x.RecruiterId, x.HiringManagerId }).FirstOrDefaultAsync();
        foreach (var uid in new[] { job?.RecruiterId, job?.HiringManagerId, o.CreatedBy }.Where(x => x.HasValue).Distinct())
            await _core.NotifyAsync(uid, notify);
        if (o.Status == OfferStatus.Accepted)
        {
            await _msg.SendEventAsync(_db, o.TenantId, RecruitmentTemplates.OfferAccepted, cand?.Email, new MessageValues()
                .Set("CandidateName", cand?.FullName).Set("JobTitle", v.JobTitle).Set("OfferNumber", o.OfferNumber).Set("AcceptedAt", $"{now:dd/MM/yyyy HH:mm} UTC"));
            // batch 3: pre-employment checklist starts when the offer is accepted
            if (_pre != null) await _pre.StartAsync(a);
        }
        return ResponseDTO.Succeeded("Your answer was recorded", new { o.Status });
    }

    private static bool SameName(string? typed, string? profile)
    {
        static string n(string? s) => string.Join(' ', (s ?? "").Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return n(typed).Length > 0 && n(typed) == n(profile);
    }
}
