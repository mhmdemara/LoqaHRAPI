using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.BackgroundJobs;
using LoqaHR.Dtos.BackgroundJobs;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.BackgroundJobs
{
    /// <summary>Follow up and manage background jobs (platform admin screen).</summary>
    public interface IBackgroundJobAdminService
    {
        Task<ResponseDTO> GetJobsAsync(BackgroundJobFilterDto filter);
        Task<ResponseDTO> GetJobAsync(Guid id);
        Task<ResponseDTO> GetStatsAsync();
        Task<ResponseDTO> CreateJobAsync(CreateBackgroundJobDto dto);
        Task<ResponseDTO> RetryAsync(Guid id);
        Task<ResponseDTO> RetryDeadLettersAsync(string? jobType);
        Task<ResponseDTO> CancelAsync(Guid id);
        Task<ResponseDTO> DeleteJobAsync(Guid id);

        Task<ResponseDTO> GetRecurringAsync();
        Task<ResponseDTO> CreateRecurringAsync(CreateRecurringJobDto dto);
        Task<ResponseDTO> UpdateRecurringAsync(UpdateRecurringJobDto dto);
        Task<ResponseDTO> DeleteRecurringAsync(int id);
        Task<ResponseDTO> TriggerRecurringAsync(int id);
    }

    public class BackgroundJobAdminService : IBackgroundJobAdminService
    {
        private const string Ok = "Done";

        private readonly AppDbContext _db;
        private readonly IBackgroundJobQueue _queue;
        private readonly JobRegistry _registry;
        private readonly JobSignal _signal;

        public BackgroundJobAdminService(AppDbContext db, IBackgroundJobQueue queue, JobRegistry registry, JobSignal signal)
        {
            _db = db;
            _queue = queue;
            _registry = registry;
            _signal = signal;
        }

        /* ------------------------------------------------------------ jobs */

        public async Task<ResponseDTO> GetJobsAsync(BackgroundJobFilterDto filter)
        {
            var page = Math.Max(1, filter.PageIndex ?? 1);
            var pageSize = Math.Clamp(filter.PageSize ?? 20, 1, 200);

            var query = _db.BackgroundJobs.AsNoTracking().AsQueryable();
            if (filter.Status.HasValue) query = query.Where(j => j.Status == filter.Status);
            if (!string.IsNullOrWhiteSpace(filter.JobType)) query = query.Where(j => j.JobType == filter.JobType);
            if (!string.IsNullOrWhiteSpace(filter.Queue)) query = query.Where(j => j.Queue == filter.Queue.ToLower());
            if (filter.FromDate.HasValue) query = query.Where(j => j.CreatedAt >= filter.FromDate);
            if (filter.ToDate.HasValue) query = query.Where(j => j.CreatedAt <= filter.ToDate);
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim();
                query = query.Where(j => j.JobType.Contains(s)
                    || (j.CorrelationId != null && j.CorrelationId.Contains(s))
                    || (j.LastError != null && j.LastError.Contains(s)));
            }

            var total = await query.CountAsync();
            var rows = await query.OrderByDescending(j => j.CreatedAt)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(j => new BackgroundJobDto
                {
                    Id = j.Id,
                    JobType = j.JobType,
                    Queue = j.Queue,
                    Priority = j.Priority,
                    Status = j.Status,
                    Attempts = j.Attempts,
                    MaxAttempts = j.MaxAttempts,
                    RunAt = j.RunAt,
                    LockedBy = j.LockedBy,
                    LastError = j.LastError,
                    CorrelationId = j.CorrelationId,
                    CreatedBy = j.CreatedBy,
                    CreatedAt = j.CreatedAt,
                    StartedAt = j.StartedAt,
                    CompletedAt = j.CompletedAt,
                    DurationMs = j.DurationMs,
                })
                .ToListAsync();

            return ResponseDTO.SuccessPaginatedRes(rows, total, page, pageSize, Ok);
        }

        public async Task<ResponseDTO> GetJobAsync(Guid id)
        {
            var dto = await _db.BackgroundJobs.AsNoTracking().Where(j => j.Id == id)
                .Select(j => new BackgroundJobDetailsDto
                {
                    Id = j.Id,
                    JobType = j.JobType,
                    Queue = j.Queue,
                    Priority = j.Priority,
                    Status = j.Status,
                    Attempts = j.Attempts,
                    MaxAttempts = j.MaxAttempts,
                    RunAt = j.RunAt,
                    LockedBy = j.LockedBy,
                    LastError = j.LastError,
                    CorrelationId = j.CorrelationId,
                    CreatedBy = j.CreatedBy,
                    CreatedAt = j.CreatedAt,
                    StartedAt = j.StartedAt,
                    CompletedAt = j.CompletedAt,
                    DurationMs = j.DurationMs,
                    Payload = j.Payload,
                    Result = j.Result,
                    IdempotencyKey = j.IdempotencyKey,
                })
                .FirstOrDefaultAsync();
            return dto is null ? ResponseDTO.Error("Job not found") : ResponseDTO.Succeeded(Ok, dto);
        }

        public async Task<ResponseDTO> GetStatsAsync()
        {
            var now = DateTime.UtcNow;
            var since = now.AddHours(-24);

            var counts = await _db.BackgroundJobs.AsNoTracking()
                .GroupBy(j => new { j.Status, Scheduled = j.Status == BackgroundJobStatus.Pending && j.RunAt > now })
                .Select(g => new { g.Key.Status, g.Key.Scheduled, Count = g.Count() })
                .ToListAsync();

            var last24 = _db.BackgroundJobs.AsNoTracking().Where(j => j.CompletedAt >= since);

            var stats = new BackgroundJobStatsDto
            {
                Pending = counts.Where(c => c.Status == BackgroundJobStatus.Pending && !c.Scheduled).Sum(c => c.Count),
                Scheduled = counts.Where(c => c.Scheduled).Sum(c => c.Count),
                Processing = counts.Where(c => c.Status == BackgroundJobStatus.Processing).Sum(c => c.Count),
                Succeeded = counts.Where(c => c.Status == BackgroundJobStatus.Succeeded).Sum(c => c.Count),
                DeadLetter = counts.Where(c => c.Status == BackgroundJobStatus.DeadLetter).Sum(c => c.Count),
                Cancelled = counts.Where(c => c.Status == BackgroundJobStatus.Cancelled).Sum(c => c.Count),
                SucceededLast24h = await last24.CountAsync(j => j.Status == BackgroundJobStatus.Succeeded),
                // jobs with at least one failed attempt in the last 24 hours
                FailedAttemptsLast24h = await _db.BackgroundJobs.AsNoTracking()
                    .CountAsync(j => j.LastError != null && (j.CompletedAt >= since || j.StartedAt >= since)),
                AvgDurationMsLast24h = await last24.Where(j => j.Status == BackgroundJobStatus.Succeeded && j.DurationMs != null)
                    .AverageAsync(j => (double?)j.DurationMs),
                RegisteredJobTypes = _registry.JobTypes.ToArray(),
            };
            return ResponseDTO.Succeeded(Ok, stats);
        }

        public async Task<ResponseDTO> CreateJobAsync(CreateBackgroundJobDto dto)
        {
            var payload = string.IsNullOrWhiteSpace(dto.Payload) ? "{}" : dto.Payload;
            var error = _registry.ValidatePayload(dto.JobType, payload);
            if (error != null) return ResponseDTO.Error(error);

            var id = await _queue.EnqueueRawAsync(dto.JobType, payload, new JobOptions
            {
                Queue = dto.Queue,
                Priority = dto.Priority,
                MaxAttempts = dto.MaxAttempts,
                RunAtUtc = dto.RunAt?.ToUniversalTime(),
                CorrelationId = "manual",
            });
            return ResponseDTO.Succeeded(Ok, id);
        }

        public async Task<ResponseDTO> RetryAsync(Guid id)
        {
            var rec = await _db.BackgroundJobs.FirstOrDefaultAsync(j => j.Id == id);
            if (rec is null) return ResponseDTO.Error("Job not found");
            if (rec.Status is BackgroundJobStatus.Pending or BackgroundJobStatus.Processing)
                return ResponseDTO.Error("Job is already queued or running");

            Requeue(rec);
            await _db.SaveChangesAsync();
            _signal.Notify(rec.Queue, rec.Id);
            return ResponseDTO.Succeeded(Ok, rec.Id);
        }

        public async Task<ResponseDTO> RetryDeadLettersAsync(string? jobType)
        {
            var query = _db.BackgroundJobs.Where(j => j.Status == BackgroundJobStatus.DeadLetter);
            if (!string.IsNullOrWhiteSpace(jobType)) query = query.Where(j => j.JobType == jobType);

            var recs = await query.OrderBy(j => j.CreatedAt).Take(1000).ToListAsync();
            foreach (var rec in recs) Requeue(rec);
            await _db.SaveChangesAsync();
            foreach (var queue in recs.Select(r => r.Queue).Distinct()) _signal.Notify(queue, Guid.Empty);

            return ResponseDTO.Succeeded(Ok, recs.Count);
        }

        public async Task<ResponseDTO> CancelAsync(Guid id)
        {
            // only jobs that have not started
            var affected = await _db.BackgroundJobs
                .Where(j => j.Id == id && j.Status == BackgroundJobStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(j => j.Status, BackgroundJobStatus.Cancelled)
                    .SetProperty(j => j.CompletedAt, DateTime.UtcNow));
            return affected == 0 ? ResponseDTO.Error("Only pending jobs can be cancelled") : ResponseDTO.Succeeded(Ok, id);
        }

        public async Task<ResponseDTO> DeleteJobAsync(Guid id)
        {
            var affected = await _db.BackgroundJobs
                .Where(j => j.Id == id && j.Status != BackgroundJobStatus.Processing)
                .ExecuteDeleteAsync();
            return affected == 0 ? ResponseDTO.Error("Job not found or is running") : ResponseDTO.Succeeded(Ok, id);
        }

        /* ------------------------------------------------------- recurring */

        public async Task<ResponseDTO> GetRecurringAsync()
        {
            var recs = await _db.RecurringJobs.AsNoTracking().OrderBy(r => r.Name).ToListAsync();
            return ResponseDTO.Succeeded(Ok, recs.Select(ToDto).ToList());
        }

        public async Task<ResponseDTO> CreateRecurringAsync(CreateRecurringJobDto dto)
        {
            var error = ValidateRecurring(dto, out var dailyAt);
            if (error != null) return ResponseDTO.Error(error);
            var name = dto.Name.Trim();
            if (await _db.RecurringJobs.AnyAsync(r => r.Name == name))
                return ResponseDTO.Error("A recurring job with the same name already exists");

            var rec = new RecurringJob { Name = name, CreatedAt = DateTime.UtcNow };
            Apply(rec, dto, dailyAt);
            _db.RecurringJobs.Add(rec);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, ToDto(rec));
        }

        public async Task<ResponseDTO> UpdateRecurringAsync(UpdateRecurringJobDto dto)
        {
            var rec = await _db.RecurringJobs.FirstOrDefaultAsync(r => r.ID == dto.Id);
            if (rec is null) return ResponseDTO.Error("Recurring job not found");

            var error = ValidateRecurring(dto, out var dailyAt);
            if (error != null) return ResponseDTO.Error(error);
            var name = dto.Name.Trim();
            if (await _db.RecurringJobs.AnyAsync(r => r.ID != dto.Id && r.Name == name))
                return ResponseDTO.Error("A recurring job with the same name already exists");

            rec.Name = name;
            Apply(rec, dto, dailyAt);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok, ToDto(rec));
        }

        public async Task<ResponseDTO> DeleteRecurringAsync(int id)
        {
            var affected = await _db.RecurringJobs.Where(r => r.ID == id).ExecuteDeleteAsync();
            return affected == 0 ? ResponseDTO.Error("Recurring job not found") : ResponseDTO.Succeeded(Ok, id);
        }

        /// <summary>Run now; the next scheduled run is not changed.</summary>
        public async Task<ResponseDTO> TriggerRecurringAsync(int id)
        {
            var rec = await _db.RecurringJobs.AsNoTracking().FirstOrDefaultAsync(r => r.ID == id);
            if (rec is null) return ResponseDTO.Error("Recurring job not found");

            var jobId = await _queue.EnqueueRawAsync(rec.JobType, rec.Payload, new JobOptions
            {
                Queue = rec.Queue,
                CorrelationId = $"recurring:{rec.Name}:manual",
            });
            return ResponseDTO.Succeeded(Ok, jobId);
        }

        /* --------------------------------------------------------- helpers */

        private static RecurringJobDto ToDto(RecurringJob r) => new()
        {
            Id = r.ID,
            Name = r.Name,
            JobType = r.JobType,
            Payload = r.Payload,
            Queue = r.Queue,
            IntervalMinutes = r.IntervalMinutes,
            DailyAtUtc = r.DailyAtUtc.HasValue ? r.DailyAtUtc.Value.ToString(@"hh\:mm") : null,
            IsActive = r.IsActive,
            NextRunAt = r.NextRunAt,
            LastRunAt = r.LastRunAt,
            LastJobId = r.LastJobId,
            CreatedAt = r.CreatedAt,
        };

        private static void Requeue(BackgroundJob rec)
        {
            rec.Status = BackgroundJobStatus.Pending;
            rec.Attempts = 0;
            rec.RunAt = DateTime.UtcNow;
            rec.LockedBy = null;
            rec.LockedUntil = null;
            rec.CompletedAt = null;
        }

        private string? ValidateRecurring(CreateRecurringJobDto dto, out TimeSpan? dailyAt)
        {
            dailyAt = null;
            if (string.IsNullOrWhiteSpace(dto.Name)) return "Name is required";
            if (!string.IsNullOrWhiteSpace(dto.DailyAtUtc))
            {
                dailyAt = RecurringSchedule.ParseDailyAt(dto.DailyAtUtc);
                if (dailyAt is null) return "DailyAtUtc must be in HH:mm format";
            }
            if (dailyAt is null && (dto.IntervalMinutes ?? 0) <= 0)
                return "Set IntervalMinutes or DailyAtUtc";
            return _registry.ValidatePayload(dto.JobType, string.IsNullOrWhiteSpace(dto.Payload) ? "{}" : dto.Payload);
        }

        private static void Apply(RecurringJob rec, CreateRecurringJobDto dto, TimeSpan? dailyAt)
        {
            var scheduleChanged = rec.IntervalMinutes != dto.IntervalMinutes || rec.DailyAtUtc != dailyAt || (!rec.IsActive && dto.IsActive);

            rec.JobType = dto.JobType;
            rec.Payload = string.IsNullOrWhiteSpace(dto.Payload) ? "{}" : dto.Payload;
            rec.Queue = string.IsNullOrWhiteSpace(dto.Queue) ? null : dto.Queue.Trim().ToLowerInvariant();
            rec.IntervalMinutes = dailyAt.HasValue ? null : dto.IntervalMinutes;
            rec.DailyAtUtc = dailyAt;
            rec.IsActive = dto.IsActive;

            if (scheduleChanged || rec.NextRunAt == default)
                rec.NextRunAt = RecurringSchedule.ComputeNextRun(rec, DateTime.UtcNow);
        }
    }
}
