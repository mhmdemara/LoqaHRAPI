using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Jobs
{
    /// <summary>
    /// Keeps the schedules of employees on shift rotations generated ahead (company setting Attendance.RotationHorizonDays).
    /// Seeded as the recurring job "shift-rotations" (daily).
    /// </summary>
    [JobName("attendance.rotation-extend")]
    public class RotationExtendPayload
    {
    }

    public class RotationExtendJob : IJobHandler<RotationExtendPayload>
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;

        public RotationExtendJob(AppDbContext db, IServiceProvider services)
        {
            _db = db;
            _services = services;
        }

        public async Task HandleAsync(RotationExtendPayload payload, JobContext context, CancellationToken ct)
        {
            var tenants = await _db.ShiftAssignments.IgnoreQueryFilters()
                .Where(a => a.IsActive)
                .Select(a => a.TenantId).Distinct().ToListAsync(ct);
            var extended = 0;
            foreach (var tenant in tenants)
            {
                await TenantScope.RunAsync(_services, tenant, async sp =>
                {
                    extended += await sp.GetRequiredService<IShiftRotationService>().ExtendAllAsync();
                });
            }
            context.Result = new { companies = tenants.Count, extended };
        }
    }

    /// <summary>
    /// Escalates approval steps past their time limit (WorkflowStepInstance.DueAt).
    /// Seeded as the recurring job "workflow-sla" (every 30 minutes).
    /// </summary>
    [JobName("workflow.sla-escalation")]
    public class WorkflowSlaPayload
    {
    }

    public class WorkflowSlaJob : IJobHandler<WorkflowSlaPayload>
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;

        public WorkflowSlaJob(AppDbContext db, IServiceProvider services)
        {
            _db = db;
            _services = services;
        }

        public async Task HandleAsync(WorkflowSlaPayload payload, JobContext context, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var tenants = await _db.WorkflowStepInstances.IgnoreQueryFilters()
                .Where(s => s.Status == WorkflowState.PendingApproval && s.DueAt != null && s.DueAt <= now
                            && (s.EscalatedAt == null || s.EscalatedAt < s.DueAt))
                .Select(s => s.TenantId).Distinct().ToListAsync(ct);
            int escalated = 0, flagged = 0;
            foreach (var tenant in tenants)
            {
                await TenantScope.RunAsync(_services, tenant, async sp =>
                {
                    var (e, f) = await sp.GetRequiredService<IWorkflowSlaService>().EscalateOverdueAsync();
                    escalated += e;
                    flagged += f;
                });
            }
            context.Result = new { companies = tenants.Count, escalated, flagged };
        }
    }
}
