using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Assets;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Integration;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Asset
{
    /// <summary>
    /// Assets in the approvals inbox (workflow "Assets": a new asset, or a change of its branch).
    /// The decision itself is written on the asset by WorkflowEntityRegistry (WorkflowStatus / ApprovedBy / ApprovedOn);
    /// nothing is sent to D365 on approval (edits are sent by the outbox when they are saved).
    /// </summary>
    public class AssetWorkflow : IWorkflowDecisionHandler, IWorkflowRequestDetailsProvider
    {
        private readonly AppDbContext _db;

        public AssetWorkflow(AppDbContext db) => _db = db;

        public bool Handles(string targetEntity) => string.Equals(targetEntity, ErpOutboxQueue.Assets, StringComparison.OrdinalIgnoreCase);

        public Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId) => Task.CompletedTask;

        public async Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId)
        {
            var a = await _db.AssetModel.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == entityId);
            if (a == null) return null;
            var requesterId = a.WorkflowRequesterId ?? a.UserId ?? 0;
            var name = (await _db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == requesterId)
                .Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "").Trim();

            var what = a.WorkflowReason == AssetWorkflowReason.BranchChanged ? "Asset branch change" : "New asset";
            var lines = new List<string> { $"Asset {a.AssetId} {a.AssetName}" };
            if (a.WorkflowReason == AssetWorkflowReason.BranchChanged)
                lines.Add($"Branch: {(string.IsNullOrWhiteSpace(a.PreviousBranchCode) ? "—" : a.PreviousBranchCode)} → {a.BranchCode}");
            else if (!string.IsNullOrWhiteSpace(a.BranchCode))
                lines.Add($"Branch {a.BranchCode}");
            void Add(string label, string? v) { if (!string.IsNullOrWhiteSpace(v)) lines.Add($"{label} {v}"); }
            Add("Group", a.AssetGroup);
            Add("Type", a.AssetType);
            Add("Location", a.Location);
            Add("Serial", a.SerialNum);
            Add("Responsible", string.IsNullOrWhiteSpace(a.WorkerName) ? a.WorkerCode : $"{a.WorkerName} ({a.WorkerCode})");
            lines.Add($"Acquired {a.AcquisitionDate:yyyy-MM-dd}");

            return new RequestDataDTO
            {
                Status = (a.WorkflowStatus ?? RequestStatus.Pending).ToString(),
                TransDate = a.WorkflowStartedAt ?? a.CreatedAt,
                RequestType = what,
                Title = $"{what}: {a.AssetId} {a.AssetName}" + (name.Length > 0 ? $" — {name}" : ""),
                UserName = name,
                RequestInfo = string.Join(Environment.NewLine, lines),
            };
        }
    }
}
