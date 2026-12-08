using Microsoft.EntityFrameworkCore;
using LoqaHR.Access.Models.BackgroundJobs;

namespace LoqaHR.Access.DbContext
{
    /// <summary>
    /// في AppDbContext.OnModelCreating:
    ///   modelBuilder.ConfigureBackgroundJobs();
    /// </summary>
    public static class BackgroundJobsModelConfiguration
    {
        public static ModelBuilder ConfigureBackgroundJobs(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BackgroundJob>(e =>
            {
                e.Property(j => j.Id).ValueGeneratedNever();
                e.Property(j => j.Status).HasConversion<int>();

                // الاستعلام الأساسي للـ Workers: (Queue, Status, RunAt) مع ترتيب الأولوية
                e.HasIndex(j => new { j.Queue, j.Status, j.Priority, j.RunAt })
                    .HasDatabaseName("IX_BackgroundJobs_Dequeue");

                // استرجاع المهام المعلقة بعد Crash
                e.HasIndex(j => new { j.Status, j.LockedUntil })
                    .HasDatabaseName("IX_BackgroundJobs_Lock");

                e.HasIndex(j => j.IdempotencyKey)
                    .HasFilter("[IdempotencyKey] IS NOT NULL")
                    .HasDatabaseName("IX_BackgroundJobs_Idempotency");

                e.HasIndex(j => new { j.Status, j.CompletedAt })
                    .HasDatabaseName("IX_BackgroundJobs_Cleanup");

                e.HasIndex(j => j.CreatedAt);
            });

            modelBuilder.Entity<RecurringJob>(e =>
            {
                e.HasIndex(r => r.Name).IsUnique();
                e.HasIndex(r => new { r.IsActive, r.NextRunAt });
            });

            return modelBuilder;
        }
    }
}
