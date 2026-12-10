using System.Runtime.CompilerServices;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildRegistryWriterAcceptanceTests
{
    [Fact]
    public async Task RegistryWritesAreSerializedAndReadersUsePublishedSnapshots()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(512, TimeSpan.FromHours(1), 512),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var manager = new AssociationManager(service);
        await service.StartAsync(CancellationToken.None);

        Association[] unique = Enumerable.Range(0, 128)
            .Select(index => CreateGuild("registry-" + index))
            .ToArray();
        await Task.WhenAll(unique.Select(guild => Task.Run(() =>
            Assert.True(manager.TryAddGuildForValidation(guild)))));

        Association[] duplicates = Enumerable.Range(0, 32)
            .Select(_ => CreateGuild("same-name"))
            .ToArray();
        int duplicateSuccesses = 0;
        await Task.WhenAll(duplicates.Select(guild => Task.Run(() =>
        {
            if (manager.TryAddGuildForValidation(guild))
            {
                Interlocked.Increment(ref duplicateSuccesses);
            }
        })));

        Assert.Equal(1, duplicateSuccesses);
        Assert.Equal(129, manager.GetGuildsSnapshot().Count);
        Assert.All(unique, guild => Assert.Same(guild, manager.FindGuild(guild.sGuildName)));

        IList<Association> detached = manager.GetGuildsSnapshot();
        detached.Clear();
        Assert.Equal(129, manager.GetGuildsSnapshot().Count);

        await Task.WhenAll(unique.Take(64).Select(guild => Task.Run(() =>
            Assert.True(manager.TryRemoveGuildForValidation(guild)))));
        Assert.Equal(65, manager.GetGuildsSnapshot().Count);
        Assert.All(unique.Take(64), guild => Assert.Null(manager.FindGuild(guild.sGuildName)));
        Assert.All(unique.Skip(64), guild => Assert.Same(guild, manager.FindGuild(guild.sGuildName)));
        Assert.Equal(0, service.Metrics.Pending);
        Assert.True(service.Metrics.Enqueued >= 224);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ProductionRegistryUsesWriterCoreAndAtomicSnapshot()
    {
        string root = FindRepositoryRoot();
        string manager = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "AssociationManager.cs"));
        string association = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs"));

        Assert.Contains("private readonly List<Association> _guilds", manager, StringComparison.Ordinal);
        Assert.Contains("private Association[] _guildSnapshot", manager, StringComparison.Ordinal);
        Assert.Contains("private readonly GlobalDomainRuntimeService _runtime", manager, StringComparison.Ordinal);
        Assert.Contains("internal AssociationManager(GlobalDomainRuntimeService runtime)", manager, StringComparison.Ordinal);
        Assert.Contains("Volatile.Read(ref _guildSnapshot)", manager, StringComparison.Ordinal);
        Assert.Contains("Volatile.Write(ref _guildSnapshot", manager, StringComparison.Ordinal);
        Assert.Contains("ExecuteGuildStateWrite(\n                \"add-guild\"", manager, StringComparison.Ordinal);
        Assert.Contains("M2Share.UserEngine?.GetPlayObject(sChief)", manager, StringComparison.Ordinal);
        Assert.Contains("SetGuildInfoWithResolvedChief", association, StringComparison.Ordinal);
        Assert.DoesNotContain("IList<Association> GuildList", manager, StringComparison.Ordinal);
        Assert.DoesNotContain("new List<Association>(GuildList)", manager, StringComparison.Ordinal);
        Assert.DoesNotContain("M2Share.RuntimeServices.GlobalDomains.ExecuteStateWrite", manager, StringComparison.Ordinal);
    }

    private static Association CreateGuild(string name)
    {
        var guild = (Association)RuntimeHelpers.GetUninitializedObject(typeof(Association));
        guild.sGuildName = name;
        return guild;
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
