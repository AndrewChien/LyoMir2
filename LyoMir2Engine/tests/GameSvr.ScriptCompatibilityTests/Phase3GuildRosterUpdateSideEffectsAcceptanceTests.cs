using GameSvr.Runtime;
using System.Runtime.CompilerServices;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildRosterUpdateSideEffectsAcceptanceTests
{
    [Fact]
    public void RankUpdateTextParsesIntoDetachedCandidateBeforeWriterSubmission()
    {
        const string rankData = "#1 <Chief>\rchief\r#99 <Officer>\rmember";

        Assert.Equal(
            0,
            Association.ParseGuildRosterUpdateCandidate(rankData, out GuildRosterUpdateCandidate candidate));

        Assert.Equal(2, candidate.Ranks.Count);
        Assert.Equal(1, candidate.Ranks[0].RankNo);
        Assert.Equal("Chief", candidate.Ranks[0].RankName);
        Assert.Equal("chief", Assert.Single(candidate.Ranks[0].Members).MemberName);
        Assert.Equal(99, candidate.Ranks[1].RankNo);
        Assert.Equal("Officer", candidate.Ranks[1].RankName);
        Assert.Equal("member", Assert.Single(candidate.Ranks[1].Members).MemberName);
        Assert.All(
            candidate.Ranks.SelectMany(rank => rank.Members),
            member => Assert.Null(member.PlayObject));
    }

    [Fact]
    public async Task RankUpdateCandidatesCommitAtomicallyAndKeepPublishedSnapshotsDetached()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(256, TimeSpan.FromHours(1), 256),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var guild = new Association("rank-update-validation", service);
        await service.StartAsync(CancellationToken.None);

        Assert.True(guild.MoveMemberToRank("chief", null, 1, "Chief"));
        Assert.True(guild.MoveMemberToRank("member", null, 99, "Member"));
        GuildRosterSnapshot beforeUpdate = guild.GetRosterSnapshot();
        TPlayObject onlineChief = CreateOnlineMarker("chief");

        GuildRosterUpdateCandidate first = CreateCandidate(onlineChief, "Officer");
        Assert.Throws<NotSupportedException>(() =>
            ((IList<GuildRankUpdateCandidate>)first.Ranks).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IList<GuildMemberUpdateCandidate>)first.Ranks[0].Members).Clear());
        Assert.Equal(0, guild.ApplyRosterUpdateCandidateForValidation(first));
        Assert.Equal(-1, guild.ApplyRosterUpdateCandidateForValidation(first));

        GuildRosterSnapshot afterFirstUpdate = guild.GetRosterSnapshot();
        Assert.Equal("Member", beforeUpdate.Ranks[1].RankName);
        Assert.Equal("Officer", afterFirstUpdate.Ranks[1].RankName);
        Assert.Same(onlineChief, afterFirstUpdate.Ranks[0].Members[0].PlayObject);

        GuildRosterUpdateCandidate missingMember = new(
            new[]
            {
                new GuildRankUpdateCandidate(
                    1,
                    "Chief",
                    new[] { new GuildMemberUpdateCandidate("chief", onlineChief) })
            });
        Assert.Equal(-6, guild.ApplyRosterUpdateCandidateForValidation(missingMember));

        int committed = 0;
        await Task.WhenAll(Enumerable.Range(0, 32).Select(index => Task.Run(() =>
        {
            if (guild.ApplyRosterUpdateCandidateForValidation(
                    CreateCandidate(onlineChief, "Officer-" + index)) == 0)
            {
                Interlocked.Increment(ref committed);
            }
        })));

        Assert.Equal(32, committed);
        Assert.StartsWith("Officer-", guild.GetRosterSnapshot().Ranks[1].RankName, StringComparison.Ordinal);
        Assert.Equal(0, service.Metrics.Pending);
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ProductionRankUpdateKeepsPlayerAndFileSideEffectsOutsideWriterCore()
    {
        string root = FindRepositoryRoot();
        string association = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs"));
        string candidate = File.ReadAllText(Path.Combine(
            root,
            "src", "GameSvr",
            "Associations",
            "GuildRosterUpdateCandidate.cs"));

        string updateEntry = Slice(
            association,
            "public int UpdateRank(string sRankData)",
            "internal static int ParseGuildRosterUpdateCandidate");
        string writerCore = Slice(
            association,
            "private GuildRosterUpdateCommitResult UpdateRankCore(GuildRosterUpdateCandidate candidate)",
            "private bool RosterMatchesCandidateCore");

        Assert.Contains("ResolveGuildRosterUpdateCandidate", updateEntry, StringComparison.Ordinal);
        Assert.Contains("ExecuteGuildStateWrite", updateEntry, StringComparison.Ordinal);
        Assert.Contains("ApplyRosterUpdateSideEffects", updateEntry, StringComparison.Ordinal);
        Assert.Contains("commit.Roster", updateEntry, StringComparison.Ordinal);
        Assert.Contains("SaveGuildInfoFile", updateEntry, StringComparison.Ordinal);
        Assert.DoesNotContain("M2Share.UserEngine", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveGuildInfoFile", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("RefRankInfo", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("RefShowName", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("UpdateGuildFile", writerCore, StringComparison.Ordinal);
        Assert.Contains("ReadOnlyCollection<GuildRankUpdateCandidate>", candidate, StringComparison.Ordinal);
        Assert.Contains("ReadOnlyCollection<GuildMemberUpdateCandidate>", candidate, StringComparison.Ordinal);
    }

    private static GuildRosterUpdateCandidate CreateCandidate(TPlayObject chief, string memberRankName)
    {
        return new GuildRosterUpdateCandidate(
            new[]
            {
                new GuildRankUpdateCandidate(
                    1,
                    "Chief",
                    new[] { new GuildMemberUpdateCandidate("chief", chief) }),
                new GuildRankUpdateCandidate(
                    99,
                    memberRankName,
                    new[] { new GuildMemberUpdateCandidate("member", null) })
            });
    }

    private static TPlayObject CreateOnlineMarker(string name)
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_sCharName = name;
        return player;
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
