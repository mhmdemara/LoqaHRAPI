using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using LoqaHR.Services.BackgroundJobs.Abstractions;

namespace LoqaHR.Services.BackgroundJobs.Core
{
    /// <summary>
    /// تسجيل كل أنواع المهام: الاسم ↔ نوع الـ Payload ↔ الـ Handler.
    /// بيتبني مرة واحدة وقت الـ Startup (Singleton).
    /// </summary>
    public sealed class JobRegistry
    {
        private readonly Dictionary<string, JobDescriptor> _byName = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<Type, JobDescriptor> _byPayload = new();

        public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        public IReadOnlyCollection<string> JobTypes => _byName.Keys.OrderBy(k => k).ToArray();

        public void Register<TPayload, THandler>(string? name = null, string? defaultQueue = null)
            where TPayload : class
            where THandler : class, IJobHandler<TPayload>
        {
            var jobName = name
                ?? typeof(TPayload).GetCustomAttribute<JobNameAttribute>()?.Name
                ?? typeof(TPayload).Name;

            if (_byName.ContainsKey(jobName))
                throw new InvalidOperationException($"Background job '{jobName}' is registered twice.");

            var descriptor = new JobDescriptor(jobName, typeof(TPayload), defaultQueue, async (sp, json, ctx, ct) =>
            {
                TPayload? payload;
                try
                {
                    payload = JsonSerializer.Deserialize<TPayload>(json, JsonOptions);
                }
                catch (JsonException ex)
                {
                    throw new PermanentJobException($"Invalid payload for job '{jobName}': {ex.Message}", ex);
                }

                if (payload is null)
                    throw new PermanentJobException($"Empty payload for job '{jobName}'.");

                var handler = sp.GetRequiredService<THandler>();
                await handler.HandleAsync(payload, ctx, ct);
            });

            _byName[jobName] = descriptor;
            _byPayload[typeof(TPayload)] = descriptor;
        }

        public JobDescriptor GetByPayload(Type payloadType)
        {
            if (_byPayload.TryGetValue(payloadType, out var d)) return d;
            throw new InvalidOperationException(
                $"No background job handler registered for payload '{payloadType.Name}'. Call services.AddBackgroundJob<{payloadType.Name}, THandler>().");
        }

        public bool TryGet(string jobType, out JobDescriptor descriptor) => _byName.TryGetValue(jobType, out descriptor!);

        public bool IsRegistered(string jobType) => _byName.ContainsKey(jobType);

        /// <summary>يتأكد إن الـ JSON صالح للنوع ده (يستخدم في لوحة التحكم)</summary>
        public string? ValidatePayload(string jobType, string json)
        {
            if (!TryGet(jobType, out var d)) return $"Unknown job type '{jobType}'.";
            try
            {
                return JsonSerializer.Deserialize(string.IsNullOrWhiteSpace(json) ? "{}" : json, d.PayloadType, JsonOptions) is null
                    ? "Empty payload."
                    : null;
            }
            catch (JsonException ex)
            {
                return ex.Message;
            }
        }
    }

    public sealed record JobDescriptor(
        string Name,
        Type PayloadType,
        string? DefaultQueue,
        Func<IServiceProvider, string, JobContext, CancellationToken, Task> Execute);
}
