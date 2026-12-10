using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase3WorldTickStageBenchmarks
{
    private const int TicksPerInvoke = 64;

    private readonly WorldTickStageBudgetTracker _budgetTracker = new(
        new WorldTickStageBudgetOptions(
            true,
            Enumerable.Repeat(TimeSpan.FromSeconds(1), 10).ToArray(),
            5,
            TimeSpan.FromSeconds(5)));

    private static readonly WorldStage[] LegacyStages =
    [
        WorldStage.Inputs,
        WorldStage.Humans,
        WorldStage.Monsters,
        WorldStage.Merchants,
        WorldStage.Npcs,
        WorldStage.Missions,
        WorldStage.Events,
        WorldStage.MapDoors,
        WorldStage.Outputs
    ];

    private static readonly WorldTickStage[] CompatibilityStageSegments =
    [
        WorldTickStage.StructuralChanges,
        WorldTickStage.Buff,
        WorldTickStage.Inputs,
        WorldTickStage.Movement,
        WorldTickStage.Combat,
        WorldTickStage.Ai,
        WorldTickStage.Combat,
        WorldTickStage.Scripts,
        WorldTickStage.Combat,
        WorldTickStage.Scripts,
        WorldTickStage.Combat,
        WorldTickStage.Scripts,
        WorldTickStage.StructuralChanges,
        WorldTickStage.InterestManagement,
        WorldTickStage.Outputs,
        WorldTickStage.Snapshots
    ];

    [Benchmark(Baseline = true, OperationsPerInvoke = TicksPerInvoke)]
    public int LegacyOwnerStageTelemetry()
    {
        int scopes = 0;
        for (int tick = 0; tick < TicksPerInvoke; tick++)
        {
            foreach (WorldStage stage in LegacyStages)
            {
                using GameServerMetrics.DurationScope scope = GameServerMetrics.MeasureStage(stage);
                scopes++;
            }
        }
        return scopes;
    }

    [Benchmark(OperationsPerInvoke = TicksPerInvoke)]
    public int LegacyPlusSystemStageTelemetry()
    {
        int scopes = 0;
        for (int tick = 0; tick < TicksPerInvoke; tick++)
        {
            foreach (WorldStage stage in LegacyStages)
            {
                using GameServerMetrics.DurationScope scope = GameServerMetrics.MeasureStage(stage);
                scopes++;
            }
            foreach (WorldTickStage stage in CompatibilityStageSegments)
            {
                using GameServerMetrics.DurationScope scope = GameServerMetrics.MeasureTickStage(stage);
                scopes++;
            }
        }
        return scopes;
    }
    [Benchmark(OperationsPerInvoke = TicksPerInvoke)]
    public int SystemStageTelemetryWithCumulativeBudgets()
    {
        int scopes = 0;
        for (int tick = 0; tick < TicksPerInvoke; tick++)
        {
            using WorldTickStageBudgetTracker.TickScope budgetTick = _budgetTracker.BeginTick(tick);
            foreach (WorldStage stage in LegacyStages)
            {
                using GameServerMetrics.DurationScope scope = GameServerMetrics.MeasureStage(stage);
                scopes++;
            }
            foreach (WorldTickStage stage in CompatibilityStageSegments)
            {
                using GameServerMetrics.DurationScope scope =
                    GameServerMetrics.MeasureTickStage(stage, _budgetTracker);
                scopes++;
            }
        }
        return scopes;
    }
}
