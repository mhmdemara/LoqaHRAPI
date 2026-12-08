using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace LoqaHR.Services.BackgroundJobs.Core
{
    /// <summary>
    /// الـ Channel الداخلي: لما مهمة تتضاف، بنكتب في Channel الطابور بتاعها
    /// فـ Worker فاضي يصحى ويسحبها على طول (من غير ما يستنى الـ Poll).
    /// الداتابيز هي اللي بتضمن عدم الضياع، والـ Channel للسرعة بس.
    /// </summary>
    public sealed class JobSignal
    {
        private readonly ConcurrentDictionary<string, Channel<Guid>> _channels = new(StringComparer.OrdinalIgnoreCase);

        private Channel<Guid> For(string queue) => _channels.GetOrAdd(queue, _ =>
            Channel.CreateBounded<Guid>(new BoundedChannelOptions(10_000)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = false,
                SingleWriter = false,
            }));

        public void Notify(string queue, Guid jobId) => For(queue).Writer.TryWrite(jobId);

        /// <summary>
        /// يستنى لحد ما مهمة جديدة تتضاف للطابور أو الـ timeout يخلص.
        /// بيرجع true لو اتصحى بسبب مهمة جديدة.
        /// </summary>
        public async Task<bool> WaitAsync(string queue, TimeSpan timeout, CancellationToken cancellationToken)
        {
            var reader = For(queue).Reader;
            if (reader.TryRead(out _)) return true;

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(timeout);
            try
            {
                if (await reader.WaitToReadAsync(timeoutCts.Token))
                    return reader.TryRead(out _);
                return false;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return false; // timeout → poll the database
            }
        }
    }
}
