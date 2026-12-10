using System.Collections.Concurrent;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildStateWriterAcceptanceTests
{
    [Fact]
    public async Task GuildScalarAndContestWritesAreSerializedByGlobalWriter()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(256, TimeSpan.FromHours(1), 256),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var guild = new Association("state-validation", service);

        await service.StartAsync(CancellationToken.None);
        int callerThreadId = Environment.CurrentManagedThreadId;
        var writerThreads = new ConcurrentBag<int>();
        await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() =>
        {
            Assert.True(guild.GainExp(1));
            writerThreads.Add(service.ExecuteStateWrite(
                "validation",
                "capture-thread",
                () => Environment.CurrentManagedThreadId));
        })));

        guild.BuildPoint = 10;
        guild.Aurae = 20;
        guild.Stability = 30;
        guild.Flourishing = 40;
        guild.ChiefItemCount = 50;
        guild.m_boEnableAuthAlly = true;
        guild.StartTeamFight();
        await Task.WhenAll(Enumerable.Range(0, 32).Select(index => Task.Run(() =>
        {
            guild.TeamFightWhoWinPoint("member-" + index, 3);
            guild.AddTeamFightMember("member-" + index);
        })));
        guild.EndTeamFight();

        Assert.Equal(64, guild.Experience);
        Assert.Equal(10, guild.BuildPoint);
        Assert.Equal(20, guild.Aurae);
        Assert.Equal(30, guild.Stability);
        Assert.Equal(40, guild.Flourishing);
        Assert.Equal(50, guild.ChiefItemCount);
        Assert.True(guild.m_boEnableAuthAlly);
        Assert.Equal(96, guild.nContestPoint);
        Assert.False(guild.boTeamFight);
        Assert.Equal(32, guild.GetRelationsSnapshot().ContestMembers.Count);
        Assert.Single(writerThreads.Distinct());
        Assert.DoesNotContain(callerThreadId, writerThreads);
        Assert.Equal(service.Metrics.WriterThreadId, writerThreads.First());

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StateWriterUsesHardBackpressureAndRejectsBypassWhileStopping()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(1, TimeSpan.FromHours(1), 1),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        await service.StartAsync(CancellationToken.None);

        Task first = Task.Run(() => service.ExecuteStateWrite("guild", "blocked", () =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
        }));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
        Task second = Task.Run(() => service.ExecuteStateWrite("guild", "queued", () => { }));
        Assert.True(SpinWait.SpinUntil(
            () => service.Metrics.Pending == 1,
            TimeSpan.FromSeconds(5)));
        Assert.Throws<InvalidOperationException>(() =>
            service.ExecuteStateWrite("guild", "overflow", () => { }));

        release.Set();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Throws<InvalidOperationException>(() =>
            service.ExecuteStateWrite("guild", "expected-failure", () =>
                throw new InvalidOperationException("expected state failure")));
        Assert.Equal(7, service.ExecuteStateWrite("guild", "after-failure", () => 7));

        using var stopEntered = new ManualResetEventSlim(false);
        using var stopRelease = new ManualResetEventSlim(false);
        Task blockingStopCommand = Task.Run(() => service.ExecuteStateWrite("guild", "stop-blocked", () =>
        {
            stopEntered.Set();
            Assert.True(stopRelease.Wait(TimeSpan.FromSeconds(5)));
        }));
        Assert.True(stopEntered.Wait(TimeSpan.FromSeconds(5)));
        Task stop = service.StopAsync(CancellationToken.None);
        Assert.True(SpinWait.SpinUntil(
            () => service.Metrics.Running == 0 && service.Metrics.WriterThreadId != 0,
            TimeSpan.FromSeconds(5)));
        Assert.Throws<InvalidOperationException>(() =>
            service.ExecuteStateWrite("guild", "stopping-bypass", () => { }));

        stopRelease.Set();
        await blockingStopCommand.WaitAsync(TimeSpan.FromSeconds(5));
        await stop.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(0, service.Metrics.Pending);
        Assert.True(service.Metrics.Rejected >= 2);
        Assert.True(service.Metrics.Failed >= 1);

        int callerThreadId = Environment.CurrentManagedThreadId;
        Assert.Equal(callerThreadId, service.ExecuteStateWrite(
            "guild",
            "after-stop",
            () => Environment.CurrentManagedThreadId));
    }

    [Fact]
    public void GuildCompatibilityNamesExposeWriterControlledProperties()
    {
        string[] controlledNames =
        {
            nameof(Association.m_nBuildPoint),
            nameof(Association.m_nAurae),
            nameof(Association.m_nStability),
            nameof(Association.m_nFlourishing),
            nameof(Association.m_nChiefItemCount),
            nameof(Association.m_lExperience),
            nameof(Association.m_boEnableAuthAlly)
        };

        foreach (string name in controlledNames)
        {
            Assert.NotNull(typeof(Association).GetProperty(name));
            Assert.Null(typeof(Association).GetField(name));
        }

        Assert.Null(typeof(Association).GetField("TeamFightDeadList"));
        Assert.Equal(
            typeof(List<string>),
            typeof(Association).GetField(
                "_contestMembers",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.FieldType);

        string root = FindRepositoryRoot();
        string association = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs"));
        string runtime = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Runtime", "GlobalDomainRuntimeService.cs"));
        string metrics = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Diagnostics", "GameServerMetrics.cs"));
        Assert.Contains("ExecuteGuildStateWrite", association, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_GLOBAL_STATE_WRITER_MODE", runtime, StringComparison.Ordinal);
        Assert.Contains("GlobalDomainResultCommand<TResult>", runtime, StringComparison.Ordinal);
        Assert.Contains("_workerStopped.Task.IsCompleted", runtime, StringComparison.Ordinal);
        Assert.Contains("lyomir2.global.domain.state_writer.enabled", metrics, StringComparison.Ordinal);
        Assert.Contains("lyomir2.global.domain.state_writer.thread_id", metrics, StringComparison.Ordinal);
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

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
