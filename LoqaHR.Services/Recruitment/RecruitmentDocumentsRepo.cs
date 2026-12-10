using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

public interface IRecruitmentDocumentsRepo
{
    Task<ResponseDTO> Upload(int userId, RecruitmentEntity entity, int entityId, RecruitmentFileCategory category, Stream content, string fileName, long length);

    /// <summary>Null when the file does not exist or the user may not read it.</summary>
    Task<(RecruitmentFileModel File, Stream Content)?> Download(int userId, int fileId);

    Task<ResponseDTO> Delete(int userId, int fileId);
}

/// <summary>Attachments of plans, requisitions, openings and candidates for internal users (authorised download only).</summary>
public class RecruitmentDocumentsRepo : IRecruitmentDocumentsRepo
{
    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;
    private readonly IRecruitmentFileService _files;

    public RecruitmentDocumentsRepo(RecruitmentCore core, IRecruitmentFileService files)
    {
        _core = core;
        _db = core.Db;
        _files = files;
    }

    public async Task<ResponseDTO> Upload(int userId, RecruitmentEntity entity, int entityId, RecruitmentFileCategory category, Stream content, string fileName, long length)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!await CanWriteAsync(scope, entity, entityId)) return ResponseDTO.Error("You can not add files to this record");
        if (!CategoryFits(entity, category)) return ResponseDTO.Error("This file category is not used for this record");

        var res = await _files.SaveAsync(entity, entityId, category, content, fileName, length, _core.TenantId, userId, null);
        if (!res.Ok) return ResponseDTO.Error(res.Error!);
        await _db.SaveChangesAsync();
        _core.Audit(entity, entityId, "FileAdded", userId, details: $"{category}: {res.File!.FileName}");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Uploaded", RecFiles.ToDto(res.File));
    }

    public async Task<(RecruitmentFileModel File, Stream Content)?> Download(int userId, int fileId)
    {
        var f = await _db.RecruitmentFiles.FirstOrDefaultAsync(x => x.Id == fileId && !x.IsDeleted);
        if (f == null) return null;
        var scope = await _core.ScopeAsync(userId);
        if (!await CanReadAsync(scope, f.Entity, f.EntityId)) return null;
        return await _files.OpenAsync(f);
    }

    public async Task<ResponseDTO> Delete(int userId, int fileId)
    {
        var f = await _db.RecruitmentFiles.FirstOrDefaultAsync(x => x.Id == fileId && !x.IsDeleted);
        if (f == null) return ResponseDTO.Error("File not found");
        var scope = await _core.ScopeAsync(userId);
        if (!(scope.IsHrAdmin || (f.CreatedBy == userId && await CanWriteAsync(scope, f.Entity, f.EntityId))))
            return ResponseDTO.Error("You can not delete this file");
        f.IsDeleted = true;   // kept on disk for the audit trail
        f.UpdatedBy = userId;
        f.UpdatedAt = DateTime.UtcNow;
        _core.Audit(f.Entity, f.EntityId, "FileDeleted", userId, details: $"{f.Category}: {f.FileName}");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }

    private static bool CategoryFits(RecruitmentEntity e, RecruitmentFileCategory c) => e switch
    {
        RecruitmentEntity.ManpowerPlan => c is RecruitmentFileCategory.PlanAttachment or RecruitmentFileCategory.FinancialApproval or RecruitmentFileCategory.Other,
        RecruitmentEntity.Requisition => c is RecruitmentFileCategory.JobDescription or RecruitmentFileCategory.NeedJustification or RecruitmentFileCategory.FinancialApproval or RecruitmentFileCategory.Other,
        RecruitmentEntity.JobOpening => c is RecruitmentFileCategory.JobDescription or RecruitmentFileCategory.Other,
        RecruitmentEntity.Candidate => ((int)c >= 10 && (int)c < 20) || c == RecruitmentFileCategory.Other,
        RecruitmentEntity.Assessment => c is RecruitmentFileCategory.AssessmentResult or RecruitmentFileCategory.Other,
        RecruitmentEntity.Offer => c is RecruitmentFileCategory.SignedOffer or RecruitmentFileCategory.Other,
        // batch 3
        RecruitmentEntity.PreEmploymentItem => ((int)c >= 10 && (int)c < 20) || c is RecruitmentFileCategory.ReferenceReport or RecruitmentFileCategory.BackgroundReport or RecruitmentFileCategory.Other,
        RecruitmentEntity.OnboardingTask => c is RecruitmentFileCategory.OnboardingAttachment or RecruitmentFileCategory.Other,
        _ => false
    };

    /// <summary>Pre-employment documents (ID, bank, medical): recruitment team managing the opening only.</summary>
    private async Task<bool> PreEmploymentAsync(RecruitmentScope s, int itemId, bool write)
    {
        if (!s.IsTeam) return false;
        var x = await _db.PreEmploymentItems.Include(i => i.Application).ThenInclude(a => a!.JobOpening).FirstOrDefaultAsync(i => i.Id == itemId);
        if (x?.Application?.JobOpening == null) return false;
        if (write && x.Status == PreEmploymentItemStatus.Verified) return false;
        return write ? RecruitmentCore.CanManageOpening(s, x.Application.JobOpening) : await _core.VisibleApplications(s).AnyAsync(a => a.Id == x.ApplicationId);
    }

    /// <summary>Onboarding attachments: HR / recruitment team, the task owner, the manager of the new employee.</summary>
    private async Task<bool> OnboardingAsync(RecruitmentScope s, int taskId)
    {
        var t = await _db.OnboardingTasks.Include(x => x.Plan).FirstOrDefaultAsync(x => x.Id == taskId);
        return t?.Plan != null && (s.IsTeam || t.AssigneeId == s.UserId || t.Plan.ManagerId == s.UserId);
    }

    private async Task<bool> CanWriteAsync(RecruitmentScope s, RecruitmentEntity e, int id)
    {
        switch (e)
        {
            case RecruitmentEntity.ManpowerPlan:
                return s.IsHrAdmin && await _db.ManpowerPlans.AnyAsync(p => p.Id == id && p.Status != ManpowerPlanStatus.Closed);
            case RecruitmentEntity.Requisition:
                var r = await _db.JobRequisitions.FirstOrDefaultAsync(x => x.Id == id);
                if (r == null) return false;
                bool editable = r.Status is RequisitionStatus.Draft or RequisitionStatus.Rejected;
                return s.IsHrAdmin || (editable && (r.CreatedBy == s.UserId || r.HiringManagerId == s.UserId));
            case RecruitmentEntity.JobOpening:
                var o = await _db.JobOpenings.FirstOrDefaultAsync(x => x.Id == id);
                return o != null && RecruitmentCore.CanManageOpening(s, o);
            case RecruitmentEntity.Candidate:
                return s.IsTeam && await _db.Candidates.AnyAsync(c => c.Id == id && !c.IsAnonymized);
            case RecruitmentEntity.Assessment:
            {
                var x = await _db.Assessments.Include(a => a.Application).ThenInclude(a => a!.JobOpening).FirstOrDefaultAsync(a => a.Id == id);
                return x?.Application?.JobOpening != null && s.IsTeam && RecruitmentCore.CanManageOpening(s, x.Application.JobOpening);
            }
            case RecruitmentEntity.Offer:
            {
                var x = await _db.JobOffers.Include(a => a.Application).ThenInclude(a => a!.JobOpening).FirstOrDefaultAsync(a => a.Id == id);
                return x?.Application?.JobOpening != null && s.IsTeam && RecruitmentCore.CanManageOpening(s, x.Application.JobOpening);
            }
            case RecruitmentEntity.PreEmploymentItem:
                return await PreEmploymentAsync(s, id, true);
            case RecruitmentEntity.OnboardingTask:
                return await OnboardingAsync(s, id);
            default:
                return false;
        }
    }

    private async Task<bool> CanReadAsync(RecruitmentScope s, RecruitmentEntity e, int id)
    {
        switch (e)
        {
            case RecruitmentEntity.ManpowerPlan:
                return s.IsHrAdmin;
            case RecruitmentEntity.Requisition:
                if (s.IsTeam) return true;
                if (await _db.JobRequisitions.AnyAsync(r => r.Id == id && (r.CreatedBy == s.UserId || r.HiringManagerId == s.UserId || r.ReportingToId == s.UserId)))
                    return true;
                return await _db.WorkflowStepInstances.AnyAsync(x => x.WorkflowInstance.TargetEntity == RequisitionRepo.WorkflowEntity
                                                                     && x.WorkflowInstance.TargetEntityId == id
                                                                     && (x.AssignedToUserId == s.UserId || x.ActionByUserId == s.UserId));
            case RecruitmentEntity.JobOpening:
                return await _core.VisibleOpenings(s).AnyAsync(o => o.Id == id);
            case RecruitmentEntity.Candidate:
                return s.IsTeam || await _core.VisibleApplications(s).AnyAsync(a => a.CandidateId == id);
            case RecruitmentEntity.Assessment:
            {
                var appId = await _db.Assessments.Where(a => a.Id == id).Select(a => a.ApplicationId).FirstOrDefaultAsync();
                return await _core.VisibleApplications(s).AnyAsync(a => a.Id == appId);
            }
            case RecruitmentEntity.Offer:
            {
                var appId = await _db.JobOffers.Where(a => a.Id == id).Select(a => a.ApplicationId).FirstOrDefaultAsync();
                return s.IsTeam && await _core.VisibleApplications(s).AnyAsync(a => a.Id == appId);
            }
            case RecruitmentEntity.PreEmploymentItem:
                return await PreEmploymentAsync(s, id, false);
            case RecruitmentEntity.OnboardingTask:
                return await OnboardingAsync(s, id);
            // employee records have their own endpoints and rules (EmployeeRecordsController)
            case RecruitmentEntity.EmployeeDocument:
            case RecruitmentEntity.EmployeeContract:
            // employee relations files: EmployeeRelationsController only
            case RecruitmentEntity.ErCase:
            case RecruitmentEntity.ErPolicy:
                return false;
            default:
                return s.IsHrAdmin;
        }
    }
}
