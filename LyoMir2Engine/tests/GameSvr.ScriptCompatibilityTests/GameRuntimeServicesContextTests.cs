using GameSvr;
using GameSvr.Runtime;
using GameSvr.Scripting;
using System.Reflection;
using System.Text.RegularExpressions;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GameRuntimeServicesContextTests
{
    private static readonly string[] LegacyMembers =
    {
        "Shooter" + "Runtime",
        "AreaFlag" + "Runtime",
        "Gme" + "Runtime",
        "EventMap" + "Runtime",
        "ItemEvent" + "Runtime",
        "DuelChallenge" + "Runtime",
        "Nation" + "Runtime",
        "Ectype" + "Runtime"
    };

    [Fact]
    public void ContextPublishesNineReadOnlyServiceReferences()
    {
        var context = new GameRuntimeServices();
        var properties = typeof(GameRuntimeServices)
            .GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .ToDictionary(property => property.Name, StringComparer.Ordinal);

        Assert.Equal(9, properties.Count);
        Assert.All(properties.Values, property => Assert.False(property.CanWrite));
        Assert.NotNull(context.Shooter);
        Assert.NotNull(context.AreaFlags);
        Assert.NotNull(context.Gme);
        Assert.NotNull(context.EventMaps);
        Assert.NotNull(context.ItemEvents);
        Assert.NotNull(context.DuelChallenges);
        Assert.NotNull(context.Nations);
        Assert.NotNull(context.Ectypes);
        Assert.NotNull(context.GlobalDomains);
    }

    [Fact]
    public void TestScopesRestoreNestedOverridesInStrictLifoOrder()
    {
        var baseline = M2Share.RuntimeServices;
        var outerContext = baseline.WithEventMaps(null);
        var innerNation = new NationRuntimeService();
        var innerContext = outerContext.WithNations(innerNation);
        var outerScope = M2Share.PushRuntimeServicesForTesting(outerContext);
        var innerScope = M2Share.PushRuntimeServicesForTesting(innerContext);

        Assert.Same(innerContext, M2Share.RuntimeServices);
        Assert.Throws<InvalidOperationException>(() => outerScope.Dispose());
        innerScope.Dispose();
        Assert.Same(outerContext, M2Share.RuntimeServices);
        outerScope.Dispose();
        Assert.Same(baseline, M2Share.RuntimeServices);
    }

    [Fact]
    public async Task AsyncLocalOverridesRemainIsolatedAcrossParallelTests()
    {
        var baseline = M2Share.RuntimeServices;
        using var ready = new CountdownEvent(2);
        using var release = new ManualResetEventSlim(false);

        async Task VerifyAsync(EventMapRuntimeService service)
        {
            var context = baseline.WithEventMaps(service);
            using (M2Share.PushRuntimeServicesForTesting(context))
            {
                ready.Signal();
                Assert.True(release.Wait(TimeSpan.FromSeconds(10)));
                await Task.Yield();
                Assert.Same(service, M2Share.RuntimeServices.EventMaps);
            }
        }

        var first = Task.Run(() => VerifyAsync(new EventMapRuntimeService()));
        var second = Task.Run(() => VerifyAsync(new EventMapRuntimeService()));
        Assert.True(ready.Wait(TimeSpan.FromSeconds(10)));
        release.Set();
        await Task.WhenAll(first, second);

        Assert.Same(baseline, M2Share.RuntimeServices);
    }

    [Fact]
    public void LegacyWritableRootsCannotReturnToProductionSource()
    {
        foreach (var member in LegacyMembers)
        {
            Assert.Null(typeof(M2Share).GetField(member, BindingFlags.Public | BindingFlags.Static));
            Assert.Null(typeof(M2Share).GetProperty(member, BindingFlags.Public | BindingFlags.Static));
        }

        var repositoryRoot = FindRepositoryRoot();
        var productionRoot = Path.Combine(repositoryRoot, "src", "GameSvr");
        var legacyPattern = new Regex(
            @"\bM2Share\.(?:" + string.Join("|", LegacyMembers.Select(Regex.Escape)) + @")\b",
            RegexOptions.CultureInvariant);
        var forbiddenTestSetter = new Regex(
            @"\bM2Share\.Set(?:" + string.Join("|", LegacyMembers.Select(Regex.Escape)) + @")ForTesting\s*\(",
            RegexOptions.CultureInvariant);

        var violations = Directory.EnumerateFiles(productionRoot, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => !string.Equals(file, Path.Combine(productionRoot, "M2Share.cs"), StringComparison.OrdinalIgnoreCase))
            .SelectMany(file => File.ReadLines(file).Select((line, index) => new { file, line, lineNumber = index + 1 }))
            .Where(entry => legacyPattern.IsMatch(entry.line) || forbiddenTestSetter.IsMatch(entry.line))
            .Select(entry => $"{Path.GetRelativePath(repositoryRoot, entry.file)}:{entry.lineNumber}: {entry.line.Trim()}")
            .ToArray();

        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Unable to locate repository root.");
    }
}
