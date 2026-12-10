using System.Threading.Channels;
using System.Runtime.ExceptionServices;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.Runtime
{
    public sealed record GlobalDomainRuntimeOptions(
        int QueueCapacity,
        TimeSpan MaintenanceInterval,
        int MaxDrainPerCycle)
    {
        public static GlobalDomainRuntimeOptions FromEnvironment()
        {
            return new GlobalDomainRuntimeOptions(
                ReadBoundedInt("LYOMIR2_GLOBAL_DOMAIN_QUEUE_CAPACITY", 1024, 16, 65_536),
                TimeSpan.FromMilliseconds(ReadBoundedInt("LYOMIR2_GLOBAL_DOMAIN_MAINTENANCE_MS", 10_000, 100, 3_600_000)),
                ReadBoundedInt("LYOMIR2_GLOBAL_DOMAIN_MAX_DRAIN", 256, 1, 65_536));
        }

        private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
        {
            var raw = Environment.GetEnvironmentVariable(name);
            if (!int.TryParse(raw, out var value))
            {
                return fallback;
            }

            return Math.Clamp(value, minimum, maximum);
        }
    }

    public readonly record struct GlobalDomainRuntimeMetrics(
        int QueueCapacity,
        int Pending,
        long Enqueued,
        long Rejected,
        long Drained,
        long Failed,
        long MaintenanceRuns,
        long MaintenanceCoalesced,
        int Running,
        int WriterThreadId,
        bool StateWritesEnabled);

    public sealed class GlobalDomainRuntimeService : IHostedService, IDisposable
    {
        private readonly GlobalDomainRuntimeOptions _options;
        private readonly Channel<GlobalDomainWorkItem> _queue;
        private readonly AutoResetEvent _signal = new(false);
        private readonly CancellationTokenSource _stop = new();
        private readonly TaskCompletionSource _workerStopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly Action<string> _log;
        private readonly Action _maintenanceAction;
        private readonly bool _usesDefaultMaintenance;
        private readonly bool _stateWriterEnabled;
        private readonly GlobalPostCommitDispatcher _postCommit;
        private Thread _worker;
        private int _running;
        private int _pending;
        private int _maintenanceQueued;
        private int _writerThreadId;
        private long _nextMaintenanceTick;
        private long _nextCastleSaveTick;
        private long _enqueued;
        private long _rejected;
        private long _drained;
        private long _failed;
        private long _maintenanceRuns;
        private long _maintenanceCoalesced;
        private bool _disposed;

        public GlobalDomainRuntimeService()
            : this(GlobalDomainRuntimeOptions.FromEnvironment(), M2Share.MainOutMessage)
        {
        }

        internal GlobalDomainRuntimeService(
            GlobalDomainRuntimeOptions options,
            Action<string> log = null,
            Action maintenanceAction = null,
            SellOffMarketWriterOptions marketWriterOptions = null,
            bool? stateWriterEnabled = null)
        {
            ArgumentNullException.ThrowIfNull(options);
            if (options.QueueCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options));
            }

            if (options.MaintenanceInterval <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(options));
            }

            if (options.MaxDrainPerCycle <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options));
            }

            _options = options;
            _log = log ?? (_ => { });
            _usesDefaultMaintenance = maintenanceAction == null;
            _maintenanceAction = maintenanceAction ?? RunGameMaintenance;
            _stateWriterEnabled = stateWriterEnabled ?? ReadStateWriterEnabled();
            Market = new SellOffMarketRuntimeService(
                marketWriterOptions ?? SellOffMarketWriterOptions.FromEnvironment(options.QueueCapacity),
                _log);
            _postCommit = new GlobalPostCommitDispatcher(
                options.QueueCapacity,
                TimeSpan.FromSeconds(5),
                _log);
            _queue = Channel.CreateBounded<GlobalDomainWorkItem>(new BoundedChannelOptions(options.QueueCapacity)
            {
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false,
                FullMode = BoundedChannelFullMode.Wait
            });
        }

        public SellOffMarketRuntimeService Market { get; }

        public GlobalPostCommitMetrics PostCommitMetrics => _postCommit.Metrics;

        internal bool StateWriterEnabled => _stateWriterEnabled;

        public GlobalDomainRuntimeMetrics Metrics => new(
            _options.QueueCapacity,
            Math.Max(0, Volatile.Read(ref _pending)),
            Interlocked.Read(ref _enqueued),
            Interlocked.Read(ref _rejected),
            Interlocked.Read(ref _drained),
            Interlocked.Read(ref _failed),
            Interlocked.Read(ref _maintenanceRuns),
            Interlocked.Read(ref _maintenanceCoalesced),
            Volatile.Read(ref _running),
            Volatile.Read(ref _writerThreadId),
            _stateWriterEnabled);

        public Task StartAsync(CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return Task.CompletedTask;
            }

            _postCommit.Start();
            Market.StartWriter();
            Volatile.Write(ref _nextMaintenanceTick, Environment.TickCount64);
            Volatile.Write(
                ref _nextCastleSaveTick,
                Environment.TickCount64 + (_usesDefaultMaintenance
                    ? GetCastleSaveIntervalMilliseconds()
                    : 60_000L));
            _worker = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = "LyoMir2 Global Domain"
            };
            _worker.Start();
            PublishMetrics();
            return Task.CompletedTask;
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            if (Interlocked.Exchange(ref _running, 0) != 0)
            {
                _stop.Cancel();
                _queue.Writer.TryComplete();
                _signal.Set();
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                try
                {
                    await _workerStopped.Task.WaitAsync(timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    _log("[GlobalDomain] WARN global domain worker did not stop before the shutdown deadline.");
                }
            }
            if (_workerStopped.Task.IsCompleted)
            {
                _postCommit.Stop();
            }
            Market.StopWriter();
            PublishMetrics();
        }

        public bool TryRequestMaintenance(long sourceTick)
        {
            ThrowIfDisposed();
            if (Interlocked.CompareExchange(ref _maintenanceQueued, 1, 0) != 0)
            {
                Interlocked.Increment(ref _maintenanceCoalesced);
                return true;
            }

            if (TryEnqueue(GlobalDomainWorkItem.Maintenance(sourceTick)))
            {
                return true;
            }

            Volatile.Write(ref _maintenanceQueued, 0);
            return false;
        }

        public bool TryEnqueueCommand(string domain, string reason, Action action)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("Global domain cannot be empty.", nameof(domain));
            }

            ArgumentNullException.ThrowIfNull(action);
            return TryEnqueue(GlobalDomainWorkItem.Command(domain, reason ?? string.Empty, action));
        }

        internal void ExecuteStateWrite(string domain, string reason, Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            ExecuteStateWrite(
                domain,
                reason,
                () =>
                {
                    action();
                    return true;
                });
        }

        internal TResult ExecuteStateWrite<TResult>(string domain, string reason, Func<TResult> action)
        {
            ThrowIfDisposed();
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("Global domain cannot be empty.", nameof(domain));
            }

            ArgumentNullException.ThrowIfNull(action);
            if (!_stateWriterEnabled ||
                Environment.CurrentManagedThreadId == Volatile.Read(ref _writerThreadId))
            {
                return action();
            }

            if (Volatile.Read(ref _running) == 0)
            {
                if (!_stop.IsCancellationRequested || _workerStopped.Task.IsCompleted)
                {
                    return action();
                }

                Interlocked.Increment(ref _rejected);
                PublishMetrics();
                throw new InvalidOperationException("全局领域 Writer 正在停止，状态写被拒绝: " + domain + '/' + reason);
            }

            var command = new GlobalDomainResultCommand<TResult>(action);
            if (!TryEnqueue(GlobalDomainWorkItem.Command(domain, reason ?? string.Empty, command.Execute)))
            {
                throw new InvalidOperationException("全局领域 Writer 有界队列已满，状态写被拒绝: " + domain + '/' + reason);
            }

            return command.Wait();
        }

        internal void EnqueuePostCommit(string domain, string reason, Action action)
        {
            _postCommit.Enqueue(domain, reason, action);
        }

        internal int DrainForValidation(int maxItems)
        {
            if (maxItems <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxItems));
            }

            return Drain(maxItems);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                StopAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            catch
            {
                // Dispose must not hide the original shutdown path exception.
            }

            _stop.Dispose();
            _signal.Dispose();
            _postCommit.Dispose();
            Market.Dispose();
            _disposed = true;
        }

        private bool TryEnqueue(in GlobalDomainWorkItem item)
        {
            if (!_queue.Writer.TryWrite(item))
            {
                Interlocked.Increment(ref _rejected);
                PublishMetrics();
                return false;
            }

            Interlocked.Increment(ref _pending);
            Interlocked.Increment(ref _enqueued);
            _signal.Set();
            PublishMetrics();
            return true;
        }

        private void WorkerLoop()
        {
            Volatile.Write(ref _writerThreadId, Environment.CurrentManagedThreadId);
            PublishMetrics();
            try
            {
                while (!_stop.IsCancellationRequested)
                {
                    QueueMaintenanceIfDue();
                    var drained = Drain(_options.MaxDrainPerCycle);
                    if (drained > 0)
                    {
                        continue;
                    }

                    _signal.WaitOne(GetWaitTimeout());
                }
            }
            catch (OperationCanceledException) when (_stop.IsCancellationRequested)
            {
            }
            finally
            {
                Drain(int.MaxValue);
                Volatile.Write(ref _running, 0);
                Volatile.Write(ref _writerThreadId, 0);
                _workerStopped.TrySetResult();
                PublishMetrics();
            }
        }

        private TimeSpan GetWaitTimeout()
        {
            var remaining = Volatile.Read(ref _nextMaintenanceTick) - Environment.TickCount64;
            if (remaining <= 0)
            {
                return TimeSpan.Zero;
            }

            var maximum = _options.MaintenanceInterval;
            if (remaining > maximum.TotalMilliseconds)
            {
                return maximum;
            }

            return TimeSpan.FromMilliseconds(Math.Max(1, remaining));
        }

        private void QueueMaintenanceIfDue()
        {
            var now = Environment.TickCount64;
            var due = Volatile.Read(ref _nextMaintenanceTick);
            if (now < due)
            {
                return;
            }

            Volatile.Write(ref _nextMaintenanceTick, now + (long)_options.MaintenanceInterval.TotalMilliseconds);
            TryRequestMaintenance(HUtil32.GetTickCount());
        }

        private int Drain(int maxItems)
        {
            var drained = 0;
            while (drained < maxItems && _queue.Reader.TryRead(out var item))
            {
                Interlocked.Decrement(ref _pending);
                Execute(item);
                drained++;
            }

            if (drained > 0) PublishMetrics();
            return drained;
        }

        private void Execute(in GlobalDomainWorkItem item)
        {
            try
            {
                if (item.Kind == GlobalDomainWorkKind.Maintenance)
                {
                    RunMaintenance();
                }
                else
                {
                    item.Action?.Invoke();
                }

                Interlocked.Increment(ref _drained);
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref _failed);
                _log("[GlobalDomain] ERROR " + item.Describe() + ": " + ex.Message);
                PublishMetrics();
            }
            finally
            {
                if (item.Kind == GlobalDomainWorkKind.Maintenance)
                {
                    Volatile.Write(ref _maintenanceQueued, 0);
                }
            }
        }

        private void RunMaintenance()
        {
            _maintenanceAction();
            Interlocked.Increment(ref _maintenanceRuns);
        }

        private void RunGameMaintenance()
        {
            RunMaintenanceDomain("guild", () => M2Share.GuildManager?.Run());
            RunMaintenanceDomain("castle", RunCastleMaintenance);
            RunMaintenanceDomain("ranking", ScriptRankingService.RefreshRankSnapshots);
        }

        private void RunCastleMaintenance()
        {
            var castleManager = M2Share.CastleManager;
            castleManager?.Run();
            if (castleManager == null)
            {
                return;
            }

            var now = Environment.TickCount64;
            if (now < Volatile.Read(ref _nextCastleSaveTick))
            {
                return;
            }

            Volatile.Write(ref _nextCastleSaveTick, now + GetCastleSaveIntervalMilliseconds());
            castleManager.Save();
        }

        private void RunMaintenanceDomain(string domain, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Interlocked.Increment(ref _failed);
                _log("[GlobalDomain] ERROR maintenance domain=" + domain + ": " + ex.Message);
            }
        }

        private static long GetCastleSaveIntervalMilliseconds()
        {
            return Math.Max(1_000L, M2Share.g_Config?.dwConsoleShowUserCountTime ?? 60_000L);
        }

        private static bool ReadStateWriterEnabled()
        {
            string mode = Environment.GetEnvironmentVariable("LYOMIR2_GLOBAL_STATE_WRITER_MODE")
                ?.Trim()
                .ToUpperInvariant() ?? string.Empty;
            return mode is not ("DISABLED" or "OFF" or "FALSE" or "0");
        }

        private void PublishMetrics()
        {
            GameServerMetrics.PublishGlobalDomainStateWriter(Metrics);
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(GlobalDomainRuntimeService));
            }
        }

        private enum GlobalDomainWorkKind : byte
        {
            Maintenance = 1,
            Command = 2
        }

        private readonly struct GlobalDomainWorkItem
        {
            private GlobalDomainWorkItem(
                GlobalDomainWorkKind kind,
                long sourceTick,
                string domain,
                string reason,
                Action action)
            {
                Kind = kind;
                SourceTick = sourceTick;
                Domain = domain;
                Reason = reason;
                Action = action;
            }

            public GlobalDomainWorkKind Kind { get; }

            public long SourceTick { get; }

            public string Domain { get; }

            public string Reason { get; }

            public Action Action { get; }

            public static GlobalDomainWorkItem Maintenance(long sourceTick)
                => new(GlobalDomainWorkKind.Maintenance, sourceTick, "maintenance", "guild-castle", null);

            public static GlobalDomainWorkItem Command(string domain, string reason, Action action)
                => new(GlobalDomainWorkKind.Command, 0, domain, reason, action);

            public string Describe()
                => Kind == GlobalDomainWorkKind.Maintenance
                    ? "maintenance tick=" + SourceTick
                    : "command domain=" + Domain + " reason=" + Reason;
        }

        private sealed class GlobalDomainResultCommand<TResult>
        {
            private readonly Func<TResult> _action;
            private readonly TaskCompletionSource<TResult> _completion =
                new(TaskCreationOptions.RunContinuationsAsynchronously);

            public GlobalDomainResultCommand(Func<TResult> action)
            {
                _action = action;
            }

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
}
