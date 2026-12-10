using System.Runtime.ExceptionServices;
using System.Threading.Channels;

namespace GameSvr.Runtime
{
    public sealed record SellOffMarketWriterOptions(
        bool Enabled,
        int QueueCapacity,
        TimeSpan StopTimeout)
    {
        public static SellOffMarketWriterOptions Disabled { get; } =
            new(false, 1, TimeSpan.FromSeconds(5));

        internal static SellOffMarketWriterOptions FromEnvironment(int fallbackCapacity)
        {
            string mode = Environment.GetEnvironmentVariable("LYOMIR2_GLOBAL_MARKET_WRITER_MODE")
                ?.Trim()
                .ToUpperInvariant() ?? string.Empty;
            bool enabled = mode switch
            {
                "" or "AUTHORITY" or "ENABLED" or "1" or "TRUE" or "ON" => true,
                _ => false
            };
            return new SellOffMarketWriterOptions(
                enabled,
                ReadBoundedInt(
                    "LYOMIR2_GLOBAL_MARKET_QUEUE_CAPACITY",
                    fallbackCapacity,
                    16,
                    65_536),
                TimeSpan.FromMilliseconds(ReadBoundedInt(
                    "LYOMIR2_GLOBAL_MARKET_STOP_TIMEOUT_MS",
                    5_000,
                    100,
                    60_000)));
        }

        private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
        {
            return int.TryParse(Environment.GetEnvironmentVariable(name), out int value)
                ? Math.Clamp(value, minimum, maximum)
                : Math.Clamp(fallback, minimum, maximum);
        }
    }

    public readonly record struct SellOffMarketWriterMetrics(
        bool Enabled,
        int QueueCapacity,
        int Pending,
        long Enqueued,
        long Rejected,
        long Drained,
        long Failed,
        long StopTimeouts,
        int Running,
        int WriterThreadId);

    public sealed partial class SellOffMarketRuntimeService : IDisposable
    {
        private readonly SellOffMarketWriterOptions _writerOptions;
        private readonly Action<string> _writerLog;
        private Channel<IMarketWriteCommand> _writerQueue;
        private AutoResetEvent _writerSignal;
        private Thread _writerThread;
        private int _writerState;
        private int _writerPending;
        private int _writerThreadId;
        private long _writerEnqueued;
        private long _writerRejected;
        private long _writerDrained;
        private long _writerFailed;
        private long _writerStopTimeouts;

        public SellOffMarketRuntimeService()
            : this(SellOffMarketWriterOptions.Disabled)
        {
        }

        internal SellOffMarketRuntimeService(
            SellOffMarketWriterOptions options,
            Action<string> log = null)
        {
            _writerOptions = options ?? throw new ArgumentNullException(nameof(options));
            if (options.QueueCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options));
            }
            if (options.StopTimeout <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(options));
            }
            _writerLog = log ?? (_ => { });
        }

        public SellOffMarketWriterMetrics WriterMetrics => new(
            _writerOptions.Enabled,
            _writerOptions.QueueCapacity,
            Math.Max(0, Volatile.Read(ref _writerPending)),
            Interlocked.Read(ref _writerEnqueued),
            Interlocked.Read(ref _writerRejected),
            Interlocked.Read(ref _writerDrained),
            Interlocked.Read(ref _writerFailed),
            Interlocked.Read(ref _writerStopTimeouts),
            Volatile.Read(ref _writerState) == 1 ? 1 : 0,
            Volatile.Read(ref _writerThreadId));

        internal void StartWriter()
        {
            if (!_writerOptions.Enabled)
            {
                PublishWriterMetrics();
                return;
            }
            if (Interlocked.CompareExchange(ref _writerState, 1, 0) != 0)
            {
                return;
            }

            _writerQueue = Channel.CreateBounded<IMarketWriteCommand>(new BoundedChannelOptions(
                _writerOptions.QueueCapacity)
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false,
                FullMode = BoundedChannelFullMode.Wait
            });
            _writerSignal = new AutoResetEvent(false);
            _writerThread = new Thread(WriterLoop)
            {
                IsBackground = true,
                Name = "LyoMir2 SellOff Market"
            };
            _writerThread.Start();
            PublishWriterMetrics();
        }

        internal bool StopWriter()
        {
            if (!_writerOptions.Enabled)
            {
                return true;
            }

            int state = Volatile.Read(ref _writerState);
            if (state is 0 or 3)
            {
                return true;
            }
            if (state == 1 && Interlocked.CompareExchange(ref _writerState, 2, 1) == 1)
            {
                _writerQueue.Writer.TryComplete();
                _writerSignal.Set();
            }

            Thread writerThread = _writerThread;
            if (writerThread == null || writerThread == Thread.CurrentThread)
            {
                return false;
            }

            bool stopped = writerThread.Join(_writerOptions.StopTimeout);
            if (stopped)
            {
                Volatile.Write(ref _writerState, 3);
            }
            else
            {
                Interlocked.Increment(ref _writerStopTimeouts);
                _writerLog("[GlobalDomain] WARN sell-off market writer did not stop before the shutdown deadline.");
            }
            PublishWriterMetrics();
            return stopped;
        }

        public void Dispose()
        {
            bool stopped = StopWriter();
            if (stopped)
            {
                _writerSignal?.Dispose();
                _writerSignal = null;
            }
        }

        internal bool TryExecuteWriterCommandForValidation(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            MarketWriteDispatch dispatch = TryDispatchOptionalWrite(
                "validation",
                () =>
                {
                    action();
                    return true;
                },
                out bool result);
            if (dispatch == MarketWriteDispatch.Inline)
            {
                action();
                return true;
            }
            return dispatch == MarketWriteDispatch.Completed && result;
        }

        private bool TryDispatchRequiredWrite(string operation, Action action)
        {
            MarketWriteDispatch dispatch = TryDispatchWrite(
                operation,
                () =>
                {
                    action();
                    return true;
                },
                out _);
            if (dispatch == MarketWriteDispatch.Rejected)
            {
                throw new InvalidOperationException(
                    "寄售市场专用 Writer 已停止或有界队列已满，操作被拒绝: " + operation);
            }
            return dispatch == MarketWriteDispatch.Completed;
        }

        private MarketWriteDispatch TryDispatchOptionalWrite<TResult>(
            string operation,
            Func<TResult> action,
            out TResult result)
        {
            return TryDispatchWrite(operation, action, out result);
        }

        private MarketWriteDispatch TryDispatchWrite<TResult>(
            string operation,
            Func<TResult> action,
            out TResult result)
        {
            result = default;
            int writerState = Volatile.Read(ref _writerState);
            if (!_writerOptions.Enabled || writerState is 0 or 3 ||
                Environment.CurrentManagedThreadId == Volatile.Read(ref _writerThreadId))
            {
                return MarketWriteDispatch.Inline;
            }
            if (writerState != 1)
            {
                RecordWriterRejection();
                return MarketWriteDispatch.Rejected;
            }

            var command = new MarketWriteCommand<TResult>(operation, action);
            Interlocked.Increment(ref _writerPending);
            if (!_writerQueue.Writer.TryWrite(command))
            {
                Interlocked.Decrement(ref _writerPending);
                RecordWriterRejection();
                return MarketWriteDispatch.Rejected;
            }

            Interlocked.Increment(ref _writerEnqueued);
            _writerSignal.Set();
            PublishWriterMetrics();
            result = command.Wait();
            return MarketWriteDispatch.Completed;
        }

        private void WriterLoop()
        {
            Volatile.Write(ref _writerThreadId, Environment.CurrentManagedThreadId);
            PublishWriterMetrics();
            try
            {
                while (Volatile.Read(ref _writerState) == 1)
                {
                    if (DrainWriterQueue() == 0)
                    {
                        _writerSignal.WaitOne();
                    }
                }
                DrainWriterQueue();
            }
            finally
            {
                Volatile.Write(ref _writerThreadId, 0);
                if (Volatile.Read(ref _writerState) == 2)
                {
                    Volatile.Write(ref _writerState, 3);
                }
                PublishWriterMetrics();
            }
        }

        private int DrainWriterQueue()
        {
            int drained = 0;
            while (_writerQueue.Reader.TryRead(out IMarketWriteCommand command))
            {
                Interlocked.Decrement(ref _writerPending);
                try
                {
                    command.Execute();
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref _writerFailed);
                    _writerLog("[GlobalDomain] ERROR market operation=" + command.Operation + ": " + ex.Message);
                }
                Interlocked.Increment(ref _writerDrained);
                drained++;
            }
            if (drained > 0) PublishWriterMetrics();
            return drained;
        }

        private void RecordWriterRejection()
        {
            Interlocked.Increment(ref _writerRejected);
            PublishWriterMetrics();
        }

        private void PublishWriterMetrics()
        {
            GameServerMetrics.PublishSellOffMarketWriter(WriterMetrics);
        }

        private interface IMarketWriteCommand
        {
            string Operation { get; }
            void Execute();
        }

        private sealed class MarketWriteCommand<TResult> : IMarketWriteCommand
        {
            private readonly Func<TResult> _action;
            private readonly TaskCompletionSource<TResult> _completion =
                new(TaskCreationOptions.RunContinuationsAsynchronously);

            public MarketWriteCommand(string operation, Func<TResult> action)
            {
                Operation = operation;
                _action = action ?? throw new ArgumentNullException(nameof(action));
            }

            public string Operation { get; }

            public void Execute()
            {
                try
                {
                    _completion.TrySetResult(_action());
                }
                catch (Exception ex)
                {
                    _completion.TrySetException(ex);
                    throw;
                }
            }

            public TResult Wait()
            {
                try
                {
                    return _completion.Task.GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    ExceptionDispatchInfo.Capture(ex).Throw();
                    throw;
                }
            }
        }
    }

    internal enum MarketWriteDispatch : byte
    {
        Inline = 0,
        Completed = 1,
        Rejected = 2
    }
}
