using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Dtos.Workflow;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Services.Settings;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Workflow
{
    /// <summary>
    /// Approval time limits (SLA): escalation of overdue steps and approval-time analytics.
    ///
    /// A pending step gets DueAt when it starts (WorkflowStep.SlaHours, else the company setting Workflow.DefaultSlaHours).
    /// When DueAt passes:
    ///   - step with EscalateToManager and a person as approver: the step moves to that person's manager
    ///     (EscalatedFromUserId keeps who had it) with a new DueAt; at most Workflow.MaxEscalations times (company setting, 2);
    ///   - otherwise (role step, no manager, limit reached): it is flagged overdue once and the approver is reminded.
    /// </summary>
    public interface IWorkflowSlaService
    {
        /// <summary>Current company. Returns (escalated, flagged).</summary>
        Task<(int Escalated, int Flagged)> EscalateOverdueAsync();

        Task<ResponseDTO> GetAnalytics(string? from, string? to, string? targetEntity);
    }

    public class WorkflowSlaService : IWorkflowSlaService
    {
        private readonly AppDbContext _db;
        private readonly IPushNotification _push;
        private readonly ITenantSettings _settings;
        private readonly WorkflowEmailNotifier? _emails;
        private readonly ILogger<WorkflowSlaService>? _logger;

        public WorkflowSlaService(AppDbContext db, IPushNotification push, ITenantSettings settings,
            WorkflowEmailNotifier? emails = null, ILogger<WorkflowSlaService>? logger = null)
        {
            _db = db;
            _push = push;
            _settings = settings;
            _emails = emails;
            _logger = logger;
        }

        private int DefaultSlaHours => _settings.Current.Int(TenantSettingsCatalog.Keys.DefaultSlaHours);
        private int MaxEscalations => _settings.Current.Int(TenantSettingsCatalog.Keys.MaxEscalations);

        // ================================================================== escalation

        public async Task<(int Escalated, int Flagged)> EscalateOverdueAsync()
        {
            var now = DateTime.UtcNow;
            var due = await _db.WorkflowStepInstances
                .Include(s => s.Step)
                .Include(s => s.WorkflowInstance)
                .Where(s => s.Status == WorkflowState.PendingApproval
                            && s.DueAt != null && s.DueAt <= now
                            && (s.EscalatedAt == null || s.EscalatedAt < s.DueAt)
                            && (s.WorkflowInstance.Status == WorkflowState.PendingApproval || s.WorkflowInstance.Status == WorkflowState.Submitted))
                .OrderBy(s => s.DueAt)
                .Take(500)
                .ToListAsync();
            if (due.Count == 0) return (0, 0);

            var userIds = due.SelectMany(s => new[] { s.AssignedToUserId ?? 0, s.RequesterUserId }).Where(i => i > 0).Distinct().ToList();
            var users = await _db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, u.ParentId, Name = u.FirstName + " " + u.LastName })
                .ToDictionaryAsync(u => u.Id);
            var managerIds = users.Values.Where(u => u.ParentId.HasValue).Select(u => u.ParentId!.Value).Distinct().ToList();
            var activeManagers = await _db.Users.AsNoTracking()
                .Where(u => managerIds.Contains(u.Id) && u.Status == UserStatus.Active)
                .Select(u => u.Id).ToListAsync();

            var notices = new List<(int UserId, string Message)>();
            var emailTo = new List<(int UserId, string Request, string Requester)>();
            int escalated = 0, flagged = 0;

            foreach (var s in due)
            {
                var display = WorkflowEntityRegistry.DisplayName(s.WorkflowInstance.TargetEntity);
                var requester = users.TryGetValue(s.RequesterUserId, out var r) ? r.Name.Trim() : "";
                int? manager = s.AssignedToUserId.HasValue && users.TryGetValue(s.AssignedToUserId.Value, out var a) ? a.ParentId : null;

                var canMove = s.Step.EscalateToManager
                              && s.AssignedToUserId.HasValue
                              && s.EscalationCount < MaxEscalations
                              && manager.HasValue
                              && activeManagers.Contains(manager.Value)
                              && manager != s.RequesterUserId
                              && manager != s.AssignedToUserId;

                if (canMove)
                {
                    var from = s.AssignedToUserId!.Value;
                    s.EscalatedFromUserId = from;
                    s.AssignedToUserId = manager;
                    s.EscalationCount++;
                    s.EscalatedAt = now;
                    var hours = s.Step.SlaHours ?? DefaultSlaHours;
                    s.DueAt = hours > 0 ? now.AddHours(hours) : null;
                    s.Comment = Trim300($"Escalated (no action in time) from user {from}" + (string.IsNullOrEmpty(s.Comment) ? "" : " | " + s.Comment));
                    notices.Add((manager!.Value, $"{display} from {requester} was escalated to you (no action in time)."));
                    notices.Add((from, $"{display} from {requester} was escalated to your manager (no action in time)."));
                    emailTo.Add((manager.Value, display, requester));
                    escalated++;
                }
                else
                {
                    s.EscalatedAt = now; // flagged once for this deadline
                    if (s.AssignedToUserId.HasValue)
                        notices.Add((s.AssignedToUserId.Value, $"{display} from {requester} is past its time limit and waiting for your approval."));
                    flagged++;
                }
            }
            await _db.SaveChangesAsync();

            foreach (var (userId, message) in notices)
            {
                try { await _push.SendPushToUser(userId, message, "Workflow Approval", NotiTypeEnum.Workflow); }
                catch (Exception ex) { _logger?.LogWarning(ex, "Escalation push to {User} failed", userId); }
            }
            if (_emails != null)
            {
                foreach (var g in emailTo.GroupBy(e => (e.Request, e.Requester)))
                {
                    try { await _emails.ApprovalNeededAsync(g.Select(x => x.UserId).Distinct(), g.Key.Request, g.Key.Requester); }
                    catch (Exception ex) { _logger?.LogWarning(ex, "Escalation e-mail failed"); }
                }
            }
            return (escalated, flagged);
        }

        // ================================================================== analytics

        public async Task<ResponseDTO> GetAnalytics(string? from, string? to, string? targetEntity)
        {
            var toDay = ParseDay(to) ?? DateTime.UtcNow.Date;
            var fromDay = ParseDay(from) ?? toDay.AddDays(-29);
            if (fromDay > toDay) return ResponseDTO.Error("The start date must be before the end date");
            if ((toDay - fromDay).TotalDays > 366) return ResponseDTO.Error("Choose at most one year");
            var toExclusive = toDay.AddDays(1);
            var now = DateTime.UtcNow;

            var instances = _db.WorkflowInstances.AsNoTracking().Where(i => i.CreatedAt >= fromDay && i.CreatedAt < toExclusive);
            if (!string.IsNullOrWhiteSpace(targetEntity)) instances = instances.Where(i => i.TargetEntity == targetEntity);

            var inst = await instances.Select(i => new { i.Id, i.TargetEntity, i.Status, i.CreatedAt }).ToListAsync();
            var instIds = inst.Select(i => i.Id).ToList();

            var steps = await _db.WorkflowStepInstances.AsNoTracking()
                .Where(s => instIds.Contains(s.WorkflowInstanceId)
                            && (s.Status == WorkflowState.Approved || s.Status == WorkflowState.Rejected || s.Status == WorkflowState.PendingApproval))
                .Select(s => new
                {
                    s.Id, s.WorkflowInstanceId, s.Status, s.CreatedAt, s.ActionDate, s.DueAt, s.AssignedToUserId, s.AssignedRole,
                    s.ActionByUserId, s.EscalationCount, s.EscalatedFromUserId, s.RequesterUserId,
                })
                .ToListAsync();

            // overdue now: any pending step past its time, whatever the period
            var overdueQ = _db.WorkflowStepInstances.AsNoTracking()
                .Where(s => s.Status == WorkflowState.PendingApproval && s.DueAt != null && s.DueAt < now
                            && (s.WorkflowInstance.Status == WorkflowState.PendingApproval || s.WorkflowInstance.Status == WorkflowState.Submitted));
            if (!string.IsNullOrWhiteSpace(targetEntity)) overdueQ = overdueQ.Where(s => s.WorkflowInstance.TargetEntity == targetEntity);
            var overdue = await overdueQ
                .OrderBy(s => s.DueAt)
                .Take(300)
                .Select(s => new
                {
                    s.Id, s.WorkflowInstanceId, s.WorkflowInstance.TargetEntity, s.WorkflowInstance.TargetEntityId,
                    s.CreatedAt, DueAt = s.DueAt!.Value, s.AssignedToUserId, s.AssignedRole, s.RequesterUserId,
                    s.EscalationCount, s.EscalatedFromUserId,
                })
                .ToListAsync();

            var pendingNow = await _db.WorkflowStepInstances.AsNoTracking()
                .Where(s => s.Status == WorkflowState.PendingApproval && s.AssignedToUserId != null
                            && (s.WorkflowInstance.Status == WorkflowState.PendingApproval || s.WorkflowInstance.Status == WorkflowState.Submitted))
                .GroupBy(s => s.AssignedToUserId!.Value)
                .Select(g => new { UserId = g.Key, Count = g.Count(), Overdue = g.Count(x => x.DueAt != null && x.DueAt < now) })
                .ToDictionaryAsync(x => x.UserId);

            var nameIds = steps.Select(s => s.ActionByUserId ?? 0)
                .Concat(overdue.SelectMany(o => new[] { o.AssignedToUserId ?? 0, o.RequesterUserId, o.EscalatedFromUserId ?? 0 }))
                .Concat(pendingNow.Keys)
                .Where(i => i > 0).Distinct().ToList();
            var names = await _db.Users.AsNoTracking().Where(u => nameIds.Contains(u.Id))
                .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName })
                .ToDictionaryAsync(u => u.Id, u => u.Name.Trim());
            string? Name(int? id) => id.HasValue && names.TryGetValue(id.Value, out var n) ? n : null;

            // decided steps: hours on the step, in time or not
            var decided = steps.Where(s => s.Status != WorkflowState.PendingApproval && s.ActionDate.HasValue)
                .Select(s => new
                {
                    s.WorkflowInstanceId,
                    s.ActionByUserId,
                    Hours = Math.Max(0, (s.ActionDate!.Value - s.CreatedAt).TotalHours),
                    OnTime = s.DueAt.HasValue ? s.ActionDate <= s.DueAt : (bool?)null,
                    s.ActionDate,
                })
                .ToList();

            // decided requests: hours from submission to the last decision
            var instById = inst.ToDictionary(i => i.Id);
            var finals = decided.GroupBy(d => d.WorkflowInstanceId)
                .Where(g => instById.TryGetValue(g.Key, out var i) && (i.Status == WorkflowState.Approved || i.Status == WorkflowState.Completed || i.Status == WorkflowState.Rejected))
                .ToDictionary(g => g.Key, g => Math.Max(0, (g.Max(x => x.ActionDate!.Value) - instById[g.Key].CreatedAt).TotalHours));

            var escalationsByInst = steps.Where(s => s.EscalationCount > 0).GroupBy(s => s.WorkflowInstanceId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.EscalationCount));

            var result = new WorkflowAnalyticsDto
            {
                From = fromDay,
                To = toDay,
                Requests = inst.Count,
                Approved = inst.Count(i => i.Status == WorkflowState.Approved || i.Status == WorkflowState.Completed),
                Rejected = inst.Count(i => i.Status == WorkflowState.Rejected),
                Pending = inst.Count(i => i.Status == WorkflowState.PendingApproval || i.Status == WorkflowState.Submitted),
                Cancelled = inst.Count(i => i.Status == WorkflowState.Canceled),
                AvgHoursToDecision = Avg(finals.Values),
                AvgHoursPerStep = Avg(decided.Select(d => d.Hours)),
                OnTimePercent = Percent(decided.Where(d => d.OnTime.HasValue).Select(d => d.OnTime!.Value)),
                OverdueNow = overdue.Count,
                Escalations = escalationsByInst.Values.Sum(),
            };

            foreach (var g in inst.GroupBy(i => i.TargetEntity).OrderByDescending(g => g.Count()))
            {
                var ids = g.Select(i => i.Id).ToHashSet();
                var typeFinals = finals.Where(f => ids.Contains(f.Key)).Select(f => f.Value).OrderBy(v => v).ToList();
                result.ByType.Add(new WorkflowTypeStatsDto
                {
                    TargetEntity = g.Key,
                    DisplayName = WorkflowEntityRegistry.DisplayName(g.Key),
                    Requests = g.Count(),
                    Approved = g.Count(i => i.Status == WorkflowState.Approved || i.Status == WorkflowState.Completed),
                    Rejected = g.Count(i => i.Status == WorkflowState.Rejected),
                    Pending = g.Count(i => i.Status == WorkflowState.PendingApproval || i.Status == WorkflowState.Submitted),
                    AvgHoursToDecision = Avg(typeFinals),
                    MedianHoursToDecision = typeFinals.Count == 0 ? null : Math.Round(typeFinals[typeFinals.Count / 2], 1),
                    OnTimePercent = Percent(decided.Where(d => ids.Contains(d.WorkflowInstanceId) && d.OnTime.HasValue).Select(d => d.OnTime!.Value)),
                    OverdueNow = overdue.Count(o => o.TargetEntity == g.Key),
                    Escalations = escalationsByInst.Where(e => ids.Contains(e.Key)).Sum(e => e.Value),
                });
            }

            result.Approvers = decided.Where(d => d.ActionByUserId.HasValue)
                .GroupBy(d => d.ActionByUserId!.Value)
                .Select(g => new ApproverStatsDto
                {
                    UserId = g.Key,
                    Name = Name(g.Key),
                    Decided = g.Count(),
                    AvgHours = Avg(g.Select(x => x.Hours)),
                    OnTimePercent = Percent(g.Where(x => x.OnTime.HasValue).Select(x => x.OnTime!.Value)),
                    PendingNow = pendingNow.TryGetValue(g.Key, out var p) ? p.Count : 0,
                    OverdueNow = pendingNow.TryGetValue(g.Key, out var p2) ? p2.Overdue : 0,
                })
                .Concat(pendingNow.Where(p => !decided.Any(d => d.ActionByUserId == p.Key) && p.Value.Overdue > 0)
                    .Select(p => new ApproverStatsDto { UserId = p.Key, Name = Name(p.Key), PendingNow = p.Value.Count, OverdueNow = p.Value.Overdue }))
                .OrderByDescending(a => a.OverdueNow).ThenByDescending(a => a.AvgHours ?? 0)
                .Take(25)
                .ToList();

            result.Overdue = overdue.Select(o => new OverdueStepDto
            {
                StepInstanceId = o.Id,
                WorkflowInstanceId = o.WorkflowInstanceId,
                TargetEntity = o.TargetEntity,
                DisplayName = WorkflowEntityRegistry.DisplayName(o.TargetEntity),
                TargetEntityId = o.TargetEntityId,
                RequesterName = Name(o.RequesterUserId),
                AssignedTo = Name(o.AssignedToUserId) ?? o.AssignedRole,
                WaitingSince = o.CreatedAt,
                DueAt = o.DueAt,
                HoursOverdue = Math.Round((now - o.DueAt).TotalHours, 1),
                EscalationCount = o.EscalationCount,
                EscalatedFrom = Name(o.EscalatedFromUserId),
            }).ToList();

            return ResponseDTO.Succeeded("Done", result);
        }

        // ================================================================== helpers

        private static DateTime? ParseDay(string? value) =>
            DateTime.TryParseExact(value?.Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var d) ? d.Date : null;

        private static double? Avg(IEnumerable<double> values)
        {
            var list = values.ToList();
            return list.Count == 0 ? null : Math.Round(list.Average(), 1);
        }

        private static double? Percent(IEnumerable<bool> values)
        {
            var list = values.ToList();
            return list.Count == 0 ? null : Math.Round(100.0 * list.Count(v => v) / list.Count, 1);
        }

        private static string? Trim300(string? s) => s == null ? null : s.Length <= 300 ? s : s.Substring(0, 300);
    }
}
