using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildRosterWriterAcceptanceTests
{
    [Fact]
    public async Task RosterWritesAreSerializedAndReadersKeepDeepSnapshots()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(512, TimeSpan.FromHours(1), 512),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var guild = new Association("roster-validation", service);
        await service.StartAsync(CancellationToken.None);

        string[] unique = Enumerable.Range(0, 128)
            .Select(index => "member-" + index)
            .ToArray();
        await Task.WhenAll(unique.Select(name => Task.Run(() =>
            Assert.True(guild.TryAddMemberForValidation(name)))));

        var duplicateSuccesses = 0;
        await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => Task.Run(() =>
        {
            if (guild.TryAddMemberForValidation("same-member"))
            {
                Interlocked.Increment(ref duplicateSuccesses);
            }
        })));

        Assert.Equal(1, duplicateSuccesses);
        GuildRosterSnapshot beforeRemoval = guild.GetRosterSnapshot();
        Assert.Equal(129, beforeRemoval.MemberCount);
        Assert.Single(beforeRemoval.Ranks);
        Assert.Equal(129, beforeRemoval.Ranks[0].Members.Count);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<GuildRankSnapshot>)beforeRemoval.Ranks).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IList<GuildRosterMemberSnapshot>)beforeRemoval.Ranks[0].Members).Clear());

        await Task.WhenAll(unique.Take(64).Select(name => Task.Run(() =>
            Assert.True(guild.TryRemoveMemberForValidation(name)))));

        GuildRosterSnapshot afterRemoval = guild.GetRosterSnapshot();
        Assert.Equal(65, afterRemoval.MemberCount);
        Assert.Equal(129, beforeRemoval.MemberCount);
        Assert.All(unique.Take(64), name => Assert.False(guild.IsMember(name)));
        Assert.All(unique.Skip(64), name => Assert.True(guild.IsMember(name)));
        Assert.True(guild.IsMember("SAME-MEMBER"));
        Assert.Equal(0, service.Metrics.Pending);
        Assert.True(service.Metrics.Enqueued >= 224);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void RosterProductionReadsUsePublishedSnapshotAndCoreWritesUseWriter()
    {
        string root = FindRepositoryRoot();
        string association = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs"));
        string snapshot = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "GuildRosterSnapshot.cs"));

        Assert.Contains("private GuildRosterSnapshot _rosterSnapshot", association, StringComparison.Ordinal);
        Assert.Contains("Volatile.Write(ref _rosterSnapshot", association, StringComparison.Ordinal);
        Assert.Contains("GuildRosterSnapshot snapshot = GetRosterSnapshot();", association, StringComparison.Ordinal);
        Assert.Contains("\"add-member\"", association, StringComparison.Ordinal);
        Assert.Contains("\"remove-member\"", association, StringComparison.Ordinal);
        Assert.Contains("\"bind-online-member\"", association, StringComparison.Ordinal);
        Assert.Contains("ReadOnlyCollection<GuildRankSnapshot>", snapshot, StringComparison.Ordinal);
        Assert.Contains("ReadOnlyCollection<GuildRosterMemberSnapshot>", snapshot, StringComparison.Ordinal);
        Assert.DoesNotContain("return m_RankList.Sum", association, StringComparison.Ordinal);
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
