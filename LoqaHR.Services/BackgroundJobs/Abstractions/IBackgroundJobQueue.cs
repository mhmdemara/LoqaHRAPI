using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace LoqaHR.Services.BackgroundJobs.Abstractions
{
    /// <summary>
    /// الواجهة الوحيدة اللي باقي الـ Services محتاجاها:
    /// تضيف مهمة وترجع على طول، والتنفيذ بيحصل في الخلفية من غير ما المستخدم يستنى.
    /// </summary>
    public interface IBackgroundJobQueue
    {
        /// <summary>إضافة مهمة للتنفيذ فوراً (أو حسب options)</summary>
        Task<Guid> EnqueueAsync<TPayload>(TPayload payload, JobOptions? options = null, CancellationToken cancellationToken = default)
            where TPayload : class;

        /// <summary>تنفيذ بعد مدة</summary>
        Task<Guid> ScheduleAsync<TPayload>(TPayload payload, TimeSpan delay, JobOptions? options = null, CancellationToken cancellationToken = default)
            where TPayload : class;

        /// <summary>تنفيذ في وقت محدد (UTC)</summary>
        Task<Guid> ScheduleAsync<TPayload>(TPayload payload, DateTime runAtUtc, JobOptions? options = null, CancellationToken cancellationToken = default)
            where TPayload : class;

        /// <summary>إضافة مجموعة مهام في SaveChanges واحد</summary>
        Task<IReadOnlyList<Guid>> EnqueueManyAsync<TPayload>(IEnumerable<TPayload> payloads, JobOptions? options = null, CancellationToken cancellationToken = default)
            where TPayload : class;

        /// <summary>إضافة مهمة بالاسم و JSON (للوحة التحكم والمهام المتكررة)</summary>
        Task<Guid> EnqueueRawAsync(string jobType, string payloadJson, JobOptions? options = null, CancellationToken cancellationToken = default);
    }
}
