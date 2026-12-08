using LoqaHR.Access.Models;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Handlers
{
    /// <summary>Push notification (saved in the user's notification list too) sent in the background, as the given company.</summary>
    [JobName("notifications.push")]
    public class PushPayload
    {
        /// <summary>Company of the users: the notification rows are saved under it.</summary>
        public int TenantId { get; set; }
        public List<int> UserIds { get; set; } = new();
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public NotiTypeEnum Type { get; set; } = NotiTypeEnum.Common;
    }

    public class PushJob : IJobHandler<PushPayload>
    {
        private readonly IServiceProvider _services;

        public PushJob(IServiceProvider services)
        {
            _services = services;
        }

        public async Task HandleAsync(PushPayload payload, JobContext context, CancellationToken cancellationToken)
        {
            if (payload.TenantId <= 0) throw new PermanentJobException("Push job needs a TenantId.");
            var users = payload.UserIds.Where(id => id > 0).Distinct().ToList();
            if (users.Count == 0) throw new PermanentJobException("Push job has no users.");

            var sent = 0;
            await TenantScope.RunAsync(_services, payload.TenantId, async sp =>
            {
                var push = sp.GetRequiredService<IPushNotification>();
                foreach (var userId in users)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await push.SendPushToUser(userId, payload.Message, payload.Title, payload.Type);
                    sent++;
                }
            });
            context.Result = new { sent };
        }
    }
}
