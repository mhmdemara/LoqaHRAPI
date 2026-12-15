using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.Recruitment;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.Ai
{
    /// <summary>AI screening of the applications of one job opening, queued from the ranking screen.</summary>
    [JobName("recruitment.ai-screen-opening")]
    public class AiScreenOpeningPayload
    {
        public int TenantId { get; set; }
        public int OpeningId { get; set; }
        public int UserId { get; set; }
        public string Language { get; set; } = "ar";
        public bool OnlyNew { get; set; } = true;
    }

    public class AiScreenOpeningJob : IJobHandler<AiScreenOpeningPayload>
    {
        private readonly IServiceProvider _services;

        public AiScreenOpeningJob(IServiceProvider services) => _services = services;

        public async Task HandleAsync(AiScreenOpeningPayload payload, JobContext context, CancellationToken ct)
        {
            (int Done, int Failed, string? Stop) result = default;
            await TenantScope.RunAsync(_services, payload.TenantId, async sp =>
            {
                var ai = sp.GetRequiredService<IAiRecruitmentService>();
                result = await ai.ScreenBatchAsync(payload.OpeningId, payload.OnlyNew, payload.Language, payload.UserId, ct);
                var core = sp.GetRequiredService<RecruitmentCore>();
                var title = (await core.Db.JobOpenings.FindAsync(new object[] { payload.OpeningId }, ct))?.Title ?? "";
                var message = payload.Language == "en"
                    ? $"AI screening of \"{title}\" finished: {result.Done} screened" + (result.Failed > 0 ? $", {result.Failed} failed" : "") + "."
                    : $"انتهى الفرز الذكي لوظيفة «{title}»: تم فرز {result.Done}" + (result.Failed > 0 ? $"، وتعذّر {result.Failed}" : "") + ".";
                await core.NotifyAsync(payload.UserId, message);
            });
            context.Result = new { done = result.Done, failed = result.Failed, stoppedBy = result.Stop };
        }
    }
}
