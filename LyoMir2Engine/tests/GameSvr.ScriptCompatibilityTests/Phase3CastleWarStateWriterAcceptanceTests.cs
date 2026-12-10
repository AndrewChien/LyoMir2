using System.Reflection;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3CastleWarStateWriterAcceptanceTests
{
    [Fact]
    public async Task ConcurrentApplicationsSerializeAndPublishedCollectionsStayDetached()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(256, TimeSpan.FromHours(1), 256),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var castle = new TUserCastle("war-applications-validation", service);
        var existingGuild = new Association("ExistingAttacker", service);
        var concurrentGuild = new Association("ConcurrentAttacker", service);
        var attackDate = new DateTime(2026, 7, 17, 20, 0, 0, DateTimeKind.Local);
        await service.StartAsync(CancellationToken.None);

        castle.ApplyAttackApplicationsLoad(new[]
        {
            new CastleAttackApplicationSnapshot(
                existingGuild,
                existingGuild.sGuildName,
                attackDate)
        });
        CastleWarSnapshot detached = castle.GetWarSnapshot();
        var successes = 0;

        await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() =>
        {
            if (castle.TryAddAttackApplicationForValidation(
                    concurrentGuild,
                    concurrentGuild.sGuildName,
                    attackDate))
            {
                Interlocked.Increment(ref successes);
            }
        })));

        CastleWarSnapshot current = castle.GetWarSnapshot();
        Assert.Equal(1, successes);
        Assert.Single(detached.PendingApplications);
        Assert.Equal(2, current.PendingApplications.Count);
        Assert.Same(existingGuild, detached.PendingApplications[0].Guild);
        Assert.Contains(current.PendingApplications, item => item.Guild == concurrentGuild);
        Assert.Throws<NotSupportedException>(() =>
            ((IList<CastleAttackApplicationSnapshot>)current.PendingApplications).Add(
                new CastleAttackApplicationSnapshot(null, "forbidden", attackDate)));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<Association>)current.ActiveGuilds).Add(existingGuild));
        Assert.Equal(0, service.Metrics.Pending);
        Assert.True(service.Metrics.Enqueued >= 65);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task ScheduledWarTransitionsApplicationsWarningAndStopOnWriter()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(64, TimeSpan.FromHours(1), 64),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var castle = new TUserCastle("war-schedule-validation", service);
        var owner = new Association("CastleOwner", service);
        var attacker = new Association("ScheduledAttacker", service);
        var futureAttacker = new Association("FutureAttacker", service);
        var now = new DateTime(2026, 7, 17, 20, 0, 0, DateTimeKind.Local);
        await service.StartAsync(CancellationToken.None);
        castle.SetOwnershipForValidation(owner, owner.sGuildName, now.AddDays(-1));
        castle.ApplyAttackApplicationsLoad(new[]
        {
            new CastleAttackApplicationSnapshot(attacker, attacker.sGuildName, now),
            new CastleAttackApplicationSnapshot(futureAttacker, futureAttacker.sGuildName, now.AddDays(1))
        });
        CastleWarSnapshot beforeStart = castle.GetWarSnapshot();

        CastleWarMaintenanceResult started = castle.EvaluateWarMaintenanceForValidation(
            now,
            100,
            20,
            1_000,
            200);
        Assert.True(started.Started);
        Assert.True(started.ApplicationsChanged);
        Assert.True(started.After.StartChecked);
        Assert.True(started.After.IsUnderWar);
        Assert.False(started.After.ShowOverMessage);
        Assert.Equal(now, started.After.WarDate);
        Assert.Equal(100, started.After.StartTick);
        Assert.Single(started.After.PendingApplications);
        Assert.Same(futureAttacker, started.After.PendingApplications[0].Guild);
        Assert.Equal(2, started.After.ActiveGuilds.Count);
        Assert.Contains(attacker, started.After.ActiveGuilds);
        Assert.Contains(owner, started.After.ActiveGuilds);
        Assert.Equal(2, beforeStart.PendingApplications.Count);
        Assert.Empty(beforeStart.ActiveGuilds);

        CastleWarMaintenanceResult warning = castle.EvaluateWarMaintenanceForValidation(
            now.AddMinutes(1),
            901,
            20,
            1_000,
            200);
        Assert.True(warning.ShowEndingWarning);
        Assert.True(warning.After.IsUnderWar);
        Assert.True(warning.After.ShowOverMessage);

        CastleWarMaintenanceResult stopped = castle.EvaluateWarMaintenanceForValidation(
            now.AddMinutes(2),
            1_101,
            20,
            1_000,
            200);
        Assert.True(stopped.Stopped);
        Assert.False(stopped.After.IsUnderWar);
        Assert.Empty(stopped.After.ActiveGuilds);
        Assert.Single(stopped.After.PendingApplications);
        Assert.True(started.After.IsUnderWar);
        Assert.Equal(0, service.Metrics.Pending);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ProductionWarStateUsesPrivateCoreSnapshotsWriterAndPostCommit()
    {
        string root = FindRepositoryRoot();
        string userCastle = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Castle", "UserCastle.cs"));
        string forcedCommand = File.ReadAllText(Path.Combine(
            root,
            "src", "GameSvr",
            "Command",
            "Commands",
            "ForcedWallconquestWarCommand.cs"));
        Type castleType = typeof(TUserCastle);

        foreach (string fieldName in new[]
                 {
                     "_warStartChecked",
                     "_underWar",
                     "_showOverMessage",
                     "_warDate",
                     "_startCastleWarTick",
                     "_attackApplications",
                     "_activeAttackGuilds"
                 })
        {
            FieldInfo? field = castleType.GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field);
            Assert.True(field!.IsPrivate);
        }

        string maintenanceCore = ExtractMethod(
            userCastle,
            "private CastleWarMaintenanceResult EvaluateWarMaintenanceCore(");
        Assert.DoesNotContain("SaveAttackSabukWall", maintenanceCore, StringComparison.Ordinal);
        Assert.DoesNotContain("StartWallconquestWar", maintenanceCore, StringComparison.Ordinal);
        Assert.DoesNotContain("SendBroadCast", maintenanceCore, StringComparison.Ordinal);
        Assert.DoesNotContain("MainDoorControl", maintenanceCore, StringComparison.Ordinal);

        string maintenanceEffects = ExtractMethod(
            userCastle,
            "private void ApplyWarMaintenanceSideEffects(");
        Assert.Contains("SaveAttackSabukWall", maintenanceEffects, StringComparison.Ordinal);
        Assert.Contains("SendBroadCastMsgExt", maintenanceEffects, StringComparison.Ordinal);
        Assert.Contains("EnqueueCastleWorldCommand", maintenanceEffects, StringComparison.Ordinal);
        Assert.Contains("BroadcastWarStopped", maintenanceEffects, StringComparison.Ordinal);
        Assert.DoesNotContain("StartWallconquestWar", maintenanceEffects, StringComparison.Ordinal);
        Assert.DoesNotContain("MainDoorControl", maintenanceEffects, StringComparison.Ordinal);
        Assert.DoesNotContain("ApplyStopWarSideEffects", maintenanceEffects, StringComparison.Ordinal);

        string maintenanceWorldEffects = ExtractMethod(
            userCastle,
            "private void ApplyWarMaintenanceWorldSideEffects(");
        Assert.Contains("StartWallconquestWar", maintenanceWorldEffects, StringComparison.Ordinal);
        Assert.Contains("MainDoorControl", maintenanceWorldEffects, StringComparison.Ordinal);
        Assert.Contains("ApplyStopWarWorldSideEffects", maintenanceWorldEffects, StringComparison.Ordinal);

        string run = ExtractMethod(userCastle, "public void Run()");
        Assert.Contains("ExecuteCastleStateWrite", run, StringComparison.Ordinal);
        Assert.Contains("EnqueueCastlePostCommit", run, StringComparison.Ordinal);
        Assert.Contains("EvaluateWarMaintenanceCore", run, StringComparison.Ordinal);
        Assert.Contains("ApplyWarMaintenanceSideEffects", run, StringComparison.Ordinal);
        Assert.Contains("ToggleForcedWallconquestWar", forcedCommand, StringComparison.Ordinal);

        string[] legacySymbols =
        {
            "m_" + "boStartWar",
            "m_" + "boUnderWar",
            "m_" + "boShowOverMsg",
            "m_" + "dwStartCastleWarTick",
            "m_" + "WarDate",
            "m_" + "AttackWarList",
            "m_" + "AttackGuildList",
            "T" + "AttackerInfo"
        };
        string currentTest = Path.Combine(
            root,
            "tests", "GameSvr.ScriptCompatibilityTests",
            "Phase3CastleWarStateWriterAcceptanceTests.cs");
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
                return legacySymbols.Any(symbol => source.Contains(symbol, StringComparison.Ordinal));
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
