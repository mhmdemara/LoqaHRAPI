using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Dtos.Employee;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace LoqaHR.Services.Employee
{
    /// <summary>
    /// Probation periods: list (manager: direct reports, HR: everyone), evaluation by the criteria template with a
    /// recommendation (confirm / extend / end), approved through the workflow "ProbationEvaluations".
    /// The approved recommendation is applied by <see cref="ProbationWorkflow"/>.
    /// </summary>
    public interface IProbationService
    {
        Task<ResponseDTO> GetList(int currentUserId, bool isHr, ProbationStatus? status, int? endingWithinDays);
        Task<ResponseDTO> GetById(int id, int currentUserId, bool isHr);
        Task<ResponseDTO> GetMine(int userId);
        Task<ResponseDTO> Start(StartProbation dto, int currentUserId);
        Task<ResponseDTO> Evaluate(EvaluateProbation dto, int currentUserId, bool isHr);
        Task<ResponseDTO> CancelEvaluation(int evaluationId, int currentUserId, bool isHr);
        Task<ResponseDTO> Delete(int id);
    }

    public class ProbationService : IProbationService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly IWorkflowEngineService _workflow;
        private readonly IConfiguration _config;

        public ProbationService(AppDbContext db, IWorkflowEngineService workflow, IConfiguration config)
        {
            _db = db;
            _workflow = workflow;
            _config = config;
        }

        private int MaxProbationDays => TimeRequestHelpers.ConfigInt(_config, "Employee:MaxProbationDays", 180);

        public async Task<ResponseDTO> GetList(int currentUserId, bool isHr, ProbationStatus? status, int? endingWithinDays)
        {
            var q = _db.Probations.AsNoTracking().AsQueryable();
            if (!isHr)
            {
                var team = _db.Users.Where(u => u.ParentId == currentUserId).Select(u => u.Id);
                q = q.Where(p => team.Contains(p.UserId));
            }
            if (status.HasValue) q = q.Where(p => p.Status == status);
            if (endingWithinDays.HasValue)
            {
                var limit = DateTime.Now.Date.AddDays(endingWithinDays.Value);
                q = q.Where(p => (p.Status == ProbationStatus.InProgress || p.Status == ProbationStatus.UnderReview) && p.EndDate <= limit);
            }
            var rows = await q.OrderBy(p => p.Status).ThenBy(p => p.EndDate).Take(2000).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToDtos(rows, currentUserId, isHr, withEvaluations: false));
        }

        public async Task<ResponseDTO> GetById(int id, int currentUserId, bool isHr)
        {
            var p = await _db.Probations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (p == null || !await CanSeeAsync(p.UserId, currentUserId, isHr)) return ResponseDTO.Error("Probation not found");
            return ResponseDTO.Succeeded(Ok, (await ToDtos(new List<ProbationModel> { p }, currentUserId, isHr, withEvaluations: true))[0]);
        }

        /// <summary>The employee's own probation: dates and status only (evaluations stay with manager / HR).</summary>
        public async Task<ResponseDTO> GetMine(int userId)
        {
            var rows = await _db.Probations.AsNoTracking().Where(p => p.UserId == userId).OrderByDescending(p => p.StartDate).ToListAsync();
            var list = await ToDtos(rows, userId, false, withEvaluations: false);
            foreach (var d in list) { d.LastScore = null; d.CanEvaluate = false; }
            return ResponseDTO.Succeeded(Ok, list);
        }

        public async Task<ResponseDTO> Start(StartProbation dto, int currentUserId)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var start = TimeRequestHelpers.ParseDate(dto.StartDate);
            var errors = new List<string>();
            if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId && u.Status == UserStatus.Active)) errors.Add("Employee not found or inactive");
            if (start == null) errors.Add("Start date is required (yyyy-MM-dd)");
            if (dto.Days < 1 || dto.Days > MaxProbationDays) errors.Add($"Probation days must be between 1 and {MaxProbationDays}");
            if (errors.Count > 0) return Fail(errors);
            if (await _db.Probations.AnyAsync(p => p.UserId == dto.UserId && (p.Status == ProbationStatus.InProgress || p.Status == ProbationStatus.UnderReview)))
                return ResponseDTO.Error("The employee already has an open probation");

            var last = start!.Value.AddDays(dto.Days - 1);
            var entity = new ProbationModel
            {
                UserId = dto.UserId,
                StartDate = start.Value,
                EndDate = last,
                OriginalEndDate = last,
                Status = ProbationStatus.InProgress,
                CreatedBy = currentUserId,
            };
            _db.Probations.Add(entity);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> Evaluate(EvaluateProbation dto, int currentUserId, bool isHr)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var p = await _db.Probations.FirstOrDefaultAsync(x => x.Id == dto.ProbationId);
            if (p == null || !await CanSeeAsync(p.UserId, currentUserId, isHr)) return ResponseDTO.Error("Probation not found");
            if (p.UserId == currentUserId) return ResponseDTO.Error("You can't evaluate your own probation");
            if (p.Status == ProbationStatus.UnderReview) return ResponseDTO.Error("An evaluation is already waiting for approval");
            if (p.Status != ProbationStatus.InProgress) return ResponseDTO.Error("This probation is already decided");

            var errors = new List<string>();
            var criteria = await _db.ProbationCriteria.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.SortOrder).ToListAsync();
            var scores = dto.Scores ?? new();
            var comment = (dto.Comment ?? "").Trim();
            if (!Enum.IsDefined(dto.Recommendation)) errors.Add("Recommendation is not valid");
            if (criteria.Count == 0) errors.Add("No evaluation criteria are set up: ask HR to add them");
            foreach (var c in criteria)
            {
                var s = scores.FirstOrDefault(x => x.CriterionId == c.Id);
                if (s == null) errors.Add($"Score \"{c.Name}\"");
                else if (s.Score < 1 || s.Score > 5) errors.Add($"\"{c.Name}\": the score must be 1 to 5");
                else if ((s.Comment ?? "").Length > 300) errors.Add($"\"{c.Name}\": comment can't be longer than 300 characters");
            }
            if (scores.Any(s => criteria.All(c => c.Id != s.CriterionId))) errors.Add("A score is for a criterion that is not active");
            if (dto.Recommendation == ProbationRecommendation.Extend)
            {
                var totalDays = (int)(p.EndDate - p.StartDate).TotalDays + 1;
                var room = MaxProbationDays - totalDays;
                if (dto.ExtendDays is null or < 1) errors.Add("Enter the extension in days");
                else if (dto.ExtendDays > room)
                    errors.Add(room <= 0
                        ? $"The probation already reached the maximum of {MaxProbationDays} days"
                        : $"The probation can be extended by {room} days at most (maximum {MaxProbationDays} days in total)");
            }
            if (dto.Recommendation != ProbationRecommendation.Confirm && comment.Length == 0) errors.Add("Write the reason of the recommendation");
            if (comment.Length > 1000) errors.Add("Comment can't be longer than 1000 characters");
            if (errors.Count > 0) return Fail(errors);

            var totalWeight = criteria.Sum(c => c.Weight);
            var overall = criteria.Sum(c => c.Weight * scores.First(s => s.CriterionId == c.Id).Score) * 20m / Math.Max(1, totalWeight);

            var evaluation = new ProbationEvaluationModel
            {
                ProbationId = p.Id,
                EvaluatorId = currentUserId,
                Recommendation = dto.Recommendation,
                ExtendDays = dto.Recommendation == ProbationRecommendation.Extend ? dto.ExtendDays : null,
                OverallScore = Math.Round(overall, 1),
                Comment = comment.Length == 0 ? null : comment,
                Status = RequestStatus.Pending,
                CreatedBy = currentUserId,
                Scores = criteria.Select(c =>
                {
                    var s = scores.First(x => x.CriterionId == c.Id);
                    return new ProbationScoreModel
                    {
                        CriterionId = c.Id,
                        CriterionName = c.Name,
                        Weight = c.Weight,
                        Score = s.Score,
                        Comment = string.IsNullOrWhiteSpace(s.Comment) ? null : s.Comment.Trim(),
                    };
                }).ToList(),
            };
            _db.ProbationEvaluations.Add(evaluation);
            p.Status = ProbationStatus.UnderReview;
            await _db.SaveChangesAsync();

            var started = await _workflow.StartWorkflowAsync(WorkFlowTypeName.ProbationEvaluations, evaluation.Id, currentUserId, null);
            if (!started.IsSuccess)
            {
                // no workflow could start: undo, so the evaluation can be sent again
                _db.ProbationEvaluations.Remove(evaluation);
                p.Status = ProbationStatus.InProgress;
                await _db.SaveChangesAsync();
                return ResponseDTO.Error(string.IsNullOrEmpty(started.Message) ? "The approval could not start" : started.Message);
            }
            return ResponseDTO.Succeeded(Ok, evaluation.Id);
        }

        public async Task<ResponseDTO> CancelEvaluation(int evaluationId, int currentUserId, bool isHr)
        {
            var e = await _db.ProbationEvaluations.Include(x => x.Probation).FirstOrDefaultAsync(x => x.Id == evaluationId);
            if (e == null || (!isHr && e.EvaluatorId != currentUserId)) return ResponseDTO.Error("Evaluation not found");
            if (e.Status != RequestStatus.Pending) return ResponseDTO.Error("Only a pending evaluation can be cancelled");
            // the engine marks the evaluation cancelled and ProbationWorkflow reopens the probation (same DbContext)
            var res = await _workflow.CancelWorkflowAsync(WorkFlowTypeName.ProbationEvaluations, e.Id, currentUserId, "Cancelled by the evaluator");
            if (!res.IsSuccess) e.Status = RequestStatus.Cancelled;
            if (e.Probation != null && e.Probation.Status == ProbationStatus.UnderReview) e.Probation.Status = ProbationStatus.InProgress;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Cancelled");
        }

        public async Task<ResponseDTO> Delete(int id)
        {
            var p = await _db.Probations.Include(x => x.Evaluations).FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return ResponseDTO.Error("Probation not found");
            if (p.Evaluations.Count > 0) return ResponseDTO.Error("The probation has evaluations: it is kept in the history");
            _db.Probations.Remove(p);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== helpers

        private async Task<bool> CanSeeAsync(int employeeId, int currentUserId, bool isHr) =>
            isHr || await _db.Users.AnyAsync(u => u.Id == employeeId && u.ParentId == currentUserId);

        private async Task<List<ProbationDto>> ToDtos(List<ProbationModel> rows, int currentUserId, bool isHr, bool withEvaluations)
        {
            var ids = rows.Select(r => r.UserId).Distinct().ToList();
            var people = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName, u.DepartmentCode, u.ParentId })
                .ToDictionaryAsync(u => u.Id);
            var managerIds = people.Values.Where(p => p.ParentId.HasValue).Select(p => p.ParentId!.Value).Distinct().ToList();
            var managers = await _db.Users.AsNoTracking().Where(u => managerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => (u.FirstName + " " + u.LastName).Trim());

            var probationIds = rows.Select(r => r.Id).ToList();
            var evaluations = await _db.ProbationEvaluations.AsNoTracking().Include(e => e.Scores)
                .Where(e => probationIds.Contains(e.ProbationId))
                .OrderByDescending(e => e.Id)
                .ToListAsync();
            var evaluatorIds = evaluations.Select(e => e.EvaluatorId).Distinct().ToList();
            var evaluators = await _db.Users.AsNoTracking().Where(u => evaluatorIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => (u.FirstName + " " + u.LastName).Trim());

            var today = DateTime.Now.Date;
            return rows.Select(p =>
            {
                people.TryGetValue(p.UserId, out var person);
                var mine = evaluations.Where(e => e.ProbationId == p.Id).ToList();
                return new ProbationDto
                {
                    Id = p.Id,
                    UserId = p.UserId,
                    WorkerCode = person?.UniqueId,
                    WorkerName = person?.Name.Trim(),
                    DepartmentCode = person?.DepartmentCode,
                    ManagerName = person?.ParentId != null && managers.TryGetValue(person.ParentId.Value, out var mn) ? mn : null,
                    ContractId = p.ContractId,
                    StartDate = p.StartDate,
                    EndDate = p.EndDate,
                    OriginalEndDate = p.OriginalEndDate,
                    ExtensionDays = p.ExtensionDays,
                    Status = p.Status,
                    DaysLeft = (int)(p.EndDate.Date - today).TotalDays,
                    TotalDays = (int)(p.EndDate - p.StartDate).TotalDays + 1,
                    DecidedAt = p.DecidedAt,
                    CanEvaluate = p.Status == ProbationStatus.InProgress && p.UserId != currentUserId
                                  && (isHr || person?.ParentId == currentUserId),
                    LastScore = mine.FirstOrDefault()?.OverallScore,
                    Evaluations = !withEvaluations ? new() : mine.Select(e => new ProbationEvaluationDto
                    {
                        Id = e.Id,
                        EvaluatorName = evaluators.TryGetValue(e.EvaluatorId, out var en) ? en : null,
                        Recommendation = e.Recommendation,
                        ExtendDays = e.ExtendDays,
                        OverallScore = e.OverallScore,
                        Comment = e.Comment,
                        Status = e.Status,
                        CreatedAt = e.CreatedAt,
                        ApprovedOn = e.ApprovedOn,
                        Scores = e.Scores.OrderBy(s => s.Id).Select(s => new ProbationScoreDto
                        {
                            CriterionId = s.CriterionId,
                            CriterionName = s.CriterionName,
                            Weight = s.Weight,
                            Score = s.Score,
                            Comment = s.Comment,
                        }).ToList(),
                    }).ToList(),
                };
            }).ToList();
        }

        private static ResponseDTO Fail(List<string> errors) =>
            ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);
    }

    /// <summary>
    /// Workflow side of probation evaluations: the final decision is applied to the probation
    /// (confirm, extend by the days asked, or end); a rejected / cancelled evaluation puts it back in progress.
    /// Also describes the evaluation in the approvals inbox. Runs inside the engine's unit of work: never saves.
    /// </summary>
    public class ProbationWorkflow : IWorkflowDecisionHandler, IWorkflowRequestDetailsProvider
    {
        private readonly AppDbContext _db;

        public ProbationWorkflow(AppDbContext db)
        {
            _db = db;
        }

        public bool Handles(string targetEntity) => targetEntity == WorkFlowTypeName.ProbationEvaluations;

        public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
        {
            var e = await _db.ProbationEvaluations.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == entityId);
            if (e == null) return;
            var p = await _db.Probations.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == e.ProbationId);
            if (p == null) return;

            if (status != RequestStatus.Approved)
            {
                if (p.Status == ProbationStatus.UnderReview) p.Status = ProbationStatus.InProgress;
                return;
            }

            switch (e.Recommendation)
            {
                case ProbationRecommendation.Confirm:
                    p.Status = ProbationStatus.Confirmed;
                    p.DecidedAt = DateTime.UtcNow;
                    break;
                case ProbationRecommendation.Extend:
                    var days = Math.Max(0, e.ExtendDays ?? 0);
                    p.EndDate = p.EndDate.AddDays(days);
                    p.ExtensionDays += days;
                    p.ReminderSentFor = null;
                    p.Status = ProbationStatus.InProgress;
                    break;
                case ProbationRecommendation.Terminate:
                    // ending the employment itself (final settlement, clearance) is done by HR
                    p.Status = ProbationStatus.Terminated;
                    p.DecidedAt = DateTime.UtcNow;
                    break;
            }
            if (actionByUserId.HasValue) p.UpdatedBy = actionByUserId;
        }

        public async Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId)
        {
            var e = await _db.ProbationEvaluations.IgnoreQueryFilters().AsNoTracking().Include(x => x.Scores)
                .FirstOrDefaultAsync(x => x.Id == entityId);
            if (e == null) return null;
            var p = await _db.Probations.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == e.ProbationId);
            if (p == null) return null;
            var name = (await _db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == p.UserId)
                .Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "").Trim();

            var recommendation = e.Recommendation switch
            {
                ProbationRecommendation.Confirm => "Confirm",
                ProbationRecommendation.Extend => $"Extend by {e.ExtendDays} days",
                _ => "End the employment",
            };
            var lines = new List<string>
            {
                $"Employee {name}",
                $"Probation {p.StartDate:yyyy-MM-dd} to {p.EndDate:yyyy-MM-dd}" + (p.ExtensionDays > 0 ? $" (extended {p.ExtensionDays} days)" : ""),
                $"Recommendation {recommendation}",
                $"Score {e.OverallScore}%",
            };
            lines.AddRange(e.Scores.OrderBy(s => s.Id).Select(s => $"- {s.CriterionName}: {s.Score}/5"));
            if (!string.IsNullOrWhiteSpace(e.Comment)) lines.Add($"Comment {e.Comment}");

            return new RequestDataDTO
            {
                Status = e.Status.ToString(),
                TransDate = e.CreatedAt,
                RequestType = "Probation evaluation",
                Title = $"Probation evaluation: {name} ({recommendation})",
                UserName = name,
                RequestInfo = string.Join(Environment.NewLine, lines),
            };
        }
    }
}
