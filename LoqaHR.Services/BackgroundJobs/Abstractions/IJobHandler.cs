using System.Threading;
using System.Threading.Tasks;

namespace LoqaHR.Services.BackgroundJobs.Abstractions
{
    /// <summary>
    /// أي مهمة في النظام = Payload (بيانات) + Handler (منفذ).
    /// الـ Handler بيتعمله Resolve في Scope جديد لكل تنفيذ، فيقدر يستخدم AppDbContext وأي Service عادي.
    ///
    /// لو الـ Handler رمى Exception المهمة بتتعاد تلقائياً (Retry with backoff)،
    /// ولو رمى <see cref="PermanentJobException"/> بتروح DeadLetter على طول من غير إعادة.
    /// </summary>
    public interface IJobHandler<in TPayload> where TPayload : class
    {
        Task HandleAsync(TPayload payload, JobContext context, CancellationToken cancellationToken);
    }
}
