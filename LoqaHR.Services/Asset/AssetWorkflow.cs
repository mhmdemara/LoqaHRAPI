using System.Text.Json;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Integration;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Asset
{
    /// <summary>
    /// Asset change requests in the approvals inbox, and what the final approval does:
    /// the approved values are copied to the asset (never the asset number) and the change is queued for D365.
    /// Runs inside the approval's unit of work: adds / modifies only, the engine saves.
    /// </summary>
    public class AssetWorkflow : IWorkflowDecisionHandler, IWorkflowRequestDetailsProvider
    {
        private readonly AppDbContext _db;

        public AssetWorkflow(AppDbContext db) => _db = db;

        public bool Handles(string targetEntity) => string.Equals(targetEntity, ErpOutboxQueue.AssetChangeRequests, StringComparison.OrdinalIgnoreCase);

        public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
        {
            if (status != RequestStatus.Approved) return;
            var r = await _db.AssetChangeRequests.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == entityId);
            if (r == null || r.AppliedAt != null) return;
            var asset = await _db.AssetModel.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == r.AssetModelId && x.TenantId == r.TenantId);
            if (asset == null) return;

            AssetService.Apply(r, asset);
            if (!string.IsNullOrWhiteSpace(r.WorkerCode))
            {
                var user = await _db.Users.IgnoreQueryFilters()
                    .Where(u => u.TenantId == r.TenantId && u.UniqueId == r.WorkerCode)
                    .Select(u => new { u.Id, Name = (u.FirstName + " " + u.LastName).Trim() })
                    .FirstOrDefaultAsync();
                if (user != null)
                {
                    asset.UserId = user.Id;
                    asset.WorkerName = user.Name;
                }
            }
            asset.LastChangeRequestId = r.Id;
            r.AppliedAt = DateTime.UtcNow;
            await ErpOutboxQueue.EnqueueAsync(_db, ErpOutboxQueue.AssetChangeRequests, r.Id, r.TenantId);
        }

        public async Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId)
        {
            var r = await _db.AssetChangeRequests.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == entityId);
            if (r == null) return null;
            var name = (await _db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == r.UserId)
                .Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "").Trim();
            var lines = new List<string> { r.IsNewAsset ? $"New asset {r.AssetId}" : $"Asset {r.AssetId}" };
            lines.AddRange(AssetService.Diff(r).Select(c => $"{c.Field}: {c.From} → {c.To}"));
            if (!string.IsNullOrWhiteSpace(r.Reason)) lines.Add($"Reason {r.Reason}");
            return new RequestDataDTO
            {
                Status = r.Status.ToString(),
                TransDate = r.CreatedAt,
                RequestType = r.IsNewAsset ? "New asset" : "Asset change",
                Title = $"{(r.IsNewAsset ? "New asset" : "Asset change")}: {r.AssetId} {r.AssetName} — {name}",
                UserName = name,
                RequestInfo = string.Join(Environment.NewLine, lines),
            };
        }
    }
}
