using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;

namespace LoqaHRAPI.BackgroundJobs
{
    /// <summary>
    /// الـ Workers: لكل طابور عدد Workers متوازيين، كل Worker:
    ///   1) يحجز أقرب مهمة جاهزة من الداتابيز (atomic)
    ///   2) ينفذها في Scope جديد مع Timeout
    ///   3) يسجل النجاح، أو يجدول إعادة المحاولة، أو يحولها DeadLetter
    ///   4) لو مفيش شغل: يستنى إشعار من الـ Channel أو الـ PollInterval
    /// كله شغال في الخلفية، فمفيش أي Request للمستخدم بيستنى مهمة.
    /// </summary>
    public sealed class JobWorkerService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly JobRegistry _registry;
        private readonly JobSignal _signal;
        private readonly BackgroundJobsOptions _options;
        private readonly ILogger<JobWorkerService> _logger;

        public JobWorkerService(
            IServiceScopeFactory scopeFactory,
            JobRegistry registry,
            JobSignal signal,
            IOptions<BackgroundJobsOptions> options,
            ILogger<JobWorkerService> logger)
        {
            _scopeFactory = scopeFactory;
            _registry = registry;
            _signal = signal;
            _options = options.Value;
            _logger = logger;
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.Enabled)
            {
                _logger.LogInformation("Background job workers are disabled on this instance.");
                return Task.CompletedTask;
            }

            var workers = new List<Task>();
            foreach (var queue in _options.Queues.Where(q => q.Workers > 0))
            {
                var queueName = queue.Name.Trim().ToLowerInvariant();
                for (var i = 1; i <= queue.Workers; i++)
                {
                    var workerName = $"{Environment.MachineName}:{Environment.ProcessId}:{queueName}:{i}";
                    workers.Add(Task.Run(() => RunWorkerAsync(queueName, workerName, stoppingToken), CancellationToken.None));
                }
            }

            _logger.LogInformation("Background jobs started: {Workers} workers on queues [{Queues}], {Types} job types.",
                workers.Count, string.Join(", ", _options.Queues.Select(q => $"{q.Name}×{q.Workers}")), _registry.JobTypes.Count);

            return Task.WhenAll(workers);
        }

        private async Task RunWorkerAsync(string queue, string worker, CancellationToken stoppingToken)
        {
            var errorDelay = TimeSpan.FromSeconds(2);
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var processed = await TryProcessNextAsync(queue, worker, stoppingToken);
                    errorDelay = TimeSpan.FromSeconds(2);
                    if (!processed)
                        await _signal.WaitAsync(queue, _options.PollInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // مشكلة في الداتابيز مثلاً: نستنى شوية ونحاول تاني (بحد أقصى دقيقة)
                    _logger.LogError(ex, "Background worker {Worker} failed to poll queue {Queue}.", worker, queue);
                    try { await Task.Delay(errorDelay, stoppingToken); } catch (OperationCanceledException) { break; }
                    errorDelay = TimeSpan.FromSeconds(Math.Min(60, errorDelay.TotalSeconds * 2));
                }
            }
        }

        /// <summary>يرجع false لو مفيش مهام جاهزة</summary>
        private async Task<bool> TryProcessNextAsync(string queue, string worker, CancellationToken stoppingToken)
        {
            ClaimedJob? job;
            using (var claimScope = _scopeFactory.CreateScope())
            {
                var store = claimScope.ServiceProvider.GetRequiredService<JobStore>();
                job = await store.ClaimNextAsync(queue, worker, _options.LockTimeout, stoppingToken);
            }
            if (job is null) return false;

            await ProcessAsync(job, worker, stoppingToken);
            return true;
        }

        private async Task ProcessAsync(ClaimedJob job, string worker, CancellationToken stoppingToken)
        {
            var sw = Stopwatch.StartNew();
            using var scope = _scopeFactory.CreateScope();
            var store = scope.ServiceProvider.GetRequiredService<JobStore>();

            using var logScope = _logger.BeginScope(new Dictionary<string, object?>
            {
                ["JobId"] = job.Id,
                ["JobType"] = job.JobType,
                ["Attempt"] = job.Attempts,
                ["CorrelationId"] = job.CorrelationId,
            });

            // المهمة اتحجزت أكتر من المسموح (الـ Worker كان بيقع أثناء تنفيذها)
            if (job.Attempts > job.MaxAttempts)
            {
                await store.MarkFailedAsync(job.Id, worker, "Exceeded max attempts (worker crashed or timed out repeatedly).", null, 0, CancellationToken.None);
                return;
            }

            if (!_registry.TryGet(job.JobType, out var descriptor))
            {
                await store.MarkFailedAsync(job.Id, worker, $"No handler registered for job type '{job.JobType}'.", null, 0, CancellationToken.None);
                _logger.LogError("No handler registered for job type {JobType}.", job.JobType);
                return;
            }

            var context = new JobContext
            {
                JobId = job.Id,
                JobType = job.JobType,
                Attempt = job.Attempts,
                MaxAttempts = job.MaxAttempts,
                CorrelationId = job.CorrelationId,
                CreatedBy = job.CreatedBy,
            };

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            timeoutCts.CancelAfter(_options.JobTimeout);

            try
            {
                await descriptor.Execute(scope.ServiceProvider, job.Payload, context, timeoutCts.Token);

                var result = context.Result is null
                    ? null
                    : context.Result as string ?? JsonSerializer.Serialize(context.Result, JobRegistry.JsonOptions);
                await store.MarkSucceededAsync(job.Id, worker, result, sw.ElapsedMilliseconds, CancellationToken.None);
                _logger.LogInformation("Job {JobType} {JobId} succeeded in {Ms} ms.", job.JobType, job.Id, sw.ElapsedMilliseconds);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // السيرفر بيقفل: نرجّع المهمة للطابور من غير ما نحسبها محاولة فاشلة
                await store.ReleaseAsync(job.Id, worker, CancellationToken.None);
                _logger.LogWarning("Job {JobType} {JobId} was interrupted by shutdown and returned to the queue.", job.JobType, job.Id);
            }
            catch (Exception ex)
            {
                var timedOut = ex is OperationCanceledException && timeoutCts.IsCancellationRequested;
                var permanent = ex is PermanentJobException;
                var error = timedOut ? $"Timed out after {_options.JobTimeout.TotalMinutes} minutes." : ex.ToString();

                DateTime? retryAt = !permanent && job.Attempts < job.MaxAttempts
                    ? DateTime.UtcNow.Add(RetryPolicy.NextDelay(job.Attempts, _options))
                    : null;

                await store.MarkFailedAsync(job.Id, worker, error, retryAt, sw.ElapsedMilliseconds, CancellationToken.None);

                if (retryAt.HasValue)
                    _logger.LogWarning(ex, "Job {JobType} {JobId} failed (attempt {Attempt}/{Max}); retrying at {RetryAt:u}.",
                        job.JobType, job.Id, job.Attempts, job.MaxAttempts, retryAt);
                else
                    _logger.LogError(ex, "Job {JobType} {JobId} moved to dead-letter after {Attempt} attempt(s).",
                        job.JobType, job.Id, job.Attempts);
            }
        }
    }
}
