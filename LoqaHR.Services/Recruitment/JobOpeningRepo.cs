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

public interface IJobOpeningRepo
{
    Task<ResponseDTO> GetList(int userId, JobOpeningFilterDto filter);
    Task<ResponseDTO> Get(int userId, int id);

    /// <summary>New opening pre-filled from an approved requisition.</summary>
    Task<ResponseDTO> FromRequisition(int userId, int requisitionId);

    Task<ResponseDTO> Save(int userId, SaveJobOpeningDto model);
    Task<ResponseDTO> Approve(int userId, int id);
    Task<ResponseDTO> Publish(int userId, int id);
    Task<ResponseDTO> Hold(int userId, int id, string? reason);
    Task<ResponseDTO> Resume(int userId, int id);
    Task<ResponseDTO> Extend(int userId, int id, ExtendJobOpeningDto model);
    Task<ResponseDTO> Close(int userId, int id, string? reason);
    Task<ResponseDTO> Cancel(int userId, int id, string? reason);

    Task<ResponseDTO> SaveChannel(int userId, int openingId, JobOpeningChannelDto model);
    Task<ResponseDTO> RemoveChannel(int userId, int openingId, int channelId);
}

/// <summary>
/// Job openings (vacancies) opened from approved requisitions (BR-01) and published on the careers portal.
/// Draft -> Approved (HR) -> Published -> OnHold / Closed / Cancelled.
/// </summary>
public class JobOpeningRepo : IJobOpeningRepo
{
    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;

    public JobOpeningRepo(RecruitmentCore core)
    {
        _core = core;
        _db = core.Db;
    }

    // ------------------------------------------------------------------ queries

    public async Task<ResponseDTO> GetList(int userId, JobOpeningFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        var q = _core.VisibleOpenings(scope);
        if (f.Mine) q = q.Where(o => o.RecruiterId == userId || o.HiringManagerId == userId);
        if (f.Status.HasValue) q = q.Where(o => o.Status == f.Status.Value);
        if (f.RequisitionId.HasValue) q = q.Where(o => o.RequisitionId == f.RequisitionId.Value);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(o => o.ReferenceNumber.Contains(s) || o.Title.Contains(s) || (o.TitleAr != null && o.TitleAr.Contains(s)) || o.DepartmentCode.Contains(s));
        }

        int total = await q.CountAsync();
        int size = Math.Clamp(f.PageSize, 1, 200);
        int page = Math.Max(f.PageIndex, 1);
        var rows = await q.Include(o => o.Requisition).OrderByDescending(o => o.Id).Skip((page - 1) * size).Take(size).ToListAsync();
        return ResponseDTO.SuccessPaginatedRes(await ToListDtos(rows), total, page, size);
    }

    public async Task<List<JobOpeningListDto>> ToListDtos(List<JobOpeningModel> rows)
    {
        var ids = rows.Select(o => o.Id).ToList();
        var counts = await _db.JobApplications.Where(a => ids.Contains(a.JobOpeningId))
            .Select(a => new { a.JobOpeningId, a.Stage }).ToListAsync();
        var names = await _core.UserNamesAsync(rows.SelectMany(o => new[] { o.RecruiterId, o.HiringManagerId }));
        var branches = await _core.BranchNamesAsync(rows.Select(o => o.BranchId));
        return rows.Select(o => new JobOpeningListDto
        {
            Id = o.Id,
            ReferenceNumber = o.ReferenceNumber,
            Title = o.Title,
            TitleAr = o.TitleAr,
            Status = o.Status,
            RequisitionNumber = o.Requisition?.RequisitionNumber,
            DepartmentCode = o.DepartmentCode,
            DepartmentName = RecruitmentCore.DepartmentName(o.DepartmentCode),
            BranchName = RecruitmentCore.Name(branches, o.BranchId),
            EmploymentType = o.EmploymentType,
            Vacancies = o.Vacancies,
            HiredCount = o.HiredCount,
            ApplicationsCount = counts.Count(c => c.JobOpeningId == o.Id),
            NewApplicationsCount = counts.Count(c => c.JobOpeningId == o.Id && c.Stage == ApplicationStage.New),
            RecruiterName = RecruitmentCore.Name(names, o.RecruiterId),
            HiringManagerName = RecruitmentCore.Name(names, o.HiringManagerId),
            PublishDate = o.PublishDate,
            CloseDate = o.CloseDate,
            IsPublic = o.IsPublic
        }).ToList();
    }

    public async Task<ResponseDTO> Get(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var o = await _core.VisibleOpenings(scope).Include(x => x.Requisition).Include(x => x.Channels).FirstOrDefaultAsync(x => x.Id == id);
        if (o == null) return ResponseDTO.Error("Job opening not found");

        var names = await _core.UserNamesAsync(new[] { o.RecruiterId, o.HiringManagerId });
        var branches = await _core.BranchNamesAsync(new[] { o.BranchId });
        var stages = await _db.JobApplications.Where(a => a.JobOpeningId == id).Select(a => a.Stage).ToListAsync();

        var dto = new JobOpeningDto
        {
            ReferenceNumber = o.ReferenceNumber,
            Status = o.Status,
            RequisitionNumber = o.Requisition?.RequisitionNumber,
            BranchName = RecruitmentCore.Name(branches, o.BranchId),
            DepartmentName = RecruitmentCore.DepartmentName(o.DepartmentCode),
            RecruiterName = RecruitmentCore.Name(names, o.RecruiterId),
            HiringManagerName = RecruitmentCore.Name(names, o.HiringManagerId),
            PublishedAt = o.PublishedAt,
            HiredCount = o.HiredCount,
            PortalPath = await PortalPathAsync(o),
            CanManage = RecruitmentCore.CanManageOpening(scope, o),
            Channels = o.Channels.OrderBy(c => c.Id).Select(c => new JobOpeningChannelDto
            {
                Id = c.Id, Channel = c.Channel, Url = c.Url, CampaignCode = c.CampaignCode, PostedAt = c.PostedAt, EndedAt = c.EndedAt
            }).ToList(),
            ApplicationsByStage = stages.GroupBy(s => s.ToString()).ToDictionary(g => g.Key, g => g.Count()),
            History = await _core.HistoryAsync(RecruitmentEntity.JobOpening, o.Id)
        };
        CopyToDto(o, dto);
        dto.CanEdit = dto.CanManage && o.Status is not (JobOpeningStatus.Closed or JobOpeningStatus.Cancelled);
        return ResponseDTO.Succeeded("Done", dto);
    }

    public async Task<ResponseDTO> FromRequisition(int userId, int requisitionId)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team can open vacancies");
        var r = await _db.JobRequisitions.FirstOrDefaultAsync(x => x.Id == requisitionId);
        if (r == null) return ResponseDTO.Error("Requisition not found");
        if (r.Status != RequisitionStatus.Approved) return ResponseDTO.Error("The requisition is not approved");
        int remaining = await RemainingAsync(r, excludeOpeningId: null);
        if (remaining <= 0) return ResponseDTO.Error("All the vacancies of this requisition already have openings");

        var text = string.Join("\n\n", new[] { r.JobDescription, r.Responsibilities }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var req = string.Join("\n", new[] { r.Qualifications, r.Experience, r.Skills, r.Certifications, r.Languages }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return ResponseDTO.Succeeded("Done", new SaveJobOpeningDto
        {
            RequisitionId = r.Id,
            Title = r.JobTitle,
            BranchId = r.BranchId,
            DepartmentCode = r.DepartmentCode,
            JobTitle = r.JobTitle,
            EmploymentType = r.EmploymentType,
            WorkLocation = r.WorkLocation,
            Vacancies = remaining,
            RecruiterId = scope.IsRecruiter ? userId : null,
            HiringManagerId = r.HiringManagerId,
            Description = RecruitmentCore.Trim(text, 4000),
            Requirements = RecruitmentCore.Trim(req, 4000),
            MinExperienceYears = r.MinExperienceYears,
            SalaryFrom = r.SalaryFrom,
            SalaryTo = r.SalaryTo,
            IsPublic = true,
            PublishDate = DateTime.UtcNow.Date,
            CloseDate = DateTime.UtcNow.Date.AddDays(30)
        });
    }

    // ------------------------------------------------------------------ save

    public async Task<ResponseDTO> Save(int userId, SaveJobOpeningDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team can manage job openings");

        var errors = Validate(m);
        if (errors.Count > 0) return ResponseDTO.ErrorData("Invalid job opening", errors);

        JobOpeningModel? o;
        bool isNew = m.Id == 0;
        if (isNew)
        {
            o = new JobOpeningModel { CreatedBy = userId, CreatedAt = DateTime.UtcNow, Status = JobOpeningStatus.Draft };
        }
        else
        {
            o = await _db.JobOpenings.FirstOrDefaultAsync(x => x.Id == m.Id);
            if (o == null) return ResponseDTO.Error("Job opening not found");
            if (!RecruitmentCore.CanManageOpening(scope, o)) return ResponseDTO.Error("You can not change this job opening");
            if (o.Status is JobOpeningStatus.Closed or JobOpeningStatus.Cancelled) return ResponseDTO.Error("A closed job opening can not be changed");
        }

        // BR-01: an opening needs an approved requisition, unless HR records an exception
        if (m.IsWithoutRequisition)
        {
            if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can open a vacancy without a requisition");
            if (string.IsNullOrWhiteSpace(m.ExceptionReason)) return ResponseDTO.Error("The exception reason is required");
            o.RequisitionId = null;
        }
        else
        {
            if (!m.RequisitionId.HasValue) return ResponseDTO.Error("Select an approved requisition");
            var r = await _db.JobRequisitions.FirstOrDefaultAsync(x => x.Id == m.RequisitionId.Value);
            if (r == null) return ResponseDTO.Error("Requisition not found");
            bool sameAsBefore = !isNew && o.RequisitionId == r.Id;
            if (r.Status != RequisitionStatus.Approved && !sameAsBefore) return ResponseDTO.Error("The requisition is not approved");
            int remaining = await RemainingAsync(r, isNew ? null : o.Id);
            if (m.Vacancies > remaining)
                return ResponseDTO.Error($"The requisition has {remaining} vacancies left for openings");
            o.RequisitionId = r.Id;
        }
        if (!isNew && m.Vacancies < o.HiredCount) return ResponseDTO.Error("Vacancies can not be less than the hired candidates");

        var before = isNew ? null : o.Status.ToString();
        CopyFromDto(m, o);
        o.IsWithoutRequisition = m.IsWithoutRequisition;
        o.ExceptionReason = m.IsWithoutRequisition ? RecruitmentCore.Trim(m.ExceptionReason, 1000) : null;
        o.UpdatedBy = userId;
        o.UpdatedAt = DateTime.UtcNow;

        if (isNew)
        {
            o.ReferenceNumber = await _core.NextNumberAsync("JOB", _core.TenantId);
            _db.JobOpenings.Add(o);
        }
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.JobOpening, o.Id, isNew ? "Created" : "Updated", userId, before, o.Status.ToString(),
            o.IsWithoutRequisition ? o.ExceptionReason : null);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", new { o.Id, o.ReferenceNumber });
    }

    // ------------------------------------------------------------------ status actions

    public async Task<ResponseDTO> Approve(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can approve a job opening");
        var o = await _db.JobOpenings.FirstOrDefaultAsync(x => x.Id == id);
        if (o == null) return ResponseDTO.Error("Job opening not found");
        if (o.Status != JobOpeningStatus.Draft) return ResponseDTO.Error("Only a draft job opening can be approved");
        return await SetStatus(o, JobOpeningStatus.Approved, userId, "Approved", null);
    }

    public async Task<ResponseDTO> Publish(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var o = await _db.JobOpenings.Include(x => x.Channels).Include(x => x.Requisition).FirstOrDefaultAsync(x => x.Id == id);
        if (o == null) return ResponseDTO.Error("Job opening not found");
        if (!RecruitmentCore.CanManageOpening(scope, o)) return ResponseDTO.Error("You can not publish this job opening");

        // HR can publish a draft directly (implicit approval); a recruiter needs HR approval first
        bool allowed = o.Status == JobOpeningStatus.Approved || (o.Status == JobOpeningStatus.Draft && scope.IsHrAdmin);
        if (!allowed)
            return ResponseDTO.Error(o.Status == JobOpeningStatus.Draft ? "The job opening must be approved by HR first" : $"A {o.Status} job opening can not be published");

        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(o.Description)) e.Add("Description is required before publishing");
        if (o.CloseDate.HasValue && o.CloseDate.Value.Date < DateTime.UtcNow.Date) e.Add("Close date is in the past");
        if (o.Requisition != null && o.Requisition.Status != RequisitionStatus.Approved) e.Add("The requisition is no longer approved");
        if (e.Count > 0) return ResponseDTO.ErrorData("The job opening can not be published", e);

        var now = DateTime.UtcNow;
        o.PublishedAt = now;
        o.PublishDate ??= now.Date;
        if (o.IsPublic && !o.Channels.Any(c => c.Channel == PostingChannel.CareersPortal && c.EndedAt == null))
        {
            var ch = new JobOpeningChannelModel { JobOpening = o, Channel = PostingChannel.CareersPortal, PostedAt = now, CreatedBy = userId, CreatedAt = now, TenantId = o.TenantId };
            o.Channels.Add(ch);
            _db.JobOpeningChannels.Add(ch);
        }
        var res = await SetStatus(o, JobOpeningStatus.Published, userId, "Published", null);
        if (res.IsSuccess && o.HiringManagerId.HasValue && o.HiringManagerId != userId)
            await _core.NotifyAsync(o.HiringManagerId, $"Job opening {o.ReferenceNumber} - {o.Title} is published");
        return res;
    }

    public async Task<ResponseDTO> Hold(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var (o, err) = await LoadManaged(userId, id);
        if (o == null) return err!;
        if (o.Status != JobOpeningStatus.Published) return ResponseDTO.Error("Only a published job opening can be put on hold");
        return await SetStatus(o, JobOpeningStatus.OnHold, userId, "OnHold", reason);
    }

    public async Task<ResponseDTO> Resume(int userId, int id)
    {
        var (o, err) = await LoadManaged(userId, id);
        if (o == null) return err!;
        if (o.Status != JobOpeningStatus.OnHold) return ResponseDTO.Error("The job opening is not on hold");
        if (o.CloseDate.HasValue && o.CloseDate.Value.Date < DateTime.UtcNow.Date) return ResponseDTO.Error("Extend the close date first");
        return await SetStatus(o, JobOpeningStatus.Published, userId, "Resumed", null);
    }

    public async Task<ResponseDTO> Extend(int userId, int id, ExtendJobOpeningDto m)
    {
        var (o, err) = await LoadManaged(userId, id);
        if (o == null) return err!;
        if (o.Status is JobOpeningStatus.Closed or JobOpeningStatus.Cancelled) return ResponseDTO.Error("A closed job opening can not be extended");
        if (m.CloseDate.Date < DateTime.UtcNow.Date) return ResponseDTO.Error("The new close date must be today or later");
        if (o.CloseDate.HasValue && m.CloseDate.Date <= o.CloseDate.Value.Date) return ResponseDTO.Error("The new close date must be after the current one");
        var old = o.CloseDate;
        o.CloseDate = m.CloseDate.Date;
        o.UpdatedBy = userId;
        o.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.JobOpening, id, "Extended", userId, old?.ToString("yyyy-MM-dd"), o.CloseDate?.ToString("yyyy-MM-dd"), m.Reason);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Close date extended");
    }

    public async Task<ResponseDTO> Close(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var (o, err) = await LoadManaged(userId, id);
        if (o == null) return err!;
        if (o.Status is not (JobOpeningStatus.Published or JobOpeningStatus.OnHold or JobOpeningStatus.Approved))
            return ResponseDTO.Error($"A {o.Status} job opening can not be closed");
        await EndChannelsAsync(o.Id);
        return await SetStatus(o, JobOpeningStatus.Closed, userId, "Closed", reason);
    }

    public async Task<ResponseDTO> Cancel(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can cancel a job opening");
        var o = await _db.JobOpenings.FirstOrDefaultAsync(x => x.Id == id);
        if (o == null) return ResponseDTO.Error("Job opening not found");
        if (o.Status is JobOpeningStatus.Closed or JobOpeningStatus.Cancelled) return ResponseDTO.Error("The job opening is already closed");
        if (o.HiredCount > 0) return ResponseDTO.Error("Candidates were hired on this opening: close it instead");
        await EndChannelsAsync(o.Id);
        return await SetStatus(o, JobOpeningStatus.Cancelled, userId, "Cancelled", reason);
    }

    // ------------------------------------------------------------------ channels

    public async Task<ResponseDTO> SaveChannel(int userId, int openingId, JobOpeningChannelDto m)
    {
        var (o, err) = await LoadManaged(userId, openingId);
        if (o == null) return err!;
        if (m.Url != null && m.Url.Length > 0 && !Uri.TryCreate(m.Url, UriKind.Absolute, out _)) return ResponseDTO.Error("The link is not valid");

        JobOpeningChannelModel? c;
        if (m.Id > 0)
        {
            c = await _db.JobOpeningChannels.FirstOrDefaultAsync(x => x.Id == m.Id && x.JobOpeningId == openingId);
            if (c == null) return ResponseDTO.Error("Channel not found");
        }
        else
        {
            c = new JobOpeningChannelModel { JobOpeningId = openingId, CreatedBy = userId, CreatedAt = DateTime.UtcNow, TenantId = o.TenantId };
            _db.JobOpeningChannels.Add(c);
        }
        c.Channel = m.Channel;
        c.Url = RecruitmentCore.Trim(m.Url, 500);
        c.CampaignCode = RecruitmentCore.Trim(m.CampaignCode, 100);
        c.PostedAt = m.PostedAt ?? c.PostedAt ?? DateTime.UtcNow;
        c.EndedAt = m.EndedAt;
        c.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.JobOpening, openingId, m.Id > 0 ? "ChannelUpdated" : "ChannelAdded", userId, details: m.Channel.ToString());
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", c.Id);
    }

    public async Task<ResponseDTO> RemoveChannel(int userId, int openingId, int channelId)
    {
        var (o, err) = await LoadManaged(userId, openingId);
        if (o == null) return err!;
        var c = await _db.JobOpeningChannels.FirstOrDefaultAsync(x => x.Id == channelId && x.JobOpeningId == openingId);
        if (c == null) return ResponseDTO.Error("Channel not found");
        _db.JobOpeningChannels.Remove(c);
        _core.Audit(RecruitmentEntity.JobOpening, openingId, "ChannelRemoved", userId, details: c.Channel.ToString());
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Removed");
    }

    // ------------------------------------------------------------------ helpers

    private async Task<(JobOpeningModel?, ResponseDTO?)> LoadManaged(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var o = await _db.JobOpenings.FirstOrDefaultAsync(x => x.Id == id);
        if (o == null) return (null, ResponseDTO.Error("Job opening not found"));
        if (!RecruitmentCore.CanManageOpening(scope, o)) return (null, ResponseDTO.Error("You can not manage this job opening"));
        return (o, null);
    }

    private async Task<ResponseDTO> SetStatus(JobOpeningModel o, JobOpeningStatus to, int userId, string action, string? reason)
    {
        var from = o.Status;
        o.Status = to;
        o.UpdatedBy = userId;
        o.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.JobOpening, o.Id, action, userId, from.ToString(), to.ToString(), reason);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded($"Job opening {to}");
    }

    private async Task EndChannelsAsync(int openingId)
    {
        var open = await _db.JobOpeningChannels.Where(c => c.JobOpeningId == openingId && c.EndedAt == null).ToListAsync();
        foreach (var c in open) c.EndedAt = DateTime.UtcNow;
    }

    /// <summary>Vacancies of the requisition not given to other (non cancelled) openings yet.</summary>
    private async Task<int> RemainingAsync(JobRequisitionModel r, int? excludeOpeningId)
    {
        int used = await _db.JobOpenings
            .Where(o => o.RequisitionId == r.Id && o.Status != JobOpeningStatus.Cancelled && (!excludeOpeningId.HasValue || o.Id != excludeOpeningId.Value))
            .SumAsync(o => (int?)o.Vacancies) ?? 0;
        return Math.Max(r.Vacancies - used, 0);
    }

    /// <summary>/careers/{company}/jobs/{reference} - company = Tenants.NormalizedName.</summary>
    private async Task<string?> PortalPathAsync(JobOpeningModel o)
    {
        if (!o.IsPublic) return null;
        var code = await _db.Tenants.Where(t => t.Id == o.TenantId).Select(t => t.NormalizedName).FirstOrDefaultAsync();
        return string.IsNullOrWhiteSpace(code) ? null : $"/careers/{code.ToLowerInvariant()}/jobs/{o.ReferenceNumber}";
    }

    private static void CopyFromDto(SaveJobOpeningDto m, JobOpeningModel o)
    {
        o.Title = m.Title.Trim();
        o.TitleAr = RecruitmentCore.Trim(m.TitleAr, 150);
        o.BranchId = m.BranchId;
        o.DepartmentCode = m.DepartmentCode.Trim();
        o.JobTitle = m.JobTitle.Trim();
        o.EmploymentType = m.EmploymentType;
        o.WorkLocation = RecruitmentCore.Trim(m.WorkLocation, 150);
        o.Vacancies = m.Vacancies;
        o.RecruiterId = m.RecruiterId;
        o.HiringManagerId = m.HiringManagerId;
        o.Description = RecruitmentCore.Trim(m.Description, 4000);
        o.DescriptionAr = RecruitmentCore.Trim(m.DescriptionAr, 4000);
        o.Requirements = RecruitmentCore.Trim(m.Requirements, 4000);
        o.MinExperienceYears = m.MinExperienceYears;
        o.ShowSalary = m.ShowSalary;
        o.SalaryFrom = m.SalaryFrom;
        o.SalaryTo = m.SalaryTo;
        o.IsPublic = m.IsPublic;
        o.PublishDate = m.PublishDate?.Date;
        o.CloseDate = m.CloseDate?.Date;
        o.ScreeningTemplateId = m.ScreeningTemplateId;
    }

    private static void CopyToDto(JobOpeningModel o, JobOpeningDto d)
    {
        d.Id = o.Id;
        d.RequisitionId = o.RequisitionId;
        d.IsWithoutRequisition = o.IsWithoutRequisition;
        d.ExceptionReason = o.ExceptionReason;
        d.Title = o.Title;
        d.TitleAr = o.TitleAr;
        d.BranchId = o.BranchId;
        d.DepartmentCode = o.DepartmentCode;
        d.JobTitle = o.JobTitle;
        d.EmploymentType = o.EmploymentType;
        d.WorkLocation = o.WorkLocation;
        d.Vacancies = o.Vacancies;
        d.RecruiterId = o.RecruiterId;
        d.HiringManagerId = o.HiringManagerId;
        d.Description = o.Description;
        d.DescriptionAr = o.DescriptionAr;
        d.Requirements = o.Requirements;
        d.MinExperienceYears = o.MinExperienceYears;
        d.ShowSalary = o.ShowSalary;
        d.SalaryFrom = o.SalaryFrom;
        d.SalaryTo = o.SalaryTo;
        d.IsPublic = o.IsPublic;
        d.PublishDate = o.PublishDate;
        d.CloseDate = o.CloseDate;
        d.ScreeningTemplateId = o.ScreeningTemplateId;
    }

    private static List<string> Validate(SaveJobOpeningDto m)
    {
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(m.Title)) e.Add("Title is required");
        if (string.IsNullOrWhiteSpace(m.DepartmentCode)) e.Add("Department is required");
        if (string.IsNullOrWhiteSpace(m.JobTitle)) e.Add("Job title is required");
        if (m.Vacancies < 1) e.Add("Vacancies must be at least 1");
        if (m.SalaryFrom < 0 || m.SalaryTo < 0) e.Add("Amounts can not be negative");
        if (m.SalaryFrom.HasValue && m.SalaryTo.HasValue && m.SalaryFrom > m.SalaryTo) e.Add("Salary from must be less than salary to");
        if (m.PublishDate.HasValue && m.CloseDate.HasValue && m.CloseDate < m.PublishDate) e.Add("Close date must be after the publish date");
        return e;
    }
}
