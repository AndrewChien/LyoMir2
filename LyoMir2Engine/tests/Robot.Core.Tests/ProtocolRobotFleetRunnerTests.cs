using System.Collections.Concurrent;
using Robot.Core;
using RobotSvr.Host;

namespace Robot.Core.Tests;

public sealed class ProtocolRobotFleetRunnerTests
{
    [Fact]
    public void LiveCliClassifiesValidationLoadAndHostAndExpandsCredentials()
    {
        Assert.False(RobotHostOptions.TryParse(
            ["--live", "--account", "robot{0:D2}", "--password", "p{0}", "--character", "c{0}", "--connections", "2"],
            out _,
            out string missingDuration));
        Assert.Contains("--duration-seconds", missingDuration, StringComparison.Ordinal);

        Assert.True(RobotHostOptions.TryParse(
            [
                "--live",
                "--account", "robot{0:D2}",
                "--password", "p{0}",
                "--character", "角色{0:D2}",
                "--connections", "3",
                "--start-index", "7",
                "--startup-concurrency", "2",
                "--duration-seconds", "30",
                "--robot-id", "100"
            ],
            out RobotHostOptions options,
            out string error),
            error);

        ProtocolRobotFleetOptions fleet = Assert.IsType<ProtocolRobotFleetOptions>(options.Live);
        Assert.Equal(ProtocolRobotWorkloadKind.ExternalLoad, fleet.WorkloadKind);
        Assert.Equal(3, fleet.ConnectionCount);
        Assert.Equal("robot07", fleet.CreateLoginOptions(0).Account);
        Assert.Equal("p9", fleet.CreateLoginOptions(2).Password);
        Assert.Equal("角色09", fleet.CreateLoginOptions(2).Character);

        var validation = fleet with { ConnectionCount = 1 };
        Assert.Equal(ProtocolRobotWorkloadKind.CompatibilityValidation, validation.WorkloadKind);
        var host = validation with { DurationSeconds = null };
        Assert.Equal(ProtocolRobotWorkloadKind.IndependentHost, host.WorkloadKind);
    }

    [Fact]
    public async Task FleetUsesBoundedStartupAndIsolatesIdentityFailureAndSummary()
    {
        var connector = new RecordingConnector(
            connectDelayMilliseconds: 40,
            failAccount: "robot03",
            cancelAccount: "robot04");
        var runner = new ProtocolRobotFleetRunner(connector);
        var options = new ProtocolRobotFleetOptions(
            new ProtocolLoginOptions(
                "127.0.0.1",
                7000,
                "robot{0:D2}",
                "password{0:D2}",
                "角色{0:D2}",
                null,
                250),
            ConnectionCount: 5,
            StartIndex: 1,
            StartupConcurrency: 2,
            DurationSeconds: 10);
        var configuration = new RobotConfiguration(new RobotIdentity(100), 1000);

        ProtocolRobotFleetSummary summary = await runner.RunAsync(options, configuration);

        Assert.Equal(ProtocolRobotWorkloadKind.ExternalLoad, summary.WorkloadKind);
        Assert.Equal(5, summary.RequestedCount);
        Assert.Equal(3, summary.ConnectedCount);
        Assert.Equal(3, summary.CompletedCount);
        Assert.Equal(2, summary.FailedCount);
        Assert.Equal(0, summary.CanceledBeforeConnectCount);
        Assert.Equal(8, summary.CommandCount);
        Assert.InRange(connector.MaximumConcurrentConnects, 1, 2);
        Assert.Equal(
            [101L, 102L, 103L, 104L, 105L],
            connector.Configurations.OrderBy(static item => item.Identity.Value)
                .Select(static item => item.Identity.Value));
        Assert.Equal(5, connector.Configurations.Select(static item => item.Identity.Value).Distinct().Count());
        Assert.Equal(5, connector.Configurations.Select(static item => item.RandomSeed).Distinct().Count());
        Assert.All(connector.Configurations, item => Assert.Same(configuration.Behavior, item.Behavior));
        ProtocolRobotSessionResult[] failures = summary.Sessions.Where(static result => result.Failed).ToArray();
        Assert.Contains(failures, static result =>
            result.Account == "robot03" &&
            result.Error!.Contains("拒绝登录", StringComparison.Ordinal));
        Assert.Contains(failures, static result =>
            result.Account == "robot04" &&
            result.Error!.Contains("网关阶段取消", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FiniteWorkloadCancelsAndDisposesEveryConnectedSessionGracefully()
    {
        var connector = new RecordingConnector(connectDelayMilliseconds: 1, waitForCancellation: true);
        var runner = new ProtocolRobotFleetRunner(connector);
        var options = new ProtocolRobotFleetOptions(
            new ProtocolLoginOptions("localhost", 7000, "a{0}", "p", "c{0}", null, 50),
            ConnectionCount: 3,
            StartIndex: 0,
            StartupConcurrency: 2,
            DurationSeconds: 1);

        ProtocolRobotFleetSummary summary = await runner.RunAsync(
            options,
            new RobotConfiguration(new RobotIdentity(1), 10));

        Assert.Equal(3, summary.ConnectedCount);
        Assert.Equal(3, summary.CompletedCount);
        Assert.Equal(0, summary.FailedCount);
        Assert.Equal(0, summary.CanceledBeforeConnectCount);
        Assert.Equal(3, connector.DisposeCount);
        Assert.All(connector.Sessions, static session => Assert.True(session.SawCancellation));
        Assert.All(connector.Sessions, static session => Assert.True(session.DecisionCount > 0));
    }

    private sealed class RecordingConnector : IProtocolRobotSessionConnector
    {
        private readonly int _connectDelayMilliseconds;
        private readonly string? _failAccount;
        private readonly string? _cancelAccount;
        private readonly bool _waitForCancellation;
        private int _activeConnects;
        private int _maximumConcurrentConnects;
        private int _disposeCount;

        public RecordingConnector(
            int connectDelayMilliseconds,
            string? failAccount = null,
            string? cancelAccount = null,
            bool waitForCancellation = false)
        {
            _connectDelayMilliseconds = connectDelayMilliseconds;
            _failAccount = failAccount;
            _cancelAccount = cancelAccount;
            _waitForCancellation = waitForCancellation;
        }

        public ConcurrentBag<RobotConfiguration> Configurations { get; } = [];

        public ConcurrentBag<RecordingSession> Sessions { get; } = [];

        public int MaximumConcurrentConnects => Volatile.Read(ref _maximumConcurrentConnects);

        public int DisposeCount => Volatile.Read(ref _disposeCount);

        public async Task<IProtocolRobotSession> ConnectAsync(
            ProtocolLoginOptions login,
            RobotConfiguration configuration,
            CancellationToken cancellationToken = default)
        {
            int active = Interlocked.Increment(ref _activeConnects);
            UpdateMaximum(active);
            try
            {
                await Task.Delay(_connectDelayMilliseconds, cancellationToken);
                Configurations.Add(configuration);
                if (string.Equals(login.Account, _failAccount, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"拒绝登录 {login.Account}");
                }

                if (string.Equals(login.Account, _cancelAccount, StringComparison.Ordinal))
                {
                    throw new OperationCanceledException($"网关阶段取消 {login.Account}");
                }

                var session = new RecordingSession(
                    commandCount: configuration.Identity.Value % 10,
                    waitForCancellation: _waitForCancellation,
                    onDispose: () => Interlocked.Increment(ref _disposeCount));
                Sessions.Add(session);
                return session;
            }
            finally
            {
                Interlocked.Decrement(ref _activeConnects);
            }
        }

        private void UpdateMaximum(int candidate)
        {
            int current;
            do
            {
                current = Volatile.Read(ref _maximumConcurrentConnects);
                if (candidate <= current)
                {
                    return;
                }
            }
            while (Interlocked.CompareExchange(ref _maximumConcurrentConnects, candidate, current) != current);
        }
    }

    private sealed class RecordingSession : IProtocolRobotSession
    {
        private readonly bool _waitForCancellation;
        private readonly Action _onDispose;

        public RecordingSession(long commandCount, bool waitForCancellation, Action onDispose)
        {
            CommandCount = commandCount;
            _waitForCancellation = waitForCancellation;
            _onDispose = onDispose;
        }

        public long CommandCount { get; }

        public bool SawCancellation { get; private set; }

        public int DecisionCount { get; private set; }

        public async Task RunReceiveAsync(CancellationToken cancellationToken = default)
        {
            if (!_waitForCancellation)
            {
                return;
            }

            try
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                SawCancellation = true;
                throw;
            }
        }

        public Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DecisionCount++;
            return Task.FromResult(false);
        }

        public ValueTask DisposeAsync()
        {
            _onDispose();
            return ValueTask.CompletedTask;
        }
    }
}
