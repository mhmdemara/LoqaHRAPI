using System;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Access.Models.BackgroundJobs;
using LoqaHR.Access.DbContext;

namespace LoqaHR.Services.BackgroundJobs.Core
{
    /// <summary>المهمة بعد ما الـ Worker حجزها</summary>
    public sealed record ClaimedJob(
        Guid Id,
        string JobType,
        string Payload,
        int Attempts,
        int MaxAttempts,
        string? CorrelationId,
        string? CreatedBy);

    /// <summary>
    /// كل عمليات الداتابيز الخاصة بتنفيذ المهام.
    /// الحجز بيتم بـ UPDATE واحد atomic بـ (UPDLOCK, READPAST) فممكن تشغّل
    /// أكتر من Worker وأكتر من Instance للـ API من غير ما مهمة تتنفذ مرتين.
    /// </summary>
    public sealed class JobStore
    {
        private readonly AppDbContext dbcontext;

        public JobStore(AppDbContext _dbcontext)
        {
            dbcontext = _dbcontext;
        }

        private const string ClaimSql = @"
WITH [claim] AS (
    SELECT TOP (1) *
    FROM [BackgroundJobs] WITH (ROWLOCK, UPDLOCK, READPAST)
    WHERE [Queue] = @queue
      AND (
            ([Status] = 0 AND [RunAt] <= @now)
         OR ([Status] = 1 AND [LockedUntil] < @now)   -- Worker وقع أثناء التنفيذ
      )
    ORDER BY [Priority] DESC, [RunAt]
)
UPDATE [claim]
SET [Status] = 1,
    [LockedBy] = @worker,
    [LockedUntil] = @lockedUntil,
    [StartedAt] = @now,
    [Attempts] = [Attempts] + 1
OUTPUT inserted.[Id], inserted.[JobType], inserted.[Payload], inserted.[Attempts],
       inserted.[MaxAttempts], inserted.[CorrelationId], inserted.[CreatedBy];";

        public async Task<ClaimedJob?> ClaimNextAsync(string queue, string worker, TimeSpan lockTimeout, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var conn = dbcontext.Database.GetDbConnection();
            var openedHere = conn.State != ConnectionState.Open;
            if (openedHere) await conn.OpenAsync(ct);
            try
            {
                await using var cmd = conn.CreateCommand();
                cmd.CommandText = ClaimSql;
                AddParam(cmd, "@queue", queue);
                AddParam(cmd, "@now", now);
                AddParam(cmd, "@worker", worker);
                AddParam(cmd, "@lockedUntil", now.Add(lockTimeout));

                await using var reader = await cmd.ExecuteReaderAsync(ct);
                if (!await reader.ReadAsync(ct)) return null;

                return new ClaimedJob(
                    reader.GetGuid(0),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.GetInt32(3),
                    reader.GetInt32(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6));
            }
            finally
            {
                if (openedHere) await conn.CloseAsync();
            }
        }

        public Task<int> MarkSucceededAsync(Guid id, string worker, string? result, long durationMs, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            return dbcontext.BackgroundJobs
                .Where(j => j.Id == id && j.LockedBy == worker && j.Status == BackgroundJobStatus.Processing)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(j => j.Status, BackgroundJobStatus.Succeeded)
                    .SetProperty(j => j.CompletedAt, now)
                    .SetProperty(j => j.LockedBy, (string?)null)
                    .SetProperty(j => j.LockedUntil, (DateTime?)null)
                    .SetProperty(j => j.LastError, (string?)null)
                    .SetProperty(j => j.Result, result)
                    .SetProperty(j => j.DurationMs, durationMs), ct);
        }

        /// <summary>فشل: يا إما يتجدول لمحاولة تانية، يا إما DeadLetter</summary>
        public Task<int> MarkFailedAsync(Guid id, string worker, string error, DateTime? retryAtUtc, long durationMs, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var truncated = Truncate(error, 4000);
            var q = dbcontext.BackgroundJobs.Where(j => j.Id == id && j.LockedBy == worker && j.Status == BackgroundJobStatus.Processing);

            if (retryAtUtc.HasValue)
            {
                var runAt = retryAtUtc.Value;
                return q.ExecuteUpdateAsync(s => s
                    .SetProperty(j => j.Status, BackgroundJobStatus.Pending)
                    .SetProperty(j => j.RunAt, runAt)
                    .SetProperty(j => j.LockedBy, (string?)null)
                    .SetProperty(j => j.LockedUntil, (DateTime?)null)
                    .SetProperty(j => j.LastError, truncated)
                    .SetProperty(j => j.DurationMs, durationMs), ct);
            }

            return q.ExecuteUpdateAsync(s => s
                .SetProperty(j => j.Status, BackgroundJobStatus.DeadLetter)
                .SetProperty(j => j.CompletedAt, now)
                .SetProperty(j => j.LockedBy, (string?)null)
                .SetProperty(j => j.LockedUntil, (DateTime?)null)
                .SetProperty(j => j.LastError, truncated)
                .SetProperty(j => j.DurationMs, durationMs), ct);
        }

        /// <summary>السيرفر بيقفل أثناء التنفيذ: المهمة ترجع Pending من غير ما تتحسب محاولة</summary>
        public Task<int> ReleaseAsync(Guid id, string worker, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            return dbcontext.BackgroundJobs
                .Where(j => j.Id == id && j.LockedBy == worker && j.Status == BackgroundJobStatus.Processing)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(j => j.Status, BackgroundJobStatus.Pending)
                    .SetProperty(j => j.RunAt, now)
                    .SetProperty(j => j.Attempts, j => j.Attempts - 1)
                    .SetProperty(j => j.LockedBy, (string?)null)
                    .SetProperty(j => j.LockedUntil, (DateTime?)null), ct);
        }

        private static void AddParam(DbCommand cmd, string name, object value)
        {
            var p = cmd.CreateParameter();
            p.ParameterName = name;
            p.Value = value;
            cmd.Parameters.Add(p);
        }

        public static string Truncate(string value, int max) =>
            string.IsNullOrEmpty(value) || value.Length <= max ? value : value.Substring(0, max);
    }
}
