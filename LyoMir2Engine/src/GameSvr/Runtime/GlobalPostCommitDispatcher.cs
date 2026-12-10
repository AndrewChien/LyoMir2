using System.Threading.Channels;

namespace GameSvr.Runtime
{
    public readonly record struct GlobalPostCommitMetrics(
        int QueueCapacity,
        int Pending,
        long Enqueued,
        long BackpressureWaits,
        long Rejected,
        long Drained,
        long Failed,
        long StopTimeouts,
        int Running,
        int ThreadId);

    internal sealed class GlobalPostCommitDispatcher : IDisposable
    {
        private readonly int _queueCapacity;
        private readonly TimeSpan _stopTimeout;
        private readonly Action<string> _log;
        private readonly Channel<PostCommitWorkItem> _queue;
        private readonly AutoResetEvent _signal = new(false);
        private Thread _thread;
        private int _state;
        private int _pending;
        private int _threadId;
        private long _enqueued;
        private long _backpressureWaits;
        private long _rejected;
        private long _drained;
        private long _failed;
        private long _stopTimeouts;
        private bool _disposed;

        internal GlobalPostCommitDispatcher(
            int queueCapacity,
            TimeSpan stopTimeout,
            Action<string> log)
        {
            if (queueCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(queueCapacity));
            }
            if (stopTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(stopTimeout));
            }

            _queueCapacity = queueCapacity;
            _stopTimeout = stopTimeout;
            _log = log ?? (_ => { });
            _queue = Channel.CreateBounded<PostCommitWorkItem>(new BoundedChannelOptions(queueCapacity)
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false,
                FullMode = BoundedChannelFullMode.Wait
            });
        }

        internal GlobalPostCommitMetrics Metrics => new(
            _queueCapacity,
            Math.Max(0, Volatile.Read(ref _pending)),
            Interlocked.Read(ref _enqueued),
            Interlocked.Read(ref _backpressureWaits),
            Interlocked.Read(ref _rejected),
            Interlocked.Read(ref _drained),
            Interlocked.Read(ref _failed),
            Interlocked.Read(ref _stopTimeouts),
            Volatile.Read(ref _state) == 1 ? 1 : 0,
            Volatile.Read(ref _threadId));

        internal void Start()
        {
            ThrowIfDisposed();
            if (Interlocked.CompareExchange(ref _state, 1, 0) != 0)
            {
                return;
            }

            _thread = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = "LyoMir2 Global PostCommit"
            };
            _thread.Start();
            PublishMetrics();
        }

        internal void Enqueue(string domain, string reason, Action action)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(action);
            int state = Volatile.Read(ref _state);
            if (state is 0 or 3 || Environment.CurrentManagedThreadId == Volatile.Read(ref _threadId))
            {
                action();
                return;
            }
            if (state != 1)
            {
                Reject(domain, reason, null);
            }

            var item = new PostCommitWorkItem(domain ?? string.Empty, reason ?? string.Empty, action);
            Interlocked.Increment(ref _pending);
            try
            {
                if (!_queue.Writer.TryWrite(item))
                {
                    Interlocked.Increment(ref _backpressureWaits);
                    PublishMetrics();
                    _queue.Writer.WriteAsync(item).AsTask().GetAwaiter().GetResult();
                }
            }
            catch (Exception ex)
            {
                Interlocked.Decrement(ref _pending);
                Reject(domain, reason, ex);
            }

            Interlocked.Increment(ref _enqueued);
            _signal.Set();
            PublishMetrics();
        }

        internal bool Stop()
        {
            int state = Volatile.Read(ref _state);
            if (state is 0 or 3)
            {
                return true;
            }
            if (state == 1 && Interlocked.CompareExchange(ref _state, 2, 1) == 1)
            {
                _queue.Writer.TryComplete();
                _signal.Set();
            }

            Thread thread = _thread;
            if (thread == null || thread == Thread.CurrentThread)
            {
                return false;
            }

            bool stopped = thread.Join(_stopTimeout);
            if (!stopped)
            {
                Interlocked.Increment(ref _stopTimeouts);
                _log("[GlobalDomain] WARN post-commit dispatcher did not stop before the shutdown deadline.");
            }
            PublishMetrics();
            return stopped;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            if (Stop())
            {
                _signal.Dispose();
                _disposed = true;
            }
        }

        private void WorkerLoop()
        {
            Volatile.Write(ref _threadId, Environment.CurrentManagedThreadId);
            PublishMetrics();
            try
            {
                while (Volatile.Read(ref _state) == 1)
                {
                    if (Drain() == 0)
                    {
                        _signal.WaitOne();
                    }
                }
                Drain();
            }
            finally
            {
                Volatile.Write(ref _threadId, 0);
                if (Volatile.Read(ref _state) == 2)
                {
                    Volatile.Write(ref _state, 3);
                }
                PublishMetrics();
            }
        }

        private int Drain()
        {
            int count = 0;
            while (_queue.Reader.TryRead(out PostCommitWorkItem item))
            {
                Interlocked.Decrement(ref _pending);
                try
                {
                    item.Action();
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref _failed);
                    _log("[GlobalDomain] ERROR post-commit " + item.Domain + '/' + item.Reason + ": " + ex.Message);
                }
                Interlocked.Increment(ref _drained);
                count++;
            }
            if (count > 0) PublishMetrics();
            return count;
        }

        private void Reject(string domain, string reason, Exception innerException)
        {
            Interlocked.Increment(ref _rejected);
            PublishMetrics();
            throw new InvalidOperationException(
                "全局提交后执行器正在停止，操作被拒绝: " + domain + '/' + reason,
                innerException);
        }

        private void PublishMetrics()
        {
            GameServerMetrics.PublishGlobalPostCommit(Metrics);
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(GlobalPostCommitDispatcher));
            }
        }

        private readonly record struct PostCommitWorkItem(
            string Domain,
            string Reason,
            Action Action);
    }
}
