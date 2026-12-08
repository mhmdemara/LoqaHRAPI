using System;

namespace LoqaHR.Services.BackgroundJobs.Abstractions
{
    /// <summary>
    /// اسم ثابت للـ Payload بيتخزن في الداتابيز بدل اسم الكلاس،
    /// عشان لو غيرت اسم الكلاس أو الـ Namespace المهام القديمة تفضل شغالة.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class JobNameAttribute : Attribute
    {
        public JobNameAttribute(string name) => Name = name;
        public string Name { get; }
    }
}
