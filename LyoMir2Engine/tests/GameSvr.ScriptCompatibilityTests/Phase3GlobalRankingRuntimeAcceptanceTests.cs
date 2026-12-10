using System.Reflection;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GlobalRankingRuntimeAcceptanceTests
{
    [Fact]
    public void RankingQueriesReadPublishedSnapshotsWithoutDatabaseOrWorldTraversal()
    {
        string ranking = Read("src", "GameSvr", "Scripting", "ScriptRankingService.cs");
        string query = Slice(
            ranking,
            "internal static IReadOnlyList<RankEntry> SnapshotRank(int rankType)",
            "internal static void PublishOnlineSnapshot(");

        Assert.Contains("Volatile.Read(ref _rankSnapshots)", query, StringComparison.Ordinal);
        Assert.DoesNotContain("TrySnapshotDatabaseRank", query, StringComparison.Ordinal);
        Assert.DoesNotContain("M2Share.UserEngine", query, StringComparison.Ordinal);
        Assert.DoesNotContain("PlayObjects", query, StringComparison.Ordinal);
    }

    [Fact]
    public void GlobalWriterOwnsRankingRefreshAndCastlePersistence()
    {
        string runtime = Read("src", "GameSvr", "Runtime", "GlobalDomainRuntimeService.cs");
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string snapshots = Read("src", "GameSvr", "UsrSystem", "UsrEngn.GlobalDomainSnapshots.cs");
        string engineRun = Slice(engine, "public void Run()", "public GoodItem GetStdItem(int nItemIdx)");

        Assert.Contains("RunMaintenanceDomain(\"ranking\", ScriptRankingService.RefreshRankSnapshots)", runtime,
            StringComparison.Ordinal);
        Assert.Contains("RunMaintenanceDomain(\"castle\", RunCastleMaintenance)", runtime,
            StringComparison.Ordinal);
        Assert.Contains("castleManager.Save();", runtime, StringComparison.Ordinal);
        Assert.DoesNotContain("CastleManager.Save()", engineRun, StringComparison.Ordinal);
        Assert.Contains("PublishGlobalRankingSnapshot(worldTickSnapshot.TickCount);", engine,
            StringComparison.Ordinal);
        Assert.Contains("ScriptRankingService.PublishOnlineSnapshot(m_PlayObjectList);", snapshots,
            StringComparison.Ordinal);
    }

    [Fact]
    public void RankingRefreshMethodIsOnlyInvokedByGlobalDomainRuntime()
    {
        string repositoryRoot = FindRepositoryRoot();
        string[] callers = Directory.EnumerateFiles(
                Path.Combine(repositoryRoot, "src", "GameSvr"),
                "*.cs",
                SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.EndsWith("ScriptRankingService.cs", StringComparison.OrdinalIgnoreCase))
            .Where(file => File.ReadAllText(file).Contains("ScriptRankingService.RefreshRankSnapshots", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(repositoryRoot, file).Replace('\\', '/'))
            .ToArray();

        Assert.Equal(new[] { "src/GameSvr/Runtime/GlobalDomainRuntimeService.cs" }, callers);
        MethodInfo? refresh = typeof(GlobalDomainRuntimeService).Assembly
            .GetType("GameSvr.Scripting.ScriptRankingService")?
            .GetMethod("RefreshRankSnapshots", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(refresh);
    }

    private static string Slice(string source, string startMarker, string endMarker)
    {
        int start = source.IndexOf(startMarker, StringComparison.Ordinal);
        int end = source.IndexOf(endMarker, start + startMarker.Length, StringComparison.Ordinal);
        Assert.True(start >= 0, $"找不到开始标记：{startMarker}");
        Assert.True(end > start, $"找不到结束标记：{endMarker}");
        return source[start..end];
    }

    private static string Read(params string[] segments) => File.ReadAllText(
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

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
