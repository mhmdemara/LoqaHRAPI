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

public interface IAssessmentRepo
{
    Task<ResponseDTO> ForApplication(int userId, int applicationId);
    Task<ResponseDTO> Save(int userId, AssessmentDto model);
    Task<ResponseDTO> Delete(int userId, int id);
}

/// <summary>Technical / language / personality / practical tests linked to the application (section 10).</summary>
public class AssessmentRepo : IAssessmentRepo
{
    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;

    public AssessmentRepo(RecruitmentCore core)
    {
        _core = core;
        _db = core.Db;
    }

    public async Task<ResponseDTO> ForApplication(int userId, int applicationId)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!await _core.VisibleApplications(scope).AnyAsync(a => a.Id == applicationId)) return ResponseDTO.Error("Application not found");
        var rows = await _db.Assessments.Where(x => x.ApplicationId == applicationId).OrderBy(x => x.Id).ToListAsync();
        var ids = rows.Select(r => r.Id).ToList();
        var files = await _db.RecruitmentFiles.Where(f => f.Entity == RecruitmentEntity.Assessment && ids.Contains(f.EntityId) && !f.IsDeleted).ToListAsync();
        return ResponseDTO.Succeeded("Done", rows.Select(x => new AssessmentDto
        {
            Id = x.Id, ApplicationId = x.ApplicationId, Type = x.Type, Name = x.Name, Provider = x.Provider, ScheduledAt = x.ScheduledAt,
            Status = x.Status, Score = x.Score, MaxScore = x.MaxScore, Result = x.Result, Notes = x.Notes,
            Files = files.Where(f => f.EntityId == x.Id).Select(RecFiles.ToDto).ToList()
        }).ToList());
    }

    public async Task<ResponseDTO> Save(int userId, AssessmentDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        var a = await _core.VisibleApplications(scope).Include(x => x.JobOpening).FirstOrDefaultAsync(x => x.Id == m.ApplicationId);
        if (a == null) return ResponseDTO.Error("Application not found");
        if (!scope.IsTeam || !RecruitmentCore.CanManageOpening(scope, a.JobOpening!)) return ResponseDTO.Error("You can not manage this job opening");
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(m.Name)) e.Add("Name is required");
        if (m.Score < 0 || m.MaxScore <= 0) e.Add("Scores are not valid");
        if (m.Score.HasValue && m.MaxScore.HasValue && m.Score > m.MaxScore) e.Add("The score is higher than the maximum");
        if (m.Status == AssessmentStatus.Completed && m.Result == AssessmentResult.None && !m.Score.HasValue) e.Add("Enter the score or the result of the completed test");
        if (e.Count > 0) return ResponseDTO.ErrorData("Invalid assessment", e);

        AssessmentModel? x;
        bool isNew = m.Id == 0;
        if (isNew)
        {
            if (ApplicationStages.IsClosed(a.Stage)) return ResponseDTO.Error("The application is closed");
            x = new AssessmentModel { ApplicationId = a.Id, TenantId = a.TenantId, CreatedBy = userId, CreatedAt = DateTime.UtcNow };
            _db.Assessments.Add(x);
        }
        else
        {
            x = await _db.Assessments.FirstOrDefaultAsync(r => r.Id == m.Id && r.ApplicationId == a.Id);
            if (x == null) return ResponseDTO.Error("Assessment not found");
        }
        var before = x.Status;
        x.Type = m.Type;
        x.Name = m.Name.Trim();
        x.Provider = RecruitmentCore.Trim(m.Provider, 150);
        x.ScheduledAt = m.ScheduledAt;
        x.Status = m.Status;
        x.Score = m.Score;
        x.MaxScore = m.MaxScore;
        x.Result = m.Result;
        x.Notes = RecruitmentCore.Trim(m.Notes, 1000);
        x.UpdatedBy = userId;
        x.UpdatedAt = DateTime.UtcNow;
        if (isNew) _core.AdvanceStage(a, ApplicationStage.Assessment, userId, "Assessment added");
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Application, a.Id, isNew ? "AssessmentAdded" : "AssessmentUpdated", userId, isNew ? null : before.ToString(), x.Status.ToString(),
            details: $"{x.Type} {x.Name} {x.Score}/{x.MaxScore} {x.Result}");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", x.Id);
    }

    public async Task<ResponseDTO> Delete(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var x = await _db.Assessments.Include(r => r.Application).ThenInclude(a => a!.JobOpening).FirstOrDefaultAsync(r => r.Id == id);
        if (x == null || !scope.IsTeam || !RecruitmentCore.CanManageOpening(scope, x.Application!.JobOpening!)) return ResponseDTO.Error("Assessment not found");
        if (x.Status == AssessmentStatus.Completed) return ResponseDTO.Error("A completed assessment can not be deleted (cancel it instead)");
        _db.Assessments.Remove(x);
        _core.Audit(RecruitmentEntity.Application, x.ApplicationId, "AssessmentDeleted", userId, details: x.Name);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }
}
