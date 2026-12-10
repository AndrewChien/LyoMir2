using Microsoft.Extensions.Hosting;
using System.Text;
using SystemModule.Common;

namespace GameSvr.Runtime
{
    internal sealed class ScriptDatabaseRuntimeOptions
    {
        internal int QueueCapacity { get; init; } = 1024;

        internal int QueueByteCapacity { get; init; } = 8 * 1024 * 1024;

        internal TimeSpan StopTimeout { get; init; } = TimeSpan.FromSeconds(5);

        internal static ScriptDatabaseRuntimeOptions FromEnvironment()
        {
            return new ScriptDatabaseRuntimeOptions
            {
                QueueCapacity = ReadInt("LYOMIR2_SCRIPT_DB_QUEUE_CAPACITY", 1024, 1, 65_536),
                QueueByteCapacity = ReadInt("LYOMIR2_SCRIPT_DB_QUEUE_BYTES", 8 * 1024 * 1024, 1024, 256 * 1024 * 1024)
            };
        }

        private static int ReadInt(string name, int fallback, int minimum, int maximum)
        {
            return int.TryParse(Environment.GetEnvironmentVariable(name), out int value)
                ? Math.Clamp(value, minimum, maximum)
                : fallback;
        }
    }

    internal readonly record struct ScriptDatabaseRuntimeMetrics(
        int QueueCapacity,
        int QueueByteCapacity,
        int Pending,
        int PendingBytes,
        int InFlight,
        int InFlightBytes,
        long Accepted,
        long RejectedCapacity,
        long RejectedStopped,
        long Completed,
        long Failed,
        long CompletionRejected,
        long StopTimeouts,
        int Running,
        int WorkerThreadId);

    internal readonly record struct ScriptDatabaseWorkResult(bool Success, object Value, string Error)
    {
        internal static ScriptDatabaseWorkResult Succeeded(object value = null) => new(true, value, string.Empty);

        internal static ScriptDatabaseWorkResult Failed(string error) => new(false, null, error ?? string.Empty);
    }

    internal sealed class ScriptDatabaseRuntimeService : IHostedService, IDisposable
    {
        private readonly ScriptDatabaseRuntimeOptions _options;
        private readonly BoundedPayloadChannel<WorkItem> _queue;
        private readonly AutoResetEvent _signal = new(false);
        private readonly Action<string> _log;
        private readonly Func<string, string, Action, bool> _completionDispatcher;
        private Thread _worker;
        private int _state;
        private int _workerThreadId;
        private int _inFlight;
        private int _inFlightBytes;
        private long _accepted;
        private long _rejectedCapacity;
        private long _rejectedStopped;
        private long _completed;
        private long _failed;
        private long _completionRejected;
        private long _stopTimeouts;
        private bool _disposed;

        internal ScriptDatabaseRuntimeService()
            : this(ScriptDatabaseRuntimeOptions.FromEnvironment(), M2Share.MainOutMessage, null)
        {
        }

        internal ScriptDatabaseRuntimeService(
            ScriptDatabaseRuntimeOptions options,
            Action<string> log,
            Func<string, string, Action, bool> completionDispatcher)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (options.QueueCapacity <= 0 || options.QueueByteCapacity <= 0 || options.StopTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(options));
            }

            _log = log ?? (_ => { });
            _completionDispatcher = completionDispatcher ?? DispatchToWorld;
            _queue = new BoundedPayloadChannel<WorkItem>(
                options.QueueCapacity,
                options.QueueByteCapacity,
                static item => item.PayloadBytes,
                singleReader: true);
        }

        internal ScriptDatabaseRuntimeMetrics Metrics => new(
            _options.QueueCapacity,
            _options.QueueByteCapacity,
            _queue.PendingCount,
            _queue.PendingBytes,
            Volatile.Read(ref _inFlight),
            Volatile.Read(ref _inFlightBytes),
            Interlocked.Read(ref _accepted),
            Interlocked.Read(ref _rejectedCapacity),
            Interlocked.Read(ref _rejectedStopped),
            Interlocked.Read(ref _completed),
            Interlocked.Read(ref _failed),
            Interlocked.Read(ref _completionRejected),
            Interlocked.Read(ref _stopTimeouts),
            Volatile.Read(ref _state) == 1 ? 1 : 0,
            Volatile.Read(ref _workerThreadId));

        public Task StartAsync(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            if (Interlocked.CompareExchange(ref _state, 1, 0) != 0)
            {
                return Task.CompletedTask;
            }

            _worker = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = "LyoMir2 Script Database"
            };
            _worker.Start();
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            int previous = Interlocked.CompareExchange(ref _state, 2, 1);
            if (previous == 0)
            {
                Volatile.Write(ref _state, 3);
                return Task.CompletedTask;
            }
            if (previous is 2 or 3)
            {
                return Task.CompletedTask;
            }

            _queue.TryComplete();
            _signal.Set();
            Thread worker = _worker;
            if (worker == null || worker == Thread.CurrentThread)
            {
                return Task.CompletedTask;
            }

            TimeSpan timeout = cancellationToken.CanBeCanceled
                ? TimeSpan.FromMilliseconds(Math.Min(_options.StopTimeout.TotalMilliseconds, 1000))
                : _options.StopTimeout;
            if (!worker.Join(timeout))
            {
                Interlocked.Increment(ref _stopTimeouts);
                SafeLog("[ScriptDatabase] WARN 数据库工作者未在停服期限内退出，剩余任务将明确取消或由后台线程终止。");
            }

            return Task.CompletedTask;
        }

        internal bool TryEnqueue(
            string domain,
            string reason,
            int payloadBytes,
            Func<ScriptDatabaseWorkResult> execute,
            Action<ScriptDatabaseWorkResult> completion = null)
        {
            ThrowIfDisposed();
            ArgumentNullException.ThrowIfNull(execute);
            if (payloadBytes < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(payloadBytes));
            }
            if (Volatile.Read(ref _state) != 1)
            {
                Interlocked.Increment(ref _rejectedStopped);
                return false;
            }

            var item = new WorkItem(
                domain ?? string.Empty,
                reason ?? string.Empty,
                Math.Max(1, payloadBytes),
                execute,
                completion);
            if (!_queue.TryWrite(item))
            {
                Interlocked.Increment(ref _rejectedCapacity);
                return false;
            }

            Interlocked.Increment(ref _accepted);
            _signal.Set();
            return true;
        }

        internal static int EstimateUtf8Payload(string value, int fixedBytes = 128)
        {
            int textBytes = string.IsNullOrEmpty(value) ? 0 : Encoding.UTF8.GetByteCount(value);
            return textBytes > int.MaxValue - fixedBytes ? int.MaxValue : textBytes + fixedBytes;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            StopAsync(CancellationToken.None).GetAwaiter().GetResult();
            if (_worker == null || !_worker.IsAlive)
            {
                _signal.Dispose();
            }
            _disposed = true;
        }

        private void WorkerLoop()
        {
            Volatile.Write(ref _workerThreadId, Environment.CurrentManagedThreadId);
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
                Volatile.Write(ref _workerThreadId, 0);
                Volatile.Write(ref _state, 3);
            }
        }

        private int Drain()
        {
            int drained = 0;
            while (_queue.TryRead(out WorkItem item))
            {
                Volatile.Write(ref _inFlightBytes, item.PayloadBytes);
                Volatile.Write(ref _inFlight, 1);
                ScriptDatabaseWorkResult result;
                try
                {
                    result = item.Execute();
                }
                catch (Exception ex)
                {
                    result = ScriptDatabaseWorkResult.Failed(ex.Message);
                }

                if (result.Success)
                {
                    Interlocked.Increment(ref _completed);
                }
                else
                {
                    Interlocked.Increment(ref _failed);
                    SafeLog("[ScriptDatabase] ERROR domain=" + item.Domain + " reason=" + item.Reason + " error=" + result.Error);
                }

                bool completionAccepted = true;
                if (item.Completion != null)
                {
                    try
                    {
                        completionAccepted = _completionDispatcher(
                            item.Domain,
                            item.Reason,
                            () => item.Completion(result));
                    }
                    catch (Exception ex)
                    {
                        completionAccepted = false;
                        SafeLog("[ScriptDatabase] ERROR 完成结果交接异常: " + ex.Message);
                    }
                }
                if (!completionAccepted)
                {
                    Interlocked.Increment(ref _completionRejected);
                    SafeLog("[ScriptDatabase] WARN 完成结果因世界交接满载或停服被拒绝: " + item.Domain + '/' + item.Reason);
                }
                Volatile.Write(ref _inFlight, 0);
                Volatile.Write(ref _inFlightBytes, 0);
                drained++;
            }

            return drained;
        }

        private static bool DispatchToWorld(string domain, string reason, Action completion)
        {
            UserEngine userEngine = M2Share.UserEngine;
            return userEngine != null
                && userEngine.IsWorldThreadRunningForValidation
                && userEngine.EnqueueWorldDomainCommand("script-database/" + domain, reason, completion);
        }

        private void SafeLog(string message)
        {
            try
            {
                _log(message);
            }
            catch
            {
                // 日志故障不能终止数据库工作者。
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ScriptDatabaseRuntimeService));
            }
        }

        private readonly record struct WorkItem(
            string Domain,
            string Reason,
            int PayloadBytes,
            Func<ScriptDatabaseWorkResult> Execute,
            Action<ScriptDatabaseWorkResult> Completion);
    }
}
