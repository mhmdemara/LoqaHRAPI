using System;

namespace LoqaHR.Services.BackgroundJobs.Abstractions
{
    /// <summary>فشل مؤقت → المهمة هتتعاد تلقائياً</summary>
    public class JobFailedException : Exception
    {
        public JobFailedException(string message) : base(message) { }
    }
}
