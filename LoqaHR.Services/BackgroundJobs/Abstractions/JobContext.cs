using System;

namespace LoqaHR.Services.BackgroundJobs.Abstractions
{
    /// <summary>معلومات التنفيذ الحالي اللي بتتبعت للـ Handler</summary>
    public sealed class JobContext
    {
        public Guid JobId { get; init; }
        public string JobType { get; init; } = string.Empty;

        /// <summary>رقم المحاولة الحالية (تبدأ من 1)</summary>
        public int Attempt { get; init; }
        public int MaxAttempts { get; init; }
        public string? CorrelationId { get; init; }
        public string? CreatedBy { get; init; }

        public bool IsLastAttempt => Attempt >= MaxAttempts;

        /// <summary>
        /// نتيجة اختيارية بتتسجل مع المهمة (مثلاً ملخص الداتا اللي اتسحبت).
        /// أي Object بيتحول JSON.
        /// </summary>
        public object? Result { get; set; }
    }
}
