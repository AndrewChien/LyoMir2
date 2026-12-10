using System.Collections.Concurrent;
using System.Diagnostics;
using Robot.Core;
using RobotSvr.Host;

namespace Robot.Core.Tests;

[Collection(TimingSensitiveTestsCollection.Name)]
public sealed class ProtocolRobotFleetLimitsTests
{
    [Fact]
    public void LiveLimitsAreParsedAndMaximumConnectionsAreEnforced()
    {
        Assert.True(RobotHostOptions.TryParse(
            [
                "--live",
                "--account", "robot{0}",
                "--password", "password{0}",
                "--character", "character{0}",
                "--connections", "4",
                "--duration-seconds", "1",
                "--max-connections", "4",
                "--login-rate", "25",
                "--action-rate", "50",
                "--queue-capacity", "3",
                "--shutdown-grace-seconds", "2"
            ],
            out RobotHostOptions options,
            out string error),
            error);

        Assert.NotNull(options.Live);
        Assert.Equal(4, options.Live.MaxConnections);
        Assert.Equal(25, options.Live.LoginRatePerSecond);
        Assert.Equal(50, options.Live.ActionRatePerSecond);
        Assert.Equal(3, options.Live.QueueCapacity);
        Assert.Equal(2, options.Live.ShutdownGraceSeconds);

        Assert.False(RobotHostOptions.TryParse(
            [
                "--live",
                "--account", "robot{0}",
                "--password", "password{0}",
                "--character", "character{0}",
                "--connections", "5",
                "--duration-seconds", "1",
                "--max-connections", "4"
            ],
            out _,
            out string rejected));
        Assert.Contains("超过配置的最大连接数", rejected, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LoginAdmissionUsesGlobalRateAndBoundedQueue()
    {
        var connector = new TimestampConnector();
        var admission = new ProtocolRobotLoginAdmission(
            connector,
            workerCount: 2,
            loginRatePerSecond: 10,
            queueCapacity: 1);
        using var stop = new CancellationTokenSource();
        using var abort = new CancellationTokenSource();
        Task runner = admission.RunAsync(stop.Token, abort.Token);
        var login = new ProtocolLoginOptions(
            "127.0.0.1",
            7000,
            "account",
            "password",
            "character",
            null,
            10);
        var configuration = new RobotConfiguration(new RobotIdentity(1), 1);

        Task<IProtocolRobotSession>[] requests = Enumerable.Range(0, 3)
            .Select(index => admission.ConnectAsync(
                login with { Account = $"account{index}" },
                configuration.CreateForIdentity(new RobotIdentity(index + 1), (uint)(index + 1))))
            .ToArray();
        IProtocolRobotSession[] sessions = await Task.WhenAll(requests);
        admission.Complete();
        await runner.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Equal(3, connector.ConnectTimestamps.Count);
        long[] timestamps = connector.ConnectTimestamps.Order().ToArray();
        TimeSpan spread = Stopwatch.GetElapsedTime(timestamps[0], timestamps[^1]);
        Assert.True(spread >= TimeSpan.FromMilliseconds(150), $"登录间隔过短：{spread}。");
        Assert.InRange(admission.PeakQueueDepth, 1, 1);
        Assert.True(admission.ThrottledLoginCount >= 2);

        foreach (IProtocolRobotSession session in sessions)
        {
            await session.DisposeAsync();
        }
    }

    [Fact]
    public async Task CanceledLoginDisposesLateConnectorResult()
    {
        var connector = new LateConnector();
        var admission = new ProtocolRobotLoginAdmission(
            connector,
            workerCount: 1,
            loginRatePerSecond: 100,
            queueCapacity: 1);
        using var stop = new CancellationTokenSource();
        using var abort = new CancellationTokenSource();
        Task runner = admission.RunAsync(stop.Token, abort.Token);
        using var requestCancellation = new CancellationTokenSource();
        Task<IProtocolRobotSession> request = admission.ConnectAsync(
            new ProtocolLoginOptions(
                "127.0.0.1",
                7000,
                "account",
                "password",
                "character",
                null,
                10),
            new RobotConfiguration(new RobotIdentity(1), 1),
            requestCancellation.Token);

        await connector.Started.Task.WaitAsync(TimeSpan.FromSeconds(1));
        requestCancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
        connector.Release.TrySetResult();
        await connector.Disposed.Task.WaitAsync(TimeSpan.FromSeconds(1));
        admission.Complete();
        await runner.WaitAsync(TimeSpan.FromSeconds(1));
    }
    [Fact]
    public async Task ActionSchedulerUsesGlobalRateBoundedQueueAndDrainsOnStop()
    {
        var scheduler = new ProtocolRobotFleetScheduler(
            decisionIntervalMilliseconds: 10,
            actionRatePerSecond: 10,
            queueCapacity: 2);
        var first = new TimestampSession();
        var second = new TimestampSession();
        await using ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration firstRegistration =
            scheduler.Register(first);
        await using ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration secondRegistration =
            scheduler.Register(second);
        using var stop = new CancellationTokenSource(TimeSpan.FromMilliseconds(240));
        using var abort = new CancellationTokenSource(TimeSpan.FromSeconds(3));

        await scheduler.RunAsync(stop.Token, abort.Token);

        long[] timestamps = first.DecisionTimestamps
            .Concat(second.DecisionTimestamps)
            .Order()
            .ToArray();
        Assert.True(timestamps.Length >= 2);
        TimeSpan spread = Stopwatch.GetElapsedTime(timestamps[0], timestamps[^1]);
        Assert.True(spread >= TimeSpan.FromMilliseconds(80), $"动作间隔过短：{spread}。");
        Assert.InRange(scheduler.PeakQueueDepth, 1, 2);
        Assert.Equal(0, scheduler.QueueDepth);
        Assert.True(scheduler.ThrottledActionCount > 0);
        Assert.Equal(timestamps.Length, scheduler.ProcessedDecisionCount);
    }

    [Fact]
    public async Task ActionQueuePeakCountsDirectReaderHandoff()
    {
        var scheduler = new ProtocolRobotFleetScheduler(
            decisionIntervalMilliseconds: 10,
            actionRatePerSecond: ProtocolRobotFleetOptions.MaximumRatePerSecond,
            queueCapacity: 1);
        var session = new SignaledDecisionSession();
        await using ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration registration =
            scheduler.Register(session);
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        using var abort = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        Task run = scheduler.RunAsync(stop.Token, abort.Token);
        await session.DecisionObserved.Task.WaitAsync(TimeSpan.FromSeconds(1));
        stop.Cancel();
        await run.WaitAsync(TimeSpan.FromSeconds(1));

        Assert.Equal(1, scheduler.PeakQueueDepth);
        Assert.Equal(0, scheduler.QueueDepth);
    }

    [Fact]
    public async Task FleetReportsGracefulDrainAndQueueMetrics()
    {
        var connector = new DurationConnector();
        var runner = new ProtocolRobotFleetRunner(connector);
        var options = new ProtocolRobotFleetOptions(
            new ProtocolLoginOptions(
                "127.0.0.1",
                7000,
                "account{0}",
                "password{0}",
                "character{0}",
                null,
                10),
            ConnectionCount: 3,
            StartIndex: 0,
            StartupConcurrency: 2,
            DurationSeconds: 1)
        {
            MaxConnections = 3,
            LoginRatePerSecond = 20,
            ActionRatePerSecond = 50,
            QueueCapacity = 2,
            ShutdownGraceSeconds = 2
        };

        ProtocolRobotFleetSummary summary = await runner.RunAsync(
            options,
            new RobotConfiguration(new RobotIdentity(100), 100));

        Assert.True(summary.GracefulShutdownCompleted);
        Assert.InRange(summary.PeakLoginQueueDepth, 1, options.QueueCapacity);
        Assert.InRange(summary.PeakActionQueueDepth, 1, options.QueueCapacity);
        Assert.True(summary.ThrottledLoginCount > 0);
        Assert.True(summary.ThrottledActionCount > 0);
        Assert.Equal(3, connector.DisposeCount);
        Assert.All(connector.Sessions, static session => Assert.False(session.DecisionActiveAtDispose));
    }

    [Fact]
    public async Task FleetAbortsActionDrainWhenGraceDeadlineExpires()
    {
        var connector = new StalledConnector();
        var runner = new ProtocolRobotFleetRunner(connector);
        var options = new ProtocolRobotFleetOptions(
            new ProtocolLoginOptions(
                "127.0.0.1",
                7000,
                "account",
                "password",
                "character",
                null,
                10),
            ConnectionCount: 1,
            StartIndex: 0,
            StartupConcurrency: 1,
            DurationSeconds: 1)
        {
            MaxConnections = 1,
            LoginRatePerSecond = 100,
            ActionRatePerSecond = 100,
            QueueCapacity = 1,
            ShutdownGraceSeconds = 1
        };

        ProtocolRobotFleetSummary summary = await runner.RunAsync(
            options,
            new RobotConfiguration(new RobotIdentity(1), 1));

        Assert.False(summary.GracefulShutdownCompleted);
        Assert.True(connector.Session.DecisionCancellationObserved);
        Assert.False(connector.Session.DecisionActiveAtDispose);
    }

    private sealed class LateConnector : IProtocolRobotSessionConnector
    {
        public TaskCompletionSource Started { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Release { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Disposed { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<IProtocolRobotSession> ConnectAsync(
            ProtocolLoginOptions options,
            RobotConfiguration configuration,
            CancellationToken cancellationToken = default)
        {
            Started.TrySetResult();
            await Release.Task;
            return new LateSession(Disposed);
        }
    }

    private sealed class LateSession : IProtocolRobotSession
    {
        private readonly TaskCompletionSource _disposed;

        public LateSession(TaskCompletionSource disposed)
        {
            _disposed = disposed;
        }

        public long CommandCount => 0;

        public Task RunReceiveAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(false);
        }

        public ValueTask DisposeAsync()
        {
            _disposed.TrySetResult();
            return ValueTask.CompletedTask;
        }
    }
    private sealed class TimestampConnector : IProtocolRobotSessionConnector
    {
        public ConcurrentQueue<long> ConnectTimestamps { get; } = new();

        public Task<IProtocolRobotSession> ConnectAsync(
            ProtocolLoginOptions options,
            RobotConfiguration configuration,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ConnectTimestamps.Enqueue(Stopwatch.GetTimestamp());
            return Task.FromResult<IProtocolRobotSession>(new TimestampSession());
        }
    }

    private sealed class TimestampSession : IProtocolRobotSession
    {
        public ConcurrentQueue<long> DecisionTimestamps { get; } = new();

        public long CommandCount => DecisionTimestamps.Count;

        public Task RunReceiveAsync(CancellationToken cancellationToken = default)
        {
            return Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        public Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DecisionTimestamps.Enqueue(Stopwatch.GetTimestamp());
            return Task.FromResult(true);
        }

        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SignaledDecisionSession : IProtocolRobotSession
    {
        private long _commandCount;

        public TaskCompletionSource DecisionObserved { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public long CommandCount => Interlocked.Read(ref _commandCount);

        public Task RunReceiveAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Interlocked.Increment(ref _commandCount);
            DecisionObserved.TrySetResult();
            return Task.FromResult(true);
        }

        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }

    private sealed class StalledConnector : IProtocolRobotSessionConnector
    {
        public StalledSession Session { get; } = new();

        public Task<IProtocolRobotSession> ConnectAsync(
            ProtocolLoginOptions options,
            RobotConfiguration configuration,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IProtocolRobotSession>(Session);
        }
    }

    private sealed class StalledSession : IProtocolRobotSession
    {
        private int _decisionActive;

        public long CommandCount => 0;

        public bool DecisionCancellationObserved { get; private set; }

        public bool DecisionActiveAtDispose { get; private set; }

        public Task RunReceiveAsync(CancellationToken cancellationToken = default)
        {
            return Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        public async Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            Interlocked.Exchange(ref _decisionActive, 1);
            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                return false;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                DecisionCancellationObserved = true;
                throw;
            }
            finally
            {
                Interlocked.Exchange(ref _decisionActive, 0);
            }
        }

        public ValueTask DisposeAsync()
        {
            DecisionActiveAtDispose = Volatile.Read(ref _decisionActive) != 0;
            return ValueTask.CompletedTask;
        }
    }
    private sealed class DurationConnector : IProtocolRobotSessionConnector
    {
        private int _disposeCount;

        public ConcurrentBag<DurationSession> Sessions { get; } = [];

        public int DisposeCount => Volatile.Read(ref _disposeCount);

        public Task<IProtocolRobotSession> ConnectAsync(
            ProtocolLoginOptions options,
            RobotConfiguration configuration,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var session = new DurationSession(() => Interlocked.Increment(ref _disposeCount));
            Sessions.Add(session);
            return Task.FromResult<IProtocolRobotSession>(session);
        }
    }

    private sealed class DurationSession : IProtocolRobotSession
    {
        private readonly Action _onDispose;
        private int _decisionActive;

        public DurationSession(Action onDispose)
        {
            _onDispose = onDispose;
        }

        public long CommandCount { get; private set; }

        public bool DecisionActiveAtDispose { get; private set; }

        public Task RunReceiveAsync(CancellationToken cancellationToken = default)
        {
            return Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        public async Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            Interlocked.Exchange(ref _decisionActive, 1);
            try
            {
                await Task.Delay(5, cancellationToken);
                CommandCount++;
                return true;
            }
            finally
            {
                Interlocked.Exchange(ref _decisionActive, 0);
            }
        }

        public ValueTask DisposeAsync()
        {
            DecisionActiveAtDispose = Volatile.Read(ref _decisionActive) != 0;
            _onDispose();
            return ValueTask.CompletedTask;
        }
    }
}
