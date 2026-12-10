using System.Text.Json;
using System.Xml.Linq;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class SourceGeneratorEvaluationTests
{
    [Fact]
    public void InventoryRemainsAnchoredToProductionSources()
    {
        using JsonDocument document = LoadReport();
        JsonElement inventory = document.RootElement.GetProperty("Inventory");

        Assert.Equal(0, inventory.GetProperty("SourceGeneratorImplementations").GetInt32());
        Assert.Equal(35, inventory.GetProperty("PacketTypes").GetInt32());
        Assert.Equal(32, inventory.GetProperty("PacketWriters").GetInt32());
        Assert.Equal(32, inventory.GetProperty("PacketReaders").GetInt32());
        Assert.Equal(3, inventory.GetProperty("CachedProductionQueries").GetInt32());
        Assert.Equal(164, inventory.GetProperty("StaticCommandGroups").GetInt32());
        Assert.True(inventory.GetProperty("StaticCommandsUseReflection").GetBoolean());
        Assert.Equal(1_790, inventory.GetProperty("DynamicScriptFiles").GetInt32());
        Assert.Equal(1_785, inventory.GetProperty("DynamicScriptModules").GetInt32());
        Assert.True(inventory.GetProperty("DynamicScriptsUseReflection").GetBoolean());

        string commandManager = Read("src", "GameSvr", "Command", "CommandManager.cs");
        string baseCommand = Read("src", "GameSvr", "Command", "BaseCommond.cs");
        string scriptManager = Read("src", "GameSvr", "Scripting", "ScriptManager.cs");
        Assert.Contains("Assembly.GetExecutingAssembly().GetTypes()", commandManager, StringComparison.Ordinal);
        Assert.Contains("CommandMethod.Invoke", baseCommand, StringComparison.Ordinal);
        Assert.Contains("scriptAssembly.GetTypes()", scriptManager, StringComparison.Ordinal);
        Assert.Contains("Activator.CreateInstance(module.Type)", scriptManager, StringComparison.Ordinal);

        string[] queries =
        [
            Read("src", "GameSvr.Simulation", "DefaultEcsHighVolumeEntityWorld.cs"),
            Read("src", "GameSvr.Simulation", "DefaultEcsMonsterWorld.cs"),
            Read("src", "GameSvr.Simulation", "PlayerProjection.cs")
        ];
        Assert.All(queries, source =>
        {
            Assert.Contains("private readonly EntitySet", source, StringComparison.Ordinal);
            Assert.Contains(".AsSet();", source, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ReportUsesRepeatableMeasurementAndCorrectnessGates()
    {
        using JsonDocument document = LoadReport();
        JsonElement root = document.RootElement;

        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.True(root.GetProperty("Passed").GetBoolean());
        JsonElement policy = root.GetProperty("Policy");
        Assert.Equal(11, policy.GetProperty("Trials").GetInt32());
        Assert.Equal(256, policy.GetProperty("WarmupInvocations").GetInt32());
        Assert.Equal(100_000, policy.GetProperty("OperationsPerTrial").GetInt32());
        Assert.Contains(
            "same checksum",
            policy.GetProperty("CorrectnessGate").GetString() ?? string.Empty,
            StringComparison.Ordinal);

        JsonElement benchmarks = root.GetProperty("Benchmarks");
        Assert.Equal(["protocol-client-packet", "static-command-dispatch"], benchmarks
            .EnumerateArray()
            .Select(benchmark => benchmark.GetProperty("Id").GetString() ?? string.Empty)
            .ToArray());
        Assert.All(benchmarks.EnumerateArray(), benchmark =>
        {
            int[] checksums = benchmark.GetProperty("Methods").EnumerateArray()
                .Select(method => method.GetProperty("Checksum").GetInt32())
                .Distinct()
                .ToArray();
            Assert.Single(checksums);
        });
    }

    [Fact]
    public void ProtocolProxyProvesCopyReductionWithoutClaimingProductionIntegration()
    {
        using JsonDocument document = LoadReport();
        JsonElement protocol = FindBenchmark(document.RootElement, "protocol-client-packet");
        JsonElement current = FindMethod(protocol, "current-get-buffer");
        JsonElement array = FindMethod(protocol, "generated-array");
        JsonElement span = FindMethod(protocol, "generated-span-reuse");

        Assert.True(current.GetProperty("AllocatedBytesPerOperation").GetDouble() >= 400);
        Assert.True(array.GetProperty("AllocatedBytesPerOperation").GetDouble() <= 40);
        Assert.Equal(0, span.GetProperty("AllocatedBytesPerOperation").GetDouble());
        Assert.True(array.GetProperty("SpeedupVsBaseline").GetDouble() > 5);
        Assert.True(span.GetProperty("SpeedupVsBaseline").GetDouble() > 5);

        string source = Read("tests", "Performance", "Benchmarks", "SourceGeneratorEvaluation.cs");
        Assert.Contains("Packet.GetBuffer()", source, StringComparison.Ordinal);
        Assert.Contains("BinaryPrimitives.WriteInt32LittleEndian", source, StringComparison.Ordinal);
        Assert.Contains("stackalloc byte[ClientPacket.PackSize]", source, StringComparison.Ordinal);
        Assert.Contains("hand-written generated-shape proxies", source, StringComparison.Ordinal);
    }

    [Fact]
    public void StaticBindingProxyRequiresProfileBeforeProductionUse()
    {
        using JsonDocument document = LoadReport();
        JsonElement binding = FindBenchmark(document.RootElement, "static-command-dispatch");
        JsonElement reflection = FindMethod(binding, "reflection-invoke");
        JsonElement generated = FindMethod(binding, "generated-delegate");

        Assert.True(reflection.GetProperty("AllocatedBytesPerOperation").GetDouble() >= 40);
        Assert.Equal(0, generated.GetProperty("AllocatedBytesPerOperation").GetDouble());
        Assert.True(generated.GetProperty("SpeedupVsBaseline").GetDouble() > 10);

        JsonElement assessment = FindAssessment(document.RootElement, "static-command-binding");
        Assert.Equal("ProfileBeforePilot", assessment.GetProperty("Decision").GetString());
        string profile = Read("tests", "Performance", "Baselines", "hotspots-20260712.md");
        Assert.DoesNotContain("MethodInfo.Invoke", profile, StringComparison.Ordinal);
        Assert.DoesNotContain("CommandManager", profile, StringComparison.Ordinal);
    }

    [Fact]
    public void DecisionsKeepGeneratorScopeNarrowAndDoNotInstallAnAnalyzer()
    {
        using JsonDocument document = LoadReport();
        JsonElement root = document.RootElement;

        Assert.Equal("PilotRecommended", FindAssessment(root, "protocol-codec").GetProperty("Decision").GetString());
        Assert.Equal("NoGenerator", FindAssessment(root, "component-query").GetProperty("Decision").GetString());
        Assert.Equal("ProfileBeforePilot", FindAssessment(root, "static-command-binding").GetProperty("Decision").GetString());
        Assert.Equal("NoMainBuildGenerator", FindAssessment(root, "dynamic-script-binding").GetProperty("Decision").GetString());
        Assert.Contains(root.GetProperty("Limitations").EnumerateArray(), limitation =>
            limitation.GetString()?.Contains("not a production Roslyn generator", StringComparison.Ordinal) == true);

        XDocument project = XDocument.Load(RepositoryPath(
            "Performance",
            "Benchmarks",
            "Performance.Benchmarks.csproj"));
        Assert.DoesNotContain(project.Descendants("ProjectReference"), reference =>
            string.Equals(reference.Attribute("OutputItemType")?.Value, "Analyzer", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(project.Descendants("ProjectReference"), reference =>
            reference.Attribute("Include")?.Value.Replace('\\', '/') == "../../SystemModule/SystemModule.csproj");
    }

    private static JsonElement FindBenchmark(JsonElement root, string id) => root
        .GetProperty("Benchmarks")
        .EnumerateArray()
        .Single(benchmark => benchmark.GetProperty("Id").GetString() == id);

    private static JsonElement FindMethod(JsonElement benchmark, string name) => benchmark
        .GetProperty("Methods")
        .EnumerateArray()
        .Single(method => method.GetProperty("Method").GetString() == name);

    private static JsonElement FindAssessment(JsonElement root, string area) => root
        .GetProperty("Assessments")
        .EnumerateArray()
        .Single(assessment => assessment.GetProperty("Area").GetString() == area);

    private static JsonDocument LoadReport() => JsonDocument.Parse(Read(
        "tests", "Performance",
        "Results",
        "source-generator-evaluation-20260714.json"));

    private static string Read(params string[] segments) => File.ReadAllText(RepositoryPath(segments));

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
