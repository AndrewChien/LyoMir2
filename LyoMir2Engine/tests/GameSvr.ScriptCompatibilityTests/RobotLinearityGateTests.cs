using System.Text.Json;
using Performance.LoadTests.FinalAcceptance;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotLinearityGateTests
{
    [Fact]
    public void ThroughOriginFitAcceptsExactLinearCpuAndMemorySamples()
    {
        RobotLinearityPoint[] points =
        [
            new(1_000, 1_250_000),
            new(5_000, 6_250_000),
            new(10_000, 12_500_000)
        ];

        double slope = RobotLinearityMath.FitSlopeThroughOrigin(points);

        Assert.Equal(1_250, slope, precision: 6);
        Assert.Equal(
            0,
            RobotLinearityMath.MaximumRelativeDeviation(points, slope),
            precision: 6);
    }

    [Fact]
    public void ThroughOriginFitReportsWorstRelativeDeviation()
    {
        RobotLinearityPoint[] points =
        [
            new(1, 8),
            new(2, 20),
            new(3, 30)
        ];

        double slope = RobotLinearityMath.FitSlopeThroughOrigin(points);
        double deviation = RobotLinearityMath.MaximumRelativeDeviation(points, slope);

        Assert.Equal(69d / 7d, slope, precision: 6);
        Assert.Equal(13d / 69d, deviation, precision: 6);
    }

    [Fact]
    public void CpuUpperEnvelopeAllowsSublinearGrowthButRejectsUnitCostRegression()
    {
        Assert.Equal(1, RobotLinearityMath.MaximumUnitCostGrowthRatio(
        [
            new(1_000, 100),
            new(5_000, 450),
            new(10_000, 700)
        ]), precision: 6);
        Assert.Equal(1.5, RobotLinearityMath.MaximumUnitCostGrowthRatio(
        [
            new(1_000, 100),
            new(5_000, 750),
            new(10_000, 1_200)
        ]), precision: 6);
    }

    [Fact]
    public void AffineFitSeparatesFixedPrivateCommitFromPerSessionGrowth()
    {
        RobotLinearityPoint[] points =
        [
            new(1_000, 3_200_000),
            new(5_000, 8_000_000),
            new(10_000, 14_000_000)
        ];

        RobotLinearityAffineFit fit = RobotLinearityMath.FitAffine(points);

        Assert.Equal(2_000_000, fit.Intercept, precision: 6);
        Assert.Equal(1_200, fit.Slope, precision: 6);
        Assert.Equal(0, RobotLinearityMath.MaximumRelativeDeviation(points, fit), precision: 6);
    }

    [Fact]
    public void ProductionRobotSourcesHaveOnlyFleetAndProcessTelemetryTimers()
    {
        RobotLinearitySourceAudit audit = RobotLinearitySourceAuditor.Run();

        Assert.True(audit.Passed, string.Join(Environment.NewLine, audit.Failures));
        Assert.True(audit.RuntimeSourceFileCount > 0);
        Assert.Equal(0, audit.DedicatedThreadOrTimerCreationCount);
        Assert.Equal(1, audit.FleetSchedulerPeriodicTimerCount);
        Assert.Equal(1, audit.ProcessTelemetryPeriodicTimerCount);
        Assert.Empty(audit.UnexpectedPeriodicTimerFiles);
        Assert.Equal(0, audit.FullWorldTypeReferenceCount);
        Assert.True(audit.UsesReadOnlyMemoryObservationContract);
    }

    [Fact]
    public void CommittedReportEnforcesThreeTierCpuMemoryThreadAndTimerLinearity()
    {
        string reportPath = RepositoryPath(
            "Performance",
            "Baselines",
            "robot-linearity-gate-20260716.json");
        byte[] bytes = File.ReadAllBytes(reportPath);
        Assert.False(bytes.Length >= 3
            && bytes[0] == 0xEF
            && bytes[1] == 0xBB
            && bytes[2] == 0xBF);
        string text = new System.Text.UTF8Encoding(false, true).GetString(bytes);
        Assert.DoesNotContain("\r", text, StringComparison.Ordinal);
        Assert.EndsWith("\n", text, StringComparison.Ordinal);

        using JsonDocument document = JsonDocument.Parse(bytes);
        JsonElement root = document.RootElement;
        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.True(root.GetProperty("Passed").GetBoolean());
        Assert.Empty(root.GetProperty("Failures").EnumerateArray());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("SourceRevision").GetString()));

        JsonElement options = root.GetProperty("Options");
        Assert.Equal([1_000, 5_000, 10_000], options.GetProperty("RobotCounts")
            .EnumerateArray().Select(static value => value.GetInt32()).ToArray());
        Assert.Equal(20, options.GetProperty("DecisionsPerRobot").GetInt32());
        Assert.Equal(50, options.GetProperty("DecisionIntervalMilliseconds").GetInt32());
        Assert.Equal(100_000, options.GetProperty("ActionRatePerSecond").GetInt32());

        JsonElement policy = root.GetProperty("Policy");
        Assert.Equal(30, policy.GetProperty("MinimumCpuSignalMilliseconds").GetDouble());
        Assert.Equal(1.35,
            policy.GetProperty("MaximumCpuPerDecisionGrowthRatio").GetDouble(), precision: 6);
        Assert.Equal(0.15, policy.GetProperty("MaximumManagedRelativeDeviation").GetDouble(), precision: 6);
        Assert.Equal(0.35, policy.GetProperty("MaximumPrivateRelativeDeviation").GetDouble(), precision: 6);
        Assert.Equal(8, policy.GetProperty("MaximumRuntimePeakThreadDelta").GetInt32());
        Assert.Equal(4, policy.GetProperty("MaximumRuntimeThreadDeltaSpread").GetInt32());
        Assert.Equal(2, policy.GetProperty("MaximumMemoryWorkerThreadDelta").GetInt32());

        Assert.True(root.GetProperty("CpuMillisecondsPerDecisionSlope").GetDouble() > 0);
        Assert.True(root.GetProperty("CpuMaximumRelativeDeviation").GetDouble() >= 0);
        Assert.True(root.GetProperty("CpuMaximumPerDecisionGrowthRatio").GetDouble() <= 1.35);
        Assert.True(root.GetProperty("ManagedBytesPerSessionSlope").GetDouble() > 0);
        Assert.True(root.GetProperty("ManagedMaximumRelativeDeviation").GetDouble() <= 0.15);
        Assert.True(root.GetProperty("PrivateBytesPerSessionSlope").GetDouble() > 0);
        Assert.True(root.GetProperty("PrivateFixedBytesIntercept").GetDouble() >= 0);
        Assert.True(root.GetProperty("PrivateMaximumRelativeDeviation").GetDouble() <= 0.35);
        Assert.True(root.GetProperty("RuntimeThreadDeltaSpread").GetInt32() <= 4);

        JsonElement[] cpuTiers = root.GetProperty("CpuTiers").EnumerateArray().ToArray();
        Assert.Equal([1_000, 5_000, 10_000], cpuTiers
            .Select(static tier => tier.GetProperty("RobotCount").GetInt32()).ToArray());
        Assert.All(cpuTiers, static tier =>
        {
            Assert.True(tier.GetProperty("StaircasePassed").GetBoolean());
            Assert.True(tier.GetProperty("CpuMilliseconds").GetDouble() >= 30);
            Assert.True(tier.GetProperty("ProcessedDecisions").GetInt64()
                >= tier.GetProperty("TargetDecisions").GetInt64());
            Assert.Equal(1, tier.GetProperty("SchedulerTimerCount").GetInt32());
            Assert.True(tier.GetProperty("PeakThreadDelta").GetInt32() <= 8);
            Assert.True(tier.GetProperty("PeakQueueDepth").GetInt32()
                <= tier.GetProperty("QueueCapacity").GetInt32());
            Assert.Equal(0, tier.GetProperty("FinalQueueDepth").GetInt32());
            Assert.Equal(tier.GetProperty("RobotCount").GetInt32(),
                tier.GetProperty("ActiveSessionsBeforeShutdown").GetInt32());
            Assert.Equal(0, tier.GetProperty("ActiveSessionsAfterShutdown").GetInt32());
        });

        JsonElement[] memoryTiers = root.GetProperty("MemoryTiers").EnumerateArray().ToArray();
        Assert.Equal([1_000, 5_000, 10_000], memoryTiers
            .Select(static tier => tier.GetProperty("RobotCount").GetInt32()).ToArray());
        Assert.All(memoryTiers, static tier =>
        {
            Assert.True(tier.GetProperty("WorkerPassed").GetBoolean());
            Assert.True(tier.GetProperty("ManagedDeltaBytes").GetInt64() > 0);
            Assert.True(tier.GetProperty("PrivateDeltaBytes").GetInt64() > 0);
            Assert.InRange(Math.Abs(tier.GetProperty("ThreadDelta").GetInt32()), 0, 2);
        });

        JsonElement sourceAudit = root.GetProperty("SourceAudit");
        Assert.True(sourceAudit.GetProperty("Passed").GetBoolean());
        Assert.Equal(0, sourceAudit.GetProperty("DedicatedThreadOrTimerCreationCount").GetInt32());
        Assert.Equal(1, sourceAudit.GetProperty("FleetSchedulerPeriodicTimerCount").GetInt32());
        Assert.Equal(0, sourceAudit.GetProperty("FullWorldTypeReferenceCount").GetInt32());
    }

    private static string RepositoryPath(params string[] segments) =>
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray());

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
