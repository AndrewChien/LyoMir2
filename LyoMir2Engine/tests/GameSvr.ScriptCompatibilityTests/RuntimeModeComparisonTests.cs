using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RuntimeModeComparisonTests
{
    private static readonly string[] ModeNames = ["jit-pgo", "ready-to-run", "native-aot"];
    private static readonly string[] OperationNames = ["顺序遍历更新", "随机实体访问", "结构变化", "缓存查询"];

    [Fact]
    public void ComparisonCompileSliceRemovesUnusedThirdPartyCandidatesOnlyWhenExplicit()
    {
        XDocument project = XDocument.Load(RepositoryPath(
            "Performance",
            "EcsComparison",
            "Performance.EcsComparison.csproj"));
        XElement root = project.Root!;

        Assert.Equal(
            "$(DefineConstants);LYOMIR2_RUNTIME_MODE_COMPARISON",
            root.Descendants("DefineConstants").Single().Value);
        Assert.Equal(
            "'$(LyoMir2RuntimeModeComparison)' == 'true'",
            root.Descendants("DefineConstants").Single().Attribute("Condition")?.Value);

        foreach (string package in new[] { "Arch", "DefaultEcs" })
        {
            XElement reference = Assert.Single(root.Descendants("PackageReference"), element =>
                element.Attribute("Include")?.Value == package);
            Assert.Equal(
                "'$(LyoMir2RuntimeModeComparison)' != 'true'",
                reference.Parent?.Attribute("Condition")?.Value);
        }

        XElement compileGroup = Assert.Single(root.Elements("ItemGroup"), element =>
            element.Attribute("Condition")?.Value == "'$(LyoMir2RuntimeModeComparison)' == 'true'");
        Assert.Equal(
            ["ArchEcsCandidate.cs", "DefaultEcsCandidate.cs"],
            compileGroup.Elements("Compile")
                .Select(element => element.Attribute("Remove")?.Value ?? string.Empty)
                .ToArray());
        Assert.Contains(
            "'$(LyoMir2RuntimeModeComparison)' != 'true'",
            root.Elements("ItemGroup")
                .Single(element => element.Elements("TrimmerRootAssembly").Any())
                .Attribute("Condition")?.Value ?? string.Empty,
            StringComparison.Ordinal);
    }

    [Fact]
    public void BenchmarkHostExposesMinimalStartupAndDynamicCodeProofs()
    {
        string program = File.ReadAllText(RepositoryPath("Performance", "EcsComparison", "Program.cs"));
        string runner = File.ReadAllText(RepositoryPath(
            "Performance",
            "EcsComparison",
            "EcsComparisonRunner.cs"));

        Assert.Contains("--startup-probe", program, StringComparison.Ordinal);
        Assert.Contains("RUNTIME_MODE_STARTUP_READY", program, StringComparison.Ordinal);
        Assert.True(
            program.IndexOf("--startup-probe", StringComparison.Ordinal) <
            program.IndexOf("FindRepositoryRoot", StringComparison.Ordinal));
        Assert.Contains("#if LYOMIR2_RUNTIME_MODE_COMPARISON", runner, StringComparison.Ordinal);
        Assert.Contains("RuntimeFeature.IsDynamicCodeSupported", runner, StringComparison.Ordinal);
        Assert.Contains("RuntimeFeature.IsDynamicCodeCompiled", runner, StringComparison.Ordinal);
    }

    [Fact]
    public void WindowsMeasurementScriptKeepsTheThreeModesComparableAndAuditable()
    {
        string path = RepositoryPath("Performance", "Tools", "Measure-RuntimeModes.ps1");
        byte[] bytes = File.ReadAllBytes(path);
        Assert.True(bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble));
        string script = File.ReadAllText(path, Encoding.UTF8);

        Assert.Contains("LyoMir2RuntimeModeComparison=true", script, StringComparison.Ordinal);
        Assert.Contains("MSBuildProjectExtensionsPath", script, StringComparison.Ordinal);
        Assert.Contains("--self-contained", script, StringComparison.Ordinal);
        Assert.Contains("PublishReadyToRun=false", script, StringComparison.Ordinal);
        Assert.Contains("PublishReadyToRun=true", script, StringComparison.Ordinal);
        Assert.Contains("PublishAot=true", script, StringComparison.Ordinal);
        Assert.Contains("DOTNET_TieredPGO", script, StringComparison.Ordinal);
        Assert.Contains("PeakWorkingSet64", script, StringComparison.Ordinal);
        Assert.Contains("PrivateMemorySize64", script, StringComparison.Ordinal);
        Assert.Contains("20260714 + $iteration", script, StringComparison.Ordinal);
        Assert.Contains("ValidationStateSha256", script, StringComparison.Ordinal);
        Assert.DoesNotContain("NoWarn", script, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CommittedReportProvesStartupMemoryAndDeploymentTradeoffs()
    {
        using JsonDocument document = LoadReport();
        JsonElement root = document.RootElement;
        Dictionary<string, JsonElement> modes = ReadModes(root);

        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.True(root.GetProperty("Passed").GetBoolean());
        Assert.Equal(11, root.GetProperty("Policy").GetProperty("RepetitionsPerMode").GetInt32());
        Assert.True(root.GetProperty("Policy").GetProperty("SelfContained").GetBoolean());
        Assert.True(root.GetProperty("Policy").GetProperty("SymbolsExcludedFromDeploymentBytes").GetBoolean());
        Assert.Equal(
            "9A52CCB5ED3FA7B1C1473AD0528077928CDE595D0FB3DFAB90F58846E536EFAA",
            root.GetProperty("Input").GetProperty("Sha256").GetString());
        Assert.Equal(26_992, root.GetProperty("Input").GetProperty("MonsterCount").GetInt32());

        JsonElement jit = modes["jit-pgo"];
        JsonElement readyToRun = modes["ready-to-run"];
        JsonElement nativeAot = modes["native-aot"];
        Assert.True(jit.GetProperty("RuntimeProof").GetProperty("DynamicCodeSupported").GetBoolean());
        Assert.True(readyToRun.GetProperty("RuntimeProof").GetProperty("DynamicCodeSupported").GetBoolean());
        Assert.False(nativeAot.GetProperty("RuntimeProof").GetProperty("DynamicCodeSupported").GetBoolean());
        Assert.False(nativeAot.GetProperty("RuntimeProof").GetProperty("DynamicCodeCompiled").GetBoolean());
        Assert.Equal("0", jit.GetProperty("RuntimeProof").GetProperty("ReadyToRun").GetString());
        Assert.Equal("1", readyToRun.GetProperty("RuntimeProof").GetProperty("ReadyToRun").GetString());

        double jitStartup = StartupMilliseconds(jit);
        double r2rStartup = StartupMilliseconds(readyToRun);
        double aotStartup = StartupMilliseconds(nativeAot);
        Assert.True(aotStartup < r2rStartup);
        Assert.True(r2rStartup < jitStartup);

        long jitPrivate = WorkloadPrivateBytes(jit);
        Assert.True(WorkloadPrivateBytes(readyToRun) < jitPrivate);
        Assert.True(WorkloadPrivateBytes(nativeAot) < jitPrivate);
        Assert.Equal(186, jit.GetProperty("Deployment").GetProperty("RuntimeFileCount").GetInt32());
        Assert.Equal(186, readyToRun.GetProperty("Deployment").GetProperty("RuntimeFileCount").GetInt32());
        Assert.Equal(1, nativeAot.GetProperty("Deployment").GetProperty("RuntimeFileCount").GetInt32());
        Assert.True(
            nativeAot.GetProperty("Deployment").GetProperty("RuntimeBytes").GetInt64() <
            jit.GetProperty("Deployment").GetProperty("RuntimeBytes").GetInt64() / 10);
        Assert.All(modes.Values, mode =>
        {
            Assert.True(mode.GetProperty("Deployment").GetProperty("SelfContained").GetBoolean());
            Assert.False(mode.GetProperty("Deployment").GetProperty("RequiresInstalledDotNetRuntime").GetBoolean());
        });
    }

    [Fact]
    public void CommittedReportKeepsThroughputSemanticsAndAllRawSamples()
    {
        using JsonDocument document = LoadReport();
        JsonElement root = document.RootElement;
        Dictionary<string, JsonElement> modes = ReadModes(root);
        string stateHash = root.GetProperty("StateHash").GetString()!;

        foreach (JsonElement mode in modes.Values)
        {
            Assert.Equal(stateHash, mode.GetProperty("Workload").GetProperty("ValidationStateSha256").GetString());
            JsonElement[] operations = mode.GetProperty("Workload").GetProperty("Operations").EnumerateArray().ToArray();
            Assert.Equal(OperationNames, operations.Select(operation => operation.GetProperty("Operation").GetString()).ToArray());
            Assert.All(operations, operation => Assert.True(
                operation.GetProperty("OperationsPerSecondMedian").GetDouble() > 0));
        }

        Dictionary<string, JsonElement> r2rOperations = ReadOperations(modes["ready-to-run"]);
        Dictionary<string, JsonElement> aotOperations = ReadOperations(modes["native-aot"]);
        Assert.True(r2rOperations["顺序遍历更新"].GetProperty("ThroughputDeltaPercent").GetDouble() < -20);
        Assert.True(r2rOperations["缓存查询"].GetProperty("ThroughputDeltaPercent").GetDouble() < -50);
        Assert.InRange(
            aotOperations["顺序遍历更新"].GetProperty("ThroughputDeltaPercent").GetDouble(),
            -10,
            10);
        Assert.True(aotOperations["随机实体访问"].GetProperty("ThroughputDeltaPercent").GetDouble() > 0);
        Assert.True(aotOperations["结构变化"].GetProperty("ThroughputDeltaPercent").GetDouble() > 0);
        Assert.True(aotOperations["缓存查询"].GetProperty("ThroughputDeltaPercent").GetDouble() > 0);

        JsonElement[] runs = root.GetProperty("Runs").EnumerateArray().ToArray();
        Assert.Equal(66, runs.Length);
        foreach (string mode in ModeNames)
        {
            Assert.Equal(11, runs.Count(run =>
                run.GetProperty("Mode").GetString() == mode && run.GetProperty("Kind").GetString() == "startup"));
            Assert.Equal(11, runs.Count(run =>
                run.GetProperty("Mode").GetString() == mode && run.GetProperty("Kind").GetString() == "workload"));
        }
        Assert.All(runs, run =>
        {
            Assert.Equal(0, run.GetProperty("StderrBytes").GetInt32());
            Assert.True(run.GetProperty("WallClockMilliseconds").GetDouble() > 0);
            Assert.True(run.GetProperty("PeakWorkingSetBytes").GetInt64() > 0);
            Assert.True(run.GetProperty("PeakPrivateMemoryBytes").GetInt64() > 0);
        });
        Assert.Equal(4, root.GetProperty("OperationChecksums").EnumerateObject().Count());
        Assert.NotEmpty(root.GetProperty("Limitations").EnumerateArray());
    }

    private static double StartupMilliseconds(JsonElement mode) =>
        mode.GetProperty("Startup").GetProperty("WallClockMillisecondsMedian").GetDouble();

    private static long WorkloadPrivateBytes(JsonElement mode) =>
        mode.GetProperty("Workload").GetProperty("PeakPrivateMemoryBytesMedian").GetInt64();

    private static Dictionary<string, JsonElement> ReadModes(JsonElement root) =>
        root.GetProperty("Summary").EnumerateArray().ToDictionary(
            mode => mode.GetProperty("Name").GetString()!,
            StringComparer.Ordinal);

    private static Dictionary<string, JsonElement> ReadOperations(JsonElement mode) =>
        mode.GetProperty("Workload").GetProperty("Operations").EnumerateArray().ToDictionary(
            operation => operation.GetProperty("Operation").GetString()!,
            StringComparer.Ordinal);

    private static JsonDocument LoadReport() => JsonDocument.Parse(File.ReadAllText(RepositoryPath(
        "Performance",
        "Results",
        "runtime-mode-comparison-20260714.json")));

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
