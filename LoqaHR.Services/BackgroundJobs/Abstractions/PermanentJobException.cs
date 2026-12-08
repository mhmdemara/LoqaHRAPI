using System;

namespace LoqaHR.Services.BackgroundJobs.Abstractions
{
    /// <summary>
    /// خطأ نهائي مش هيتصلح بإعادة المحاولة (بيانات غلط، سجل مش موجود...).
    /// المهمة بتروح DeadLetter على طول.
    /// </summary>
    public class PermanentJobException : Exception
    {
        public PermanentJobException(string message) : base(message) { }
        public PermanentJobException(string message, Exception inner) : base(message, inner) { }
    }
}
