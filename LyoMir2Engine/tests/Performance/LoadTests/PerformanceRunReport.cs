using System.Text.Json.Serialization;
using Performance.LoadTests.Scenarios;

namespace Performance.LoadTests;

internal sealed partial record PerformanceRunReport(
    int SchemaVersion,
    string SourceRevision,
    EnvironmentMetadata Environment,
    IReadOnlyList<ScenarioResult> Results)
{
    public static PerformanceRunReport Create(EnvironmentMetadata environment, IReadOnlyList<ScenarioResult> results)
    {
        return new PerformanceRunReport(1, ReadSourceRevision(), environment, results);
    }

    private static string ReadSourceRevision()
    {
        return typeof(PerformanceRunReport).Assembly
            .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
            .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "unknown";
    }

    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(PerformanceRunReport))]
    internal partial class JsonContext : JsonSerializerContext;
}
