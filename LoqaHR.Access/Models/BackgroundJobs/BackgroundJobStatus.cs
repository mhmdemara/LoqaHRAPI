namespace LoqaHR.Access.Models.BackgroundJobs
{
    /// <summary>
    /// دورة حياة الـ Job داخل الـ Queue
    /// Pending → Processing → Succeeded
    ///                      ↘ Pending (retry with backoff) → ... → DeadLetter
    /// </summary>
    public enum BackgroundJobStatus
    {
        /// <summary>في انتظار التنفيذ (أو في انتظار إعادة المحاولة)</summary>
        Pending = 0,

        /// <summary>محجوز لدى Worker ويتم تنفيذه حالياً</summary>
        Processing = 1,

        /// <summary>تم التنفيذ بنجاح</summary>
        Succeeded = 2,

        /// <summary>فشل نهائياً بعد استنفاد كل المحاولات</summary>
        DeadLetter = 3,

        /// <summary>تم إلغاؤه يدوياً قبل التنفيذ</summary>
        Cancelled = 4,
    }
}
