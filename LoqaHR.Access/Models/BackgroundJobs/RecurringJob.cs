using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.BackgroundJobs
{
    /// <summary>
    /// مهمة متكررة: الـ Scheduler بيعمل منها BackgroundJob جديد كل ما ييجي ميعادها.
    /// الميعاد إما كل N دقيقة (IntervalMinutes) أو يومياً في ساعة معينة (DailyAtUtc).
    /// </summary>
    [Table("RecurringJobs")]
    public class RecurringJob
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }

        /// <summary>اسم فريد للمهمة المتكررة</summary>
        [Required, StringLength(150), DisplayName("الاسم")]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(150), DisplayName("نوع المهمة")]
        public string JobType { get; set; } = string.Empty;

        [Required, DisplayName("البيانات")]
        public string Payload { get; set; } = "{}";

        /// <summary>فاضي = الطابور الافتراضي للمهمة</summary>
        [StringLength(50), DisplayName("الطابور")]
        public string? Queue { get; set; }

        /// <summary>كل كام دقيقة (لو DailyAtUtc فاضي)</summary>
        [DisplayName("التكرار بالدقائق")]
        public int? IntervalMinutes { get; set; }

        /// <summary>يومياً في الوقت ده (UTC) — مثال 06:00</summary>
        [DisplayName("يومياً في الساعة (UTC)")]
        public TimeSpan? DailyAtUtc { get; set; }

        [DisplayName("نشط")]
        public bool IsActive { get; set; } = true;

        [DisplayName("موعد التشغيل القادم")]
        public DateTime NextRunAt { get; set; } = DateTime.UtcNow;

        [DisplayName("آخر تشغيل")]
        public DateTime? LastRunAt { get; set; }

        /// <summary>آخر Job اتعمل من المهمة دي</summary>
        public Guid? LastJobId { get; set; }

        [DisplayName("تاريخ الإنشاء")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
