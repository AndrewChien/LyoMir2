using GameSvr.Runtime;
using System.Runtime.CompilerServices;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildLoadTwoPhaseAcceptanceTests
{
    [Fact]
    public async Task ParsedGuildLoadCandidateCommitsAtomicallyAndKeepsOldSnapshotsDetached()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var guild = new Association("load-validation", service);
        var ally = new Association("load-ally", service);
        var enemy = new Association("load-enemy", service);
        await service.StartAsync(CancellationToken.None);
        Assert.True(guild.TryAddMemberForValidation("old-member"));
        GuildRosterSnapshot beforeLoad = guild.GetRosterSnapshot();
        TPlayObject onlineChief = CreateOnlineMarker("chief");

        string[] lines =
        {
            M2Share.g_Config.sGuildNotice,
            "+notice-one",
            M2Share.g_Config.sGuildWar,
            "+load-enemy 12345",
            M2Share.g_Config.sGuildAll,
            "+load-ally",
            M2Share.g_Config.sGuildMember,
            "#1 Chief",
            "+chief",
            "#99 Officer",
            "+member"
        };
        GuildLoadCandidate candidate = Association.ParseGuildLoadCandidate(
            lines,
            name => name == "load-ally" ? ally : name == "load-enemy" ? enemy : null,
            name => name == "chief" ? onlineChief : null,
            loadTick: 1000);

        Assert.Throws<NotSupportedException>(() => ((IList<string>)candidate.Notices).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<GuildWarLoadCandidate>)candidate.Wars).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<GuildRankUpdateCandidate>)candidate.Ranks).Clear());
        guild.ApplyGuildLoadCandidateForValidation(candidate);

        GuildRosterSnapshot roster = guild.GetRosterSnapshot();
        GuildRelationsSnapshot relations = guild.GetRelationsSnapshot();
        Assert.Equal(2, roster.Ranks.Count);
        Assert.Equal(
            new[] { "chief", "member" },
            roster.Ranks.SelectMany(rank => rank.Members).Select(member => member.MemberName));
        Assert.Same(onlineChief, roster.Ranks[0].Members[0].PlayObject);
        Assert.Equal("old-member", Assert.Single(beforeLoad.Ranks[0].Members).MemberName);
        Assert.Equal("notice-one", Assert.Single(relations.Notices));
        Assert.Same(ally, Assert.Single(relations.Allies));
        GuildWarSnapshot war = Assert.Single(relations.Wars);
        Assert.Same(enemy, war.Guild);
        Assert.Equal(1000, war.StartTick);
        Assert.Equal(12345, war.Duration);
        Assert.Equal(0, service.Metrics.Pending);
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task GuildFileAndConfigurationIoProduceCandidatesBeforeWriterCommit()
    {
        string previousGuildDir = M2Share.g_Config.sGuildDir;
        string tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2GuildLoad", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        string guildFile = Path.Combine(tempRoot, "load-file.txt");
        string configFile = Path.Combine(tempRoot, "load-file.ini");

        try
        {
            M2Share.g_Config.sGuildDir = tempRoot;
            using (var lines = new StringList())
            {
                lines.Add(M2Share.g_Config.sGuildNotice);
                lines.Add("+disk-notice");
                lines.Add(M2Share.g_Config.sGuildMember);
                lines.Add("#1 DiskChief");
                lines.Add("+disk-chief");
                lines.SaveToFile(guildFile);
            }
            File.WriteAllText(
                configFile,
                "[Guild]\r\nBuildPoint=11\r\nAurae=12\r\nStability=13\r\nFlourishing=14\r\nChiefItemCount=15\r\nExperience=16\r\n");

            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(64, TimeSpan.FromHours(1), 64),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var guild = new Association("disk-load", service);
            await service.StartAsync(CancellationToken.None);

            Assert.True(guild.LoadGuildFile("load-file.txt"));
            Assert.Equal("disk-notice", Assert.Single(guild.GetRelationsSnapshot().Notices));
            Assert.Equal("disk-chief", Assert.Single(guild.GetRosterSnapshot().Ranks[0].Members).MemberName);

            var conf = new GuildConf("disk-load", configFile);
            GuildConfigurationLoadCandidate configuration = conf.ReadLoadCandidate(
                new GuildConfigurationLoadCandidate(1, 2, 3, 4, 5, 6));
            guild.ApplyGuildConfigurationCandidateForValidation(configuration);
            Assert.Equal(11, guild.BuildPoint);
            Assert.Equal(12, guild.Aurae);
            Assert.Equal(13, guild.Stability);
            Assert.Equal(14, guild.Flourishing);
            Assert.Equal(15, guild.ChiefItemCount);
            Assert.Equal(16, guild.Experience);

            guild.BuildPoint = 21;
            conf.SaveGuildConfig(guild);
            GuildConfigurationLoadCandidate reloaded = new GuildConf("disk-load", configFile)
                .ReadLoadCandidate(configuration);
            Assert.Equal(21, reloaded.BuildPoint);
            await service.StopAsync(CancellationToken.None);
        }
        finally
        {
            M2Share.g_Config.sGuildDir = previousGuildDir;
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void ProductionLoadWriterCoreContainsNoFilePlayerOrRegistrySideEffects()
    {
        string root = FindRepositoryRoot();
        string association = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs"));
        string manager = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "AssociationManager.cs"));
        string guildConf = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "GuildConf.cs"));
        string loadCore = Slice(
            association,
            "private void ApplyGuildLoadCore(GuildLoadCandidate candidate)",
            "private GuildConfigurationLoadCandidate CaptureGuildConfigurationDefaults");
        string loadEntry = Slice(
            association,
            "public bool LoadGuildFile(string sGuildFileName)",
            "private static bool TryReadGuildLoadCandidate");
        string managerLoad = Slice(
            manager,
            "public void LoadGuildInfo()",
            "public Association MemberOfGuild");

        Assert.DoesNotContain("File.", loadCore, StringComparison.Ordinal);
        Assert.DoesNotContain("StringList", loadCore, StringComparison.Ordinal);
        Assert.DoesNotContain("M2Share.UserEngine", loadCore, StringComparison.Ordinal);
        Assert.DoesNotContain("M2Share.GuildManager", loadCore, StringComparison.Ordinal);
        Assert.Contains("TryReadGuildLoadCandidate", loadEntry, StringComparison.Ordinal);
        Assert.Contains("ExecuteGuildStateWrite", loadEntry, StringComparison.Ordinal);
        Assert.Contains("loadList.LoadFromFile", managerLoad, StringComparison.Ordinal);
        Assert.Contains("guild.PrepareGuildLoadCandidate", managerLoad, StringComparison.Ordinal);
        Assert.Contains("guild.ApplyPreparedGuildLoadCore", managerLoad, StringComparison.Ordinal);
        Assert.DoesNotContain("LoadGuildInfoCore", manager, StringComparison.Ordinal);
        Assert.Contains("SaveGuildListFile", manager, StringComparison.Ordinal);
        Assert.Contains("SemaphoreSlim _persistenceGate", association, StringComparison.Ordinal);
        Assert.Contains("SemaphoreSlim _persistenceGate", manager, StringComparison.Ordinal);
        Assert.Contains("SemaphoreSlim _ioGate", guildConf, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "Load();",
            Slice(guildConf, "public GuildConf", "internal GuildConfigurationLoadCandidate"),
            StringComparison.Ordinal);
        Assert.Contains("Save();", guildConf, StringComparison.Ordinal);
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
