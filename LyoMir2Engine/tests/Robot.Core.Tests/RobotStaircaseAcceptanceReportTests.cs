using System.Text.Json;

namespace Robot.Core.Tests;

public sealed class RobotStaircaseAcceptanceReportTests
{
    [Fact]
    public void CommittedReportProvesAllThreeRobotTiersCompleted()
    {
        string repositoryRoot = FindRepositoryRoot();
        string reportPath = Path.Combine(
            repositoryRoot,
            "tests", "Performance",
            "Results",
            "robot-staircase-20260713.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(reportPath));
        JsonElement root = document.RootElement;

        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.True(root.GetProperty("Passed").GetBoolean());
        Assert.Equal(
            [1000, 5000, 10000],
            root.GetProperty("Options")
                .GetProperty("RobotCounts")
                .EnumerateArray()
                .Select(static item => item.GetInt32())
                .ToArray());
        Assert.Equal(2, root.GetProperty("Options").GetProperty("DecisionsPerRobot").GetInt32());

        JsonElement[] tiers = root.GetProperty("Tiers").EnumerateArray().ToArray();
        Assert.Equal(3, tiers.Length);
        int[] expectedCounts = [1000, 5000, 10000];
        for (int index = 0; index < tiers.Length; index++)
        {
            JsonElement tier = tiers[index];
            int robotCount = expectedCounts[index];
            Assert.Equal(robotCount, tier.GetProperty("RobotCount").GetInt32());
            Assert.Equal(robotCount * 2L, tier.GetProperty("TargetDecisions").GetInt64());
            Assert.True(
                tier.GetProperty("ProcessedDecisions").GetInt64() >= robotCount * 2L,
                $"{robotCount} 档未完成目标决策数。");
            Assert.True(tier.GetProperty("TargetReached").GetBoolean());
            Assert.True(tier.GetProperty("Passed").GetBoolean());
            Assert.Empty(tier.GetProperty("FailedChecks").EnumerateArray());
            Assert.Equal(1, tier.GetProperty("SchedulerTimerCount").GetInt32());
            Assert.Equal(robotCount, tier.GetProperty("QueueCapacity").GetInt32());
            Assert.InRange(
                tier.GetProperty("PeakQueueDepth").GetInt32(),
                1,
                robotCount);
            Assert.Equal(0, tier.GetProperty("FinalQueueDepth").GetInt32());
            Assert.Equal(robotCount, tier.GetProperty("ActiveSessionsBeforeShutdown").GetInt32());
            Assert.Equal(0, tier.GetProperty("ActiveSessionsAfterShutdown").GetInt32());
            Assert.True(tier.GetProperty("DecisionsPerSecond").GetDouble() > 0);
            Assert.True(tier.GetProperty("PeakPrivateMemoryBytes").GetInt64() > 0);
            Assert.True(tier.GetProperty("PeakThreadCount").GetInt32() > 0);
            Assert.True(tier.GetProperty("DecisionLatencyP999Milliseconds").GetDouble() >= 0);
        }

        int[] peakThreads = tiers
            .Select(static tier => tier.GetProperty("PeakThreadCount").GetInt32())
            .ToArray();
        Assert.All(tiers, static tier => Assert.InRange(
            tier.GetProperty("PeakThreadCount").GetInt32() -
            tier.GetProperty("ThreadCountBefore").GetInt32(),
            0,
            8));
        Assert.InRange(peakThreads[^1] - peakThreads[0], 0, 8);
        Assert.All(peakThreads, static count => Assert.InRange(count, 1, 99));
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

        throw new DirectoryNotFoundException("无法定位包含 LyoMir2.sln 的仓库根目录。");
    }
}
