using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

public interface IPreEmploymentRepo
{
    Task<ResponseDTO> GetTemplates();
    Task<ResponseDTO> SaveTemplate(int userId, PreEmploymentTemplateDto m);
    Task<ResponseDTO> DeleteTemplate(int userId, int id);
    Task<ResponseDTO> ForApplication(int userId, int applicationId);
    Task<ResponseDTO> Start(int userId, int applicationId);
    Task<ResponseDTO> AddItem(int userId, AddPreEmploymentItemDto m);
    Task<ResponseDTO> DeleteItem(int userId, int itemId);
    Task<ResponseDTO> Review(int userId, int itemId, ReviewItemDto m);
    Task<ResponseDTO> PortalList(CandidateIdentity me);
    Task<ResponseDTO> PortalUpload(CandidateIdentity me, int itemId, Stream content, string fileName, long length);
}

/// <summary>
/// Section 13: documents and checks before joining. The checklist starts when the candidate accepts
/// the offer (no sensitive documents are asked before that). The candidate uploads from the portal,
/// HR verifies / rejects with a reason and the expiry date. BR-12 uses <see cref="IsComplete"/>.
/// </summary>
public class PreEmploymentRepo : IPreEmploymentRepo
{
    private readonly RecruitmentCore _core;
    private readonly IRecruitmentFileService _files;
    private readonly RecruitmentMessaging _msg;
    private AppDbContext _db => _core.Db;

    public PreEmploymentRepo(RecruitmentCore core, IRecruitmentFileService files, RecruitmentMessaging msg)
    {
        _core = core;
        _files = files;
        _msg = msg;
    }

    private static readonly PreEmploymentItemStatus[] DoneStatuses = { PreEmploymentItemStatus.Verified, PreEmploymentItemStatus.Waived };

    // ------------------------------------------------------------------ templates (HR)

    public async Task<ResponseDTO> GetTemplates()
    {
        await EnsureDefaultTemplateAsync(_core.TenantId);
        var list = await _db.PreEmploymentTemplates.Include(t => t.Items).OrderByDescending(t => t.IsDefault).ThenBy(t => t.Name).ToListAsync();
        return ResponseDTO.Succeeded("Done", list.Select(ToDto).ToList());
    }

    private static PreEmploymentTemplateDto ToDto(PreEmploymentTemplateModel t) => new()
    {
        Id = t.Id, Name = t.Name, NameAr = t.NameAr, IsDefault = t.IsDefault, IsActive = t.IsActive, EmploymentType = t.EmploymentType, DepartmentCode = t.DepartmentCode,
        Items = t.Items.OrderBy(i => i.SortOrder).Select(i => new PreEmploymentTemplateItemDto
        {
            Id = i.Id, Name = i.Name, NameAr = i.NameAr, Type = i.Type, Category = i.Category, IsMandatory = i.IsMandatory, CandidateUploads = i.CandidateUploads,
            RequiresExpiry = i.RequiresExpiry, Instructions = i.Instructions, SortOrder = i.SortOrder
        }).ToList()
    };

    public async Task<ResponseDTO> SaveTemplate(int userId, PreEmploymentTemplateDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR changes the pre-employment checklists");
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(m.Name)) errors.Add("Name is required");
        if (m.Items.Count == 0) errors.Add("Add at least one item");
        if (m.Items.Any(i => string.IsNullOrWhiteSpace(i.Name))) errors.Add("Every item needs a name");
        if (m.Items.Any(i => i.Type == PreEmploymentItemType.Document && i.CandidateUploads && i.Category.HasValue && ((int)i.Category < 10 || (int)i.Category >= 20) && i.Category != RecruitmentFileCategory.Other))
            errors.Add("A document uploaded by the candidate needs a candidate document type");
        if (errors.Count > 0) return ResponseDTO.ErrorData("Invalid checklist", errors);

        PreEmploymentTemplateModel t;
        if (m.Id == 0)
        {
            t = new PreEmploymentTemplateModel { CreatedBy = userId, CreatedAt = DateTime.UtcNow };
            _db.PreEmploymentTemplates.Add(t);
        }
        else
        {
            var found = await _db.PreEmploymentTemplates.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == m.Id);
            if (found == null) return ResponseDTO.Error("Checklist not found");
            t = found;
            _db.PreEmploymentTemplateItems.RemoveRange(t.Items);
            t.Items.Clear();
        }
        t.Name = RecruitmentCore.Trim(m.Name, 150)!;
        t.NameAr = RecruitmentCore.Trim(m.NameAr, 150);
        t.EmploymentType = m.EmploymentType;
        t.DepartmentCode = RecruitmentCore.Trim(m.DepartmentCode, 50);
        t.IsActive = m.IsActive || m.IsDefault;
        t.UpdatedBy = userId;
        t.UpdatedAt = DateTime.UtcNow;
        if (m.IsDefault && !t.IsDefault)
            foreach (var other in await _db.PreEmploymentTemplates.Where(x => x.IsDefault && x.Id != t.Id).ToListAsync()) other.IsDefault = false;
        t.IsDefault = m.IsDefault;
        int n = 1;
        foreach (var i in m.Items)
            t.Items.Add(new PreEmploymentTemplateItemModel
            {
                Template = t, Name = RecruitmentCore.Trim(i.Name, 150)!, NameAr = RecruitmentCore.Trim(i.NameAr, 150), Type = i.Type,
                Category = i.Type == PreEmploymentItemType.Document ? i.Category ?? RecruitmentFileCategory.Other : null,
                IsMandatory = i.IsMandatory, CandidateUploads = i.Type == PreEmploymentItemType.Document && i.CandidateUploads, RequiresExpiry = i.RequiresExpiry,
                Instructions = RecruitmentCore.Trim(i.Instructions, 500), SortOrder = n++, CreatedBy = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
            });
        _core.Audit(RecruitmentEntity.Setup, t.Id, m.Id == 0 ? "PreEmploymentTemplateCreated" : "PreEmploymentTemplateUpdated", userId, details: t.Name);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", t.Id);
    }

    public async Task<ResponseDTO> DeleteTemplate(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR changes the pre-employment checklists");
        var t = await _db.PreEmploymentTemplates.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return ResponseDTO.Error("Checklist not found");
        if (t.IsDefault) return ResponseDTO.Error("The default checklist can not be deleted");
        // lines of the hires are copies: the template can be removed
        _db.PreEmploymentTemplateItems.RemoveRange(t.Items);
        _db.PreEmploymentTemplates.Remove(t);
        _core.Audit(RecruitmentEntity.Setup, id, "PreEmploymentTemplateDeleted", userId, details: t.Name);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }

    public async Task EnsureDefaultTemplateAsync(int tenantId)
    {
        if (await _db.PreEmploymentTemplates.IgnoreQueryFilters().AnyAsync(t => t.TenantId == tenantId)) return;
        var now = DateTime.UtcNow;
        var t = new PreEmploymentTemplateModel { Name = "Standard checklist", NameAr = "القائمة الأساسية", IsDefault = true, IsActive = true, TenantId = tenantId, CreatedAt = now, UpdatedAt = now };
        int n = 1;
        void Add(string en, string ar, PreEmploymentItemType type, RecruitmentFileCategory? cat, bool mandatory, bool candidate, bool expiry, string? hint = null) =>
            t.Items.Add(new PreEmploymentTemplateItemModel
            {
                Template = t, Name = en, NameAr = ar, Type = type, Category = cat, IsMandatory = mandatory, CandidateUploads = candidate, RequiresExpiry = expiry, Instructions = hint,
                SortOrder = n++, TenantId = tenantId, CreatedAt = now, UpdatedAt = now
            });
        Add("National ID / Iqama", "الهوية الوطنية / الإقامة", PreEmploymentItemType.Document, RecruitmentFileCategory.IdDocument, true, true, true, "Both sides, clear colour copy");
        Add("Passport", "جواز السفر", PreEmploymentItemType.Document, RecruitmentFileCategory.Passport, false, true, true, "Needed for non-citizens");
        Add("Educational certificates", "المؤهلات الدراسية", PreEmploymentItemType.Document, RecruitmentFileCategory.Certificate, true, true, false);
        Add("Experience letters", "شهادات الخبرة", PreEmploymentItemType.Document, RecruitmentFileCategory.ExperienceLetter, false, true, false);
        Add("Bank account details (IBAN)", "بيانات الحساب البنكي (IBAN)", PreEmploymentItemType.Document, RecruitmentFileCategory.BankDetails, true, true, false, "Bank letter or screenshot showing the IBAN and your name");
        Add("Medical check", "الفحص الطبي", PreEmploymentItemType.MedicalCheck, RecruitmentFileCategory.MedicalReport, true, true, true);
        Add("Personal photo", "صورة شخصية", PreEmploymentItemType.Document, RecruitmentFileCategory.Photo, false, true, false, "White background");
        Add("Reference check", "التحقق من المراجع", PreEmploymentItemType.ReferenceCheck, null, false, false, false);
        Add("Background check", "التحقق من الخلفية", PreEmploymentItemType.BackgroundCheck, null, false, false, false);
        _db.PreEmploymentTemplates.Add(t);
        await _db.SaveChangesAsync();
    }

    // ------------------------------------------------------------------ checklist of a hire

    /// <summary>Copies the matching checklist (employment type / department, else the default) when the offer is accepted. Idempotent.</summary>
    public async Task<bool> StartAsync(JobApplicationModel a)
    {
        int tenantId = a.TenantId;
        if (await _db.PreEmploymentItems.IgnoreQueryFilters().AnyAsync(i => i.ApplicationId == a.Id && i.TenantId == tenantId)) return false;
        await EnsureDefaultTemplateAsync(tenantId);
        var offer = await _db.JobOffers.IgnoreQueryFilters().Include(o => o.Versions).Where(o => o.ApplicationId == a.Id && o.TenantId == tenantId)
            .OrderByDescending(o => o.Id).FirstOrDefaultAsync();
        var version = offer?.Versions.OrderByDescending(v => v.VersionNo).FirstOrDefault(v => v.Status == OfferVersionStatus.Approved);
        var opening = await _db.JobOpenings.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == a.JobOpeningId);
        var empType = version?.EmploymentType ?? opening?.EmploymentType;
        var dept = version?.DepartmentCode ?? opening?.DepartmentCode;
        var templates = await _db.PreEmploymentTemplates.IgnoreQueryFilters().Include(t => t.Items)
            .Where(t => t.TenantId == tenantId && t.IsActive).ToListAsync();
        var t = templates
            .Where(x => (x.EmploymentType == null || x.EmploymentType == empType) && (x.DepartmentCode == null || string.Equals(x.DepartmentCode, dept, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(x => (x.EmploymentType != null ? 2 : 0) + (x.DepartmentCode != null ? 1 : 0)).ThenByDescending(x => x.IsDefault)
            .FirstOrDefault() ?? templates.FirstOrDefault(x => x.IsDefault);
        if (t == null) return false;
        var now = DateTime.UtcNow;
        foreach (var i in t.Items.OrderBy(i => i.SortOrder))
            _db.PreEmploymentItems.Add(new PreEmploymentItemModel
            {
                ApplicationId = a.Id, Name = i.Name, NameAr = i.NameAr, Type = i.Type, Category = i.Category, IsMandatory = i.IsMandatory, CandidateUploads = i.CandidateUploads,
                RequiresExpiry = i.RequiresExpiry, Instructions = i.Instructions, SortOrder = i.SortOrder, TenantId = tenantId, CreatedAt = now, UpdatedAt = now
            });
        _core.Audit(RecruitmentEntity.Application, a.Id, "PreEmploymentStarted", null, details: t.Name, tenantId: tenantId);
        await _db.SaveChangesAsync();
        await RequestDocumentsAsync(a);
        return true;
    }

    private async Task RequestDocumentsAsync(JobApplicationModel a)
    {
        var c = await _db.Candidates.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == a.CandidateId);
        if (c == null || c.IsAnonymized) return;
        var items = await _db.PreEmploymentItems.IgnoreQueryFilters().Where(i => i.ApplicationId == a.Id && i.TenantId == a.TenantId && i.CandidateUploads)
            .OrderBy(i => i.SortOrder).ToListAsync();
        if (items.Count == 0) return;
        string list(bool ar) => "<ul>" + string.Concat(items.Select(i => $"<li>{RecruitmentMessaging.H(ar ? i.NameAr ?? i.Name : i.Name)}{(i.IsMandatory ? "" : ar ? " (اختياري)" : " (optional)")}</li>")) + "</ul>";
        var job = await _db.JobOpenings.IgnoreQueryFilters().Where(o => o.Id == a.JobOpeningId).Select(o => new { o.Title, o.TitleAr }).FirstOrDefaultAsync();
        var url = _msg.PortalUrl(await CompanyCodeAsync(a.TenantId), "applications");
        await _msg.SendEventAsync(_db, a.TenantId, RecruitmentTemplates.DocumentsRequested, c.Email, new MessageValues()
            .Set("CandidateName", c.FullName).Set("JobTitle", job?.Title, job?.TitleAr ?? job?.Title)
            .Html("DocumentsListHtml", list(false), list(true))
            .Html("PortalButtonHtml", RecruitmentMessaging.Button(url, "Upload documents"), RecruitmentMessaging.Button(url, "رفع المستندات")));
    }

    private async Task<string> CompanyCodeAsync(int tenantId) =>
        (await _db.Tenants.IgnoreQueryFilters().Where(t => t.Id == tenantId).Select(t => t.NormalizedName).FirstOrDefaultAsync() ?? "").ToLowerInvariant();

    /// <summary>BR-12: every mandatory item verified, no expired verification. Optional items may be waived / pending.</summary>
    public static bool IsComplete(IEnumerable<PreEmploymentItemModel> items)
    {
        var list = items.ToList();
        return list.Count > 0 && list.Where(i => i.IsMandatory).All(i => i.Status == PreEmploymentItemStatus.Verified && (!i.ExpiryDate.HasValue || i.ExpiryDate.Value.Date >= DateTime.UtcNow.Date));
    }

    public static List<string> MissingItems(IEnumerable<PreEmploymentItemModel> items) =>
        items.Where(i => i.IsMandatory && !(i.Status == PreEmploymentItemStatus.Verified && (!i.ExpiryDate.HasValue || i.ExpiryDate.Value.Date >= DateTime.UtcNow.Date)))
            .OrderBy(i => i.SortOrder).Select(i => i.Name).ToList();

    private async Task<(JobApplicationModel? app, RecruitmentScope scope, bool manage)> AppAsync(int userId, int applicationId)
    {
        var scope = await _core.ScopeAsync(userId);
        var a = await _core.VisibleApplications(scope).Include(x => x.JobOpening).FirstOrDefaultAsync(x => x.Id == applicationId);
        bool manage = a?.JobOpening != null && scope.IsTeam && RecruitmentCore.CanManageOpening(scope, a.JobOpening);
        return (a, scope, manage);
    }

    public async Task<ResponseDTO> ForApplication(int userId, int applicationId)
    {
        var (a, scope, manage) = await AppAsync(userId, applicationId);
        // identity / bank documents: recruitment team only (section 19, sensitive data)
        if (a == null || !scope.IsTeam) return ResponseDTO.Error("Application not found");
        var items = await _db.PreEmploymentItems.Where(i => i.ApplicationId == applicationId).OrderBy(i => i.SortOrder).ToListAsync();
        var names = await _core.UserNamesAsync(items.Select(i => i.ReviewedBy));
        var dto = new PreEmploymentDto
        {
            ApplicationId = applicationId, Started = items.Count > 0, Total = items.Count, Done = items.Count(i => DoneStatuses.Contains(i.Status)),
            MandatoryTotal = items.Count(i => i.IsMandatory), MandatoryDone = items.Count(i => i.IsMandatory && i.Status == PreEmploymentItemStatus.Verified),
            Complete = IsComplete(items), CanManage = manage && !ApplicationStages.IsClosed(a.Stage),
        };
        foreach (var i in items) dto.Items.Add(await ItemDto(i, names));
        dto.History = (await _core.HistoryAsync(RecruitmentEntity.Application, applicationId))
            .Where(h => h.Action.StartsWith("PreEmployment") || h.Action.StartsWith("Document")).ToList();
        return ResponseDTO.Succeeded("Done", dto);
    }

    private async Task<PreEmploymentItemDto> ItemDto(PreEmploymentItemModel i, Dictionary<int, string>? names, bool ignoreFilters = false) => new()
    {
        Id = i.Id, ApplicationId = i.ApplicationId, Name = i.Name, NameAr = i.NameAr, Type = i.Type, Category = i.Category, IsMandatory = i.IsMandatory,
        CandidateUploads = i.CandidateUploads, RequiresExpiry = i.RequiresExpiry, Instructions = i.Instructions, SortOrder = i.SortOrder, Status = i.Status,
        ExpiryDate = i.ExpiryDate, SubmittedAt = i.SubmittedAt, ReviewedAt = i.ReviewedAt, ReviewedByName = names == null ? null : RecruitmentCore.Name(names, i.ReviewedBy),
        RejectReason = i.RejectReason, Notes = names == null ? null : i.Notes,
        Files = await _files.ListAsync(RecruitmentEntity.PreEmploymentItem, i.Id, ignoreFilters)
    };

    /// <summary>HR starts the checklist by hand (e.g. offer accepted before batch 3 was installed).</summary>
    public async Task<ResponseDTO> Start(int userId, int applicationId)
    {
        var (a, _, manage) = await AppAsync(userId, applicationId);
        if (a == null || !manage) return ResponseDTO.Error("You can not manage this application");
        if (a.Stage != ApplicationStage.OfferAccepted) return ResponseDTO.Error("The checklist starts after the offer is accepted");
        if (!await StartAsync(a)) return ResponseDTO.Error("The checklist is already started");
        return ResponseDTO.Succeeded("Checklist started");
    }

    public async Task<ResponseDTO> AddItem(int userId, AddPreEmploymentItemDto m)
    {
        var (a, _, manage) = await AppAsync(userId, m.ApplicationId);
        if (a == null || !manage) return ResponseDTO.Error("You can not manage this application");
        if (string.IsNullOrWhiteSpace(m.Name)) return ResponseDTO.Error("Name is required");
        if (!await _db.PreEmploymentItems.AnyAsync(i => i.ApplicationId == a.Id)) return ResponseDTO.Error("The checklist is not started");
        int order = await _db.PreEmploymentItems.Where(i => i.ApplicationId == a.Id).MaxAsync(i => (int?)i.SortOrder) ?? 0;
        var item = new PreEmploymentItemModel
        {
            ApplicationId = a.Id, Name = RecruitmentCore.Trim(m.Name, 150)!, NameAr = RecruitmentCore.Trim(m.NameAr, 150), Type = m.Type,
            Category = m.Type == PreEmploymentItemType.Document ? m.Category ?? RecruitmentFileCategory.Other : null, IsMandatory = m.IsMandatory,
            CandidateUploads = m.Type == PreEmploymentItemType.Document && m.CandidateUploads, RequiresExpiry = m.RequiresExpiry,
            Instructions = RecruitmentCore.Trim(m.Instructions, 500), SortOrder = order + 1, CreatedBy = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        _db.PreEmploymentItems.Add(item);
        _core.Audit(RecruitmentEntity.Application, a.Id, "PreEmploymentItemAdded", userId, details: item.Name);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Added", item.Id);
    }

    public async Task<ResponseDTO> DeleteItem(int userId, int itemId)
    {
        var item = await _db.PreEmploymentItems.FirstOrDefaultAsync(i => i.Id == itemId);
        if (item == null) return ResponseDTO.Error("Item not found");
        var (a, _, manage) = await AppAsync(userId, item.ApplicationId);
        if (a == null || !manage) return ResponseDTO.Error("You can not manage this application");
        if (item.Status == PreEmploymentItemStatus.Verified) return ResponseDTO.Error("A verified item can not be removed");
        if (item.IsMandatory) return ResponseDTO.Error("A mandatory item can not be removed (BR-12)");
        _db.PreEmploymentItems.Remove(item);
        _core.Audit(RecruitmentEntity.Application, a.Id, "PreEmploymentItemRemoved", userId, details: item.Name);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Removed");
    }

    public async Task<ResponseDTO> Review(int userId, int itemId, ReviewItemDto m)
    {
        var item = await _db.PreEmploymentItems.FirstOrDefaultAsync(i => i.Id == itemId);
        if (item == null) return ResponseDTO.Error("Item not found");
        var (a, _, manage) = await AppAsync(userId, item.ApplicationId);
        if (a == null || !manage) return ResponseDTO.Error("You can not manage this application");
        if (await _db.HiringRecords.AnyAsync(h => h.ApplicationId == a.Id && (h.Status == HiringStatus.Sent || h.Status == HiringStatus.Completed)))
            return ResponseDTO.Error("The employee is already sent to the ERP");

        var errors = new List<string>();
        var today = DateTime.UtcNow.Date;
        int files = await _db.RecruitmentFiles.CountAsync(f => f.Entity == RecruitmentEntity.PreEmploymentItem && f.EntityId == item.Id && !f.IsDeleted);
        switch (m.Status)
        {
            case PreEmploymentItemStatus.Verified:
                if (item.Type == PreEmploymentItemType.Document && files == 0) errors.Add("Upload or receive the document before verifying it");
                if (item.Type != PreEmploymentItemType.Document && files == 0 && string.IsNullOrWhiteSpace(m.Notes)) errors.Add("Write the result of the check (or attach the report)");
                if (item.RequiresExpiry && !m.ExpiryDate.HasValue) errors.Add("The expiry date is required for this document");
                if (m.ExpiryDate.HasValue && m.ExpiryDate.Value.Date < today) errors.Add("The document is already expired");
                break;
            case PreEmploymentItemStatus.Rejected:
                if (string.IsNullOrWhiteSpace(m.Reason)) errors.Add("A reason is required");   // BR-14
                break;
            case PreEmploymentItemStatus.Waived:
                if (item.IsMandatory) errors.Add("A mandatory item can not be waived (BR-12)");
                if (string.IsNullOrWhiteSpace(m.Reason)) errors.Add("A reason is required");
                break;
            case PreEmploymentItemStatus.UnderReview:
            case PreEmploymentItemStatus.Pending:
                break;
            default:
                errors.Add("Status not allowed");
                break;
        }
        if (errors.Count > 0) return ResponseDTO.ErrorData("Not saved", errors);

        var from = item.Status;
        item.Status = m.Status;
        item.ExpiryDate = m.Status == PreEmploymentItemStatus.Verified ? m.ExpiryDate?.Date : item.ExpiryDate;
        item.RejectReason = m.Status is PreEmploymentItemStatus.Rejected or PreEmploymentItemStatus.Waived ? RecruitmentCore.Trim(m.Reason, 1000) : null;
        if (!string.IsNullOrWhiteSpace(m.Notes)) item.Notes = RecruitmentCore.Trim(m.Notes, 2000);
        item.ReviewedBy = userId;
        item.ReviewedAt = DateTime.UtcNow;
        item.UpdatedBy = userId;
        item.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.Application, a.Id, "Document" + m.Status, userId, from.ToString(), m.Status.ToString(), m.Reason, details: item.Name);
        await _db.SaveChangesAsync();

        if (m.Status == PreEmploymentItemStatus.Rejected && item.CandidateUploads)
        {
            var c = await _db.Candidates.FirstOrDefaultAsync(x => x.Id == a.CandidateId);
            var url = _msg.PortalUrl(await CompanyCodeAsync(a.TenantId), "applications");
            if (c != null && !c.IsAnonymized)
                await _msg.SendEventAsync(_db, a.TenantId, RecruitmentTemplates.DocumentRejected, c.Email, new MessageValues()
                    .Set("CandidateName", c.FullName).Set("DocumentName", item.Name, item.NameAr ?? item.Name).Set("Reason", item.RejectReason)
                    .Set("JobTitle", a.JobOpening?.Title)
                    .Html("PortalButtonHtml", RecruitmentMessaging.Button(url, "Upload again"), RecruitmentMessaging.Button(url, "رفع المستند")));
        }
        var all = await _db.PreEmploymentItems.Where(i => i.ApplicationId == a.Id).ToListAsync();
        if (IsComplete(all) && m.Status == PreEmploymentItemStatus.Verified)
            await _core.NotifyAsync(a.JobOpening?.RecruiterId ?? userId, "Pre-employment complete: the employee can be sent to the ERP");
        return ResponseDTO.Succeeded("Saved", new { Complete = IsComplete(all) });
    }

    // ------------------------------------------------------------------ portal

    public async Task<ResponseDTO> PortalList(CandidateIdentity me)
    {
        var apps = await _db.JobApplications.IgnoreQueryFilters().Include(a => a.JobOpening)
            .Where(a => a.CandidateId == me.CandidateId && a.TenantId == me.TenantId).ToListAsync();
        var ids = apps.Select(a => a.Id).ToList();
        var items = await _db.PreEmploymentItems.IgnoreQueryFilters().Where(i => ids.Contains(i.ApplicationId) && i.TenantId == me.TenantId)
            .OrderBy(i => i.SortOrder).ToListAsync();
        var result = new List<PortalPreEmploymentDto>();
        foreach (var g in items.GroupBy(i => i.ApplicationId))
        {
            var a = apps.First(x => x.Id == g.Key);
            if (a.Stage is ApplicationStage.Rejected or ApplicationStage.Withdrawn) continue;
            var dto = new PortalPreEmploymentDto
            {
                ApplicationId = a.Id, JobTitle = a.JobOpening?.Title ?? "", JobTitleAr = a.JobOpening?.TitleAr, Total = g.Count(),
                Done = g.Count(i => DoneStatuses.Contains(i.Status)), Complete = IsComplete(g)
            };
            // the candidate sees what he has to upload (+ the status of the checks done by HR, no notes)
            foreach (var i in g.Where(i => i.CandidateUploads)) dto.Items.Add(await ItemDto(i, null, ignoreFilters: true));
            result.Add(dto);
        }
        return ResponseDTO.Succeeded("Done", result);
    }

    public async Task<ResponseDTO> PortalUpload(CandidateIdentity me, int itemId, Stream content, string fileName, long length)
    {
        var item = await _db.PreEmploymentItems.IgnoreQueryFilters().Include(i => i.Application)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.TenantId == me.TenantId);
        if (item?.Application == null || item.Application.CandidateId != me.CandidateId || !item.CandidateUploads) return ResponseDTO.Error("Document not found");
        if (item.Application.Stage is ApplicationStage.Rejected or ApplicationStage.Withdrawn or ApplicationStage.Hired) return ResponseDTO.Error("This checklist is closed");
        if (item.Status is PreEmploymentItemStatus.Verified or PreEmploymentItemStatus.Waived) return ResponseDTO.Error("This document is already accepted");
        int count = await _db.RecruitmentFiles.IgnoreQueryFilters().CountAsync(f => f.TenantId == me.TenantId && f.Entity == RecruitmentEntity.PreEmploymentItem && f.EntityId == item.Id && !f.IsDeleted);
        if (count >= 5) return ResponseDTO.Error("You reached the maximum number of files for this document");

        var cat = item.Category ?? RecruitmentFileCategory.Other;
        var res = await _files.SaveAsync(RecruitmentEntity.PreEmploymentItem, item.Id, cat, content, fileName, length, me.TenantId, null, me.CandidateId);
        if (!res.Ok) return ResponseDTO.Error(res.Error!);
        var from = item.Status;
        item.Status = PreEmploymentItemStatus.UnderReview;
        item.SubmittedAt = DateTime.UtcNow;
        item.RejectReason = null;
        item.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Application, item.ApplicationId, "DocumentSubmitted", null, from.ToString(), item.Status.ToString(), candidateId: me.CandidateId,
            details: item.Name, tenantId: me.TenantId);
        await _db.SaveChangesAsync();
        var recruiter = await _db.JobOpenings.IgnoreQueryFilters().Where(o => o.Id == item.Application.JobOpeningId).Select(o => o.RecruiterId).FirstOrDefaultAsync();
        await _core.NotifyAsync(recruiter, $"New document to review: {item.Name}");
        return ResponseDTO.Succeeded("Uploaded", RecFiles.ToDto(res.File!));
    }

    // ------------------------------------------------------------------ background job

    /// <summary>Verified documents whose expiry date passed become Expired (they block the hire again).</summary>
    public async Task<int> ExpireDocumentsAsync(DateTime now)
    {
        var today = now.Date;
        var rows = await _db.PreEmploymentItems.IgnoreQueryFilters().Include(i => i.Application)
            .Where(i => i.Status == PreEmploymentItemStatus.Verified && i.ExpiryDate != null && i.ExpiryDate < today).ToListAsync();
        foreach (var i in rows)
        {
            i.Status = PreEmploymentItemStatus.Expired;
            i.UpdatedAt = now;
            _core.Audit(RecruitmentEntity.Application, i.ApplicationId, "DocumentExpired", null, "Verified", "Expired", details: i.Name, tenantId: i.TenantId);
        }
        if (rows.Count > 0) await _db.SaveChangesAsync();
        foreach (var i in rows.Where(r => r.Application != null && r.Application.Stage != ApplicationStage.Hired))
        {
            var recruiter = await _db.JobOpenings.IgnoreQueryFilters().Where(o => o.Id == i.Application!.JobOpeningId).Select(o => o.RecruiterId).FirstOrDefaultAsync();
            await _core.NotifyAsync(recruiter, $"Document expired: {i.Name}");
        }
        return rows.Count;
    }
}
