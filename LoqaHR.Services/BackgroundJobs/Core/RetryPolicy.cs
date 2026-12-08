using System;

namespace LoqaHR.Services.BackgroundJobs.Core
{
    /// <summary>Exponential backoff + jitter: 30s, 1m, 2m, 4m ... (max 60m) ±20%</summary>
    public static class RetryPolicy
    {
        public static TimeSpan NextDelay(int attempt, BackgroundJobsOptions options)
        {
            var baseSeconds = Math.Max(1, options.RetryBaseDelaySeconds);
            var maxSeconds = Math.Max(baseSeconds, options.RetryMaxDelayMinutes * 60);
            var exp = Math.Min(maxSeconds, baseSeconds * Math.Pow(2, Math.Max(0, attempt - 1)));
            var jitter = 1 + (Random.Shared.NextDouble() * 0.4 - 0.2);
            return TimeSpan.FromSeconds(Math.Min(maxSeconds, exp * jitter));
        }
    }
}
