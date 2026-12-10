using System.Diagnostics.Metrics;
using GameSvr;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3WorldTickStageTests
{
    private const string NewStagePrefix = "lyomir2.world.stage.";

    [Fact]
    public void WorldTickPublishesAllTenSystemStagesInCompatibilityOrder()
    {
        var measurements = new List<string>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, activeListener) =>
            {
                if (instrument.Meter.Name == GameServerMetrics.MeterName
                    && instrument.Name.StartsWith(NewStagePrefix, StringComparison.Ordinal)
                    && instrument.Name.EndsWith(".duration", StringComparison.Ordinal))
                {
                    activeListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<double>((instrument, _, _, _) =>
            measurements.Add(instrument.Name));
        listener.Start();

        var engine = new UserEngine();
        try
        {
            engine.ProcessWorldTickForValidation();
        }
        finally
        {
            engine.Stop();
        }

        Assert.Equal(
            [
                "lyomir2.world.stage.structural_changes.duration",
                "lyomir2.world.stage.buff.duration",
                "lyomir2.world.stage.inputs.duration",
                "lyomir2.world.stage.movement.duration",
                "lyomir2.world.stage.combat.duration",
                "lyomir2.world.stage.ai.duration",
                "lyomir2.world.stage.combat.duration",
                "lyomir2.world.stage.scripts.duration",
                "lyomir2.world.stage.combat.duration",
                "lyomir2.world.stage.scripts.duration",
                "lyomir2.world.stage.combat.duration",
                "lyomir2.world.stage.scripts.duration",
                "lyomir2.world.stage.structural_changes.duration",
                "lyomir2.world.stage.interest_management.duration",
                "lyomir2.world.stage.outputs.duration",
                "lyomir2.world.stage.snapshots.duration"
            ],
            measurements);
        Assert.Equal(
            [
                WorldTickStage.Inputs,
                WorldTickStage.Movement,
                WorldTickStage.Ai,
                WorldTickStage.Combat,
                WorldTickStage.Buff,
                WorldTickStage.Scripts,
                WorldTickStage.StructuralChanges,
                WorldTickStage.InterestManagement,
                WorldTickStage.Outputs,
                WorldTickStage.Snapshots
            ],
            Enum.GetValues<WorldTickStage>());
    }

    [Fact]
    public void StageSplitPreservesLegacyWorldCallOrderAndMetrics()
    {
        string root = FindRepositoryRoot();
        string engine = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string metrics = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "Diagnostics", "GameServerMetrics.cs"));
        string adr = File.ReadAllText(Path.Combine(root, "docs", "Architecture", "ADR", "ADR-0113-phase3-world-tick-stage-split.md"));
        string report = File.ReadAllText(Path.Combine(root, "tests", "Performance", "Baselines", "phase3-world-tick-stage-split-20260715.md"));
        string todo = File.ReadAllText(Path.Combine(root, "极致性能与统一假人架构改造TODO.md"));

        AssertOrderedOccurrences(
            engine,
            "ResetMonsterSpawnBudget();",
            "BeginWorldObjectEcsAuthority();",
            "BeginMonsterEcsAuthority();",
            "AdvanceBuffScheduler();",
            "DrainWorldDomainCommands();",
            "DrainWorldInputs();",
            "FlushAIRuntimeStateSnapshot();",
            "AdvanceProjectileAuthority(ProjectileExecutionPhase.Human);",
            "ProcessHumans();",
            "ProcessPlayerEcsProjection();",
            "DrainCombatPipeline();",
            "AdvanceProjectileAuthority(ProjectileExecutionPhase.Monster);",
            "ProcessMonsters();",
            "ProcessMonsterAiSchedulerShadow();",
            "ProcessMonsterEcsShadow();",
            "DrainCombatPipeline();",
            "ProcessMerchants();",
            "DrainCombatPipeline();",
            "ProcessNpcs();",
            "DrainCombatPipeline();",
            "ProcessMissions();",
            "ProcessEvents();",
            "DrainDeferredScriptEvents(",
            "ProcessWorldObjectEcsShadow();",
            "ProcessVisibilityMapMaintenance();",
            "ProcessMapDoor();",
            "DrainWorldOutputs();",
            "PublishDefenseRuntimeSnapshots();",
            "CompleteWorldObjectEcsAuthority();",
            "CompleteMonsterEcsAuthority();");

        Assert.Contains("MeasureStage(WorldStage.Humans)", engine, StringComparison.Ordinal);
        Assert.Contains("MeasureStage(WorldStage.Monsters)", engine, StringComparison.Ordinal);
        Assert.Contains("MeasureStage(WorldStage.Merchants)", engine, StringComparison.Ordinal);
        Assert.Contains("MeasureStage(WorldStage.Npcs)", engine, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.system.humans.duration", metrics, StringComparison.Ordinal);
        Assert.Contains("lyomir2.world.system.monsters.duration", metrics, StringComparison.Ordinal);
        Assert.Equal(10, CountOccurrences(
            metrics,
            "Duration = Meter.CreateHistogram<double>(\"lyomir2.world.stage."));
        Assert.Contains("Phase3WorldTickStageBenchmarks", File.ReadAllText(
            Path.Combine(
                root,
                "tests", "Performance",
                "Benchmarks",
                "Phase3WorldTickStageBenchmarks.cs")),
            StringComparison.Ordinal);
        Assert.Contains("保序阶段拆分", adr, StringComparison.Ordinal);
        Assert.Contains("334.258 ns", report, StringComparison.Ordinal);
        Assert.Contains("1.087 us", report, StringComparison.Ordinal);
        Assert.Contains("752.4 ns/Tick", report, StringComparison.Ordinal);
        Assert.Contains("- [x] 将 Tick 拆成输入、移动、AI、战斗、Buff、脚本、结构变更、兴趣管理、输出、快照阶段", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 每阶段设置预算与指标", todo, StringComparison.Ordinal);
    }

    private static void AssertOrderedOccurrences(string source, params string[] values)
    {
        int offset = 0;
        foreach (string value in values)
        {
            int index = source.IndexOf(value, offset, StringComparison.Ordinal);
            Assert.True(index >= 0, $"未按顺序找到生产调用：{value}");
            offset = index + value.Length;
        }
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
}
