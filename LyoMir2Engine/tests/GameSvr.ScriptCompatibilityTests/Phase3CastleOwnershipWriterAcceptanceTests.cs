using System.Reflection;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3CastleOwnershipWriterAcceptanceTests
{
    [Fact]
    public async Task ConcurrentOwnershipWritesPublishOnlyCompleteDetachedSnapshots()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(256, TimeSpan.FromHours(1), 256),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var castle = new TUserCastle("ownership-writer-validation", service);
        var firstGuild = new Association("OwnershipFirst", service);
        var secondGuild = new Association("OwnershipSecond", service);
        var firstDate = new DateTime(2026, 7, 15, 1, 2, 3, DateTimeKind.Local);
        var secondDate = new DateTime(2026, 7, 16, 4, 5, 6, DateTimeKind.Local);
        await service.StartAsync(CancellationToken.None);

        castle.SetOwnershipForValidation(firstGuild, firstGuild.sGuildName, firstDate);
        CastleOwnershipSnapshot detached = castle.GetOwnershipSnapshot();
        Task[] writes = Enumerable.Range(0, 128)
            .Select(index => Task.Run(() =>
            {
                Association guild = (index & 1) == 0 ? firstGuild : secondGuild;
                DateTime date = (index & 1) == 0 ? firstDate : secondDate;
                castle.SetOwnershipForValidation(guild, guild.sGuildName, date);
            }))
            .ToArray();
        Task allWrites = Task.WhenAll(writes);

        while (!allWrites.IsCompleted)
        {
            AssertCompleteTuple(castle.GetOwnershipSnapshot());
            Thread.Yield();
        }
        await allWrites;

        castle.SetOwnershipForValidation(secondGuild, secondGuild.sGuildName, secondDate);
        CastleOwnershipSnapshot current = castle.GetOwnershipSnapshot();
        Assert.Same(secondGuild, current.OwnerGuild);
        Assert.Equal(secondGuild.sGuildName, current.OwnerGuildName);
        Assert.Equal(secondDate, current.ChangeDate);
        Assert.Same(firstGuild, detached.OwnerGuild);
        Assert.Equal(firstGuild.sGuildName, detached.OwnerGuildName);
        Assert.Equal(firstDate, detached.ChangeDate);
        Assert.Equal(0, service.Metrics.Pending);
        Assert.True(service.Metrics.Enqueued >= 130);

        await service.StopAsync(CancellationToken.None);

        void AssertCompleteTuple(CastleOwnershipSnapshot snapshot)
        {
            bool isFirst = ReferenceEquals(snapshot.OwnerGuild, firstGuild) &&
                           snapshot.OwnerGuildName == firstGuild.sGuildName &&
                           snapshot.ChangeDate == firstDate;
            bool isSecond = ReferenceEquals(snapshot.OwnerGuild, secondGuild) &&
                            snapshot.OwnerGuildName == secondGuild.sGuildName &&
                            snapshot.ChangeDate == secondDate;
            Assert.True(isFirst || isSecond, "Published ownership snapshot contained a torn tuple.");
        }
    }

    [Fact]
    public void OwnershipChangeResultUsesGuildIdentityAndCaseInsensitiveName()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(16, TimeSpan.FromHours(1), 16),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var castle = new TUserCastle("ownership-change-validation", service);
        var firstGuild = new Association("OwnerGuild", service);
        var replacementGuild = new Association("OwnerGuild", service);
        var firstDate = new DateTime(2026, 7, 15);

        CastleOwnershipCommitResult initial = castle.SetOwnershipForValidation(
            firstGuild,
            "OwnerGuild",
            firstDate);
        CastleOwnershipCommitResult sameOwner = castle.SetOwnershipForValidation(
            firstGuild,
            "ownerguild",
            firstDate.AddDays(1));
        CastleOwnershipCommitResult replaced = castle.SetOwnershipForValidation(
            replacementGuild,
            "OwnerGuild",
            firstDate.AddDays(2));
        CastleOwnershipCommitResult cleared = castle.SetOwnershipForValidation(
            null,
            string.Empty,
            firstDate.AddDays(3));
        CastleOwnershipCommitResult stillClear = castle.SetOwnershipForValidation(
            null,
            string.Empty,
            firstDate.AddDays(4));

        Assert.True(initial.Changed);
        Assert.False(sameOwner.Changed);
        Assert.Equal("OwnerGuild", initial.After.OwnerGuildName);
        Assert.Equal("ownerguild", sameOwner.After.OwnerGuildName);
        Assert.True(replaced.Changed);
        Assert.True(cleared.Changed);
        Assert.False(stillClear.Changed);
        Assert.Same(firstGuild, initial.After.OwnerGuild);
        Assert.Same(replacementGuild, replaced.After.OwnerGuild);
        Assert.Null(cleared.After.OwnerGuild);
        Assert.Same(firstGuild, initial.After.OwnerGuild);
    }

    [Fact]
    public void ProductionOwnershipUsesPrivateCoreWriterSnapshotsAndPostCommitEffects()
    {
        string root = FindRepositoryRoot();
        string userCastlePath = Path.Combine(root, "src", "GameSvr", "Castle", "UserCastle.cs");
        string userCastle = File.ReadAllText(userCastlePath);
        string castleConf = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Castle", "CastleConfManager.cs"));
        Type castleType = typeof(TUserCastle);

        Assert.True(castleType.GetField("_masterGuild", BindingFlags.Instance | BindingFlags.NonPublic)!.IsPrivate);
        Assert.True(castleType.GetField("_ownerGuildName", BindingFlags.Instance | BindingFlags.NonPublic)!.IsPrivate);
        Assert.True(castleType.GetField("_changeDate", BindingFlags.Instance | BindingFlags.NonPublic)!.IsPrivate);
        Assert.Contains("new CastleOwnershipSnapshot(", userCastle, StringComparison.Ordinal);
        Assert.Contains("ExecuteStateWrite(\"castle\"", userCastle, StringComparison.Ordinal);
        Assert.Contains("EnqueuePostCommit(\"castle\"", userCastle, StringComparison.Ordinal);

        string commitCore = ExtractMethod(
            userCastle,
            "private CastleOwnershipCommitResult CommitOwnershipCore(");
        Assert.DoesNotContain("SaveConfigFile", commitCore, StringComparison.Ordinal);
        Assert.DoesNotContain("RefMemberName", commitCore, StringComparison.Ordinal);
        Assert.DoesNotContain("SendBroadCastMsgExt", commitCore, StringComparison.Ordinal);
        Assert.DoesNotContain("TriggerCastleOwnershipChangedScripts", commitCore, StringComparison.Ordinal);

        string sideEffects = ExtractMethod(
            userCastle,
            "private void ApplyCastleOwnershipSideEffects(");
        Assert.Contains("SaveConfigFile", sideEffects, StringComparison.Ordinal);
        Assert.Contains("RefMemberName", sideEffects, StringComparison.Ordinal);
        Assert.Contains("SendBroadCastMsgExt", sideEffects, StringComparison.Ordinal);
        Assert.Contains("TriggerCastleOwnershipChangedScripts", sideEffects, StringComparison.Ordinal);
        Assert.Contains("commit.Before.OwnerGuild", sideEffects, StringComparison.Ordinal);
        Assert.Contains("commit.After.OwnerGuild", sideEffects, StringComparison.Ordinal);

        Assert.Contains("ApplyOwnershipLoad", castleConf, StringComparison.Ordinal);
        Assert.Contains("GetOwnershipSnapshot", castleConf, StringComparison.Ordinal);
        Assert.Contains("ownership.OwnerGuildName", castleConf, StringComparison.Ordinal);
        Assert.Contains("ownership.ChangeDate", castleConf, StringComparison.Ordinal);

        string legacyMasterGuild = "m_" + "MasterGuild";
        string legacyOwnerName = "m_" + "sOwnGuild";
        string legacyChangeDate = "m_" + "ChangeDate";
        string currentTest = Path.Combine(
            root,
            "tests", "GameSvr.ScriptCompatibilityTests",
            "Phase3CastleOwnershipWriterAcceptanceTests.cs");
        string[] externalReferences = Directory
            .EnumerateFiles(Path.Combine(root, "src", "GameSvr"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains(Path.Combine("ScriptSystem", "ReferenceOpenMir2"), StringComparison.OrdinalIgnoreCase))
            .Concat(Directory.EnumerateFiles(
                Path.Combine(root, "tests", "GameSvr.ScriptCompatibilityTests"),
                "*.cs",
                SearchOption.AllDirectories).Where(path => !path.Equals(currentTest, StringComparison.OrdinalIgnoreCase)))
            .Where(path =>
            {
                string source = File.ReadAllText(path);
                return source.Contains(legacyMasterGuild, StringComparison.Ordinal) ||
                       source.Contains(legacyOwnerName, StringComparison.Ordinal) ||
                       source.Contains(legacyChangeDate, StringComparison.Ordinal);
            })
            .ToArray();
        Assert.Empty(externalReferences);
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Method signature was not found: {signature}");
        int openingBrace = source.IndexOf('{', start);
        Assert.True(openingBrace >= 0, $"Method body was not found: {signature}");
        int depth = 0;
        for (int index = openingBrace; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}' && --depth == 0)
            {
                return source[start..(index + 1)];
            }
        }

        throw new InvalidOperationException($"Method body was not terminated: {signature}");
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
