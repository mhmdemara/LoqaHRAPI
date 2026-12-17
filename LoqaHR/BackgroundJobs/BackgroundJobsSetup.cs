using LoqaHR.Services.BackgroundJobs;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.BackgroundJobs.Handlers;
using LoqaHR.Services.BackgroundJobs.Jobs;
using LoqaHR.Services.Workflow;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LoqaHRAPI.BackgroundJobs
{
    /// <summary>
    /// Background jobs (ported from the Osol site): a table-backed queue with retries, recurring jobs and an admin screen.
    ///
    /// Program.cs:  builder.Services.AddBackgroundJobs(builder.Configuration);
    /// A new job:   a payload class [JobName("area.action")] + an IJobHandler&lt;TPayload&gt;, then
    ///              services.AddBackgroundJob&lt;MyPayload, MyJob&gt;("queue") below.
    /// Enqueue:     inject IBackgroundJobQueue and call EnqueueAsync(payload) / ScheduleAsync(payload, delay).
    /// Settings:    appsettings "BackgroundJobs" (all optional, see BackgroundJobsOptions).
    /// </summary>
    public static class BackgroundJobsSetup
    {
        public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<BackgroundJobsOptions>(configuration.GetSection(BackgroundJobsOptions.SectionName));

            services.TryAddSingleton(new JobRegistry());
            services.TryAddSingleton<JobSignal>();
            services.TryAddScoped<JobStore>();
            services.TryAddScoped<IBackgroundJobQueue, BackgroundJobQueue>();
            services.TryAddScoped<IBackgroundJobAdminService, BackgroundJobAdminService>();
            services.TryAddScoped<WorkflowEmailNotifier>();

            services.AddHostedService<JobWorkerService>();
            services.AddHostedService<RecurringJobScheduler>();

            // time for running jobs to go back to the queue when the server stops
            services.Configure<HostOptions>(o =>
            {
                if (o.ShutdownTimeout < TimeSpan.FromSeconds(30)) o.ShutdownTimeout = TimeSpan.FromSeconds(30);
            });

            // ready-made jobs
            services.AddBackgroundJob<EmailPayload, EmailJob>("notifications");
            services.AddBackgroundJob<PushPayload, PushJob>("notifications");

            // app jobs
            services.AddBackgroundJob<WorkflowReminderPayload, WorkflowReminderJob>("notifications");
            services.AddBackgroundJob<WorkflowSlaPayload, WorkflowSlaJob>("notifications");
            services.AddBackgroundJob<RotationExtendPayload, RotationExtendJob>("default");
            services.AddBackgroundJob<EmployeeExpiryAlertsPayload, EmployeeExpiryAlertsJob>("notifications");
            services.AddBackgroundJob<EmployeeActionsPayload, EmployeeActionsJob>("default");
            services.AddBackgroundJob<ErPolicyRemindersPayload, ErPolicyRemindersJob>("notifications");
            services.AddBackgroundJob<AttendanceDailyEmailPayload, AttendanceDailyEmailJob>("notifications");
            services.AddBackgroundJob<OpsFailureAlertsPayload, OpsFailureAlertsJob>("notifications");
            services.AddBackgroundJob<LoqaHR.Services.Ai.AiScreenOpeningPayload, LoqaHR.Services.Ai.AiScreenOpeningJob>("default");
            // D365 integration: approved requests + asset changes out, asset data in (queue "heavy" = one worker, so runs never overlap)
            services.AddBackgroundJob<ErpOutboxPushPayload, ErpOutboxPushJob>("heavy");
            services.AddBackgroundJob<ErpAssetSyncPayload, ErpAssetSyncJob>("heavy");

            return services;
        }

        /// <summary>Registers a job type. Its name comes from [JobName] on the payload, or the class name.</summary>
        public static IServiceCollection AddBackgroundJob<TPayload, THandler>(this IServiceCollection services, string? defaultQueue = null, string? name = null)
            where TPayload : class
            where THandler : class, IJobHandler<TPayload>
        {
            var registry = services
                .Where(d => d.ServiceType == typeof(JobRegistry))
                .Select(d => d.ImplementationInstance)
                .OfType<JobRegistry>()
                .FirstOrDefault()
                ?? throw new InvalidOperationException("Call services.AddBackgroundJobs(configuration) before AddBackgroundJob<,>().");

            registry.Register<TPayload, THandler>(name, defaultQueue);
            services.TryAddScoped<THandler>();
            return services;
        }
    }
}
