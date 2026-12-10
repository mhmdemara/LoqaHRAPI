using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Performance;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Learning
{
    /// <summary>
    /// Training enrollment requests in the approvals inbox, and what their decision does (the status itself is
    /// written by the workflow registry): the employee is told the result.
    /// </summary>
    public class LearningWorkflow : IWorkflowDecisionHandler, IWorkflowRequestDetailsProvider
    {
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;

        public LearningWorkflow(AppDbContext db, PerformanceCore core)
        {
            _db = db;
            _core = core;
        }

        public bool Handles(string targetEntity) => targetEntity == WorkFlowTypeName.TrainingEnrollments;

        public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
        {
            if (status is not (RequestStatus.Approved or RequestStatus.Rejected)) return;
            var e = await _db.Enrollments.IgnoreQueryFilters().Include(x => x.Course).Include(x => x.Session).FirstOrDefaultAsync(x => x.Id == entityId);
            if (e == null) return;
            var when = e.Session != null ? $" ({e.Session.StartDate:yyyy-MM-dd})" : "";
            if (status == RequestStatus.Approved)
                await _core.NotifyAsync(e.UserId, $"تمت الموافقة على تسجيلك في دورة {e.Course!.Title}{when}", $"Your enrollment in {e.Course.Title}{when} is approved");
            else
                await _core.NotifyAsync(e.UserId, $"رُفض طلب تسجيلك في دورة {e.Course!.Title}", $"Your enrollment request for {e.Course.Title} was rejected");
        }

        public async Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId)
        {
            var e = await _db.Enrollments.IgnoreQueryFilters().AsNoTracking().Include(x => x.Course).Include(x => x.Session).FirstOrDefaultAsync(x => x.Id == entityId);
            if (e == null) return null;
            var name = (await _db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == e.UserId)
                .Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "").Trim();
            var c = e.Course!;
            var lines = new List<string>
            {
                $"Employee {name}",
                $"Course {c.Code} {c.Title} ({c.Delivery}, {c.DurationHours:0.#} h)",
            };
            if (e.Session != null)
            {
                lines.Add($"Session {e.Session.StartDate:yyyy-MM-dd} to {e.Session.EndDate:yyyy-MM-dd}" + (string.IsNullOrEmpty(e.Session.Location) ? "" : $" · {e.Session.Location}"));
                var enrolled = await _db.Enrollments.IgnoreQueryFilters().CountAsync(x => x.SessionId == e.SessionId && x.Status == EnrollmentStatus.Enrolled);
                if (e.Session.Capacity > 0) lines.Add($"Seats {enrolled} / {e.Session.Capacity}");
            }
            if (c.Cost > 0) lines.Add($"Cost {c.Cost:#,0.##}");
            if (e.IdpItemId.HasValue) lines.Add("From the development plan");
            if (!string.IsNullOrWhiteSpace(e.Reason)) lines.Add($"Reason {e.Reason}");
            return new RequestDataDTO
            {
                Status = e.Status == EnrollmentStatus.PendingApproval ? "Pending" : e.Status.ToString(),
                TransDate = e.CreatedAt,
                RequestType = "Training enrollment",
                Title = $"Training: {c.Title} — {name}",
                UserName = name,
                RequestInfo = string.Join(Environment.NewLine, lines),
            };
        }
    }

    /// <summary>An approved (external) training request goes into the employee's learning record.</summary>
    public class TrainingRequestRecordHandler : IWorkflowDecisionHandler
    {
        private readonly AppDbContext _db;

        public TrainingRequestRecordHandler(AppDbContext db) => _db = db;

        public bool Handles(string targetEntity) => targetEntity == WorkFlowTypeName.TrainingRequests;

        public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
        {
            if (status != RequestStatus.Approved) return;
            var r = await _db.TrainingRequest!.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == entityId);
            if (r == null || await _db.LearningRecords.IgnoreQueryFilters().AnyAsync(x => x.TrainingRequestId == entityId)) return;
            _db.LearningRecords.Add(new LearningRecordModel
            {
                UserId = r.UserId,
                Type = LearningRecordType.ExternalTraining,
                Source = LearningRecordSource.TrainingRequest,
                Title = string.IsNullOrWhiteSpace(r.CourseName) ? "Training" : r.CourseName.Trim(),
                TrainingRequestId = r.Id,
                Provider = r.TrainerName,
                CompletedOn = r.TransDate.Date,
                Notes = r.Comments,
                TenantId = r.TenantId,
                CreatedBy = actionByUserId,
            });
        }
    }
}
