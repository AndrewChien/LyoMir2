using System.Text.Json;
using System.Xml.Linq;

namespace Robot.Core.Tests;

public sealed class RobotCoreProjectBoundaryAcceptanceTests
{
    [Fact]
    public void CoreOwnsTheOnlyBehaviorBlackboardConfigurationAndDecisionContracts()
    {
        string root = FindRepositoryRoot();
        XDocument coreProject = XDocument.Load(Path.Combine(root, "src", "Robot.Core", "Robot.Core.csproj"));

        Assert.Empty(coreProject.Descendants("ProjectReference"));
        Assert.Empty(coreProject.Descendants("PackageReference"));
        Assert.Equal("false", coreProject.Descendants("UseWindowsForms").Single().Value);
        Assert.Equal("false", coreProject.Descendants("UseWPF").Single().Value);

        string behavior = Read("src", "Robot.Core", "StandardRobotBehavior.cs");
        string blackboard = Read("src", "Robot.Core", "RobotBlackboard.cs");
        string runtime = Read("src", "Robot.Core", "RobotRuntime.cs");
        string perception = Read("src", "Robot.Core", "IRobotPerception.cs");
        string command = Read("src", "Robot.Core", "IRobotCommandSink.cs");
        string pipeline = Read("src", "Robot.Core", "RobotDecisionPipeline.cs");

        Assert.Contains("public sealed class StandardRobotBehavior", behavior, StringComparison.Ordinal);
        Assert.Contains("public struct RobotBlackboard", blackboard, StringComparison.Ordinal);
        Assert.Contains("public sealed record RobotConfiguration", runtime, StringComparison.Ordinal);
        Assert.Contains("public interface IRobotPerception", perception, StringComparison.Ordinal);
        Assert.Contains("public interface IRobotCommandSink", command, StringComparison.Ordinal);
        Assert.Contains("public static class RobotDecisionPipeline", pipeline, StringComparison.Ordinal);

        string gameAdapter = Read("src", "Robot.GameSvrAdapter", "GameSvrRobotDecisionAdapter.cs");
        string protocolAdapter = Read("src", "Robot.ProtocolAdapter", "ProtocolRobotDecisionAdapter.cs");
        string gameHost = Read("src", "GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs");
        string protocolHost = Read("src", "RobotSvr", "Host", "ProtocolRobotSession.cs");
        Assert.Contains("RobotDecisionPipeline.Decide(_runtime, perception)", gameAdapter, StringComparison.Ordinal);
        Assert.Contains("RobotDecisionPipeline.Decide(_runtime, perception)", protocolAdapter, StringComparison.Ordinal);
        Assert.Contains("new GameSvrRobotDecisionAdapter(runtime)", gameHost, StringComparison.Ordinal);
        Assert.Contains("new ProtocolRobotDecisionAdapter(runtime)", protocolHost, StringComparison.Ordinal);

        string[] retiredAuthorityPaths =
        {
            "src/GameSvr/RobotPlay/RobotCoreRollout.cs",
            "src/GameSvr/RobotPlay/RobotPlayObject.ActThink.cs",
            "src/GameSvr/RobotPlay/RobotPlayObject.DoThink.cs",
            "src/GameSvr/RobotPlay/RobotPlayObject.AutoAvoid.cs",
            "src/RobotSvr/ClMain.cs",
            "src/RobotSvr/Objects",
            "src/RobotSvr/Scenes",
            "src/RobotSvr/Maps"
        };
        foreach (string retired in retiredAuthorityPaths)
        {
            string path = Path.Combine(root, retired.Replace('/', Path.DirectorySeparatorChar));
            Assert.False(File.Exists(path), retired);
            Assert.False(Directory.Exists(path), retired);
        }
    }

    [Fact]
    public void BoundaryInventoryAccountsForEveryRequiredResponsibilityAndConsumer()
    {
        using JsonDocument document = JsonDocument.Parse(Read(
            "docs", "Architecture",
            "Inventories",
            "RobotCoreBoundary.json"));
        JsonElement root = document.RootElement;

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("src/Robot.Core/Robot.Core.csproj", root.GetProperty("project").GetString());
        Assert.Equal(4, root.GetProperty("responsibilities").GetArrayLength());
        Assert.Equal(0, root.GetProperty("allowedProjectReferences").GetArrayLength());
        Assert.Equal(2, root.GetProperty("productionAdapters").GetArrayLength());

        foreach (JsonElement responsibility in root.GetProperty("responsibilities").EnumerateArray())
        {
            string path = responsibility.GetProperty("productionCore").GetString() ?? string.Empty;
            Assert.True(File.Exists(Path.Combine(
                FindRepositoryRoot(),
                path.Replace('/', Path.DirectorySeparatorChar))), path);
        }

        Assert.Contains(root.GetProperty("retiredAuthorityPaths").EnumerateArray(),
            item => item.GetString() == "src/RobotSvr/Objects");
        Assert.Contains(root.GetProperty("runtimeRollback").EnumerateArray(),
            item => item.GetString() == "LYOMIR_ROBOT_HOST_MODE=protocol");
    }

    private static string Read(params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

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
        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }
}
