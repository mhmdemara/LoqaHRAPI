using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.Integration;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Integration
{
    /// <summary>
    /// The request types sent to D365 by the outbox, and the helper that queues one.
    /// </summary>
    public static class ErpOutboxQueue
    {
        /// <summary>An asset whose values were corrected in LoqaHR (AssetModel.NeedsErpUpdate); EntityId = asset id.</summary>
        public const string Assets = WorkFlowTypeName.Assets;

        /// <summary>Workflow target entities that are sent to D365 when finally approved.</summary>
        public static readonly IReadOnlyList<string> Entities = new[]
        {
            WorkFlowTypeName.LeaveRequests,
            WorkFlowTypeName.LoanRequests,
            WorkFlowTypeName.ResignationRequests,
            WorkFlowTypeName.BankInstallationRequests,
            WorkFlowTypeName.ClearanceRequests,
            WorkFlowTypeName.TravelRequests,
            Assets,
        };

        public static bool IsSupported(string? targetEntity) =>
            targetEntity != null && Entities.Contains(targetEntity, StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Adds the record to the outbox (no save: it goes with the caller's SaveChanges, so the approval
        /// and the outbox row are written together). A record already queued is not added twice;
        /// a failed / skipped one is put back in the queue. With <paramref name="resendIfSent"/> (an asset edited again)
        /// a row that was already sent is queued again too.
        /// </summary>
        public static async Task EnqueueAsync(AppDbContext db, string targetEntity, int entityId, int tenantId, bool resendIfSent = false)
        {
            var local = db.ErpOutbox.Local.FirstOrDefault(x => x.TargetEntity == targetEntity && x.EntityId == entityId && x.TenantId == tenantId);
            var row = local ?? await db.ErpOutbox.IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.TargetEntity == targetEntity && x.EntityId == entityId);

            if (row == null)
            {
                db.ErpOutbox.Add(new ErpOutboxModel
                {
                    TenantId = tenantId,
                    TargetEntity = targetEntity,
                    EntityId = entityId,
                    Status = ErpOutboxStatus.Pending,
                    NextAttemptAt = DateTime.UtcNow,
                });
                return;
            }

            if (row.Status is ErpOutboxStatus.Failed or ErpOutboxStatus.Skipped || (resendIfSent && row.Status == ErpOutboxStatus.Sent))
            {
                row.Status = ErpOutboxStatus.Pending;
                row.Attempts = 0;
                row.NextAttemptAt = DateTime.UtcNow;
            }
        }
    }

    /// <summary>
    /// Queues approved leave / loan / resignation / bank installation / clearance / travel requests for D365.
    /// Runs inside the approval's unit of work (see IWorkflowDecisionHandler), so it only adds rows.
    /// Assets are not sent on approval: they are queued by AssetService when their values are edited.
    /// </summary>
    public class ErpOutboxDecisionHandler : IWorkflowDecisionHandler
    {
        private readonly AppDbContext _db;

        public ErpOutboxDecisionHandler(AppDbContext db) => _db = db;

        public bool Handles(string targetEntity) =>
            ErpOutboxQueue.IsSupported(targetEntity) && !string.Equals(targetEntity, ErpOutboxQueue.Assets, StringComparison.OrdinalIgnoreCase);

        public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
        {
            if (status != RequestStatus.Approved) return;
            var entry = WorkflowEntityRegistry.Find(targetEntity);
            if (entry == null) return;
            if (await _db.FindAsync(entry.ModelType, entityId) is not BaseTenant entity) return;
            await ErpOutboxQueue.EnqueueAsync(_db, entry.Name, entityId, entity.TenantId);
        }
    }
}
