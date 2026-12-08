using System;

namespace LoqaHR.Services.BackgroundJobs.Abstractions
{
    /// <summary>إعدادات اختيارية عند إضافة مهمة</summary>
    public sealed class JobOptions
    {
        /// <summary>اسم الطابور (default لو فاضي)</summary>
        public string? Queue { get; set; }

        /// <summary>الأعلى يتنفذ الأول</summary>
        public int Priority { get; set; }

        /// <summary>أقصى عدد محاولات (القيمة الافتراضية من الإعدادات لو فاضي)</summary>
        public int? MaxAttempts { get; set; }

        /// <summary>تنفيذ بعد مدة</summary>
        public TimeSpan? Delay { get; set; }

        /// <summary>تنفيذ في وقت محدد (UTC)</summary>
        public DateTime? RunAtUtc { get; set; }

        /// <summary>
        /// مفتاح لمنع التكرار: لو فيه مهمة لسه ما خلصتش بنفس المفتاح، مش هتتضاف تاني
        /// وهيرجع رقم المهمة الموجودة.
        /// </summary>
        public string? IdempotencyKey { get; set; }

        public string? CorrelationId { get; set; }

        /// <summary>
        /// true (الافتراضي): بيعمل SaveChanges على طول ويصحّي الـ Workers.
        /// false: بيضيف المهمة للـ DbContext بس، وتتحفظ مع الـ SaveChanges بتاعك
        /// في نفس الـ Transaction (Outbox حقيقي).
        /// </summary>
        public bool SaveImmediately { get; set; } = true;
    }
}
