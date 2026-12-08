using System;
using System.Collections.Generic;

namespace LoqaHR.Services.BackgroundJobs.Core
{
    /// <summary>
    /// الإعدادات من appsettings.json → "BackgroundJobs".
    /// كل القيم ليها Default معقول، فالـ Section نفسه اختياري.
    /// </summary>
    public class BackgroundJobsOptions
    {
        public const string SectionName = "BackgroundJobs";

        /// <summary>تشغيل الـ Workers في الـ Instance دي (ممكن تقفلها في Instance مخصصة للـ API بس)</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>الطوابير وعدد الـ Workers لكل طابور</summary>
        public List<QueueOptions> Queues { get; set; } = new()
        {
            new QueueOptions { Name = "default", Workers = 4 },
            new QueueOptions { Name = "notifications", Workers = 4 },
            new QueueOptions { Name = "heavy", Workers = 1 },
        };

        /// <summary>كل قد إيه الـ Worker يدور في الداتابيز لو مفيش إشعار جه من الـ Channel</summary>
        public int PollIntervalSeconds { get; set; } = 5;

        /// <summary>أقصى وقت لتنفيذ المهمة الواحدة قبل ما تتلغي وتتعاد</summary>
        public int JobTimeoutMinutes { get; set; } = 10;

        /// <summary>عدد المحاولات الافتراضي</summary>
        public int DefaultMaxAttempts { get; set; } = 5;

        /// <summary>أول انتظار قبل إعادة المحاولة (بيتضاعف مع كل محاولة)</summary>
        public int RetryBaseDelaySeconds { get; set; } = 30;

        /// <summary>أقصى انتظار بين المحاولات</summary>
        public int RetryMaxDelayMinutes { get; set; } = 60;

        /// <summary>كل قد إيه الـ Scheduler يشيك على المهام المتكررة</summary>
        public int SchedulerIntervalSeconds { get; set; } = 30;

        /// <summary>مسح المهام الناجحة/الملغية الأقدم من كده</summary>
        public int SucceededRetentionDays { get; set; } = 7;

        /// <summary>مسح المهام الفاشلة نهائياً الأقدم من كده</summary>
        public int DeadLetterRetentionDays { get; set; } = 30;

        /// <summary>مهام متكررة بتتضاف تلقائياً أول ما السيستم يشتغل لو مش موجودة</summary>
        public List<RecurringJobSeed> RecurringJobs { get; set; } = new();

        public TimeSpan PollInterval => TimeSpan.FromSeconds(Math.Max(1, PollIntervalSeconds));
        public TimeSpan JobTimeout => TimeSpan.FromMinutes(Math.Max(1, JobTimeoutMinutes));

        /// <summary>الحجز بيخلص بعد مدة التنفيذ + هامش، عشان لو الـ Worker وقع المهمة ترجع تتسحب</summary>
        public TimeSpan LockTimeout => JobTimeout + TimeSpan.FromMinutes(2);
    }

    public class QueueOptions
    {
        public string Name { get; set; } = "default";
        public int Workers { get; set; } = 1;
    }

    public class RecurringJobSeed
    {
        public string Name { get; set; } = string.Empty;
        public string JobType { get; set; } = string.Empty;
        public string Payload { get; set; } = "{}";
        public string? Queue { get; set; }
        public int? IntervalMinutes { get; set; }

        /// <summary>"HH:mm" UTC</summary>
        public string? DailyAtUtc { get; set; }
    }
}
