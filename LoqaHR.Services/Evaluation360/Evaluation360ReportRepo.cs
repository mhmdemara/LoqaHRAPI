using ClosedXML.Excel;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Evaluation360;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Evaluation360;

/// <summary>Results: full report (HR / manager), anonymised employee summary, team results, Excel export.</summary>
public interface IEvaluation360Report
{
    /// <param name="viewerId">current user</param>
    /// <param name="isHrOrAdmin">current user has admin / hr role</param>
    Task<ResponseDTO> GetParticipantReport(int viewerId, bool isHrOrAdmin, int participantId);
    Task<ResponseDTO> GetMyResults(int userId);
    Task<ResponseDTO> GetTeamResults(int managerId, int? cycleId);
    Task<byte[]?> ExportCycleResults(int cycleId);
}

public class Evaluation360ReportRepo : IEvaluation360Report
{
    private readonly AppDbContext _context;

    public const string OthersGroup = "Others";

    public Evaluation360ReportRepo(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ResponseDTO> GetParticipantReport(int viewerId, bool isHrOrAdmin, int participantId)
    {
        try
        {
            var p = await _context.EvalParticipants
                .Where(x => x.Id == participantId)
                .Select(x => new
                {
                    x.Id,
                    x.CycleId,
                    x.EmployeeId,
                    x.ManagerId,
                    x.TemplateId,
                    EmployeeParentId = x.Employee!.ParentId,
                    CycleStatus = x.Cycle!.Status,
                    x.Cycle.ShowResultsToEmployee
                })
                .FirstOrDefaultAsync();
            if (p == null) return ResponseDTO.Error("Report not found");

            bool isManager = p.ManagerId == viewerId || p.EmployeeParentId == viewerId;
            bool isEmployee = p.EmployeeId == viewerId;
            bool closed = p.CycleStatus is EvalCycleStatus.Closed or EvalCycleStatus.Published;

            if (isHrOrAdmin)
            {
                // HR / admin can follow the live report at any time
            }
            else if (isManager && closed)
            {
                // direct manager sees the full report once the cycle is closed
            }
            else if (isEmployee && p.CycleStatus == EvalCycleStatus.Published && p.ShowResultsToEmployee)
            {
                return ResponseDTO.Succeeded("Done", await BuildReport(participantId, employeeView: true));
            }
            else
            {
                return ResponseDTO.Error("You are not allowed to view this report");
            }

            return ResponseDTO.Succeeded("Done", await BuildReport(participantId, employeeView: false));
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetMyResults(int userId)
    {
        try
        {
            var data = await _context.EvalParticipants
                .Where(p => p.EmployeeId == userId
                            && p.Cycle!.Status == EvalCycleStatus.Published
                            && p.Cycle.ShowResultsToEmployee)
                .OrderByDescending(p => p.Cycle!.PublishedAt)
                .Select(p => new MyEvalResultDto
                {
                    ParticipantId = p.Id,
                    CycleId = p.CycleId,
                    CycleName = p.Cycle!.Name,
                    PublishedAt = p.Cycle.PublishedAt,
                    FinalScore = p.FinalScore
                })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", data);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetTeamResults(int managerId, int? cycleId)
    {
        try
        {
            var data = await _context.EvalParticipants
                .Where(p => (p.ManagerId == managerId || p.Employee!.ParentId == managerId)
                            && p.Cycle!.Status != EvalCycleStatus.Draft
                            && p.Cycle.Status != EvalCycleStatus.Cancelled
                            && (!cycleId.HasValue || p.CycleId == cycleId.Value))
                .OrderByDescending(p => p.Cycle!.StartDate).ThenBy(p => p.Employee!.FirstName)
                .Select(p => new TeamEvalResultDto
                {
                    ParticipantId = p.Id,
                    CycleId = p.CycleId,
                    CycleName = p.Cycle!.Name,
                    CycleStatus = p.Cycle.Status,
                    EmployeeId = p.EmployeeId,
                    EmployeeName = p.Employee!.FirstName + " " + (p.Employee.LastName ?? ""),
                    JobName = p.Employee.JobName,
                    Status = p.Status,
                    TotalRaters = p.Assignments.Count,
                    SubmittedRaters = p.Assignments.Count(a => a.Status == EvalAssignmentStatus.Submitted),
                    // score only after the cycle is closed
                    FinalScore = p.Cycle.Status == EvalCycleStatus.Closed || p.Cycle.Status == EvalCycleStatus.Published ? p.FinalScore : null
                })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", data);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<byte[]?> ExportCycleResults(int cycleId)
    {
        var cycle = await _context.EvalCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cycleId);
        if (cycle == null) return null;

        var participants = await _context.EvalParticipants
            .Where(p => p.CycleId == cycleId)
            .OrderBy(p => p.Employee!.FirstName)
            .Select(p => new
            {
                p.Id,
                p.TemplateId,
                Code = p.Employee!.UniqueId,
                Name = p.Employee.FirstName + " " + (p.Employee.LastName ?? ""),
                p.Employee.JobName,
                p.Employee.DepartmentCode,
                Template = p.Template!.Name,
                p.Status,
                Total = p.Assignments.Count,
                Submitted = p.Assignments.Count(a => a.Status == EvalAssignmentStatus.Submitted),
                p.FinalScore
            })
            .AsNoTracking()
            .ToListAsync();

        var ids = participants.Select(p => p.Id).ToList();
        var responses = await Evaluation360DataLoader.LoadSubmittedResponses(_context, ids);
        var weights = await Evaluation360DataLoader.LoadWeights(_context, participants.Select(p => p.TemplateId).Distinct().ToList());
        var groups = System.Enum.GetValues<EvalRaterType>();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("360 Results");

        var headers = new List<string> { "Code", "Employee", "Job", "Department", "Template", "Status", "Raters", "Submitted" };
        headers.AddRange(groups.Select(g => g + " Avg"));
        headers.Add("Final Score %");
        for (int i = 0; i < headers.Count; i++)
        {
            ws.Cell(1, i + 1).Value = headers[i];
            ws.Cell(1, i + 1).Style.Font.Bold = true;
            ws.Cell(1, i + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        int row = 2;
        foreach (var p in participants)
        {
            var calc = Evaluation360Calculator.Calculate(
                responses.TryGetValue(p.Id, out var list) ? list : new List<EvalScoreResponse>(),
                weights.TryGetValue(p.TemplateId, out var w) ? w : new Dictionary<EvalRaterType, decimal>(),
                cycle.RatingScale);

            int col = 1;
            ws.Cell(row, col++).Value = p.Code ?? "";
            ws.Cell(row, col++).Value = p.Name;
            ws.Cell(row, col++).Value = p.JobName ?? "";
            ws.Cell(row, col++).Value = p.DepartmentCode ?? "";
            ws.Cell(row, col++).Value = p.Template ?? "";
            ws.Cell(row, col++).Value = p.Status.ToString();
            ws.Cell(row, col++).Value = p.Total;
            ws.Cell(row, col++).Value = p.Submitted;
            foreach (var g in groups)
            {
                var avg = calc.Groups.FirstOrDefault(x => x.RaterType == g)?.Average;
                if (avg.HasValue) ws.Cell(row, col).Value = (double)avg.Value;
                col++;
            }
            var final = p.FinalScore ?? calc.FinalPercent;
            if (final.HasValue) ws.Cell(row, col).Value = (double)final.Value;
            row++;
        }

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    // =================================== Report builder ===================================

    private async Task<EvalParticipantReportDto> BuildReport(int participantId, bool employeeView)
    {
        var header = await _context.EvalParticipants
            .Where(x => x.Id == participantId)
            .Select(x => new
            {
                x.Id,
                x.CycleId,
                CycleName = x.Cycle!.Name,
                CycleStatus = x.Cycle.Status,
                x.Cycle.RatingScale,
                x.Cycle.MinRatersToShow,
                x.EmployeeId,
                EmployeeName = x.Employee!.FirstName + " " + (x.Employee.LastName ?? ""),
                EmployeeCode = x.Employee.UniqueId,
                x.Employee.JobName,
                x.TemplateId,
                TemplateName = x.Template!.Name,
                x.FinalScore
            })
            .AsNoTracking()
            .FirstAsync();

        int scale = header.RatingScale;

        var invited = await _context.EvalAssignments
            .Where(a => a.ParticipantId == participantId)
            .GroupBy(a => a.RaterType)
            .Select(g => new { RaterType = g.Key, Count = g.Count() })
            .ToListAsync();

        var weights = (await Evaluation360DataLoader.LoadWeights(_context, new List<int> { header.TemplateId }))
            .TryGetValue(header.TemplateId, out var w) ? w : new Dictionary<EvalRaterType, decimal>();

        var responses = (await Evaluation360DataLoader.LoadSubmittedResponses(_context, new List<int> { participantId }))
            .TryGetValue(participantId, out var r) ? r : new List<EvalScoreResponse>();

        var questions = await _context.EvalTemplateQuestions
            .Where(t => t.TemplateId == header.TemplateId)
            .OrderBy(t => t.Question!.Competency!.SortOrder).ThenBy(t => t.SortOrder)
            .Select(t => new
            {
                t.QuestionId,
                t.Question!.Text,
                t.Question.TextAr,
                t.Question.QuestionType,
                t.Question.CompetencyId,
                CompetencyName = t.Question.Competency!.Name,
                CompetencyNameAr = t.Question.Competency.NameAr
            })
            .AsNoTracking()
            .ToListAsync();

        var calc = Evaluation360Calculator.Calculate(responses, weights, scale);

        // ----------------------------- anonymity mapping -----------------------------
        // Which display group each rater type goes to for this viewer.
        var groupOf = new Dictionary<EvalRaterType, string?>();
        var allTypes = weights.Keys.Union(invited.Select(i => i.RaterType)).Distinct().OrderBy(t => (int)t).ToList();
        foreach (var t in allTypes) groupOf[t] = t.ToString();

        if (employeeView)
        {
            var anonymous = new[] { EvalRaterType.Peer, EvalRaterType.Subordinate };
            var small = anonymous
                .Where(t => allTypes.Contains(t))
                .Where(t => CountResponses(responses, t) < header.MinRatersToShow)
                .ToList();

            if (small.Count > 0)
            {
                int merged = small.Sum(t => CountResponses(responses, t));
                foreach (var t in small)
                    groupOf[t] = merged >= header.MinRatersToShow && small.Count > 1 ? OthersGroup : null; // null = hidden
            }
        }

        var report = new EvalParticipantReportDto
        {
            ParticipantId = header.Id,
            CycleId = header.CycleId,
            CycleName = header.CycleName,
            CycleStatus = header.CycleStatus,
            EmployeeId = header.EmployeeId,
            EmployeeName = header.EmployeeName.Trim(),
            EmployeeCode = header.EmployeeCode,
            JobName = header.JobName,
            TemplateName = header.TemplateName,
            RatingScale = scale,
            IsEmployeeView = employeeView,
            FinalOnScale = calc.FinalOnScale,
            FinalPercent = header.FinalScore ?? calc.FinalPercent,
            InvitedCount = invited.Sum(i => i.Count),
            ResponsesCount = responses.Count
        };

        // ----------------------------------- groups -----------------------------------
        foreach (var display in allTypes.Select(t => groupOf[t]).Where(g => g != null).Distinct())
        {
            var types = allTypes.Where(t => groupOf[t] == display).ToList();
            var groupResponses = responses.Where(x => types.Contains(x.RaterType)).ToList();
            var avg = Evaluation360Calculator.Mean(groupResponses.Select(x => Evaluation360Calculator.RaterAverage(x)));

            report.Groups.Add(new EvalGroupScoreDto
            {
                Group = display!,
                Weight = types.Sum(t => weights.TryGetValue(t, out var tw) ? tw : 0),
                InvitedCount = invited.Where(i => types.Contains(i.RaterType)).Sum(i => i.Count),
                ResponsesCount = groupResponses.Count,
                Average = avg,
                Percent = Evaluation360Calculator.ToPercent(avg, scale)
            });
        }

        var hiddenTypes = allTypes.Where(t => groupOf[t] == null).ToList();
        if (hiddenTypes.Count > 0)
        {
            report.Groups.Add(new EvalGroupScoreDto
            {
                Group = string.Join(" / ", hiddenTypes),
                Weight = hiddenTypes.Sum(t => weights.TryGetValue(t, out var tw) ? tw : 0),
                InvitedCount = invited.Where(i => hiddenTypes.Contains(i.RaterType)).Sum(i => i.Count),
                ResponsesCount = responses.Count(x => hiddenTypes.Contains(x.RaterType)),
                Hidden = true
            });
        }

        // -------------------------------- competencies --------------------------------
        var others = responses.Where(x => x.RaterType != EvalRaterType.Self).ToList();
        var self = responses.Where(x => x.RaterType == EvalRaterType.Self).ToList();

        foreach (var comp in questions.Where(q => q.QuestionType == EvalQuestionType.Rating)
                     .GroupBy(q => new { q.CompetencyId, q.CompetencyName, q.CompetencyNameAr }))
        {
            int compId = comp.Key.CompetencyId;
            bool Filter(EvalScoreAnswer a) => a.CompetencyId == compId;

            var compCalc = Evaluation360Calculator.Calculate(responses, weights, scale, Filter);
            var selfAvg = Evaluation360Calculator.Mean(self.Select(x => Evaluation360Calculator.RaterAverage(x, Filter)));
            var othersAvg = Evaluation360Calculator.Mean(others.Select(x => Evaluation360Calculator.RaterAverage(x, Filter)));

            var dto = new EvalCompetencyScoreDto
            {
                CompetencyId = compId,
                Name = comp.Key.CompetencyName,
                NameAr = comp.Key.CompetencyNameAr,
                SelfAverage = selfAvg,
                OthersAverage = othersAvg,
                Gap = selfAvg.HasValue && othersAvg.HasValue ? Evaluation360Calculator.Round(othersAvg.Value - selfAvg.Value) : null,
                WeightedPercent = compCalc.FinalPercent
            };

            foreach (var display in allTypes.Select(t => groupOf[t]).Where(g => g != null).Distinct())
            {
                var types = allTypes.Where(t => groupOf[t] == display).ToList();
                dto.ByGroup[display!] = Evaluation360Calculator.Mean(
                    responses.Where(x => types.Contains(x.RaterType)).Select(x => Evaluation360Calculator.RaterAverage(x, Filter)));
            }

            report.Competencies.Add(dto);
        }

        // --------------------------------- questions ---------------------------------
        foreach (var q in questions.Where(q => q.QuestionType == EvalQuestionType.Rating))
        {
            var othersScores = others
                .SelectMany(x => x.Answers.Where(a => a.QuestionId == q.QuestionId && a.Score.HasValue))
                .Select(a => (decimal?)a.Score!.Value)
                .ToList();
            var selfScore = self
                .SelectMany(x => x.Answers.Where(a => a.QuestionId == q.QuestionId && a.Score.HasValue))
                .Select(a => (decimal?)a.Score!.Value)
                .FirstOrDefault();

            report.Questions.Add(new EvalQuestionScoreDto
            {
                QuestionId = q.QuestionId,
                CompetencyName = q.CompetencyName,
                Text = q.Text,
                TextAr = q.TextAr,
                OthersAverage = Evaluation360Calculator.Mean(othersScores),
                SelfScore = selfScore,
                ResponsesCount = othersScores.Count
            });
        }

        var rated = report.Questions.Where(q => q.OthersAverage.HasValue).ToList();
        report.Strengths = rated.OrderByDescending(q => q.OthersAverage).Take(3).ToList();
        report.DevelopmentAreas = rated.OrderBy(q => q.OthersAverage)
            .Where(q => !report.Strengths.Contains(q) || rated.Count <= 3)
            .Take(3).ToList();

        // --------------------------------- comments ---------------------------------
        var comments = await _context.EvalAnswers
            .Where(a => a.Assignment!.ParticipantId == participantId
                        && a.Assignment.Status == EvalAssignmentStatus.Submitted
                        && a.Comment != null && a.Comment != "")
            .Select(a => new { a.Assignment!.RaterType, Question = a.Question!.Text, Text = a.Comment! })
            .AsNoTracking()
            .ToListAsync();

        var overall = await _context.EvalAssignments
            .Where(a => a.ParticipantId == participantId
                        && a.Status == EvalAssignmentStatus.Submitted
                        && a.OverallComment != null && a.OverallComment != "")
            .Select(a => new { a.RaterType, Text = a.OverallComment! })
            .AsNoTracking()
            .ToListAsync();

        report.Comments = comments
            .Select(c => new EvalCommentDto { Group = DisplayGroup(groupOf, c.RaterType), Question = c.Question, Text = c.Text })
            .Concat(overall.Select(c => new EvalCommentDto { Group = DisplayGroup(groupOf, c.RaterType), Question = null, Text = c.Text }))
            // stable order that does not reveal who wrote what
            .OrderBy(c => c.Question ?? "~").ThenBy(c => c.Group).ThenBy(c => c.Text)
            .ToList();

        return report;
    }

    private static int CountResponses(List<EvalScoreResponse> responses, EvalRaterType type) =>
        responses.Count(r => r.RaterType == type);

    private static string? DisplayGroup(Dictionary<EvalRaterType, string?> map, EvalRaterType type) =>
        map.TryGetValue(type, out var g) ? g : type.ToString();
}
