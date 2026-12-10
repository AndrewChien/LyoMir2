using System.Reflection;
using RobotSvr.Host;

namespace Robot.Core.Tests;

[Collection(TimingSensitiveTestsCollection.Name)]
public sealed class ProtocolRobotFleetArchitectureTests
{
    [Fact]
    public async Task OneSchedulerTimerDrivesManySessions()
    {
        var scheduler = new ProtocolRobotFleetScheduler(decisionIntervalMilliseconds: 10);
        CountingSession[] sessions = Enumerable.Range(0, 256)
            .Select(static _ => new CountingSession())
            .ToArray();
        ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration[] registrations = sessions
            .Select(scheduler.Register)
            .ToArray();
        using var cancellation = new CancellationTokenSource();
        Task schedulerTask = scheduler.RunAsync(cancellation.Token);
        var firstDecisionDeadlineUtc = DateTime.UtcNow.AddSeconds(2);
        while (sessions.Any(static session => session.DecisionCount == 0))
        {
            Assert.True(DateTime.UtcNow < firstDecisionDeadlineUtc,
                "Not every session received its first scheduler decision in time.");
            await Task.Delay(10);
        }

        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => schedulerTask);

        Assert.Equal(1, scheduler.TimerCreationCount);
        Assert.True(scheduler.TickCount > 0);
        Assert.Equal(sessions.Length, scheduler.ActiveSessionCount);
        Assert.All(sessions, static session => Assert.True(session.DecisionCount > 0));

        foreach (ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration registration in registrations)
        {
            await registration.DisposeAsync();
        }

        Assert.Equal(0, scheduler.ActiveSessionCount);
    }

    [Fact]
    public async Task DecisionFailureIsIsolatedFromOtherScheduledSessions()
    {
        var scheduler = new ProtocolRobotFleetScheduler(decisionIntervalMilliseconds: 10);
        var healthy = new CountingSession();
        var failing = new CountingSession(failFirstDecision: true);
        ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration healthyRegistration =
            scheduler.Register(healthy);
        ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration failingRegistration =
            scheduler.Register(failing);
        using var cancellation = new CancellationTokenSource();
        Task schedulerTask = scheduler.RunAsync(cancellation.Token);

        Exception failure = await failingRegistration.Failure.WaitAsync(TimeSpan.FromSeconds(1));
        var healthyDeadlineUtc = DateTime.UtcNow.AddSeconds(2);
        while (healthy.DecisionCount <= 1)
        {
            Assert.True(DateTime.UtcNow < healthyDeadlineUtc, "Healthy session did not receive a second scheduler decision in time.");
            await Task.Delay(10);
        }

        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => schedulerTask);

        Assert.Contains("模拟决策失败", failure.Message, StringComparison.Ordinal);
        Assert.Equal(1, failing.DecisionCount);
        Assert.True(healthy.DecisionCount > 1);
        Assert.Equal(1, scheduler.ActiveSessionCount);

        await failingRegistration.DisposeAsync();
        await healthyRegistration.DisposeAsync();
        Assert.Equal(0, scheduler.ActiveSessionCount);
    }
    [Fact]
    public void SessionHasNoPrivateTimerOrThreadAndGatewayUsesSharedBuffers()
    {
        string repositoryRoot = FindRepositoryRoot();
        string sessionSource = File.ReadAllText(Path.Combine(
            repositoryRoot,
            "src", "RobotSvr",
            "Host",
            "ProtocolRobotSession.cs"));
        string schedulerSource = File.ReadAllText(Path.Combine(
            repositoryRoot,
            "src", "RobotSvr",
            "Host",
            "ProtocolRobotFleetScheduler.cs"));
        string gatewaySource = File.ReadAllText(Path.Combine(
            repositoryRoot,
            "src", "RobotSvr",
            "Host",
            "ProtocolGatewayConnection.cs"));

        Assert.DoesNotContain("Task.Delay", sessionSource, StringComparison.Ordinal);
        Assert.DoesNotContain("PeriodicTimer", sessionSource, StringComparison.Ordinal);
        Assert.DoesNotContain("new Timer", sessionSource, StringComparison.Ordinal);
        Assert.DoesNotContain("new Thread", sessionSource, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(schedulerSource, "new PeriodicTimer"));
        Assert.Contains("PooledByteBuffer.Rent", gatewaySource, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", gatewaySource, StringComparison.Ordinal);
        Assert.Contains("MaximumFrameBytes = 1024 * 1024", gatewaySource, StringComparison.Ordinal);
        Assert.DoesNotContain("new byte[4096]", gatewaySource, StringComparison.Ordinal);
    }

    [Fact]
    public void StaticMapSummaryAndBehaviorConfigurationAreShared()
    {
        FieldInfo? unknownMap = typeof(ProtocolRobotPerceptionState).GetField(
            "UnknownMap",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(unknownMap);
        var behavior = new Robot.Core.RobotBehaviorConfig { SearchRange = 30 };
        var template = new Robot.Core.RobotConfiguration(
            new Robot.Core.RobotIdentity(1),
            randomSeed: 10,
            behavior);
        Robot.Core.RobotConfiguration first = template.CreateForIdentity(
            new Robot.Core.RobotIdentity(2),
            randomSeed: 11);
        Robot.Core.RobotConfiguration second = template.CreateForIdentity(
            new Robot.Core.RobotIdentity(3),
            randomSeed: 12);

        Assert.True(unknownMap.IsInitOnly);
        Assert.Same(template.Behavior, first.Behavior);
        Assert.Same(template.Behavior, second.Behavior);
        Assert.NotEqual(first.Identity, second.Identity);
        Assert.NotEqual(first.RandomSeed, second.RandomSeed);
    }

    private static int CountOccurrences(string source, string value)
    {
        int count = 0;
        int offset = 0;
        while ((offset = source.IndexOf(value, offset, StringComparison.Ordinal)) >= 0)
        {
            count++;
            offset += value.Length;
        }

        return count;
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("无法从测试输出目录定位 LyoMir2.sln。");
    }

    private sealed class CountingSession : IProtocolRobotSession
    {
        private readonly bool _failFirstDecision;
        private int _decisionCount;

        public CountingSession(bool failFirstDecision = false)
        {
            _failFirstDecision = failFirstDecision;
        }

        public long CommandCount => 0;

        public int DecisionCount => Volatile.Read(ref _decisionCount);

        public Task RunReceiveAsync(CancellationToken cancellationToken = default)
        {
            return Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        public Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int count = Interlocked.Increment(ref _decisionCount);
            if (_failFirstDecision && count == 1)
            {
                throw new InvalidOperationException("模拟决策失败");
            }

            return Task.FromResult(false);
        }

        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }
}
