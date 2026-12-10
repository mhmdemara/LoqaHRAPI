using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Evaluation360;
using LoqaHR.Dtos.Evaluation360;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Evaluation360;

public interface IEvaluation360Cycle
{
    Task<ResponseDTO> GetCycles();
    Task<ResponseDTO> GetCycleById(int id);
    Task<ResponseDTO> SaveCycle(int userId, SaveEvalCycleDto model);
    Task<ResponseDTO> DeleteCycle(int id);

    Task<ResponseDTO> GenerateParticipants(int userId, GenerateParticipantsDto model);
    Task<ResponseDTO> GetParticipants(EvalParticipantFilterDto filter);
    Task<ResponseDTO> RemoveParticipant(int participantId);
    Task<ResponseDTO> GetAssignments(int participantId);
    Task<ResponseDTO> AddAssignment(int userId, AddEvalAssignmentDto model);
    Task<ResponseDTO> RemoveAssignment(int assignmentId);

    Task<ResponseDTO> Launch(int userId, int cycleId);
    Task<ResponseDTO> Close(int userId, int cycleId);
    Task<ResponseDTO> Reopen(int userId, int cycleId);
    Task<ResponseDTO> Publish(int userId, int cycleId);
    Task<ResponseDTO> Cancel(int userId, int cycleId);
    Task<ResponseDTO> SendReminders(int cycleId);
    Task<ResponseDTO> GetDashboard(int cycleId);
}

public class Evaluation360CycleRepo : IEvaluation360Cycle
{
    private readonly AppDbContext _context;
    private readonly IPushNotification _push;

    private const string NotificationTitle = "360 Evaluation";

    public Evaluation360CycleRepo(AppDbContext context, IPushNotification push)
    {
        _context = context;
        _push = push;
    }

    // ==================================== Cycles ====================================

    public async Task<ResponseDTO> GetCycles()
    {
        try
        {
            var cycles = await _context.EvalCycles
                .OrderByDescending(c => c.StartDate)
                .Select(c => new EvalCycleDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    StartDate = c.StartDate,
                    EndDate = c.EndDate,
                    Status = c.Status,
                    RatingScale = c.RatingScale,
                    MinRatersToShow = c.MinRatersToShow,
                    ShowResultsToEmployee = c.ShowResultsToEmployee,
                    LaunchedAt = c.LaunchedAt,
                    ClosedAt = c.ClosedAt,
                    PublishedAt = c.PublishedAt,
                    ParticipantsCount = c.Participants.Count,
                    AssignmentsCount = c.Participants.SelectMany(p => p.Assignments).Count(),
                    SubmittedCount = c.Participants.SelectMany(p => p.Assignments).Count(a => a.Status == EvalAssignmentStatus.Submitted)
                })
                .ToListAsync();

            cycles.ForEach(c => c.CompletionPercent = c.AssignmentsCount == 0 ? 0 : Math.Round(c.SubmittedCount * 100m / c.AssignmentsCount, 1));
            return ResponseDTO.Succeeded("Done", cycles);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetCycleById(int id)
    {
        var dto = await LoadCycleDto(id);
        return dto == null ? ResponseDTO.Error("Cycle not found") : ResponseDTO.Succeeded("Done", dto);
    }

    public async Task<ResponseDTO> SaveCycle(int userId, SaveEvalCycleDto model)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(model.Name)) return ResponseDTO.Error("Cycle name is required");
            if (model.EndDate.Date < model.StartDate.Date) return ResponseDTO.Error("End date must be after start date");
            if (model.RatingScale < 3 || model.RatingScale > 10) return ResponseDTO.Error("Rating scale must be between 3 and 10");
            if (model.MinRatersToShow < 1) return ResponseDTO.Error("Anonymity threshold must be at least 1");
            if (model.GoalsWeight < 0 || model.GoalsWeight > 100) return ResponseDTO.Error("The goals weight must be between 0 and 100");
            if (model.GoalCycleId.HasValue && !await _context.GoalCycles.AnyAsync(g => g.Id == model.GoalCycleId))
                return ResponseDTO.Error("Goal cycle not found");

            EvalCycleModel? entity;
            if (model.Id == 0)
            {
                entity = new EvalCycleModel { Status = EvalCycleStatus.Draft, CreatedAt = DateTime.Now, CreatedBy = userId };
                await _context.EvalCycles.AddAsync(entity);
            }
            else
            {
                entity = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == model.Id);
                if (entity == null) return ResponseDTO.Error("Cycle not found");
                if (entity.Status is EvalCycleStatus.Closed or EvalCycleStatus.Published or EvalCycleStatus.Cancelled)
                    return ResponseDTO.Error("Closed cycles can not be edited");
                if (entity.Status == EvalCycleStatus.Active && entity.RatingScale != model.RatingScale)
                    return ResponseDTO.Error("Rating scale can not be changed after the cycle is launched");
            }

            entity.Name = model.Name.Trim();
            entity.Description = model.Description;
            entity.StartDate = model.StartDate.Date;
            entity.EndDate = model.EndDate.Date;
            entity.RatingScale = model.RatingScale;
            entity.MinRatersToShow = model.MinRatersToShow;
            entity.ShowResultsToEmployee = model.ShowResultsToEmployee;
            entity.GoalCycleId = model.GoalCycleId;
            entity.GoalsWeight = model.GoalCycleId.HasValue ? model.GoalsWeight : 0;
            entity.UpdatedAt = DateTime.Now;
            entity.UpdatedBy = userId;

            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved successfully", entity.Id);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> DeleteCycle(int id)
    {
        try
        {
            var cycle = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == id);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status != EvalCycleStatus.Draft && cycle.Status != EvalCycleStatus.Cancelled)
                return ResponseDTO.Error("Only draft or cancelled cycles can be deleted");

            // NoAction FKs -> delete children manually (answers -> assignments -> participants)
            _context.EvalAnswers.RemoveRange(_context.EvalAnswers.Where(a => a.Assignment!.Participant!.CycleId == id));
            _context.EvalAssignments.RemoveRange(_context.EvalAssignments.Where(a => a.Participant!.CycleId == id));
            _context.EvalParticipants.RemoveRange(_context.EvalParticipants.Where(p => p.CycleId == id));
            _context.EvalCycles.Remove(cycle);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    // ============================ Participants & raters ============================

    public async Task<ResponseDTO> GenerateParticipants(int userId, GenerateParticipantsDto model)
    {
        try
        {
            var cycle = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == model.CycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status != EvalCycleStatus.Draft && cycle.Status != EvalCycleStatus.Active)
                return ResponseDTO.Error("Participants can be added only to draft or active cycles");

            // ---- 1. job -> template map (active templates only) ----
            var templateJobs = await _context.EvalTemplateJobs
                .Where(j => j.Template!.IsActive)
                .Select(j => new { j.JobName, j.TemplateId })
                .ToListAsync();
            var jobTemplate = templateJobs
                .GroupBy(j => j.JobName.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().TemplateId, StringComparer.OrdinalIgnoreCase);

            var templateIds = jobTemplate.Values.Distinct().ToList();
            var rules = (await _context.EvalTemplateRaterRules
                    .Where(r => templateIds.Contains(r.TemplateId))
                    .AsNoTracking()
                    .ToListAsync())
                .GroupBy(r => r.TemplateId)
                .ToDictionary(g => g.Key, g => g.Select(r => new EvalRuleInfo
                {
                    RaterType = r.RaterType,
                    Weight = r.Weight,
                    MinRaters = r.MinRaters,
                    MaxRaters = r.MaxRaters,
                    PeerScope = r.PeerScope,
                    RaterJobNames = Evaluation360SetupRepo.SplitJobs(r.RaterJobNames)
                }).ToList());

            // ---- 2. all active employees of the tenant (AppUser query filter = active + tenant) ----
            var employees = await _context.Users
                .Select(u => new EvalEmployeeInfo
                {
                    Id = u.Id,
                    Name = (u.FirstName + " " + (u.LastName ?? "")).Trim(),
                    JobName = u.JobName,
                    DepartmentCode = u.DepartmentCode,
                    BusinessUnitCode = u.BusinessUnitCode,
                    TeamId = u.TeamId,
                    ParentId = u.ParentId
                })
                .AsNoTracking()
                .ToListAsync();

            // ---- 3. targets after filters ----
            IEnumerable<EvalEmployeeInfo> targets = employees;
            if (model.EmployeeIds?.Count > 0)
                targets = targets.Where(e => model.EmployeeIds.Contains(e.Id));
            if (model.JobNames?.Count > 0)
                targets = targets.Where(e => e.JobName != null && model.JobNames.Any(j => string.Equals(j.Trim(), e.JobName.Trim(), StringComparison.OrdinalIgnoreCase)));
            if (model.DepartmentCodes?.Count > 0)
                targets = targets.Where(e => e.DepartmentCode != null && model.DepartmentCodes.Contains(e.DepartmentCode));

            var existing = await _context.EvalParticipants
                .Where(p => p.CycleId == cycle.Id)
                .Include(p => p.Assignments)
                .ToListAsync();

            var result = new GenerateParticipantsResultDto();
            var random = new Random();
            var newAssignments = new List<EvalAssignmentModel>();

            foreach (var emp in targets.ToList())
            {
                if (string.IsNullOrWhiteSpace(emp.JobName) || !jobTemplate.TryGetValue(emp.JobName.Trim(), out int templateId))
                {
                    result.EmployeesWithoutTemplate.Add($"{emp.Name} ({emp.JobName ?? "no job"})");
                    continue;
                }

                var participant = existing.FirstOrDefault(p => p.EmployeeId == emp.Id);
                if (participant != null)
                {
                    if (!model.ReplaceExisting) continue;
                    if (participant.Assignments.Any(a => a.Status != EvalAssignmentStatus.Pending))
                    {
                        result.Warnings.Add($"{emp.Name}: skipped, evaluation already started");
                        continue;
                    }
                    _context.EvalAssignments.RemoveRange(participant.Assignments.Where(a => !a.IsManual));
                    participant.TemplateId = templateId;
                    participant.ManagerId = emp.ParentId;
                    participant.Status = EvalParticipantStatus.Pending;
                    participant.UpdatedAt = DateTime.Now;
                    participant.UpdatedBy = userId;
                    result.ParticipantsReplaced++;
                }
                else
                {
                    participant = new EvalParticipantModel
                    {
                        CycleId = cycle.Id,
                        EmployeeId = emp.Id,
                        TemplateId = templateId,
                        ManagerId = emp.ParentId,
                        Status = EvalParticipantStatus.Pending,
                        CreatedAt = DateTime.Now,
                        CreatedBy = userId
                    };
                    await _context.EvalParticipants.AddAsync(participant);
                    result.ParticipantsAdded++;
                }

                var keepManual = participant.Assignments.Where(a => a.IsManual).Select(a => a.RaterId).ToHashSet();
                var generated = Evaluation360AssignmentGenerator.Generate(
                    emp, employees, rules.TryGetValue(templateId, out var r) ? r : new List<EvalRuleInfo>(), random, result.Warnings);

                foreach (var g in generated.Where(g => !keepManual.Contains(g.RaterId)))
                {
                    var assignment = new EvalAssignmentModel
                    {
                        Participant = participant,
                        RaterId = g.RaterId,
                        RaterType = g.RaterType,
                        Status = EvalAssignmentStatus.Pending,
                        CreatedAt = DateTime.Now,
                        CreatedBy = userId
                    };
                    participant.Assignments.Add(assignment);
                    newAssignments.Add(assignment);
                }
            }

            result.AssignmentsAdded = newAssignments.Count;
            await _context.SaveChangesAsync();

            if (cycle.Status == EvalCycleStatus.Active)
                await NotifyRaters(newAssignments.Select(a => a.RaterId).Distinct(), cycle);

            return ResponseDTO.Succeeded("Participants generated", result);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetParticipants(EvalParticipantFilterDto filter)
    {
        try
        {
            var query = _context.EvalParticipants.Where(p => p.CycleId == filter.CycleId);

            if (filter.Status.HasValue)
                query = query.Where(p => p.Status == filter.Status.Value);
            if (!string.IsNullOrWhiteSpace(filter.DepartmentCode))
                query = query.Where(p => p.Employee!.DepartmentCode == filter.DepartmentCode);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim();
                query = query.Where(p => p.Employee!.FirstName.Contains(s)
                                         || (p.Employee.LastName != null && p.Employee.LastName.Contains(s))
                                         || (p.Employee.UniqueId != null && p.Employee.UniqueId.Contains(s))
                                         || (p.Employee.JobName != null && p.Employee.JobName.Contains(s)));
            }

            int total = await query.CountAsync();
            int pageSize = filter.PageSize <= 0 ? 20 : filter.PageSize;
            int pageIndex = filter.PageIndex <= 0 ? 1 : filter.PageIndex;

            var data = await query
                .OrderBy(p => p.Employee!.FirstName)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new EvalParticipantDto
                {
                    Id = p.Id,
                    CycleId = p.CycleId,
                    EmployeeId = p.EmployeeId,
                    EmployeeName = p.Employee!.FirstName + " " + (p.Employee.LastName ?? ""),
                    EmployeeCode = p.Employee.UniqueId,
                    JobName = p.Employee.JobName,
                    DepartmentCode = p.Employee.DepartmentCode,
                    TemplateId = p.TemplateId,
                    TemplateName = p.Template!.Name,
                    ManagerName = _context.Users.Where(u => u.Id == p.ManagerId).Select(u => u.FirstName + " " + (u.LastName ?? "")).FirstOrDefault(),
                    Status = p.Status,
                    TotalRaters = p.Assignments.Count,
                    SubmittedRaters = p.Assignments.Count(a => a.Status == EvalAssignmentStatus.Submitted),
                    FinalScore = p.FinalScore
                })
                .ToListAsync();

            return ResponseDTO.SuccessPaginatedRes(data, total, pageIndex, pageSize);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> RemoveParticipant(int participantId)
    {
        try
        {
            var participant = await _context.EvalParticipants
                .Include(p => p.Cycle)
                .Include(p => p.Assignments)
                .FirstOrDefaultAsync(p => p.Id == participantId);
            if (participant == null) return ResponseDTO.Error("Participant not found");
            if (participant.Cycle!.Status is not (EvalCycleStatus.Draft or EvalCycleStatus.Active))
                return ResponseDTO.Error("Participants can be removed only from draft or active cycles");
            if (participant.Assignments.Any(a => a.Status == EvalAssignmentStatus.Submitted))
                return ResponseDTO.Error("Some raters already submitted their evaluation for this employee");

            var assignmentIds = participant.Assignments.Select(a => a.Id).ToList();
            _context.EvalAnswers.RemoveRange(_context.EvalAnswers.Where(a => assignmentIds.Contains(a.AssignmentId)));
            _context.EvalAssignments.RemoveRange(participant.Assignments);
            _context.EvalParticipants.Remove(participant);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Removed");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetAssignments(int participantId)
    {
        try
        {
            var data = await _context.EvalAssignments
                .Where(a => a.ParticipantId == participantId)
                .OrderBy(a => a.RaterType).ThenBy(a => a.Rater!.FirstName)
                .Select(a => new EvalAssignmentDto
                {
                    Id = a.Id,
                    ParticipantId = a.ParticipantId,
                    RaterId = a.RaterId,
                    RaterName = a.Rater!.FirstName + " " + (a.Rater.LastName ?? ""),
                    RaterJobName = a.Rater.JobName,
                    RaterType = a.RaterType,
                    Status = a.Status,
                    SubmittedAt = a.SubmittedAt,
                    IsManual = a.IsManual
                })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", data);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> AddAssignment(int userId, AddEvalAssignmentDto model)
    {
        try
        {
            var participant = await _context.EvalParticipants
                .Include(p => p.Cycle)
                .FirstOrDefaultAsync(p => p.Id == model.ParticipantId);
            if (participant == null) return ResponseDTO.Error("Participant not found");
            if (participant.Cycle!.Status is not (EvalCycleStatus.Draft or EvalCycleStatus.Active))
                return ResponseDTO.Error("Raters can be changed only in draft or active cycles");
            if (!await _context.Users.AnyAsync(u => u.Id == model.RaterId))
                return ResponseDTO.Error("Rater not found or inactive");
            if (model.RaterType == EvalRaterType.Self && model.RaterId != participant.EmployeeId)
                return ResponseDTO.Error("Self evaluation rater must be the employee himself");
            if (model.RaterType != EvalRaterType.Self && model.RaterId == participant.EmployeeId)
                return ResponseDTO.Error("The employee can only be added as Self rater");
            if (await _context.EvalAssignments.AnyAsync(a => a.ParticipantId == model.ParticipantId && a.RaterId == model.RaterId))
                return ResponseDTO.Error("This rater is already assigned to the employee");

            var assignment = new EvalAssignmentModel
            {
                ParticipantId = participant.Id,
                RaterId = model.RaterId,
                RaterType = model.RaterType,
                Status = EvalAssignmentStatus.Pending,
                IsManual = true,
                CreatedAt = DateTime.Now,
                CreatedBy = userId
            };
            await _context.EvalAssignments.AddAsync(assignment);
            await _context.SaveChangesAsync();
            await Evaluation360DataLoader.RefreshParticipantStatus(_context, participant.Id);
            await _context.SaveChangesAsync();

            if (participant.Cycle.Status == EvalCycleStatus.Active)
                await NotifyRaters(new[] { model.RaterId }, participant.Cycle);

            return ResponseDTO.Succeeded("Rater added", assignment.Id);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> RemoveAssignment(int assignmentId)
    {
        try
        {
            var assignment = await _context.EvalAssignments
                .Include(a => a.Participant).ThenInclude(p => p!.Cycle)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);
            if (assignment == null) return ResponseDTO.Error("Assignment not found");
            if (assignment.Status == EvalAssignmentStatus.Submitted)
                return ResponseDTO.Error("Submitted evaluations can not be removed");
            if (assignment.Participant!.Cycle!.Status is not (EvalCycleStatus.Draft or EvalCycleStatus.Active))
                return ResponseDTO.Error("Raters can be changed only in draft or active cycles");

            _context.EvalAnswers.RemoveRange(_context.EvalAnswers.Where(a => a.AssignmentId == assignmentId));
            _context.EvalAssignments.Remove(assignment);
            await _context.SaveChangesAsync();
            await Evaluation360DataLoader.RefreshParticipantStatus(_context, assignment.ParticipantId);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Removed");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    // ================================== Life cycle ==================================

    public async Task<ResponseDTO> Launch(int userId, int cycleId)
    {
        try
        {
            var cycle = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status != EvalCycleStatus.Draft) return ResponseDTO.Error("Only draft cycles can be launched");
            if (cycle.EndDate.Date < DateTime.Today) return ResponseDTO.Error("Cycle end date is in the past");

            var raterIds = await _context.EvalAssignments
                .Where(a => a.Participant!.CycleId == cycleId)
                .Select(a => a.RaterId)
                .Distinct()
                .ToListAsync();
            if (raterIds.Count == 0) return ResponseDTO.Error("Generate participants and raters before launching the cycle");

            cycle.Status = EvalCycleStatus.Active;
            cycle.LaunchedAt = DateTime.Now;
            cycle.UpdatedAt = DateTime.Now;
            cycle.UpdatedBy = userId;
            await _context.SaveChangesAsync();

            await NotifyRaters(raterIds, cycle);
            return ResponseDTO.Succeeded($"Cycle launched, {raterIds.Count} raters notified");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> Close(int userId, int cycleId)
    {
        try
        {
            var cycle = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status != EvalCycleStatus.Active) return ResponseDTO.Error("Only active cycles can be closed");

            await CalculateScores(cycle);

            cycle.Status = EvalCycleStatus.Closed;
            cycle.ClosedAt = DateTime.Now;
            cycle.UpdatedAt = DateTime.Now;
            cycle.UpdatedBy = userId;
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Cycle closed and scores calculated");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> Reopen(int userId, int cycleId)
    {
        try
        {
            var cycle = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status != EvalCycleStatus.Closed) return ResponseDTO.Error("Only closed (not published) cycles can be reopened");

            cycle.Status = EvalCycleStatus.Active;
            cycle.ClosedAt = null;
            if (cycle.EndDate.Date < DateTime.Today) cycle.EndDate = DateTime.Today.AddDays(7);
            cycle.UpdatedAt = DateTime.Now;
            cycle.UpdatedBy = userId;
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Cycle reopened");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> Publish(int userId, int cycleId)
    {
        try
        {
            var cycle = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status != EvalCycleStatus.Closed) return ResponseDTO.Error("Close the cycle before publishing results");

            cycle.Status = EvalCycleStatus.Published;
            cycle.PublishedAt = DateTime.Now;
            cycle.UpdatedAt = DateTime.Now;
            cycle.UpdatedBy = userId;
            await _context.SaveChangesAsync();

            if (cycle.ShowResultsToEmployee)
            {
                var employeeIds = await _context.EvalParticipants
                    .Where(p => p.CycleId == cycleId)
                    .Select(p => p.EmployeeId)
                    .ToListAsync();
                foreach (var id in employeeIds)
                    await SafePush(id, $"Your 360 evaluation results for \"{cycle.Name}\" are now available.");
            }

            return ResponseDTO.Succeeded("Results published");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> Cancel(int userId, int cycleId)
    {
        try
        {
            var cycle = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status is EvalCycleStatus.Published or EvalCycleStatus.Cancelled)
                return ResponseDTO.Error("Cycle can not be cancelled");

            cycle.Status = EvalCycleStatus.Cancelled;
            cycle.UpdatedAt = DateTime.Now;
            cycle.UpdatedBy = userId;
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Cycle cancelled");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> SendReminders(int cycleId)
    {
        try
        {
            var cycle = await _context.EvalCycles.FirstOrDefaultAsync(c => c.Id == cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status != EvalCycleStatus.Active) return ResponseDTO.Error("Reminders can be sent only for active cycles");

            var pending = await _context.EvalAssignments
                .Where(a => a.Participant!.CycleId == cycleId && a.Status != EvalAssignmentStatus.Submitted)
                .GroupBy(a => a.RaterId)
                .Select(g => new { RaterId = g.Key, Count = g.Count() })
                .ToListAsync();

            foreach (var p in pending)
                await SafePush(p.RaterId, $"Reminder: you have {p.Count} pending 360 evaluation(s) in \"{cycle.Name}\" due {cycle.EndDate:dd/MM/yyyy}.");

            return ResponseDTO.Succeeded($"Reminder sent to {pending.Count} raters");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetDashboard(int cycleId)
    {
        try
        {
            var cycle = await LoadCycleDto(cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");

            var participants = await _context.EvalParticipants
                .Where(p => p.CycleId == cycleId)
                .Select(p => new { p.Id, p.Status, p.FinalScore, p.TemplateId, Name = p.Employee!.FirstName + " " + (p.Employee.LastName ?? "") })
                .ToListAsync();

            var assignments = await _context.EvalAssignments
                .Where(a => a.Participant!.CycleId == cycleId)
                .Select(a => new { a.ParticipantId, a.RaterType, a.Status })
                .ToListAsync();

            var dto = new EvalCycleDashboardDto
            {
                Cycle = cycle,
                ParticipantsCount = participants.Count,
                CompletedParticipants = participants.Count(p => p.Status == EvalParticipantStatus.Completed),
                InProgressParticipants = participants.Count(p => p.Status == EvalParticipantStatus.InProgress),
                PendingParticipants = participants.Count(p => p.Status == EvalParticipantStatus.Pending),
                AssignmentsTotal = assignments.Count,
                AssignmentsSubmitted = assignments.Count(a => a.Status == EvalAssignmentStatus.Submitted),
                AverageFinalScore = Evaluation360Calculator.Mean(participants.Select(p => p.FinalScore)),
                ByRaterType = assignments
                    .GroupBy(a => a.RaterType)
                    .OrderBy(g => g.Key)
                    .Select(g => new EvalRaterTypeProgressDto
                    {
                        RaterType = g.Key,
                        Total = g.Count(),
                        Submitted = g.Count(a => a.Status == EvalAssignmentStatus.Submitted)
                    }).ToList()
            };

            // Warnings: groups below the template minimum
            var templateIds = participants.Select(p => p.TemplateId).Distinct().ToList();
            var rules = await _context.EvalTemplateRaterRules
                .Where(r => templateIds.Contains(r.TemplateId) && r.MinRaters > 0)
                .Select(r => new { r.TemplateId, r.RaterType, r.MinRaters })
                .ToListAsync();
            var byParticipant = assignments.ToLookup(a => a.ParticipantId);
            foreach (var p in participants)
            {
                foreach (var rule in rules.Where(r => r.TemplateId == p.TemplateId))
                {
                    int count = byParticipant[p.Id].Count(a => a.RaterType == rule.RaterType);
                    if (count < rule.MinRaters)
                        dto.Warnings.Add($"{p.Name}: {rule.RaterType} raters {count} of minimum {rule.MinRaters}");
                }
            }

            return ResponseDTO.Succeeded("Done", dto);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    // =================================== Helpers ===================================

    private async Task CalculateScores(EvalCycleModel cycle)
    {
        var participants = await _context.EvalParticipants.Where(p => p.CycleId == cycle.Id).ToListAsync();
        var participantIds = participants.Select(p => p.Id).ToList();
        var responses = await Evaluation360DataLoader.LoadSubmittedResponses(_context, participantIds);
        var weights = await Evaluation360DataLoader.LoadWeights(_context, participants.Select(p => p.TemplateId).Distinct().ToList());

        // goals score (0..100) of the linked goal cycle, when set
        var goalScores = new Dictionary<int, decimal>();
        if (cycle.GoalCycleId.HasValue && cycle.GoalsWeight > 0)
        {
            var employeeIds = participants.Select(p => p.EmployeeId).ToList();
            goalScores = await _context.GoalPlans
                .Where(g => g.CycleId == cycle.GoalCycleId && employeeIds.Contains(g.UserId) && g.FinalScore != null)
                .ToDictionaryAsync(g => g.UserId, g => g.FinalScore!.Value);
        }

        foreach (var p in participants)
        {
            var result = Evaluation360Calculator.Calculate(
                responses.TryGetValue(p.Id, out var list) ? list : new List<EvalScoreResponse>(),
                weights.TryGetValue(p.TemplateId, out var w) ? w : new Dictionary<EvalRaterType, decimal>(),
                cycle.RatingScale);

            p.FinalScore = Evaluation360Calculator.WithGoals(result.FinalPercent,
                goalScores.TryGetValue(p.EmployeeId, out var g) ? g : null, cycle.GoalsWeight);
            p.CalculatedAt = DateTime.Now;
            p.UpdatedAt = DateTime.Now;
        }
    }

    private async Task<EvalCycleDto?> LoadCycleDto(int id)
    {
        var c = await _context.EvalCycles
            .Where(x => x.Id == id)
            .Select(x => new EvalCycleDto
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                Status = x.Status,
                RatingScale = x.RatingScale,
                MinRatersToShow = x.MinRatersToShow,
                ShowResultsToEmployee = x.ShowResultsToEmployee,
                GoalCycleId = x.GoalCycleId,
                GoalCycleName = _context.GoalCycles.Where(g => g.Id == x.GoalCycleId).Select(g => g.Name).FirstOrDefault(),
                GoalsWeight = x.GoalsWeight,
                LaunchedAt = x.LaunchedAt,
                ClosedAt = x.ClosedAt,
                PublishedAt = x.PublishedAt,
                ParticipantsCount = x.Participants.Count,
                AssignmentsCount = x.Participants.SelectMany(p => p.Assignments).Count(),
                SubmittedCount = x.Participants.SelectMany(p => p.Assignments).Count(a => a.Status == EvalAssignmentStatus.Submitted)
            })
            .FirstOrDefaultAsync();

        if (c != null)
            c.CompletionPercent = c.AssignmentsCount == 0 ? 0 : Math.Round(c.SubmittedCount * 100m / c.AssignmentsCount, 1);
        return c;
    }

    private async Task NotifyRaters(IEnumerable<int> raterIds, EvalCycleModel cycle)
    {
        foreach (var raterId in raterIds)
            await SafePush(raterId, $"You have been invited to complete 360 evaluations in \"{cycle.Name}\" before {cycle.EndDate:dd/MM/yyyy}.");
    }

    private async Task SafePush(int userId, string message)
    {
        try
        {
            await _push.SendPushToUser(userId, message, NotificationTitle, NotiTypeEnum.Evaluation360);
        }
        catch
        {
            // notification failures must not break the business operation
        }
    }
}
