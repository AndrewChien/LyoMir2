using System.Text.Json;
using System.Xml.Linq;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class VectorizationEvaluationTests
{
    private static readonly int[] Counts = [29, 128, 512, 2_048, 16_384];

    [Fact]
    public void EvaluationRemainsAnchoredToProductionShapesAndCaps()
    {
        string observation = Read("src", "Robot.Core", "RobotObservation.cs");
        string targetSearch = Read("src", "GameSvr", "Simulation", "MonsterTargetSearchBridge.cs");
        string aoe = Read("src", "GameSvr", "Simulation", "AoeSpatialBridge.cs");
        string observerGrid = Read("src", "GameSvr.Simulation", "ObserverGrid.cs");
        string scriptState = Read("src", "GameSvr", "Scripting", "ScriptCommandState.cs");
        string ability = Read("src", "GameSvr", "Players", "TPlayObject.Base.cs");

        Assert.Contains("ReadOnlyMemory<RobotVisibleActor>", observation, StringComparison.Ordinal);
        Assert.Contains("readonly record struct RobotVisibleActor", observation, StringComparison.Ordinal);
        Assert.Contains("DefaultMaxCandidates = 512", targetSearch, StringComparison.Ordinal);
        Assert.Contains("DefaultMaxCandidates = 2_048", aoe, StringComparison.Ordinal);
        Assert.Contains("SpatialEntry[] _entityScratch", observerGrid, StringComparison.Ordinal);
        Assert.Contains("HashSet<EntityId>", observerGrid, StringComparison.Ordinal);
        Assert.Contains("PermanentHumAbilityCount = 29", scriptState, StringComparison.Ordinal);
        Assert.Contains("ApplyPackedAbilityPercent", ability, StringComparison.Ordinal);
        Assert.Contains("TriggerRecalcAbilityFunctionNpc", ability, StringComparison.Ordinal);
    }

    [Fact]
    public void EvaluationIncludesPortableVectorExplicitAvx2PackingAndFallbacks()
    {
        string source = Read("tests", "Performance", "Benchmarks", "VectorizationEvaluation.cs");
        XDocument project = XDocument.Load(RepositoryPath(
            "Performance",
            "Benchmarks",
            "Performance.Benchmarks.csproj"));

        Assert.Equal("false", project.Descendants("AllowUnsafeBlocks").Single().Value);
        Assert.Contains("Vector<int>", source, StringComparison.Ordinal);
        Assert.Contains("Avx2.IsSupported", source, StringComparison.Ordinal);
        Assert.Contains("MemoryMarshal.GetArrayDataReference", source, StringComparison.Ordinal);
        Assert.Contains("DistancePackVector", source, StringComparison.Ordinal);
        Assert.Contains("DistancePackAvx2", source, StringComparison.Ordinal);
        Assert.Contains("VisibilityPackVector", source, StringComparison.Ordinal);
        Assert.Contains("VisibilityPackAvx2", source, StringComparison.Ordinal);
        Assert.Contains("return DistanceScalar", source, StringComparison.Ordinal);
        Assert.Contains("return VisibilityScalar", source, StringComparison.Ordinal);
        Assert.Contains("return AbilityScalar", source, StringComparison.Ordinal);
        Assert.DoesNotContain("unsafe {", source, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CommittedReportKeepsCorrectnessHardwareAndMeasurementPolicyAuditable()
    {
        using JsonDocument document = LoadReport();
        JsonElement root = document.RootElement;
        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.True(root.GetProperty("Passed").GetBoolean());
        JsonElement environment = root.GetProperty("Environment");
        Assert.True(environment.GetProperty("VectorHardwareAccelerated").GetBoolean());
        Assert.Equal(8, environment.GetProperty("VectorInt32Width").GetInt32());
        Assert.True(environment.GetProperty("Vector256HardwareAccelerated").GetBoolean());
        Assert.True(environment.GetProperty("Avx2Supported").GetBoolean());

        JsonElement policy = root.GetProperty("Policy");
        Assert.Equal(11, policy.GetProperty("Trials").GetInt32());
        Assert.Equal(256, policy.GetProperty("WarmupInvocations").GetInt32());
        Assert.Equal(2_000_000, policy.GetProperty("TargetElementsPerTrial").GetInt32());
        Assert.Equal(Counts, policy.GetProperty("Counts").EnumerateArray().Select(value => value.GetInt32()).ToArray());

        Dictionary<string, JsonElement> scenarios = ReadScenarios(root);
        Assert.Equal(
            ["batch-distance", "visibility-mask", "ability-flat-clamp"],
            scenarios.Keys.ToArray());
        foreach (JsonElement scenario in scenarios.Values)
        {
            Assert.Equal(Counts, scenario.GetProperty("Sizes").EnumerateArray()
                .Select(size => size.GetProperty("Count").GetInt32())
                .ToArray());
            Assert.All(scenario.GetProperty("Sizes").EnumerateArray(), size =>
            {
                Assert.True(size.GetProperty("InvocationsPerTrial").GetInt32() > 0);
                Assert.All(size.GetProperty("Methods").EnumerateArray(), method =>
                {
                    Assert.True(method.GetProperty("Supported").GetBoolean());
                    Assert.True(method.GetProperty("MedianNanosecondsPerBatch").GetDouble() > 0);
                    Assert.True(method.GetProperty("MedianNanosecondsPerElement").GetDouble() > 0);
                    Assert.True(method.GetProperty("SpeedupVsScalar").GetDouble() > 0);
                });
            });
        }
        Assert.Equal(-19_832_528, FindSize(scenarios["ability-flat-clamp"], 29)
            .GetProperty("ExpectedResult").GetInt32());
        Assert.NotEmpty(root.GetProperty("Limitations").EnumerateArray());
    }

    [Fact]
    public void CommittedReportRejectsPackingForCurrentDistanceAndVisibilityLayouts()
    {
        using JsonDocument document = LoadReport();
        Dictionary<string, JsonElement> scenarios = ReadScenarios(document.RootElement);
        JsonElement distance512 = FindSize(scenarios["batch-distance"], 512);
        JsonElement distance2048 = FindSize(scenarios["batch-distance"], 2_048);
        JsonElement visibility512 = FindSize(scenarios["visibility-mask"], 512);
        JsonElement visibility2048 = FindSize(scenarios["visibility-mask"], 2_048);

        Assert.True(Speedup(distance512, "vector-soa") > 4);
        Assert.True(Speedup(distance512, "avx2-soa") > 8);
        Assert.True(Speedup(distance512, "vector-pack") < 1);
        Assert.True(Speedup(distance512, "avx2-pack") < 1);
        Assert.True(Speedup(distance2048, "vector-pack") > 2);
        Assert.True(Speedup(distance2048, "avx2-pack") > 2);

        Assert.True(Speedup(visibility512, "vector-soa") > 1);
        Assert.True(Speedup(visibility512, "avx2-soa") > 2);
        Assert.True(Speedup(visibility512, "vector-pack") < 1);
        Assert.True(Speedup(visibility512, "avx2-pack") < 1);
        Assert.True(Speedup(visibility2048, "vector-pack") < 1);
        Assert.True(Speedup(visibility2048, "avx2-pack") < 1);
    }

    [Fact]
    public void AbilityResultIsRecordedOnlyAsAnIdealizedUpperBound()
    {
        using JsonDocument document = LoadReport();
        JsonElement ability = ReadScenarios(document.RootElement)["ability-flat-clamp"];
        JsonElement size29 = FindSize(ability, 29);

        Assert.True(Speedup(size29, "vector") > 1);
        Assert.True(Speedup(size29, "avx2") > 1);
        Assert.Contains(
            "upper bound",
            ability.GetProperty("ProductionEvidence").GetString() ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains(
            "heterogeneous",
            document.RootElement.GetProperty("Limitations")[1].GetString() ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    private static double Speedup(JsonElement size, string method) => size.GetProperty("Methods")
        .EnumerateArray()
        .Single(item => item.GetProperty("Method").GetString() == method)
        .GetProperty("SpeedupVsScalar")
        .GetDouble();

    private static JsonElement FindSize(JsonElement scenario, int count) => scenario.GetProperty("Sizes")
        .EnumerateArray()
        .Single(size => size.GetProperty("Count").GetInt32() == count);

    private static Dictionary<string, JsonElement> ReadScenarios(JsonElement root) => root
        .GetProperty("Scenarios")
        .EnumerateArray()
        .ToDictionary(scenario => scenario.GetProperty("Id").GetString()!, StringComparer.Ordinal);

    private static JsonDocument LoadReport() => JsonDocument.Parse(File.ReadAllText(RepositoryPath(
        "Performance",
        "Results",
        "vectorization-evaluation-20260714.json")));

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
