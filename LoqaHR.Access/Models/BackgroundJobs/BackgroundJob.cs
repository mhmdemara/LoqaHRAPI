using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.BackgroundJobs
{
    /// <summary>
    /// سجل الـ Job في قاعدة البيانات (Outbox).
    /// الجدول هو مصدر الحقيقة: أي Job بيتسجل هنا الأول، وبعدين الـ Workers بيسحبوه وينفذوه،
    /// فلو السيرفر وقع أو اتعمله Restart مفيش Job بيضيع.
    /// </summary>
    [Table("BackgroundJobs")]
    public class BackgroundJob
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>اسم نوع الـ Job المسجل في JobRegistry (مثال: notifications.push)</summary>
        [Required, StringLength(150), DisplayName("نوع المهمة")]
        public string JobType { get; set; } = string.Empty;

        /// <summary>بيانات المهمة بصيغة JSON</summary>
        [Required, DisplayName("البيانات")]
        public string Payload { get; set; } = "{}";

        /// <summary>اسم الطابور (يسمح بفصل المهام الثقيلة عن الخفيفة)</summary>
        [Required, StringLength(50), DisplayName("الطابور")]
        public string Queue { get; set; } = "default";

        /// <summary>الأولوية: الأعلى يتنفذ الأول</summary>
        [DisplayName("الأولوية")]
        public int Priority { get; set; }

        [DisplayName("الحالة")]
        public BackgroundJobStatus Status { get; set; } = BackgroundJobStatus.Pending;

        [DisplayName("عدد المحاولات")]
        public int Attempts { get; set; }

        [DisplayName("أقصى عدد محاولات")]
        public int MaxAttempts { get; set; } = 5;

        /// <summary>أقرب وقت مسموح فيه بالتنفيذ (UTC) — يستخدم للجدولة وللـ backoff</summary>
        [DisplayName("موعد التنفيذ")]
        public DateTime RunAt { get; set; } = DateTime.UtcNow;

        /// <summary>اسم الـ Worker اللي حاجز المهمة (Machine:Worker)</summary>
        [StringLength(150)]
        public string? LockedBy { get; set; }

        /// <summary>لو الـ Worker وقع، المهمة بترجع تتسحب تاني بعد الوقت ده</summary>
        public DateTime? LockedUntil { get; set; }

        [StringLength(4000), DisplayName("آخر خطأ")]
        public string? LastError { get; set; }

        /// <summary>نتيجة اختيارية يكتبها الـ Handler (مثلاً داتا تم سحبها)</summary>
        [DisplayName("النتيجة")]
        public string? Result { get; set; }

        /// <summary>يمنع تكرار نفس المهمة (فريد لو موجود)</summary>
        [StringLength(200)]
        public string? IdempotencyKey { get; set; }

        /// <summary>لتتبع مجموعة مهام مرتبطة ببعض</summary>
        [StringLength(100)]
        public string? CorrelationId { get; set; }

        /// <summary>المستخدم اللي أنشأ المهمة (لو موجود)</summary>
        [StringLength(450)]
        public string? CreatedBy { get; set; }

        [DisplayName("تاريخ الإنشاء")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [DisplayName("تاريخ بدء التنفيذ")]
        public DateTime? StartedAt { get; set; }

        [DisplayName("تاريخ الانتهاء")]
        public DateTime? CompletedAt { get; set; }

        /// <summary>مدة آخر تنفيذ بالمللي ثانية</summary>
        public long? DurationMs { get; set; }
    }
}
