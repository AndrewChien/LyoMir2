using System.Diagnostics.Metrics;
using GameSvr;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3WorldTickStageBudgetTests
{
    [Fact]
    public void RepeatedSegmentsAccumulateAndOnlySustainedBreachesRaiseEvents()
    {
        var events = new List<WorldTickStageBudgetEvent>();
        var options = new WorldTickStageBudgetOptions(
            true,
            Enumerable.Repeat(TimeSpan.FromMilliseconds(1), 10).ToArray(),
            sustainedBreachTicks: 2,
            warningCooldown: TimeSpan.Zero);
        var tracker = new WorldTickStageBudgetTracker(options, events.Add, new FakeClock());

        RunTick(tracker, 1, 0.6, 0.6);
        Assert.Empty(events);

        RunTick(tracker, 2, 0.7, 0.5);
        WorldTickStageBudgetEvent sustained = Assert.Single(events);
        Assert.Equal(WorldTickStage.Combat, sustained.Stage);
        Assert.Equal(2, sustained.TickIndex);
        Assert.Equal(2, sustained.ConsecutiveBreaches);
        Assert.Equal(TimeSpan.FromMilliseconds(1.2), sustained.Duration);
        Assert.Equal(TimeSpan.FromMilliseconds(1), sustained.Budget);

        RunTick(tracker, 3, 0.2, 0.2);
        RunTick(tracker, 4, 0.8, 0.4);
        Assert.Single(events);
        RunTick(tracker, 5, 0.9, 0.3);
        Assert.Equal(2, events.Count);
        Assert.Equal(2, events[1].ConsecutiveBreaches);
    }

    [Fact]
    public void BudgetMetricsExposeLimitsUtilizationOverrunsAndSustainedViolationsByStage()
    {
        var doubles = new List<(string Name, double Value, string Stage)>();
        var longs = new List<(string Name, long Value, string Stage)>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, activeListener) =>
            {
                if (instrument.Meter.Name == GameServerMetrics.MeterName
                    && instrument.Name.StartsWith("lyomir2.world.stage.budget.", StringComparison.Ordinal))
                {
                    activeListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) =>
            doubles.Add((instrument.Name, value, ReadStage(tags))));
        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
            longs.Add((instrument.Name, value, ReadStage(tags))));
        listener.Start();

        var options = new WorldTickStageBudgetOptions(
            true,
            Enumerable.Repeat(TimeSpan.FromMilliseconds(1), 10).ToArray(),
            sustainedBreachTicks: 1,
            warningCooldown: TimeSpan.Zero);
        var tracker = new WorldTickStageBudgetTracker(options, clock: new FakeClock());
        RunTick(tracker, 10, 0.75, 0.75);
        listener.RecordObservableInstruments();

        Assert.Equal(
            Enum.GetValues<WorldTickStage>().Select(ToTag).OrderBy(value => value),
            doubles
                .Where(item => item.Name == "lyomir2.world.stage.budget.utilization")
                .Select(item => item.Stage)
                .OrderBy(value => value));
        Assert.Contains(doubles, item =>
            item.Name == "lyomir2.world.stage.budget.utilization"
            && item.Stage == "combat"
            && Math.Abs(item.Value - 150d) < 0.001d);
        Assert.Equal(10, doubles.Count(item => item.Name == "lyomir2.world.stage.budget.limit"));
        Assert.All(
            doubles.Where(item => item.Name == "lyomir2.world.stage.budget.limit"),
            item => Assert.Equal(1d, item.Value));
        Assert.Contains(longs, item =>
            item.Name == "lyomir2.world.stage.budget.overruns"
            && item.Stage == "combat"
            && item.Value == 1);
        Assert.Contains(longs, item =>
            item.Name == "lyomir2.world.stage.budget.sustained_violations"
            && item.Stage == "combat"
            && item.Value == 1);
    }

    [Fact]
    public void ProductionWorldTickWiresAllSegmentsToConfigurableBudgetTracker()
    {
        string root = FindRepositoryRoot();
        string engine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string tracker = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Simulation", "WorldTickStageBudgetTracker.cs"));
        string metrics = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Diagnostics", "GameServerMetrics.cs"));

        Assert.Contains("_worldTickStageBudgetTracker.BeginTick(worldTick)", engine, StringComparison.Ordinal);
        Assert.Equal(16, CountOccurrences(engine, ", _worldTickStageBudgetTracker)"));
        Assert.Contains("LYOMIR2_WORLD_STAGE_INPUTS_BUDGET_US", tracker, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_WORLD_STAGE_SUSTAINED_BREACH_TICKS", tracker, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_WORLD_STAGE_BUDGETS", tracker, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.stage.budget.limit", metrics, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.stage.budget.utilization", metrics, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.stage.budget.overruns", metrics, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.stage.budget.sustained_violations", metrics, StringComparison.Ordinal);
    }

    private static void RunTick(
        WorldTickStageBudgetTracker tracker,
        long tickIndex,
        double firstCombatSegmentMilliseconds,
        double secondCombatSegmentMilliseconds)
    {
        using WorldTickStageBudgetTracker.TickScope tick = tracker.BeginTick(tickIndex);
        tracker.RecordStage(WorldTickStage.Combat, firstCombatSegmentMilliseconds);
        tracker.RecordStage(WorldTickStage.Combat, secondCombatSegmentMilliseconds);
    }

    private static string ReadStage(ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        foreach (KeyValuePair<string, object?> tag in tags)
        {
            if (tag.Key == "stage")
            {
                return Assert.IsType<string>(tag.Value);
            }
        }
        return string.Empty;
    }

    private static string ToTag(WorldTickStage stage)
    {
        return stage switch
        {
            WorldTickStage.Inputs => "inputs",
            WorldTickStage.Movement => "movement",
            WorldTickStage.Ai => "ai",
            WorldTickStage.Combat => "combat",
            WorldTickStage.Buff => "buff",
            WorldTickStage.Scripts => "scripts",
            WorldTickStage.StructuralChanges => "structural_changes",
            WorldTickStage.InterestManagement => "interest_management",
            WorldTickStage.Outputs => "outputs",
            WorldTickStage.Snapshots => "snapshots",
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null)
        };
    }

    private static int CountOccurrences(string source, string value)
    {
        int count = 0;
        int offset = 0;
        while ((offset = source.IndexOf(value, offset, StringComparison.Ordinal)) >= 0)
        {
            count++;
            offset += value.Length;
        }
        return count;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LyoMir2.sln")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }
        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }

    private sealed class FakeClock : IMonotonicClock
    {
        public long Frequency => TimeSpan.TicksPerSecond;

        public long GetTimestamp() => 0;
    }
}