using GameSvr.Runtime;
using System.Reflection;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildRosterCommandAcceptanceTests
{
    [Fact]
    public async Task MasterTransferRankMoveAndRenameCommitAsWholeWriterCommands()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var guild = new Association("command-validation", service);
        await service.StartAsync(CancellationToken.None);

        Assert.True(guild.MoveMemberToRank("old-chief", null, 1, "Chief"));
        Assert.True(guild.MoveMemberToRank("secondary-chief", null, 1, "Chief"));
        Assert.True(guild.TryAddMemberForValidation("new-chief"));
        Assert.True(guild.TryAddMemberForValidation("member"));
        Assert.True(guild.ChangeChief(
            "new-chief",
            null,
            "Chief",
            "Member",
            retainSecondaryChief: true));

        GuildRosterSnapshot changed = guild.GetRosterSnapshot();
        GuildRankSnapshot chiefRank = Assert.Single(changed.Ranks, rank => rank.RankNo == 1);
        Assert.Equal(new[] { "new-chief", "secondary-chief" }, chiefRank.Members.Select(member => member.MemberName));
        GuildRankSnapshot memberRank = Assert.Single(changed.Ranks, rank => rank.RankNo == 99);
        Assert.Contains(memberRank.Members, member => member.MemberName == "old-chief");
        Assert.Contains(memberRank.Members, member => member.MemberName == "member");

        Assert.Equal(
            GuildMemberRenameResult.Renamed,
            guild.TryRenameMember("member", "renamed-member", null));
        Assert.Equal(
            GuildMemberRenameResult.TargetExists,
            guild.TryRenameMember("old-chief", "renamed-member", null));
        Assert.True(guild.IsMember("renamed-member"));
        Assert.False(guild.IsMember("member"));

        Assert.Equal(
            GuildMemberTransferResult.Updated,
            guild.TransferMemberOutForMasterChange("new-chief", "Chief"));
        Assert.Equal("secondary-chief", guild.GetChiefName());
        Assert.Equal(0, service.Metrics.Pending);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ProductionCodeCannotMutateRosterOutsideAssociation()
    {
        string root = FindRepositoryRoot();
        string association = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs"));
        string rename = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "OnlineCharacterRenameService.cs"));
        string npc = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.Action.cs"));

        Assert.Contains("TransferMemberOutForMasterChange", association, StringComparison.Ordinal);
        Assert.Contains("ChangeChiefCore", association, StringComparison.Ordinal);
        Assert.Contains("MoveMemberToRankCore", association, StringComparison.Ordinal);
        Assert.Contains("RenameMemberCore", association, StringComparison.Ordinal);
        Assert.Contains("TryRenameMember", rename, StringComparison.Ordinal);
        Assert.Contains("TransferMemberOutForMasterChange", npc, StringComparison.Ordinal);
        Assert.DoesNotContain(".m_RankList", rename, StringComparison.Ordinal);
        Assert.DoesNotContain(".m_RankList", npc, StringComparison.Ordinal);

        FieldInfo rosterCore = typeof(Association).GetField(
            "m_RankList",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert.NotNull(rosterCore);
        Assert.True(rosterCore.IsPrivate);
        Assert.False(rosterCore.IsPublic);
        Assert.Contains("ExecuteGuildStateWrite(\"load-guild\"", association, StringComparison.Ordinal);
        Assert.Contains("\"backup-guild\"", association, StringComparison.Ordinal);
        Assert.Contains("BackupGuildCore", association, StringComparison.Ordinal);
        Assert.Contains("\"update-rank\"", association, StringComparison.Ordinal);
        Assert.Contains("UpdateRankCore(resolvedCandidate)", association, StringComparison.Ordinal);
        Assert.Contains("\"validation-bind-member\"", association, StringComparison.Ordinal);
        Assert.Contains("() => BindMemberCore(memberName, playObject)", association, StringComparison.Ordinal);
        Assert.Contains("ExecuteGuildStateWrite(\"validation-load-guild\"", association, StringComparison.Ordinal);

        string[] externalReferences = Directory
            .EnumerateFiles(Path.Combine(root, "src", "GameSvr"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(Path.Combine("Associations", "Association.cs"), StringComparison.OrdinalIgnoreCase))
            .Where(path => !path.Contains(Path.Combine("ScriptSystem", "ReferenceOpenMir2"), StringComparison.OrdinalIgnoreCase))
            .Where(path => File.ReadAllText(path).Contains(".m_RankList", StringComparison.Ordinal))
            .ToArray();
        Assert.Empty(externalReferences);

        string currentTest = Path.Combine(
            root,
            "tests", "GameSvr.ScriptCompatibilityTests",
            "Phase3GuildRosterCommandAcceptanceTests.cs");
        string[] testReferences = Directory
            .EnumerateFiles(
                Path.Combine(root, "tests", "GameSvr.ScriptCompatibilityTests"),
                "*.cs",
                SearchOption.AllDirectories)
            .Where(path => !path.Equals(currentTest, StringComparison.OrdinalIgnoreCase))
            .Where(path => File.ReadAllText(path).Contains(".m_RankList", StringComparison.Ordinal))
            .ToArray();
        Assert.Empty(testReferences);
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
