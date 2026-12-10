using GameSvr.Runtime;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildWarExpirationPostCommitAcceptanceTests
{
    [Fact]
    public async Task ExpirationCommitPublishesOneRelationsSnapshotAndKeepsBeforeStateDetached()
    {
        using var service = CreateService();
        var guild = new Association("war-expiration-validation", service);
        var expired = new Association("war-expiration-expired", service);
        var active = new Association("war-expiration-active", service);
        await service.StartAsync(CancellationToken.None);
        Assert.True(guild.TryAddMemberForValidation("war-member"));
        Assert.True(guild.UpsertWarFromMirror(expired, 100, 200));
        Assert.True(guild.UpsertWarFromMirror(active, 900, 200));
        GuildRelationsSnapshot before = guild.GetRelationsSnapshot();

        GuildWarExpirationCommitResult commit = guild.ExpireWars(1_000);

        Assert.True(commit.HasExpiredWars);
        Assert.Same(expired, Assert.Single(commit.ExpiredGuilds));
        Assert.Throws<NotSupportedException>(() => ((IList<Association>)commit.ExpiredGuilds).Clear());
        Assert.Equal("war-member", Assert.Single(commit.Roster.Ranks[0].Members).MemberName);
        Assert.Same(commit.Relations, guild.GetRelationsSnapshot());
        Assert.Same(active, Assert.Single(commit.Relations.Wars).Guild);
        Assert.Equal(2, before.Wars.Count);
        Assert.Equal(0, service.Metrics.Pending);
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ManagerMaintenanceDispatchesPersistenceOutsideStateWriter()
    {
        string previousGuildDir = M2Share.g_Config.sGuildDir;
        int previousServerIndex = M2Share.nServerIndex;
        string tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2GuildWarExpiration", Guid.NewGuid().ToString("N"));

        try
        {
            Directory.CreateDirectory(tempRoot);
            M2Share.g_Config.sGuildDir = tempRoot + Path.DirectorySeparatorChar;
            M2Share.nServerIndex = 1;
            using var service = CreateService();
            var manager = new AssociationManager(service);
            var guild = new Association("expiration-disk", service);
            var enemy = new Association("expiration-enemy", service);
            await service.StartAsync(CancellationToken.None);
            Assert.True(manager.TryAddGuildForValidation(guild));
            int startTick = unchecked(HUtil32.GetTickCount() - 100);
            Assert.True(guild.UpsertWarFromMirror(enemy, startTick, 1));

            int maintenanceThread = service.ExecuteStateWrite(
                "guild",
                "validation-maintenance",
                () =>
                {
                    manager.Run();
                    return Environment.CurrentManagedThreadId;
                });

            Assert.True(SpinWait.SpinUntil(
                () => service.PostCommitMetrics.Drained == 1,
                TimeSpan.FromSeconds(5)));
            GlobalPostCommitMetrics metrics = service.PostCommitMetrics;
            Assert.Equal(service.Metrics.WriterThreadId, maintenanceThread);
            Assert.NotEqual(maintenanceThread, metrics.ThreadId);
            Assert.Equal(1, metrics.Enqueued);
            Assert.Equal(0, metrics.Pending);
            Assert.Empty(guild.GetRelationsSnapshot().Wars);
            string persisted = File.ReadAllText(Path.Combine(tempRoot, "expiration-disk.1"));
            Assert.DoesNotContain("+expiration-enemy", persisted, StringComparison.Ordinal);
            await service.StopAsync(CancellationToken.None);
        }
        finally
        {
            M2Share.g_Config.sGuildDir = previousGuildDir;
            M2Share.nServerIndex = previousServerIndex;
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public async Task PostCommitDispatcherDoesNotBlockWriterAndContinuesAfterEffectFailure()
    {
        var log = new List<string>();
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(16, TimeSpan.FromHours(1), 16),
            log.Add,
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        using var completed = new ManualResetEventSlim(false);
        int effectThread = 0;
        await service.StartAsync(CancellationToken.None);

        service.EnqueuePostCommit("guild", "blocked", () =>
        {
            effectThread = Environment.CurrentManagedThreadId;
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
        });
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
        int writerThread = service.ExecuteStateWrite(
            "guild",
            "while-effect-blocked",
            () => Environment.CurrentManagedThreadId);
        Assert.NotEqual(effectThread, writerThread);
        Assert.Equal(service.Metrics.WriterThreadId, writerThread);
        service.EnqueuePostCommit("guild", "failure", () => throw new InvalidOperationException("expected-effect"));
        service.EnqueuePostCommit("guild", "completion", completed.Set);
        release.Set();

        Assert.True(completed.Wait(TimeSpan.FromSeconds(5)));
        Assert.True(SpinWait.SpinUntil(
            () => service.PostCommitMetrics.Pending == 0,
            TimeSpan.FromSeconds(5)));
        Assert.Equal(3, service.PostCommitMetrics.Drained);
        Assert.Equal(1, service.PostCommitMetrics.Failed);
        Assert.Contains(log, message => message.Contains("expected-effect", StringComparison.Ordinal));
        await service.StopAsync(CancellationToken.None);
        Assert.Equal(0, service.PostCommitMetrics.ThreadId);
    }

    [Fact]
    public void ProductionExpirationCoreAndDispatcherHaveExplicitSideEffectBoundariesAndMetrics()
    {
        string root = FindRepositoryRoot();
        string association = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs"));
        string manager = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "AssociationManager.cs"));
        string runtime = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Runtime", "GlobalDomainRuntimeService.cs"));
        string dispatcher = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Runtime", "GlobalPostCommitDispatcher.cs"));
        string metrics = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Diagnostics", "GameServerMetrics.cs"));
        string writerCore = Slice(
            association,
            "private GuildWarExpirationCommitResult ExpireWarsCore(int now)",
            "private void UpdateNoticesCore");
        string managerRun = Slice(manager, "public void Run()", "internal bool TryAddGuildForValidation");

        Assert.Contains("GuildWarExpirationCommitResult", writerCore, StringComparison.Ordinal);
        Assert.Contains("MarkRelationsChangedCore", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("SendGuildMsg", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("RefMemberName", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveGuildInfoFile", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("UpdateGuildFile", writerCore, StringComparison.Ordinal);
        Assert.Contains("EnqueuePostCommit", managerRun, StringComparison.Ordinal);
        Assert.Contains("ApplyGuildWarExpirationSideEffects", managerRun, StringComparison.Ordinal);
        Assert.DoesNotContain("EndGuildWar", managerRun, StringComparison.Ordinal);
        Assert.DoesNotContain("UpdateGuildFile", managerRun, StringComparison.Ordinal);
        Assert.Contains("_postCommit.Start()", runtime, StringComparison.Ordinal);
        Assert.Contains("_postCommit.Stop()", runtime, StringComparison.Ordinal);
        Assert.Contains("BoundedChannelOptions", dispatcher, StringComparison.Ordinal);
        Assert.Contains("FullMode = BoundedChannelFullMode.Wait", dispatcher, StringComparison.Ordinal);
        Assert.Contains("Name = \"LyoMir2 Global PostCommit\"", dispatcher, StringComparison.Ordinal);
        Assert.Contains("lyomir2.global.post_commit.backpressure_waits", metrics, StringComparison.Ordinal);
        Assert.Contains("lyomir2.global.post_commit.thread_id", metrics, StringComparison.Ordinal);
    }

    private static GlobalDomainRuntimeService CreateService()
    {
        return new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
    }

    private static string Slice(string source, string startMarker, string endMarker)
    {
        int start = source.IndexOf(startMarker, StringComparison.Ordinal);
        int end = source.IndexOf(endMarker, start, StringComparison.Ordinal);
        Assert.True(start >= 0, "Start marker was not found: " + startMarker);
        Assert.True(end > start, "End marker was not found: " + endMarker);
        return source.Substring(start, end - start);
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
