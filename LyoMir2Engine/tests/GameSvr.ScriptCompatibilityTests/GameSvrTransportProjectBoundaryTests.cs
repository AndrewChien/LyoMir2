using System.Text.Json;
using System.Xml.Linq;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GameSvrTransportProjectBoundaryTests
{
    [Fact]
    public void IndependentProjectOwnsTransportProtocolAndBufferCores()
    {
        string root = FindRepositoryRoot();
        string projectPath = Path.Combine(root, "src", "GameSvr.Transport", "GameSvr.Transport.csproj");
        XDocument project = XDocument.Load(projectPath);
        string[] references = project.Descendants("ProjectReference")
            .Select(element => element.Attribute("Include")?.Value.Replace('\\', '/'))
            .Where(static value => value is not null)
            .Cast<string>()
            .ToArray();

        Assert.Equal(new[] { "../SystemModule/SystemModule.csproj" }, references);
        Assert.Contains("GameSvr.Transport", Read("LyoMir2.sln"), StringComparison.Ordinal);

        string[] productionCores =
        {
            "InternalGatewayFrameCodec.cs",
            "InternalGatewayReceiveStateMachine.cs",
            "InternalGatewayLogicalPacketParser.cs",
            "GateOutputEnvelope.cs"
        };
        foreach (string core in productionCores)
        {
            string source = Read("src", "GameSvr.Transport", core);
            Assert.Contains("namespace GameSvr.Transport", source, StringComparison.Ordinal);
            Assert.False(File.Exists(Path.Combine(root, "src", "SystemModule", "Packet", core)), core);
        }

        string combinedCore = string.Join('\n', productionCores.Select(core =>
            Read("src", "GameSvr.Transport", core)));
        string[] forbiddenHostDependencies =
        {
            "GameServerMetrics",
            "Envirnoment",
            "System.Net.Sockets",
            "Microsoft.Data.Sqlite",
            "MySqlConnector",
            "System.Threading.Channels"
        };
        foreach (string forbidden in forbiddenHostDependencies)
        {
            Assert.DoesNotContain(forbidden, combinedCore, StringComparison.Ordinal);
        }

        Assert.Contains("PooledByteBuffer.Rent(", combinedCore, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", combinedCore, StringComparison.Ordinal);
        Assert.Contains("internal static class GateOutputEnvelope", combinedCore, StringComparison.Ordinal);

        string[] consumers =
        {
            "src/GameGate/GameGate.csproj",
            "src/GameSvr/GameSvr.csproj",
            "tests/GameSvr.ScriptCompatibilityTests/GameSvr.ScriptCompatibilityTests.csproj",
            "tests/Performance/Benchmarks/Performance.Benchmarks.csproj",
            "tests/Performance/LoadTests/Performance.LoadTests.csproj"
        };
        foreach (string consumer in consumers)
        {
            string consumerProject = File.ReadAllText(Path.Combine(
                root,
                consumer.Replace('/', Path.DirectorySeparatorChar)));
            Assert.Contains("GameSvr.Transport.csproj", consumerProject, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void BoundaryInventoryFreezesResponsibilitiesOwnershipAndRollback()
    {
        using JsonDocument document = JsonDocument.Parse(Read(
            "docs", "Architecture",
            "Inventories",
            "GameSvrTransportBoundary.json"));
        JsonElement root = document.RootElement;

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("src/GameSvr.Transport/GameSvr.Transport.csproj",
            root.GetProperty("project").GetString());
        Assert.Equal(4, root.GetProperty("responsibilities").GetArrayLength());
        Assert.Equal("src/SystemModule/SystemModule.csproj",
            root.GetProperty("allowedProjectReferences")[0].GetString());
        Assert.Equal("array-pool-lease",
            root.GetProperty("bufferOwnership").GetProperty("fragmentedFrame").GetString());
        Assert.Equal("borrowed-read-only-span",
            root.GetProperty("bufferOwnership").GetProperty("completeFrame").GetString());
        Assert.Contains(root.GetProperty("runtimeRollback").EnumerateArray(),
            item => item.GetString() == "LYOMIR2_INTERNAL_GATEWAY_FRAMING=legacy");

        foreach (JsonElement responsibility in root.GetProperty("responsibilities").EnumerateArray())
        {
            string path = responsibility.GetProperty("productionCore").GetString() ?? string.Empty;
            Assert.True(File.Exists(Path.Combine(
                FindRepositoryRoot(),
                path.Replace('/', Path.DirectorySeparatorChar))), path);
        }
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
