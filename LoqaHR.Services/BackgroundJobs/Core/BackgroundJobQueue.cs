using System.Text.Json;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.BackgroundJobs;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LoqaHR.Services.BackgroundJobs.Core
{
    /// <summary>
    /// Adding a job = one row in BackgroundJobs + a signal on the queue's channel.
    /// The request returns at once; a worker runs the job in the background.
    ///
    /// SaveImmediately (default) saves the row through a DbContext of its own, so enqueuing never
    /// saves half-done changes the caller is still building on its own context.
    /// SaveImmediately = false adds the row to the caller's context instead: it is saved with the
    /// caller's SaveChanges, in the same transaction (outbox).
    /// </summary>
    public sealed class BackgroundJobQueue : IBackgroundJobQueue
    {
        private readonly AppDbContext _callerContext;
        private readonly IServiceScopeFactory _scopes;
        private readonly JobRegistry _registry;
        private readonly JobSignal _signal;
        private readonly BackgroundJobsOptions _options;
        private readonly IHttpContextAccessor _httpContext;

        public BackgroundJobQueue(
            AppDbContext callerContext,
            IServiceScopeFactory scopes,
            JobRegistry registry,
            JobSignal signal,
            IOptions<BackgroundJobsOptions> options,
            IHttpContextAccessor httpContext)
        {
            _callerContext = callerContext;
            _scopes = scopes;
            _registry = registry;
            _signal = signal;
            _options = options.Value;
            _httpContext = httpContext;
        }

        public Task<Guid> EnqueueAsync<TPayload>(TPayload payload, JobOptions? options = null, CancellationToken cancellationToken = default)
            where TPayload : class
        {
            var descriptor = _registry.GetByPayload(typeof(TPayload));
            var json = JsonSerializer.Serialize(payload, JobRegistry.JsonOptions);
            return AddAsync(descriptor.Name, json, descriptor.DefaultQueue, options, cancellationToken);
        }

        public Task<Guid> ScheduleAsync<TPayload>(TPayload payload, TimeSpan delay, JobOptions? options = null, CancellationToken cancellationToken = default)
            where TPayload : class
        {
            options ??= new JobOptions();
            options.Delay = delay;
            return EnqueueAsync(payload, options, cancellationToken);
        }

        public Task<Guid> ScheduleAsync<TPayload>(TPayload payload, DateTime runAtUtc, JobOptions? options = null, CancellationToken cancellationToken = default)
            where TPayload : class
        {
            options ??= new JobOptions();
            options.RunAtUtc = runAtUtc;
            return EnqueueAsync(payload, options, cancellationToken);
        }

        public async Task<IReadOnlyList<Guid>> EnqueueManyAsync<TPayload>(IEnumerable<TPayload> payloads, JobOptions? options = null, CancellationToken cancellationToken = default)
            where TPayload : class
        {
            var descriptor = _registry.GetByPayload(typeof(TPayload));
            var jobs = payloads
                .Select(p => Build(descriptor.Name, JsonSerializer.Serialize(p, JobRegistry.JsonOptions), descriptor.DefaultQueue, options))
                .ToList();
            if (jobs.Count == 0) return Array.Empty<Guid>();

            if (options?.SaveImmediately ?? true)
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.BackgroundJobs.AddRange(jobs);
                await db.SaveChangesAsync(cancellationToken);
                foreach (var job in jobs) Notify(job);
            }
            else
            {
                _callerContext.BackgroundJobs.AddRange(jobs);
            }
            return jobs.Select(j => j.Id).ToList();
        }

        public Task<Guid> EnqueueRawAsync(string jobType, string payloadJson, JobOptions? options = null, CancellationToken cancellationToken = default)
        {
            if (!_registry.TryGet(jobType, out var descriptor))
                throw new InvalidOperationException($"Unknown background job type '{jobType}'.");
            return AddAsync(descriptor.Name, string.IsNullOrWhiteSpace(payloadJson) ? "{}" : payloadJson, descriptor.DefaultQueue, options, cancellationToken);
        }

        private async Task<Guid> AddAsync(string jobType, string json, string? defaultQueue, JobOptions? options, CancellationToken ct)
        {
            var saveNow = options?.SaveImmediately ?? true;
            using var scope = saveNow ? _scopes.CreateScope() : null;
            var db = scope?.ServiceProvider.GetRequiredService<AppDbContext>() ?? _callerContext;

            if (!string.IsNullOrWhiteSpace(options?.IdempotencyKey))
            {
                var key = options!.IdempotencyKey;
                var existing = await db.BackgroundJobs.AsNoTracking()
                    .Where(j => j.IdempotencyKey == key
                        && (j.Status == BackgroundJobStatus.Pending || j.Status == BackgroundJobStatus.Processing))
                    .Select(j => (Guid?)j.Id)
                    .FirstOrDefaultAsync(ct);
                if (existing.HasValue) return existing.Value;
            }

            var job = Build(jobType, json, defaultQueue, options);
            db.BackgroundJobs.Add(job);

            if (saveNow)
            {
                await db.SaveChangesAsync(ct);
                Notify(job);
            }
            // SaveImmediately = false: saved by the caller's SaveChanges; a worker finds it at its next poll.
            return job.Id;
        }

        private BackgroundJob Build(string jobType, string json, string? defaultQueue, JobOptions? options)
        {
            var now = DateTime.UtcNow;
            var runAt = options?.RunAtUtc
                ?? (options?.Delay is TimeSpan d ? now.Add(d) : now);

            return new BackgroundJob
            {
                Id = Guid.NewGuid(),
                JobType = jobType,
                Payload = json,
                Queue = (options?.Queue ?? defaultQueue ?? "default").Trim().ToLowerInvariant(),
                Priority = options?.Priority ?? 0,
                MaxAttempts = Math.Max(1, options?.MaxAttempts ?? _options.DefaultMaxAttempts),
                RunAt = runAt,
                IdempotencyKey = options?.IdempotencyKey,
                CorrelationId = options?.CorrelationId,
                // LoqaHR tokens carry the user id in the "id" claim
                CreatedBy = _httpContext.HttpContext?.User?.Claims.FirstOrDefault(c => c.Type == "id")?.Value,
                CreatedAt = now,
                Status = BackgroundJobStatus.Pending,
            };
        }

        private void Notify(BackgroundJob job)
        {
            // jobs scheduled for later do not need to wake anyone now
            if (job.RunAt <= DateTime.UtcNow.AddSeconds(1)) _signal.Notify(job.Queue, job.Id);
        }
    }
}
