namespace GameSvr.ScriptCompatibilityTests;

public sealed class GameGateReconnectLifecycleTests
{
    [Fact]
    public void ReconnectPathKeepsReceiveParserAliveAndHeartbeatUsesAcknowledgements()
    {
        string root = FindRepositoryRoot();
        string clientThread = File.ReadAllText(
            Path.Combine(root, "src", "GameGate", "Services", "ClientThread.cs"));
        string clientManager = File.ReadAllText(
            Path.Combine(root, "src", "GameGate", "Services", "ClientManager.cs"));

        Assert.Contains("DisconnectForReconnect(\"heartbeat-timeout\")", clientThread, StringComparison.Ordinal);
        Assert.Contains("_receiveStateMachine.Reset();", clientThread, StringComparison.Ordinal);
        Assert.Contains("_receiveStateMachine.Dispose();", clientThread, StringComparison.Ordinal);
        Assert.Contains("CheckServerFailCount = 0;", clientThread, StringComparison.Ordinal);
        Assert.Contains("clientThread.CheckServerIsTimeOut();", clientManager, StringComparison.Ordinal);
        Assert.DoesNotContain("clientThread.CheckServerFailCount = 0;", clientManager, StringComparison.Ordinal);

        int reconnectStart = clientThread.IndexOf(
            "private void DisconnectForReconnect",
            StringComparison.Ordinal);
        int reconnectEnd = clientThread.IndexOf(
            "public void CheckTimeOutSession",
            reconnectStart,
            StringComparison.Ordinal);
        Assert.True(reconnectStart >= 0 && reconnectEnd > reconnectStart);
        Assert.DoesNotContain(
            "_receiveStateMachine.Dispose()",
            clientThread[reconnectStart..reconnectEnd],
            StringComparison.Ordinal);
    }

    [Fact]
    public void GameServerGateDisconnectsExposeConcreteBackpressureAndSocketReasons()
    {
        string root = FindRepositoryRoot();
        string gateService = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "GameGate", "GateService.cs"));
        string gateManager = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "GameGate", "GateManager.cs"));

        Assert.Contains("send-queue-capacity", gateService, StringComparison.Ordinal);
        Assert.Contains("send-io-fault", gateService, StringComparison.Ordinal);
        Assert.Contains("protocol-error:", gateService, StringComparison.Ordinal);
        Assert.Contains("receive-queue-rejected", gateManager, StringComparison.Ordinal);
        Assert.Contains("gateService.DisconnectReason", gateManager, StringComparison.Ordinal);
        Assert.Contains("gateService.RecordSocketError", gateManager, StringComparison.Ordinal);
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

        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }
}
