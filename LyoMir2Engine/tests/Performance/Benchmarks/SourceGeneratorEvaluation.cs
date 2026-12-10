using System.Buffers.Binary;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SystemModule;

namespace Performance.Benchmarks;

internal static class SourceGeneratorEvaluation
{
    private const int Trials = 11;
    private const int WarmupInvocations = 256;
    private const int OperationsPerTrial = 100_000;
    private const int ShuffleSeed = 0x53474556;
    private static readonly ClientPacket Packet = new()
    {
        Recog = 0x12345678,
        Ident = 0x2345,
        Param = 0x3456,
        Tag = 0x4567,
        Series = 0x5678
    };
    private static readonly BindingTarget CommandTarget = new();
    private static readonly string[] CommandArguments = ["alpha", "beta"];
    private static readonly object CommandContext = new();
    private static readonly MethodInfo CommandMethod = typeof(BindingTarget).GetMethod(nameof(BindingTarget.Execute))!;
    private static readonly Func<string[], object, string> GeneratedCommand = CommandTarget.Execute;

    public static SourceGeneratorEvaluationReport Run()
    {
        string root = FindRepositoryRoot();
        SourceGeneratorInventory inventory = BuildInventory(root);
        ValidateInventory(inventory);

        SourceGeneratorBenchmarkResult protocol = Measure(
            "protocol-client-packet",
            "current-get-buffer",
            [
                new EvaluationMethod("current-get-buffer", RunCurrentPacketCodec),
                new EvaluationMethod("generated-array", RunGeneratedArrayCodec),
                new EvaluationMethod("generated-span-reuse", RunGeneratedSpanCodec)
            ],
            OperationsPerTrial);
        SourceGeneratorBenchmarkResult binding = Measure(
            "static-command-dispatch",
            "reflection-invoke",
            [
                new EvaluationMethod("reflection-invoke", RunReflectionCommand),
                new EvaluationMethod("generated-delegate", RunGeneratedCommand)
            ],
            OperationsPerTrial);

        return new SourceGeneratorEvaluationReport(
            1,
            DateTimeOffset.UtcNow,
            typeof(SourceGeneratorEvaluation).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? string.Empty,
            true,
            new SourceGeneratorEnvironment(
                RuntimeInformation.FrameworkDescription,
                RuntimeInformation.OSDescription,
                RuntimeInformation.ProcessArchitecture.ToString(),
                Environment.ProcessorCount),
            new SourceGeneratorMeasurementPolicy(
                Trials,
                WarmupInvocations,
                OperationsPerTrial,
                "Generated-shape proxies must produce the same checksum as the current/reflection baseline before timing.",
                "Method order is shuffled with a fixed seed for each trial; medians are reported."),
            inventory,
            [protocol, binding],
            [
                new SourceGeneratorAssessment(
                    "protocol-codec",
                    "PilotRecommended",
                    "Current Packets.GetBuffer uses MemoryStream/BinaryWriter plus a final copy. A generated Span codec can remove stream objects and intermediate buffers.",
                    "Pilot one fixed packet family only after a canonical schema, golden byte vectors, short-buffer rejection, and old/new differential tests exist."),
                new SourceGeneratorAssessment(
                    "component-query",
                    "NoGenerator",
                    "All three production DefaultEcs EntitySet queries are constructed once and cached; no runtime reflection or per-tick query construction remains.",
                    "Re-evaluate only if a profiler identifies query construction or component-access boilerplate as a material cost."),
                new SourceGeneratorAssessment(
                    "static-command-binding",
                    "ProfileBeforePilot",
                    "A generated delegate removes MethodInfo.Invoke overhead, but the existing fixed load Trace does not identify command dispatch as a hotspot.",
                    "Collect command-heavy production-equivalent traces before replacing the 164-group reflection registry."),
                new SourceGeneratorAssessment(
                    "dynamic-script-binding",
                    "NoMainBuildGenerator",
                    "The 1,785 script modules are compiled at runtime into collectible assemblies, so the GameSvr build cannot generate their catalog.",
                    "Keep runtime discovery unless reload profiling proves registration material; any generator would have to run inside ScriptCompiler and preserve hot-reload ordering/catalog semantics.")
            ],
            [
                "The generated implementations are hand-written generated-shape proxies, not a production Roslyn generator.",
                "Microbenchmarks isolate codec and invocation mechanics; they do not represent end-to-end server throughput.",
                "Source generation cannot remove a copy unless callers also accept a destination Span or writer contract.",
                "The existing Trace is not command-heavy and does not approve static command generation for production."
            ]);
    }

    public static void WriteReport(string path, SourceGeneratorEvaluationReport report)
    {
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        string json = JsonSerializer
            .Serialize(report, SourceGeneratorEvaluationJsonContext.Default.SourceGeneratorEvaluationReport)
            .ReplaceLineEndings("\n");
        File.WriteAllText(fullPath, json + "\n", new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static SourceGeneratorBenchmarkResult Measure(
        string id,
        string baselineMethod,
        IReadOnlyList<EvaluationMethod> methods,
        int operations)
    {
        int? expectedChecksum = null;
        foreach (EvaluationMethod method in methods)
        {
            int checksum = method.Run(WarmupInvocations);
            if (expectedChecksum.HasValue && checksum != expectedChecksum.Value)
            {
                throw new InvalidOperationException($"{id}/{method.Name} warmup checksum mismatch.");
            }
            expectedChecksum = checksum;
        }

        Thread.Sleep(100);
        var samples = methods.ToDictionary(
            method => method.Name,
            _ => new List<MeasurementSample>(Trials),
            StringComparer.Ordinal);
        for (int trial = 0; trial < Trials; trial++)
        {
            int[] order = Enumerable.Range(0, methods.Count).ToArray();
            Shuffle(order, unchecked(ShuffleSeed + trial * 7919 + id.Length * 31));
            foreach (int methodIndex in order)
            {
                EvaluationMethod method = methods[methodIndex];
                GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
                long allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
                long started = Stopwatch.GetTimestamp();
                int checksum = method.Run(operations);
                long elapsed = Stopwatch.GetTimestamp() - started;
                long allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
                samples[method.Name].Add(new MeasurementSample(
                    elapsed * 1_000_000_000d / Stopwatch.Frequency / operations,
                    (double)allocated / operations,
                    checksum));
            }
        }

        int baselineChecksum = MedianChecksum(samples[baselineMethod]);
        foreach ((string method, List<MeasurementSample> methodSamples) in samples)
        {
            if (methodSamples.Any(sample => sample.Checksum != baselineChecksum))
            {
                throw new InvalidOperationException($"{id}/{method} timed checksum mismatch.");
            }
        }

        double baselineNanoseconds = Median(samples[baselineMethod].Select(sample => sample.NanosecondsPerOperation));
        double baselineBytes = Median(samples[baselineMethod].Select(sample => sample.AllocatedBytesPerOperation));
        SourceGeneratorMethodResult[] results = methods.Select(method =>
        {
            double nanoseconds = Median(samples[method.Name].Select(sample => sample.NanosecondsPerOperation));
            double bytes = Median(samples[method.Name].Select(sample => sample.AllocatedBytesPerOperation));
            return new SourceGeneratorMethodResult(
                method.Name,
                nanoseconds,
                bytes,
                baselineNanoseconds / nanoseconds,
                baselineBytes <= 0 ? 0 : 1 - bytes / baselineBytes,
                baselineChecksum);
        }).ToArray();
        return new SourceGeneratorBenchmarkResult(id, baselineMethod, operations, results);
    }

    private static int RunCurrentPacketCodec(int operations)
    {
        int checksum = 17;
        for (int i = 0; i < operations; i++)
        {
            byte[] buffer = Packet.GetBuffer();
            checksum = Fold(checksum, buffer);
        }
        return checksum;
    }

    private static int RunGeneratedArrayCodec(int operations)
    {
        int checksum = 17;
        for (int i = 0; i < operations; i++)
        {
            var buffer = new byte[ClientPacket.PackSize];
            WriteClientPacket(buffer);
            checksum = Fold(checksum, buffer);
        }
        return checksum;
    }

    private static int RunGeneratedSpanCodec(int operations)
    {
        Span<byte> buffer = stackalloc byte[ClientPacket.PackSize];
        int checksum = 17;
        for (int i = 0; i < operations; i++)
        {
            WriteClientPacket(buffer);
            checksum = Fold(checksum, buffer);
        }
        return checksum;
    }

    private static void WriteClientPacket(Span<byte> destination)
    {
        BinaryPrimitives.WriteInt32LittleEndian(destination, Packet.Recog);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[4..], Packet.Ident);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[6..], Packet.Param);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[8..], Packet.Tag);
        BinaryPrimitives.WriteUInt16LittleEndian(destination[10..], Packet.Series);
    }

    private static int RunReflectionCommand(int operations)
    {
        int checksum = 17;
        for (int i = 0; i < operations; i++)
        {
            string result = (string)CommandMethod.Invoke(
                CommandTarget,
                new object[] { CommandArguments, CommandContext })!;
            checksum = unchecked(checksum * 31 + result.Length);
        }
        return checksum;
    }

    private static int RunGeneratedCommand(int operations)
    {
        int checksum = 17;
        for (int i = 0; i < operations; i++)
        {
            string result = GeneratedCommand(CommandArguments, CommandContext);
            checksum = unchecked(checksum * 31 + result.Length);
        }
        return checksum;
    }

    private static int Fold(int checksum, ReadOnlySpan<byte> buffer)
    {
        unchecked
        {
            foreach (byte value in buffer)
            {
                checksum = checksum * 31 + value;
            }
            return checksum;
        }
    }

    private static SourceGeneratorInventory BuildInventory(string root)
    {
        string[] packetRoots =
        [
            Path.Combine(root, "src", "SystemModule", "Packet"),
            Path.Combine(root, "src", "GameSvr", "Packets"),
            Path.Combine(root, "src", "GameGate"),
            Path.Combine(root, "src", "LoginGate", "Packet"),
            Path.Combine(root, "src", "LoginSvr", "Packet")
        ];
        string[] packetFiles = packetRoots
            .SelectMany(path => Directory.EnumerateFiles(path, "*.cs", SearchOption.AllDirectories))
            .Where(path => !IsBuildOutput(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string scriptsRoot = Path.Combine(root, "src", "GameSvr", "CSharpScripts");
        string[] scriptFiles = Directory.EnumerateFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories).ToArray();
        string[] commandFiles = Directory.EnumerateFiles(
            Path.Combine(root, "src", "GameSvr", "Command"),
            "*.cs",
            SearchOption.AllDirectories).ToArray();
        string[] queryFiles =
        [
            Path.Combine(root, "src", "GameSvr.Simulation", "DefaultEcsHighVolumeEntityWorld.cs"),
            Path.Combine(root, "src", "GameSvr.Simulation", "DefaultEcsMonsterWorld.cs"),
            Path.Combine(root, "src", "GameSvr.Simulation", "PlayerProjection.cs")
        ];
        string generatorInterface = string.Concat("IIncremental", "Generator");
        string legacyGeneratorInterface = string.Concat("ISource", "Generator");
        int generatorImplementations = EnumerateRepositorySources(root).Count(path =>
        {
            string text = File.ReadAllText(path);
            return text.Contains(generatorInterface, StringComparison.Ordinal)
                || text.Contains(legacyGeneratorInterface, StringComparison.Ordinal);
        });

        return new SourceGeneratorInventory(
            generatorImplementations,
            CountLines(packetFiles, ": Packets"),
            CountLines(packetFiles, "override void WritePacket"),
            CountLines(packetFiles, "override void ReadPacket"),
            queryFiles.Sum(path => CountOccurrences(File.ReadAllText(path), ".AsSet();")),
            CountLines(commandFiles, ": BaseCommond"),
            File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Command", "CommandManager.cs"))
                .Contains("Assembly.GetExecutingAssembly().GetTypes()", StringComparison.Ordinal),
            scriptFiles.Length,
            CountLines(scriptFiles, ": IScriptModule"),
            File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptManager.cs"))
                .Contains("scriptAssembly.GetTypes()", StringComparison.Ordinal));
    }

    private static void ValidateInventory(SourceGeneratorInventory inventory)
    {
        if (inventory.SourceGeneratorImplementations != 0
            || inventory.PacketTypes != 35
            || inventory.PacketWriters != 32
            || inventory.PacketReaders != 32
            || inventory.CachedProductionQueries != 3
            || inventory.StaticCommandGroups != 164
            || !inventory.StaticCommandsUseReflection
            || inventory.DynamicScriptFiles != 1_790
            || inventory.DynamicScriptModules != 1_785
            || !inventory.DynamicScriptsUseReflection)
        {
            throw new InvalidOperationException("Source Generator production inventory changed; review the evaluation scope.");
        }
    }

    private static IEnumerable<string> EnumerateRepositorySources(string root)
    {
        foreach (string directory in Directory.EnumerateDirectories(root))
        {
            string name = Path.GetFileName(directory);
            if (name is ".git" or "bin" or "obj" or "00-LyoCrystalServer禁止修改" or "01-OpenMir2-C禁止修改")
            {
                continue;
            }
            foreach (string file in EnumerateSources(directory))
            {
                yield return file;
            }
        }
    }

    private static IEnumerable<string> EnumerateSources(string directory)
    {
        foreach (string file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.TopDirectoryOnly))
        {
            yield return file;
        }
        foreach (string child in Directory.EnumerateDirectories(directory))
        {
            string name = Path.GetFileName(child);
            if (name is "bin" or "obj")
            {
                continue;
            }
            foreach (string file in EnumerateSources(child))
            {
                yield return file;
            }
        }
    }

    private static bool IsBuildOutput(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
        || path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);

    private static int CountLines(IEnumerable<string> files, string token) => files.Sum(file =>
        File.ReadLines(file).Count(line => line.Contains(token, StringComparison.Ordinal)));

    private static int CountOccurrences(string text, string token)
    {
        int count = 0;
        int offset = 0;
        while ((offset = text.IndexOf(token, offset, StringComparison.Ordinal)) >= 0)
        {
            count++;
            offset += token.Length;
        }
        return count;
    }

    private static double Median(IEnumerable<double> values)
    {
        double[] ordered = values.OrderBy(value => value).ToArray();
        return ordered[ordered.Length / 2];
    }

    private static int MedianChecksum(IEnumerable<MeasurementSample> samples)
    {
        int[] values = samples.Select(sample => sample.Checksum).OrderBy(value => value).ToArray();
        return values[values.Length / 2];
    }

    private static void Shuffle(Span<int> values, int seed)
    {
        var random = new Random(seed);
        for (int i = values.Length - 1; i > 0; i--)
        {
            int other = random.Next(i + 1);
            (values[i], values[other]) = (values[other], values[i]);
        }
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

    private sealed record EvaluationMethod(string Name, Func<int, int> Run);
    private readonly record struct MeasurementSample(
        double NanosecondsPerOperation,
        double AllocatedBytesPerOperation,
        int Checksum);

    private sealed class BindingTarget
    {
        public string Execute(string[] arguments, object context) =>
            arguments.Length == 2 && context != null ? "accepted" : "rejected";
    }
}

internal sealed record SourceGeneratorEvaluationReport(
    int SchemaVersion,
    DateTimeOffset CapturedAtUtc,
    string SourceRevision,
    bool Passed,
    SourceGeneratorEnvironment Environment,
    SourceGeneratorMeasurementPolicy Policy,
    SourceGeneratorInventory Inventory,
    IReadOnlyList<SourceGeneratorBenchmarkResult> Benchmarks,
    IReadOnlyList<SourceGeneratorAssessment> Assessments,
    IReadOnlyList<string> Limitations);

internal sealed record SourceGeneratorEnvironment(
    string Framework,
    string OperatingSystem,
    string Architecture,
    int LogicalProcessorCount);

internal sealed record SourceGeneratorMeasurementPolicy(
    int Trials,
    int WarmupInvocations,
    int OperationsPerTrial,
    string CorrectnessGate,
    string OrderingPolicy);

internal sealed record SourceGeneratorInventory(
    int SourceGeneratorImplementations,
    int PacketTypes,
    int PacketWriters,
    int PacketReaders,
    int CachedProductionQueries,
    int StaticCommandGroups,
    bool StaticCommandsUseReflection,
    int DynamicScriptFiles,
    int DynamicScriptModules,
    bool DynamicScriptsUseReflection);

internal sealed record SourceGeneratorBenchmarkResult(
    string Id,
    string BaselineMethod,
    int OperationsPerTrial,
    IReadOnlyList<SourceGeneratorMethodResult> Methods);

internal sealed record SourceGeneratorMethodResult(
    string Method,
    double MedianNanosecondsPerOperation,
    double AllocatedBytesPerOperation,
    double SpeedupVsBaseline,
    double AllocationReductionVsBaseline,
    int Checksum);

internal sealed record SourceGeneratorAssessment(
    string Area,
    string Decision,
    string Evidence,
    string RequiredBoundary);

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(SourceGeneratorEvaluationReport))]
internal sealed partial class SourceGeneratorEvaluationJsonContext : JsonSerializerContext;
