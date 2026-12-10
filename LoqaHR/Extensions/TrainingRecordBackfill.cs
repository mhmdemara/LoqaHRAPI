using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Learning;
using Microsoft.EntityFrameworkCore;

namespace LoqaHRAPI.Extensions
{
    /// <summary>
    /// One-time: training requests approved before the learning record existed get their record line
    /// (external training). Requests that already have one are skipped, so it does nothing once done.
    /// </summary>
    public class TrainingRecordBackfill : IHostedService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<TrainingRecordBackfill> _logger;

        public TrainingRecordBackfill(IServiceScopeFactory scopes, ILogger<TrainingRecordBackfill> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

        public async Task StartAsync(CancellationToken ct)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var total = 0;
                for (var round = 0; round < 200; round++)
                {
                    var rows = await db.TrainingRequest!.IgnoreQueryFilters().AsNoTracking()
                        .Where(r => r.Status == RequestStatus.Approved && !db.LearningRecords.IgnoreQueryFilters().Any(x => x.TrainingRequestId == r.Id))
                        .OrderBy(r => r.Id).Take(500).ToListAsync(ct);
                    if (rows.Count == 0) break;
                    foreach (var r in rows)
                        db.LearningRecords.Add(new LearningRecordModel
                        {
                            UserId = r.UserId, Type = LearningRecordType.ExternalTraining, Source = LearningRecordSource.TrainingRequest,
                            Title = string.IsNullOrWhiteSpace(r.CourseName) ? "Training" : r.CourseName.Trim(), TrainingRequestId = r.Id,
                            Provider = r.TrainerName, CompletedOn = r.TransDate.Date, Notes = r.Comments, TenantId = r.TenantId, CreatedBy = r.ApprovedBy,
                        });
                    await db.SaveChangesAsync(ct);
                    db.ChangeTracker.Clear();
                    total += rows.Count;
                }
                if (total > 0) _logger.LogInformation("Added {Count} approved training requests to the learning record", total);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Adding approved training requests to the learning record failed");
            }
        }
    }
}
