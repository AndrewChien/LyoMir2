using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(Phase3FixedMapShardWorkerCollection.Name)]
public sealed class Phase3StageGateValidationTests
{
    [Fact]
    public void IntegratedProductionBoundaryPassesStageGate()
    {
        var output = new List<string>();

        int exitCode = Phase3StageGateValidationScenarios.Validate(output.Add);

        Assert.Equal(0, exitCode);
        string summary = Assert.Single(output);
        Assert.Contains("[Phase3StageGate] OK", summary, StringComparison.Ordinal);
        Assert.Contains("workers=4", summary, StringComparison.Ordinal);
        Assert.Contains("maxPerMap=1", summary, StringComparison.Ordinal);
        Assert.Contains("messages=8192/8192", summary, StringComparison.Ordinal);
        Assert.Contains("transfers=1024", summary, StringComparison.Ordinal);
        Assert.Contains("sequence=1024", summary, StringComparison.Ordinal);
    }
}
