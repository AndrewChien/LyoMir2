using GameSvr.Runtime;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildBackupTwoPhaseAcceptanceTests
{
    [Fact]
    public async Task ConcurrentBackupCommitsPublishOneEmptyStateAndReturnDetachedBeforeSnapshots()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var guild = new Association("backup-commit-validation", service);
        var ally = new Association("backup-commit-ally", service);
        var enemy = new Association("backup-commit-enemy", service);
        await service.StartAsync(CancellationToken.None);

        Assert.True(guild.TryAddMemberForValidation("backup-member"));
        guild.UpdateNoticesForValidation(new[] { "backup-notice" });
        Assert.True(guild.TryAddAllyForValidation(ally));
        Assert.True(guild.UpsertWarFromMirror(enemy, 100, 200));
        guild.StartTeamFight();
        guild.AddTeamFightMember("backup-contest-member");
        Assert.True(guild.TryDeclareDynamicVariable("backup-variable", VarType.Integer, 7, "7"));

        GuildRosterSnapshot rosterBefore = guild.GetRosterSnapshot();
        GuildRelationsSnapshot relationsBefore = guild.GetRelationsSnapshot();
        GuildDynamicVariablesSnapshot variablesBefore = guild.GetDynamicVariablesSnapshot();
        GuildBackupCommitResult[] commits = await Task.WhenAll(
            Enumerable.Range(0, 32).Select(_ => Task.Run(guild.CommitGuildBackupForValidation)));

        GuildBackupCommitResult populated = Assert.Single(
            commits,
            commit => commit.RosterBefore.MemberCount == 1);
        Assert.Same(rosterBefore, populated.RosterBefore);
        Assert.Same(relationsBefore, populated.RelationsBefore);
        Assert.Same(variablesBefore, populated.DynamicVariablesBefore);
        Assert.Equal("backup-member", populated.RosterBefore.Ranks[0].Members[0].MemberName);
        Assert.Equal("backup-notice", Assert.Single(populated.RelationsBefore.Notices));
        Assert.Same(ally, Assert.Single(populated.RelationsBefore.Allies));
        Assert.Same(enemy, Assert.Single(populated.RelationsBefore.Wars).Guild);
        Assert.Equal("backup-contest-member", Assert.Single(populated.RelationsBefore.ContestMembers));
        Assert.Equal(7, populated.DynamicVariablesBefore.Variables["backup-variable"].IntegerValue);
        Assert.All(commits, commit =>
        {
            Assert.Equal(0, commit.RosterAfter.MemberCount);
            Assert.Empty(commit.RelationsAfter.Notices);
            Assert.Empty(commit.RelationsAfter.Allies);
            Assert.Empty(commit.RelationsAfter.Wars);
            Assert.Empty(commit.RelationsAfter.ContestMembers);
            Assert.Empty(commit.DynamicVariablesAfter.Variables);
        });
        Assert.Equal(1, rosterBefore.MemberCount);
        Assert.Empty(guild.GetRosterSnapshot().Ranks);
        Assert.Empty(guild.GetRelationsSnapshot().Notices);
        Assert.Empty(guild.GetDynamicVariablesSnapshot().Variables);
        Assert.Equal(0, service.Metrics.Pending);
        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ProductionBackupPersistsBeforeSnapshotAndClearedMainFile()
    {
        string previousGuildDir = M2Share.g_Config.sGuildDir;
        int previousServerIndex = M2Share.nServerIndex;
        string tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2GuildBackup", Guid.NewGuid().ToString("N"));
        const string guildName = "backup-disk";

        try
        {
            Directory.CreateDirectory(Path.Combine(tempRoot, guildName));
            M2Share.g_Config.sGuildDir = tempRoot + Path.DirectorySeparatorChar;
            M2Share.nServerIndex = 0;
            var guild = new Association(guildName);
            Assert.True(guild.TryAddMemberForValidation("backup-disk-member"));
            guild.UpdateNoticesForValidation(new[] { "backup-disk-notice" });

            guild.BackupGuildFile();

            string backupFile = Assert.Single(Directory.GetFiles(
                Path.Combine(tempRoot, guildName),
                "*.bak"));
            string mainFile = Path.Combine(tempRoot, guildName + ".txt");
            string backupText = File.ReadAllText(backupFile);
            string mainText = File.ReadAllText(mainFile);
            Assert.Contains("+backup-disk-member", backupText, StringComparison.Ordinal);
            Assert.Contains("+backup-disk-notice", backupText, StringComparison.Ordinal);
            Assert.DoesNotContain("+backup-disk-member", mainText, StringComparison.Ordinal);
            Assert.DoesNotContain("+backup-disk-notice", mainText, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(tempRoot, guildName + ".ini")));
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
    public void ProductionBackupWriterCoreContainsNoFileOrPlayerSideEffects()
    {
        string root = FindRepositoryRoot();
        string association = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs"));
        string result = File.ReadAllText(Path.Combine(
            root,
            "src", "GameSvr",
            "Associations",
            "GuildBackupCommitResult.cs"));
        string backupEntry = Slice(
            association,
            "public void BackupGuildFile()",
            "private GuildBackupCommitResult BackupGuildCore()");
        string writerCore = Slice(
            association,
            "private GuildBackupCommitResult BackupGuildCore()",
            "private void PersistGuildBackup");
        string persistence = Slice(
            association,
            "private void PersistGuildBackup",
            "private void ApplyGuildBackupSideEffects");

        Assert.Contains("ExecuteGuildStateWrite", backupEntry, StringComparison.Ordinal);
        Assert.Contains("PersistGuildBackup(commit)", backupEntry, StringComparison.Ordinal);
        Assert.Contains("ApplyGuildBackupSideEffects(commit.RosterBefore)", backupEntry, StringComparison.Ordinal);
        Assert.Contains("GuildBackupCommitResult", writerCore, StringComparison.Ordinal);
        Assert.Contains("PublishRosterSnapshotCore", writerCore, StringComparison.Ordinal);
        Assert.Contains("PublishRelationsSnapshotCore", writerCore, StringComparison.Ordinal);
        Assert.Contains("PublishDynamicVariablesSnapshotCore", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveGuildFile", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveGuildInfoFile", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("_persistenceGate", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("M2Share", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("RefRankInfo", writerCore, StringComparison.Ordinal);
        Assert.DoesNotContain("RefShowName", writerCore, StringComparison.Ordinal);
        Assert.Contains("_persistenceGate.Wait()", persistence, StringComparison.Ordinal);
        Assert.Contains("commit.RosterBefore", persistence, StringComparison.Ordinal);
        Assert.Contains("commit.RelationsBefore", persistence, StringComparison.Ordinal);
        Assert.Contains("commit.RosterAfter", persistence, StringComparison.Ordinal);
        Assert.Contains("commit.RelationsAfter", persistence, StringComparison.Ordinal);
        Assert.DoesNotContain("BackupGuildFileCore", association, StringComparison.Ordinal);
        Assert.Contains("RosterBefore", result, StringComparison.Ordinal);
        Assert.Contains("RelationsBefore", result, StringComparison.Ordinal);
        Assert.Contains("DynamicVariablesBefore", result, StringComparison.Ordinal);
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
