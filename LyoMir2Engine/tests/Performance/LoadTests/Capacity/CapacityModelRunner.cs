using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using Performance.LoadTests.Robots;
using Performance.LoadTests.Scenarios;

namespace Performance.LoadTests.Capacity;

internal sealed class CapacityModelRunner
{
    public async Task<CapacityModelReport> RunAsync(
        CapacityModelOptions options,
        CancellationToken cancellationToken = default)
    {
        Validate(options);
        DateTimeOffset startedAtUtc = DateTimeOffset.UtcNow;
        EnvironmentMetadata environment = EnvironmentMetadata.Capture();
        CapacityCpuProfile entityProfile = RunCpuProfile(
            ScenarioCatalog.All.Single(static scenario => scenario.Id == "S2"),
            "entity-ai",
            "Monster AI entity proxy",
            "entities/core",
            options.EntityCounts,
            options);
        CapacityCpuProfile playerProfile = RunCpuProfile(
            ScenarioCatalog.All.Single(static scenario => scenario.Id == "S1"),
            "player-world",
            "Player movement and visibility proxy",
            "players/core",
            options.PlayerCounts,
            options);
        CapacityRobotProfile robotProfile = await RunRobotProfileAsync(
            options,
            environment,
            cancellationToken).ConfigureAwait(false);

        var memoryProfiles = new List<CapacityMemoryProfile>(CapacityMemoryProfiles.All.Length);
        foreach (string profileId in CapacityMemoryProfiles.All)
        {
            memoryProfiles.Add(await RunMemoryProfileAsync(profileId, options, cancellationToken)
                .ConfigureAwait(false));
        }

        var policy = new CapacityModelPolicy(
            options.TickP99LimitMilliseconds,
            options.RobotDecisionIntervalMilliseconds,
            options.RobotDecisionP99LimitMilliseconds,
            options.CpuBudgetFraction,
            options.MemoryBudgetFraction,
            options.MemorySlopeSafetyFactor,
            options.ManagedLinearityTolerance);
        bool passed = entityProfile.Passed
            && playerProfile.Passed
            && robotProfile.Passed
            && memoryProfiles.All(static profile => profile.Passed);
        return new CapacityModelReport(
            SchemaVersion: 1,
            SourceRevision: ReadSourceRevision(),
            startedAtUtc,
            CompletedAtUtc: DateTimeOffset.UtcNow,
            environment,
            options,
            policy,
            CpuProfiles: [entityProfile, playerProfile],
            robotProfile,
            memoryProfiles,
            OperationalFormulas:
            [
                "GameSvrCoreRequirement = ActiveMonsters / EntityPlanningPerCore + TotalPlayers / PlayerPlanningPerCore + InProcessAiPlayers / RobotPlanningPerCore",
                "RobotSvrCoreRequirement = ProtocolRobotCount / RobotPlanningPerCore",
                "GameSvrSessionBytes = FixedGameSvrBytes + HumanPlayers * HumanPlanningBytes + InProcessAiPlayers * InProcessRobotPlanningBytes",
                "RobotSvrSessionBytes = FixedRobotSvrBytes + ProtocolRobotCount * ProtocolRobotPlanningBytes",
                "PlanningSessionsPerGiB = floor(1 GiB * MemoryBudgetFraction / PlanningBytesPerSession)"
            ],
            GlobalLimitations:
            [
                "S1 and S2 are deterministic CPU workload proxies, not a full GameSvr map, network, script, or database process.",
                "Memory profiles measure empty retained session objects; populated inventory, visibility, scripts, sockets, TLS, kernel buffers, and database caches require production canary calibration.",
                "Per-core coefficients are machine-local Release measurements and must not be copied across CPU, runtime, GC mode, or deployment topology without rerunning the model.",
                "A highest passing tier is reported as a lower bound; it is not rewritten as an exact saturation ceiling."
            ],
            passed);
    }

    private static CapacityCpuProfile RunCpuProfile(
        ILoadScenario scenario,
        string id,
        string name,
        string capacityUnit,
        int[] actorCounts,
        CapacityModelOptions options)
    {
        _ = scenario.Run(new ScenarioRunOptions(
            Actors: Math.Min(1_000, actorCounts[0]),
            Ticks: Math.Min(32, options.ScenarioTicks),
            options.ScenarioSeed));
        var tiers = new List<CapacityCpuTier>(actorCounts.Length);
        foreach (int actorCount in actorCounts)
        {
            var trials = new List<CapacityCpuTrial>(options.ScenarioTrials);
            for (int trial = 1; trial <= options.ScenarioTrials; trial++)
            {
                ScenarioResult result = scenario.Run(new ScenarioRunOptions(
                    actorCount,
                    options.ScenarioTicks,
                    options.ScenarioSeed));
                trials.Add(new CapacityCpuTrial(
                    trial,
                    result.Metrics.TickP99Milliseconds,
                    result.Metrics.TickP999Milliseconds,
                    result.Elapsed.TotalMilliseconds,
                    result.Metrics.OperationsPerSecond,
                    result.Metrics.CpuPercent,
                    result.Metrics.AllocatedBytes,
                    result.Metrics.Gen2Collections,
                    result.StateHash));
            }

            bool stateHashStable = trials.Select(static trial => trial.StateHash).Distinct().Count() == 1;
            double worstP99 = trials.Max(static trial => trial.TickP99Milliseconds);
            var failures = new List<string>();
            if (!stateHashStable)
            {
                failures.Add("State hash changed across identical trials.");
            }

            if (worstP99 > options.TickP99LimitMilliseconds)
            {
                failures.Add($"Worst Tick P99 {worstP99:F6} ms exceeded {options.TickP99LimitMilliseconds:F6} ms.");
            }

            tiers.Add(new CapacityCpuTier(
                actorCount,
                worstP99,
                trials.Max(static trial => trial.TickP999Milliseconds),
                stateHashStable,
                failures.Count == 0,
                failures.ToArray(),
                trials));
            Console.WriteLine(
                $"capacity.cpu profile={id}, actors={actorCount}, worstP99Ms={worstP99:F3}, passed={failures.Count == 0}");
        }

        int validated = CapacityModelMath.FindContiguousValidatedCapacity(
            tiers.Select(static tier => (tier.ActorCount, tier.Passed)));
        int planning = CapacityModelMath.ApplyCapacityBudget(validated, options.CpuBudgetFraction);
        return new CapacityCpuProfile(
            id,
            name,
            EvidenceKind: "DeterministicSyntheticCpuProxy",
            capacityUnit,
            validated,
            planning,
            IsLowerBound: tiers[^1].Passed,
            Passed: planning > 0,
            tiers,
            Limitations:
            [
                $"This profile executes Performance.LoadTests scenario {scenario.Id}; it does not instantiate the full production world.",
                "The planning value applies the configured CPU budget fraction to the highest contiguous passing tier."
            ]);
    }

    private static async Task<CapacityRobotProfile> RunRobotProfileAsync(
        CapacityModelOptions options,
        EnvironmentMetadata environment,
        CancellationToken cancellationToken)
    {
        var staircaseOptions = new RobotStaircaseOptions(
            options.RobotCounts,
            options.RobotDecisionsPerTier,
            options.RobotDecisionIntervalMilliseconds,
            ActionRatePerSecond: 100_000,
            options.RobotTimeoutSeconds,
            options.OutputPath);
        var runner = new RobotStaircaseLoadRunner();
        RobotStaircaseReport report = await runner.RunAsync(staircaseOptions, cancellationToken)
            .ConfigureAwait(false);
        var tiers = new List<CapacityRobotTier>(report.Tiers.Count);
        foreach (RobotStaircaseTierResult source in report.Tiers)
        {
            double coreEquivalents = source.CpuPercent / 100d * environment.LogicalProcessorCount;
            double decisionsPerCore = coreEquivalents <= 0
                ? 0
                : source.DecisionsPerSecond / coreEquivalents;
            var failures = new List<string>(source.FailedChecks);
            if (source.DecisionLatencyP99Milliseconds > options.RobotDecisionP99LimitMilliseconds)
            {
                failures.Add("Decision execution P99 exceeded the model limit.");
            }

            if (!double.IsFinite(decisionsPerCore) || decisionsPerCore <= 0)
            {
                failures.Add("CPU-normalized decision throughput was not positive.");
            }

            tiers.Add(new CapacityRobotTier(
                source.RobotCount,
                source.DecisionsPerSecond,
                source.DecisionLatencyP99Milliseconds,
                source.CpuPercent,
                coreEquivalents,
                decisionsPerCore,
                source.PeakQueueDepth,
                source.QueueCapacity,
                source.SchedulerTimerCount,
                source.Passed && failures.Count == 0,
                failures.ToArray()));
        }

        int highCountCutoff = Math.Max(1, options.RobotCounts.Max() / 2);
        CapacityRobotTier[] eligible = tiers
            .Where(tier => tier.Passed && tier.RobotCount >= highCountCutoff)
            .ToArray();
        double conservativeDecisionsPerCore = eligible.Length == 0
            ? 0
            : eligible.Min(static tier => tier.DecisionsPerSecondPerCore);
        int planning = CapacityModelMath.CalculateRobotCapacityPerCore(
            conservativeDecisionsPerCore,
            options.RobotDecisionIntervalMilliseconds,
            options.CpuBudgetFraction);
        int maximumValidatedConcurrent = CapacityModelMath.FindContiguousValidatedCapacity(
            tiers.Select(static tier => (tier.RobotCount, tier.Passed)));
        int targetRate = checked((int)Math.Ceiling(1000d / options.RobotDecisionIntervalMilliseconds));
        return new CapacityRobotProfile(
            Id: "robot-decision",
            Name: "Robot.Core decision and ProtocolRobotFleetScheduler",
            EvidenceKind: "ProductionRobotCoreAndFleetScheduler",
            targetRate,
            conservativeDecisionsPerCore,
            planning,
            maximumValidatedConcurrent,
            ConcurrentCapacityIsLowerBound: tiers[^1].Passed,
            Passed: report.Passed && planning > 0 && maximumValidatedConcurrent > 0,
            tiers,
            Limitations:
            [
                "The profile executes the production Robot.Core decision runtime and fleet scheduler without real gateway sockets.",
                "Planning robots/core is CPU throughput at the configured decision frequency; maximum validated concurrent robots is a separate structural lower bound."
            ]);
    }

    private static async Task<CapacityMemoryProfile> RunMemoryProfileAsync(
        string profileId,
        CapacityModelOptions options,
        CancellationToken cancellationToken)
    {
        string tempRoot = Path.Combine(
            Path.GetTempPath(),
            "lyomir2-capacity-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var samples = new List<CapacityMemorySample>(options.MemoryCounts.Length);
        try
        {
            foreach (int count in options.MemoryCounts)
            {
                string outputPath = Path.Combine(tempRoot, profileId + "-" + count + ".json");
                CapacityMemoryWorkerResult result = await RunMemoryWorkerAsync(
                    profileId,
                    count,
                    outputPath,
                    cancellationToken).ConfigureAwait(false);
                samples.Add(new CapacityMemorySample(
                    count,
                    result.ManagedBytesBefore,
                    result.ManagedBytesAfter,
                    Math.Max(0, result.ManagedBytesAfter - result.ManagedBytesBefore),
                    result.PrivateBytesBefore,
                    result.PrivateBytesAfter,
                    Math.Max(0, result.PrivateBytesAfter - result.PrivateBytesBefore),
                    result.ThreadCountBefore,
                    result.ThreadCountAfter,
                    result.Passed,
                    result.Failure));
                Console.WriteLine(
                    $"capacity.memory profile={profileId}, sessions={count}, " +
                    $"managedDelta={Math.Max(0, result.ManagedBytesAfter - result.ManagedBytesBefore)}, " +
                    $"privateDelta={Math.Max(0, result.PrivateBytesAfter - result.PrivateBytesBefore)}, " +
                    $"passed={result.Passed}");
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }

        double managedSlope = CapacityModelMath.FitSlopeThroughOrigin(
            samples,
            static sample => sample.ManagedDeltaBytes);
        double privateSlope = CapacityModelMath.FitSlopeThroughOrigin(
            samples,
            static sample => sample.PrivateDeltaBytes);
        double managedDeviation = CapacityModelMath.MaximumRelativeDeviation(
            samples,
            static sample => sample.ManagedDeltaBytes,
            managedSlope);
        double privateDeviation = CapacityModelMath.MaximumRelativeDeviation(
            samples,
            static sample => sample.PrivateDeltaBytes,
            privateSlope);
        long planningBytes = CapacityModelMath.CalculatePlanningBytesPerSession(
            samples,
            managedSlope,
            privateSlope,
            options.MemorySlopeSafetyFactor);
        int sessionsPerGiB = CapacityModelMath.CalculateSessionsPerGiB(
            planningBytes,
            options.MemoryBudgetFraction);
        long[] baselines = samples.Select(static sample => sample.PrivateBytesBefore).Order().ToArray();
        long fixedPrivateBytes = baselines.Length == 0 ? 0 : baselines[baselines.Length / 2];
        bool passed = samples.All(static sample => sample.Passed)
            && managedSlope > 0
            && managedDeviation <= options.ManagedLinearityTolerance
            && planningBytes > 0
            && sessionsPerGiB > 0;
        (string name, string evidenceKind, string[] limitations) = DescribeMemoryProfile(profileId);
        return new CapacityMemoryProfile(
            profileId,
            name,
            evidenceKind,
            managedSlope,
            privateSlope,
            managedDeviation,
            privateDeviation,
            planningBytes,
            sessionsPerGiB,
            fixedPrivateBytes,
            passed,
            samples,
            limitations);
    }

    internal static async Task<CapacityMemoryWorkerResult> RunMemoryWorkerAsync(
        string profileId,
        int count,
        string outputPath,
        CancellationToken cancellationToken)
    {
        string assemblyPath = typeof(CapacityModelRunner).Assembly.Location;
        string dotnetHost = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";
        var startInfo = new ProcessStartInfo
        {
            FileName = dotnetHost,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add(assemblyPath);
        startInfo.ArgumentList.Add("--capacity-memory-worker");
        startInfo.ArgumentList.Add(profileId);
        startInfo.ArgumentList.Add("--count");
        startInfo.ArgumentList.Add(count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--output");
        startInfo.ArgumentList.Add(outputPath);
        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("Unable to start the capacity memory worker.");
        }

        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(2));
        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw;
        }

        string stdout = await stdoutTask.ConfigureAwait(false);
        string stderr = await stderrTask.ConfigureAwait(false);
        if (!File.Exists(outputPath))
        {
            throw new InvalidOperationException(
                $"Memory worker did not produce a report. exit={process.ExitCode}; stdout={stdout}; stderr={stderr}");
        }

        string json = await File.ReadAllTextAsync(outputPath, cancellationToken).ConfigureAwait(false);
        CapacityMemoryWorkerResult? result = JsonSerializer.Deserialize(
            json,
            CapacityModelReport.CapacityModelJsonContext.Default.CapacityMemoryWorkerResult);
        if (result is null)
        {
            throw new InvalidDataException("Memory worker report was empty.");
        }

        if (process.ExitCode != 0 && result.Passed)
        {
            throw new InvalidOperationException(
                $"Memory worker exited with {process.ExitCode} despite a passing report. stderr={stderr}");
        }

        return result;
    }

    private static (string Name, string EvidenceKind, string[] Limitations) DescribeMemoryProfile(
        string profileId) => profileId switch
    {
        CapacityMemoryProfiles.HumanPlayer => (
            "Empty TPlayObject retained session",
            "ProductionGameSvrType",
            ["Does not populate inventory, visibility, scripts, network buffers, or map references."]),
        CapacityMemoryProfiles.InProcessRobot => (
            "Empty RobotPlayObject retained session",
            "ProductionGameSvrRobotType",
            ["Includes the TPlayObject base and RobotPlayObject fields but no populated world or inventory state."]),
        CapacityMemoryProfiles.ProtocolRobot => (
            "Robot.Core runtime and fleet registration",
            "ProductionRobotCoreAndFleetRegistration",
            ["Does not include a live Socket, gateway receive/send buffers, TLS, or remote GameSvr player state."]),
        _ => throw new ArgumentOutOfRangeException(nameof(profileId))
    };

    private static string ReadSourceRevision() =>
        typeof(CapacityModelRunner).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .OfType<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "unknown";

    private static void Validate(CapacityModelOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ValidateCounts(options.EntityCounts, nameof(options.EntityCounts), 1_000_000);
        ValidateCounts(options.PlayerCounts, nameof(options.PlayerCounts), 1_000_000);
        ValidateCounts(options.RobotCounts, nameof(options.RobotCounts), 10_000);
        ValidateCounts(options.MemoryCounts, nameof(options.MemoryCounts), 10_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.ScenarioTicks, 64);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.ScenarioTicks, 10_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.ScenarioTrials, 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.ScenarioTrials, 20);
        if (options.TickP99LimitMilliseconds <= 0 || options.RobotDecisionP99LimitMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }

        _ = CapacityModelMath.ApplyCapacityBudget(1, options.CpuBudgetFraction);
        _ = CapacityModelMath.CalculateSessionsPerGiB(1, options.MemoryBudgetFraction);
        if (options.MemorySlopeSafetyFactor < 1 || options.ManagedLinearityTolerance is < 0 or > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(options));
        }
    }

    private static void ValidateCounts(int[] counts, string parameterName, int maximum)
    {
        ArgumentNullException.ThrowIfNull(counts);
        if (counts.Length < 2
            || counts.Any(count => count < 1 || count > maximum)
            || !counts.SequenceEqual(counts.Order().Distinct()))
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
