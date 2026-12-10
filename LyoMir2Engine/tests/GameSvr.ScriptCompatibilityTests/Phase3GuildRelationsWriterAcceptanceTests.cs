using System.Reflection;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildRelationsWriterAcceptanceTests
{
    [Fact]
    public async Task NoticesAlliesWarsAndContestMembersPublishDetachedReadOnlySnapshots()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(256, TimeSpan.FromHours(1), 256),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var guild = new Association("relations-validation", service);
        var ally = new Association("ally-validation", service);
        Association[] warTargets = Enumerable.Range(0, 32)
            .Select(index => new Association("war-target-" + index, service))
            .ToArray();
        await service.StartAsync(CancellationToken.None);

        guild.UpdateNoticesForValidation(new[] { "first", "second" });
        GuildRelationsSnapshot beforeWrites = guild.GetRelationsSnapshot();
        Assert.True(guild.TryAddAllyForValidation(ally));
        Assert.False(guild.TryAddAllyForValidation(ally));
        Parallel.For(0, warTargets.Length, index => Assert.True(
            guild.UpsertWarFromMirror(warTargets[index], 1_000 + index, 60_000 + index)));
        guild.StartTeamFight();
        Parallel.For(0, 32, index => guild.AddTeamFightMember("member-" + index));

        GuildRelationsSnapshot published = guild.GetRelationsSnapshot();
        Assert.Equal(new[] { "first", "second" }, published.Notices);
        Assert.Same(ally, Assert.Single(published.Allies));
        Assert.Equal(32, published.Wars.Count);
        Assert.Equal(32, published.ContestMembers.Count);
        Assert.Empty(beforeWrites.Allies);
        Assert.Empty(beforeWrites.Wars);
        Assert.Empty(beforeWrites.ContestMembers);
        Assert.Throws<NotSupportedException>(() => ((IList<string>)published.Notices).Add("mutate"));
        Assert.Throws<NotSupportedException>(() => ((IList<Association>)published.Allies).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<GuildWarSnapshot>)published.Wars).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<string>)published.ContestMembers).Clear());

        GuildWarSnapshot firstWar = published.Wars.Single(war => war.Guild == warTargets[0]);
        Assert.Equal(1_000, firstWar.StartTick);
        Assert.Equal(60_000, firstWar.Duration);
        Assert.True(guild.UpsertWarFromMirror(warTargets[0], 2_000, 120_000));
        Assert.Equal(1_000, firstWar.StartTick);
        Assert.Equal(60_000, firstWar.Duration);
        Assert.Equal(2_000, guild.GetRelationsSnapshot().Wars.Single(
            war => war.Guild == warTargets[0]).StartTick);

        Assert.True(guild.TryRemoveAllyForValidation(ally));
        Assert.False(guild.TryRemoveAllyForValidation(ally));
        Assert.True(guild.TryRemoveWarForValidation(warTargets[0]));
        Assert.DoesNotContain(guild.GetRelationsSnapshot().Wars, war => war.Guild == warTargets[0]);
        Assert.Equal(0, service.Metrics.Pending);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ProductionSourcesCannotMutateGuildRelationsOutsideAssociation()
    {
        string root = FindRepositoryRoot();
        string associationPath = Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs");
        string association = File.ReadAllText(associationPath);
        string snapshot = File.ReadAllText(Path.Combine(
            root,
            "src", "GameSvr",
            "Associations",
            "GuildRelationsSnapshot.cs"));

        Assert.Contains("ExecuteGuildStateWrite(\"update-notices\"", association, StringComparison.Ordinal);
        Assert.Contains("ExecuteGuildStateWrite(\"add-ally\"", association, StringComparison.Ordinal);
        Assert.Contains("ExecuteGuildStateWrite(\"remove-ally\"", association, StringComparison.Ordinal);
        Assert.Contains("\"upsert-war\"", association, StringComparison.Ordinal);
        Assert.Contains("\"mirror-upsert-war\"", association, StringComparison.Ordinal);
        Assert.Contains("ExecuteGuildStateWrite(\"expire-wars\"", association, StringComparison.Ordinal);
        Assert.Contains("ReadOnlyCollection<GuildWarSnapshot>", snapshot, StringComparison.Ordinal);
        Assert.DoesNotContain("public List<string> NoticeList", association, StringComparison.Ordinal);
        Assert.DoesNotContain("public IList<TWarGuild> GuildWarList", association, StringComparison.Ordinal);
        Assert.DoesNotContain("public IList<Association> GuildAllList", association, StringComparison.Ordinal);
        Assert.DoesNotContain("public List<string> TeamFightDeadList", association, StringComparison.Ordinal);

        foreach (string fieldName in new[] { "_notices", "_guildWars", "_allies", "_contestMembers" })
        {
            FieldInfo field = typeof(Association).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic)!;
            Assert.NotNull(field);
            Assert.True(field.IsPrivate);
            Assert.False(field.IsPublic);
        }

        string[] legacyMembers = { ".NoticeList", ".GuildWarList", ".GuildAllList", ".TeamFightDeadList" };
        string[] externalReferences = Directory
            .EnumerateFiles(Path.Combine(root, "src", "GameSvr"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Equals(associationPath, StringComparison.OrdinalIgnoreCase))
            .Where(path => !path.Contains(Path.Combine("ScriptSystem", "ReferenceOpenMir2"), StringComparison.OrdinalIgnoreCase))
            .Where(path => legacyMembers.Any(member => File.ReadAllText(path).Contains(member, StringComparison.Ordinal)))
            .ToArray();
        Assert.Empty(externalReferences);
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
