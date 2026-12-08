using LoqaHR.Services.Recruitment;

namespace LoqaHRAPI.Extensions;

/// <summary>Runs <see cref="RecruitmentJobs"/> every "Recruitment:JobsIntervalMinutes" (default 10). 0 = disabled.</summary>
public class RecruitmentJobsHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<RecruitmentJobsHostedService> _logger;
    private readonly TimeSpan _interval;

    public RecruitmentJobsHostedService(IServiceScopeFactory scopes, IConfiguration cfg, ILogger<RecruitmentJobsHostedService> logger)
    {
        _scopes = scopes;
        _logger = logger;
        _interval = TimeSpan.FromMinutes(int.TryParse(cfg["Recruitment:JobsIntervalMinutes"], out var m) ? m : 10);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_interval <= TimeSpan.Zero) return;
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);   // let the API start first
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var jobs = scope.ServiceProvider.GetRequiredService<RecruitmentJobs>();
                var summary = await jobs.RunAsync(DateTime.UtcNow, stoppingToken);
                _logger.LogDebug("Recruitment jobs: {Summary}", summary);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Recruitment jobs failed");
            }
            await Task.Delay(_interval, stoppingToken);
        }
    }
}
