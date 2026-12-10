using System.Text.Json;
using System.Xml.Linq;
using Robot.GameSvrAdapter;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotGameSvrAdapterProjectBoundaryTests
{
    [Fact]
    public void IndependentAdapterDependsOnlyOnRobotCoreAndOwnsNoWorldAuthority()
    {
        string root = FindRepositoryRoot();
        XDocument project = XDocument.Load(Path.Combine(
            root,
            "src", "Robot.GameSvrAdapter",
            "Robot.GameSvrAdapter.csproj"));
        string[] references = project.Descendants("ProjectReference")
            .Select(element => element.Attribute("Include")?.Value.Replace('\\', '/'))
            .Where(static value => value is not null)
            .Cast<string>()
            .ToArray();

        Assert.Equal(new[] { "../Robot.Core/Robot.Core.csproj" }, references);
        Assert.Empty(project.Descendants("PackageReference"));
        Assert.Contains("Robot.GameSvrAdapter", Read("LyoMir2.sln"), StringComparison.Ordinal);
        Assert.Contains("Robot.GameSvrAdapter.csproj", Read("src", "GameSvr", "GameSvr.csproj"),
            StringComparison.Ordinal);

        string decisionAdapter = Read(
            "src", "Robot.GameSvrAdapter",
            "GameSvrRobotDecisionAdapter.cs");
        string hostAdapter = Read(
            "src", "Robot.GameSvrAdapter",
            "GameSvrRobotHostAdapter.cs");
        string combinedAdapter = string.Join('\n', Directory.EnumerateFiles(
                Path.Combine(root, "src", "Robot.GameSvrAdapter"),
                "*.cs",
                SearchOption.TopDirectoryOnly)
            .Select(File.ReadAllText));

        Assert.Contains("RobotDecisionPipeline.Decide(_runtime, perception)", decisionAdapter,
            StringComparison.Ordinal);
        Assert.DoesNotContain("new StandardRobotBehavior", decisionAdapter, StringComparison.Ordinal);
        Assert.Contains(": IRobotPerception", hostAdapter, StringComparison.Ordinal);
        Assert.Contains("RobotCommandSemantics.IsWellFormed(command)", hostAdapter,
            StringComparison.Ordinal);
        Assert.True(
            hostAdapter.IndexOf("RobotCommandSemantics.IsWellFormed(command)", StringComparison.Ordinal) <
            hostAdapter.IndexOf("_queue.TryEnqueue(_identity, command)", StringComparison.Ordinal));

        string[] forbiddenDependencies =
        {
            "using GameSvr",
            "using RobotSvr",
            "using SystemModule",
            "System.Net.Sockets",
            "System.Threading.Channels",
            "Microsoft.Data.Sqlite",
            "MySqlConnector",
            "M2Share"
        };
        foreach (string forbidden in forbiddenDependencies)
        {
            Assert.DoesNotContain(forbidden, combinedAdapter, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void InventoryFreezesProductionHostBoundedInputSingleWriterAndRollback()
    {
        string root = FindRepositoryRoot();
        string sharedCore = Read("src", "GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs");
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string buffer = Read("src", "GameSvr", "Simulation", "WorldCommandBuffer.cs");
        string startup = ExtractMethod(Read("src", "GameSvr", "GameApp.cs"),
            "public void StartAutoLoginRobots()");

        Assert.Contains("new GameSvrRobotCommandSink(", sharedCore, StringComparison.Ordinal);
        Assert.Contains("new GameSvrRobotDecisionAdapter(runtime)", sharedCore,
            StringComparison.Ordinal);
        Assert.Contains("M2Share.UserEngine.EnqueueRobotCommand(_owner, command)", sharedCore,
            StringComparison.Ordinal);

        string enqueue = ExtractMethod(engine,
            "internal bool EnqueueRobotCommand(RobotPlayObject robot, in RobotCommand command)");
        string executor = ExtractMethod(engine,
            "private void ExecuteWorldInput(PlayerInputCommand command)");
        int inputsStage = engine.IndexOf("WorldTickStage.Inputs", StringComparison.Ordinal);
        int inputDrain = engine.IndexOf("DrainWorldInputs();", inputsStage, StringComparison.Ordinal);
        int movementStage = engine.IndexOf("WorldTickStage.Movement", inputsStage, StringComparison.Ordinal);
        Assert.Contains("_worldCommandBuffer.TryEnqueueRobotInput", enqueue, StringComparison.Ordinal);
        Assert.Contains("robot.ApplySharedRobotCoreCommand(command.RobotCommand)", executor,
            StringComparison.Ordinal);
        Assert.True(inputsStage >= 0 && inputDrain > inputsStage && movementStage > inputDrain);
        Assert.Contains("Channel.CreateBounded<PlayerInputCommand>", buffer, StringComparison.Ordinal);

        int policy = startup.IndexOf("RobotHostingPolicy.FromEnvironment()", StringComparison.Ordinal);
        int protocolExit = startup.IndexOf("if (hostSelection.UsesProtocolAdapter)",
            StringComparison.Ordinal);
        int restore = startup.IndexOf("RobotLifecycle.RestoreRuntimeState", StringComparison.Ordinal);
        Assert.True(policy >= 0 && protocolExit > policy && restore > protocolExit);
        Assert.False(RobotHostingPolicy.Resolve(null).UsesProtocolAdapter);
        Assert.True(RobotHostingPolicy.Resolve("protocol").UsesProtocolAdapter);
        Assert.False(RobotHostingPolicy.Resolve("invalid-mode").IsValid);

        var metrics = new RobotCoreAuthorityMetrics();
        metrics.RecordDecision();
        metrics.RecordCommand(accepted: true);
        metrics.RecordCommand(accepted: false);
        Assert.Equal(new RobotCoreAuthorityMetricSnapshot(1, 1, 1), metrics.Snapshot());

        using JsonDocument document = JsonDocument.Parse(Read(
            "docs", "Architecture",
            "Inventories",
            "RobotGameSvrAdapterBoundary.json"));
        JsonElement inventory = document.RootElement;
        Assert.Equal(1, inventory.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("src/Robot.GameSvrAdapter/Robot.GameSvrAdapter.csproj",
            inventory.GetProperty("project").GetString());
        Assert.Equal(5, inventory.GetProperty("responsibilities").GetArrayLength());
        Assert.Equal("src/Robot.Core/Robot.Core.csproj",
            inventory.GetProperty("allowedProjectReferences")[0].GetString());
        Assert.Equal("hard-bounded-channel",
            inventory.GetProperty("boundedInput").GetProperty("capacityMode").GetString());
        Assert.Equal("WorldStage.Inputs",
            inventory.GetProperty("boundedInput").GetProperty("singleWriterStage").GetString());
        Assert.Contains(inventory.GetProperty("runtimeRollback").EnumerateArray(),
            item => item.GetString() == "LYOMIR_ROBOT_HOST_MODE=protocol");

        foreach (JsonElement responsibility in inventory.GetProperty("responsibilities").EnumerateArray())
        {
            string path = responsibility.GetProperty("productionCore").GetString() ?? string.Empty;
            Assert.True(File.Exists(Path.Combine(
                root,
                path.Replace('/', Path.DirectorySeparatorChar))), path);
        }

        foreach (JsonElement retiredPath in inventory.GetProperty("retiredAuthorityPaths").EnumerateArray())
        {
            string path = retiredPath.GetString() ?? string.Empty;
            Assert.False(File.Exists(Path.Combine(
                root,
                path.Replace('/', Path.DirectorySeparatorChar))), path);
        }
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Method not found: {signature}");
        int openBrace = source.IndexOf('{', start);
        int depth = 0;
        for (int index = openBrace; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}' && --depth == 0)
            {
                return source[start..(index + 1)];
            }
        }

        throw new InvalidOperationException($"Method body not found: {signature}");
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
