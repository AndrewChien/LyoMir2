using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Performance.LoadTests.Scenarios;

namespace Performance.LoadTests.FinalAcceptance;

internal static class GcSoakGateCommand
{
    private const int DefaultCycles = 200;
    private const double MaximumGen2Ratio = 0.50d;
    private const int MaximumCurrentGen2Collections = 1;
    private const double MaximumPauseRatio = 0.25d;
    private const long MaximumRetainedHeapBytes = 128L * 1024 * 1024;

    private static readonly ScenarioDefinition[] ScenarioDefinitions =
    [
        new(new LegacyMovementVisibilityScenario(), new MovementVisibilityScenario(), 4.0d),
        new(new LegacyMonsterAiScenario(), new MonsterAiScenario(), 1.0d),
        new(new LegacyGroupBattleScriptScenario(), new GroupBattleScriptScenario(), 1.0d),
        new(new LegacyLoginPersistenceScenario(), new LoginPersistenceScenario(), 25.0d)
    ];

    public static int Run(string[] args)
    {
        if (!args.Contains("--gc-soak-gate", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        int cycles = ReadPositiveInt(args, "--cycles", DefaultCycles);
        string output = ReadOption(args, "--output") ??
            Path.Combine("artifacts", "performance", "gc-soak-gate.json");

        Warm();
        GcSoakPathReport current = RunPath(
            "current",
            ScenarioDefinitions.Select(static definition => definition.Current).ToArray(),
            cycles);
        GcSoakPathReport legacy = RunPath(
            "legacy",
            ScenarioDefinitions.Select(static definition => definition.Legacy).ToArray(),
            cycles);
        ValidateEquivalent(legacy, current);

        GcSoakGateResult gate = Evaluate(legacy, current);
        GcSoakGateReport report = new(
            1,
            DateTimeOffset.Now,
            ReadSourceRevision(),
            EnvironmentMetadata.Capture(),
            cycles,
            legacy,
            current,
            gate);
        WriteReport(output, report);

        Console.WriteLine($"GC soak gate: {(gate.Passed ? "PASS" : "FAIL")}, " +
            $"cycles={cycles}, gen2={current.Gen2Collections}/{legacy.Gen2Collections} " +
            $"({gate.Gen2Ratio:P2}), pause={current.GcPauseMilliseconds:F3}/{legacy.GcPauseMilliseconds:F3}ms " +
            $"({gate.PauseRatio:P2})");
        foreach (string failure in gate.Failures)
        {
            Console.Error.WriteLine("  - " + failure);
        }
        Console.WriteLine("Result: " + Path.GetFullPath(output));
        return gate.Passed ? 0 : 4;
    }

    private static void Warm()
    {
        foreach (ScenarioDefinition definition in ScenarioDefinitions)
        {
            _ = definition.Legacy.Run(new ScenarioRunOptions(
                definition.Legacy.DefaultActors,
                definition.Legacy.DefaultTicks,
                20260712));
            _ = definition.Current.Run(new ScenarioRunOptions(
                definition.Current.DefaultActors,
                definition.Current.DefaultTicks,
                20260712));
        }
    }

    private static GcSoakPathReport RunPath(string path, IReadOnlyList<ILoadScenario> scenarios, int cycles)
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);

        using Process process = Process.GetCurrentProcess();
        process.Refresh();
        long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        int gen0Before = GC.CollectionCount(0);
        int gen1Before = GC.CollectionCount(1);
        int gen2Before = GC.CollectionCount(2);
        TimeSpan pauseBefore = GC.GetTotalPauseDuration();
        long peakManagedHeapBytes = GC.GetTotalMemory(forceFullCollection: false);
        long peakWorkingSetBytes = process.WorkingSet64;
        long operations = 0;
        ulong compositeHash = StateHasher.Start;
        Dictionary<string, ScenarioAccumulator> scenarioResults = scenarios.ToDictionary(
            static scenario => scenario.Id,
            static scenario => new ScenarioAccumulator(scenario.Id, scenario.Name),
            StringComparer.Ordinal);

        Stopwatch elapsed = Stopwatch.StartNew();
        foreach (ILoadScenario scenario in scenarios)
        {
            int sustainedTicks = checked(scenario.DefaultTicks * cycles);
            ScenarioResult result = scenario.Run(new ScenarioRunOptions(
                scenario.DefaultActors,
                sustainedTicks,
                20260712));
            ScenarioAccumulator accumulator = scenarioResults[scenario.Id];
            accumulator.Add(result);
            operations += result.Operations;
            compositeHash = StateHasher.Add(compositeHash, unchecked((long)result.StateHash));

            long managedHeapBytes = GC.GetTotalMemory(forceFullCollection: false);
            peakManagedHeapBytes = Math.Max(peakManagedHeapBytes, managedHeapBytes);
            process.Refresh();
            peakWorkingSetBytes = Math.Max(
                peakWorkingSetBytes,
                Math.Max(process.WorkingSet64, process.PeakWorkingSet64));
        }
        elapsed.Stop();

        long allocatedBytes = GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore;
        int gen0Collections = GC.CollectionCount(0) - gen0Before;
        int gen1Collections = GC.CollectionCount(1) - gen1Before;
        int gen2Collections = GC.CollectionCount(2) - gen2Before;
        double gcPauseMilliseconds = (GC.GetTotalPauseDuration() - pauseBefore).TotalMilliseconds;

        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        long retainedHeapBytes = GC.GetTotalMemory(forceFullCollection: false);

        return new GcSoakPathReport(
            path,
            cycles,
            operations,
            compositeHash,
            Math.Round(elapsed.Elapsed.TotalMilliseconds, 4),
            allocatedBytes,
            gen0Collections,
            gen1Collections,
            gen2Collections,
            Math.Round(gcPauseMilliseconds, 4),
            peakManagedHeapBytes,
            peakWorkingSetBytes,
            retainedHeapBytes,
            scenarioResults.Values.Select(static value => value.ToReport()).ToArray());
    }

    private static void ValidateEquivalent(GcSoakPathReport legacy, GcSoakPathReport current)
    {
        if (legacy.Operations != current.Operations || legacy.CompositeStateHash != current.CompositeStateHash)
        {
            throw new InvalidOperationException(
                $"GC 长稳 legacy/current 不等价：operations {legacy.Operations}/{current.Operations}，" +
                $"hash {legacy.CompositeStateHash:X16}/{current.CompositeStateHash:X16}。");
        }

        foreach (GcSoakScenarioReport legacyScenario in legacy.Scenarios)
        {
            GcSoakScenarioReport currentScenario = current.Scenarios.Single(
                scenario => scenario.ScenarioId == legacyScenario.ScenarioId);
            if (legacyScenario.Ticks != currentScenario.Ticks ||
                legacyScenario.Operations != currentScenario.Operations ||
                legacyScenario.StateHash != currentScenario.StateHash)
            {
                throw new InvalidOperationException(
                    $"{legacyScenario.ScenarioId} GC 长稳路径不等价：ticks " +
                    $"{legacyScenario.Ticks}/{currentScenario.Ticks}，operations " +
                    $"{legacyScenario.Operations}/{currentScenario.Operations}，hash " +
                    $"{legacyScenario.StateHash:X16}/{currentScenario.StateHash:X16}。");
            }
        }
    }

    private static GcSoakGateResult Evaluate(GcSoakPathReport legacy, GcSoakPathReport current)
    {
        double gen2Ratio = Ratio(current.Gen2Collections, legacy.Gen2Collections);
        double pauseRatio = Ratio(current.GcPauseMilliseconds, legacy.GcPauseMilliseconds);
        List<string> failures = [];
        if (legacy.Gen2Collections == 0)
        {
            failures.Add("legacy 路径未触发自然 Gen2，样本长度不足以建立下降比例。");
        }
        else if (gen2Ratio > MaximumGen2Ratio)
        {
            failures.Add($"当前路径 Gen2 比为 {gen2Ratio:P2}，要求不高于 {MaximumGen2Ratio:P0}。");
        }
        if (current.Gen2Collections > MaximumCurrentGen2Collections)
        {
            failures.Add(
                $"当前路径发生 {current.Gen2Collections} 次 Gen2，" +
                $"超过持续窗口绝对上限 {MaximumCurrentGen2Collections} 次。");
        }

        if (legacy.GcPauseMilliseconds <= 0)
        {
            failures.Add("legacy 路径未记录到 GC 暂停，样本长度不足以建立下降比例。");
        }
        else if (pauseRatio > MaximumPauseRatio)
        {
            failures.Add($"当前路径 GC 暂停比为 {pauseRatio:P2}，要求不高于 {MaximumPauseRatio:P0}。");
        }

        if (current.RetainedHeapBytes > MaximumRetainedHeapBytes)
        {
            failures.Add(
                $"当前路径强制回收后保留堆 {current.RetainedHeapBytes:N0} B，" +
                $"超过 {MaximumRetainedHeapBytes:N0} B 硬上限。");
        }

        foreach (ScenarioDefinition definition in ScenarioDefinitions)
        {
            GcSoakScenarioReport scenario = current.Scenarios.Single(
                value => value.ScenarioId == definition.Current.Id);
            if (scenario.MaxTickP999Milliseconds > definition.P999BudgetMilliseconds)
            {
                failures.Add(
                    $"{scenario.ScenarioId} 长稳最差 P99.9 {scenario.MaxTickP999Milliseconds:F3}ms " +
                    $"超过 {definition.P999BudgetMilliseconds:F3}ms 预算。");
            }
        }

        return new GcSoakGateResult(
            failures.Count == 0,
            Math.Round(gen2Ratio, 4),
            MaximumGen2Ratio,
            MaximumCurrentGen2Collections,
            Math.Round(pauseRatio, 4),
            MaximumPauseRatio,
            MaximumRetainedHeapBytes,
            failures);
    }

    private static double Ratio(double numerator, double denominator) => denominator <= 0
        ? double.PositiveInfinity
        : numerator / denominator;

    private static void WriteReport(string output, GcSoakGateReport report)
    {
        string fullPath = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(
            fullPath,
            JsonSerializer.Serialize(report, GcSoakGateJsonContext.Default.GcSoakGateReport) + Environment.NewLine,
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static string ReadSourceRevision() =>
        Assembly.GetEntryAssembly()?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "unknown";

    private static string? ReadOption(IReadOnlyList<string> args, string name)
    {
        for (int index = 0; index < args.Count - 1; index++)
        {
            if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[index + 1];
            }
        }
        return null;
    }

    private static int ReadPositiveInt(IReadOnlyList<string> args, string name, int defaultValue)
    {
        string? value = ReadOption(args, name);
        return value is null
            ? defaultValue
            : int.TryParse(value, out int parsed) && parsed > 0
                ? parsed
                : throw new ArgumentException($"{name} 必须是正整数。", name);
    }

    private sealed record ScenarioDefinition(
        ILoadScenario Legacy,
        ILoadScenario Current,
        double P999BudgetMilliseconds);

    private sealed class ScenarioAccumulator(string scenarioId, string name)
    {
        private int _ticks;
        private long _operations;
        private ulong _stateHash;
        private double _maxTickP999Milliseconds;
        private int _runs;

        public void Add(ScenarioResult result)
        {
            if (_runs == 0)
            {
                _ticks = result.Ticks;
                _operations = result.Operations;
                _stateHash = result.StateHash;
            }
            else if (_ticks != result.Ticks || _operations != result.Operations || _stateHash != result.StateHash)
            {
                throw new InvalidOperationException($"{scenarioId} 第 {_runs + 1} 轮状态不确定。");
            }

            _maxTickP999Milliseconds = Math.Max(
                _maxTickP999Milliseconds,
                result.Metrics.TickP999Milliseconds);
            _runs++;
        }

        public GcSoakScenarioReport ToReport() => new(
            scenarioId,
            name,
            _runs,
            _ticks,
            _operations,
            _stateHash,
            Math.Round(_maxTickP999Milliseconds, 4));
    }
}

internal sealed record GcSoakScenarioReport(
    string ScenarioId,
    string Name,
    int Runs,
    int Ticks,
    long Operations,
    ulong StateHash,
    double MaxTickP999Milliseconds);

internal sealed record GcSoakPathReport(
    string Path,
    int Cycles,
    long Operations,
    ulong CompositeStateHash,
    double ElapsedMilliseconds,
    long AllocatedBytes,
    int Gen0Collections,
    int Gen1Collections,
    int Gen2Collections,
    double GcPauseMilliseconds,
    long PeakManagedHeapBytes,
    long PeakWorkingSetBytes,
    long RetainedHeapBytes,
    IReadOnlyList<GcSoakScenarioReport> Scenarios);

internal sealed record GcSoakGateResult(
    bool Passed,
    double Gen2Ratio,
    double MaximumGen2Ratio,
    int MaximumCurrentGen2Collections,
    double PauseRatio,
    double MaximumPauseRatio,
    long MaximumRetainedHeapBytes,
    IReadOnlyList<string> Failures);

internal sealed record GcSoakGateReport(
    int SchemaVersion,
    DateTimeOffset GeneratedAt,
    string SourceRevision,
    EnvironmentMetadata Environment,
    int Cycles,
    GcSoakPathReport Legacy,
    GcSoakPathReport Current,
    GcSoakGateResult Gate);

[JsonSerializable(typeof(GcSoakGateReport))]
internal sealed partial class GcSoakGateJsonContext : JsonSerializerContext;
