using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class BoundedBoundaryAcceptanceTests
{
    [Fact]
    public async Task PayloadChannelEnforcesCountAndByteBudgetsAndReleasesOnRead()
    {
        var queue = new BoundedPayloadChannel<string>(2, 6, static value => value.Length);

        Assert.Equal(2, queue.Capacity);
        Assert.Equal(6, queue.ByteCapacity);
        Assert.True(queue.TryWrite("aa"));
        Assert.True(queue.TryWrite("bbb"));
        Assert.False(queue.TryWrite("cc"));
        Assert.False(queue.TryWrite("1234567"));
        Assert.Equal(2, queue.PendingCount);
        Assert.Equal(5, queue.PendingBytes);

        Assert.True(queue.TryRead(out string? first));
        Assert.Equal("aa", first);
        Assert.Equal(1, queue.PendingCount);
        Assert.Equal(3, queue.PendingBytes);
        Assert.True(queue.TryWrite("ccc"));
        Assert.Equal(2, queue.PendingCount);
        Assert.Equal(6, queue.PendingBytes);

        Assert.True(queue.TryComplete());
        Assert.False(queue.TryWrite("x"));
        Assert.True(queue.TryRead(out string? second));
        Assert.True(queue.TryRead(out string? third));
        Assert.Equal("bbb", second);
        Assert.Equal("ccc", third);
        Assert.Equal(0, queue.PendingCount);
        Assert.Equal(0, queue.PendingBytes);
        Assert.False(queue.TryRead(out _));
        Assert.False(await queue.WaitToReadAsync());
    }

    [Fact]
    public void PayloadChannelConcurrentAdmissionNeverExceedsEitherBudget()
    {
        const int capacity = 64;
        var queue = new BoundedPayloadChannel<int>(capacity, capacity, static _ => 1);
        int accepted = 0;

        Parallel.For(0, 4096, value =>
        {
            if (queue.TryWrite(value))
            {
                Interlocked.Increment(ref accepted);
            }
        });

        Assert.Equal(capacity, accepted);
        Assert.Equal(capacity, queue.PendingCount);
        Assert.Equal(capacity, queue.PendingBytes);
        while (queue.TryRead(out _))
        {
        }
        Assert.Equal(0, queue.PendingCount);
        Assert.Equal(0, queue.PendingBytes);
    }

    [Fact]
    public void ActiveRuntimeContainsNoUnboundedChannelAndKeepsFourBoundedDomains()
    {
        string root = FindRepositoryRoot();
        string[] runtimeRoots =
        [
            "SystemModule", "GameGate", "LoginGate", "SelGate", "LoginSvr", "DBSvr", "MakePlayer",
            "GameSvr", "GameSvr.Simulation", "Robot.Core", "Robot.GameSvrAdapter",
            "Robot.ProtocolAdapter", "RobotSvr"
        ];

        List<string> unbounded = [];
        foreach (string runtimeRoot in runtimeRoots)
        {
            string directory = Path.Combine(root, runtimeRoot);
            foreach (string file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                    || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                {
                    continue;
                }

                if (File.ReadAllText(file).Contains("Channel.CreateUnbounded", StringComparison.Ordinal))
                {
                    unbounded.Add(Path.GetRelativePath(root, file));
                }
            }
        }
        Assert.Empty(unbounded);

        AssertBoundedPayloadQueue(root, "LoginGate", "Services", "SessionManager.cs");
        AssertBoundedPayloadQueue(root, "LoginGate", "Services", "ServerManager.cs");
        AssertBoundedPayloadQueue(root, "SelGate", "Services", "SessionManager.cs");
        AssertBoundedPayloadQueue(root, "SelGate", "Services", "ServerService.cs");
        AssertBoundedPayloadQueue(root, "LoginSvr", "Services", "LoginService.cs");
        AssertBoundedPayloadQueue(root, "DBSvr", "Services", "UserSocService.cs");
        AssertBoundedPayloadQueue(root, "MakePlayer", "ClientManager.cs");

        string gameGate = Read(root, "GameGate", "Services", "ServerManager.cs");
        Assert.Contains("Channel.CreateBounded<GatewayClientMessage>", gameGate, StringComparison.Ordinal);
        Assert.Contains("_maximumIngressBytes", gameGate, StringComparison.Ordinal);
        Assert.Contains("PendingIngressBytes", gameGate, StringComparison.Ordinal);

        string gameGateServer = Read(root, "GameGate", "Services", "ServerService.cs");
        Assert.Contains("BoundedConcurrentQueue<int>", gameGateServer, StringComparison.Ordinal);
        Assert.Contains("WaitCloseQueue.CapacityRejected", gameGateServer, StringComparison.Ordinal);

        string world = Read(root, "GameSvr", "Simulation", "WorldCommandBuffer.cs");
        Assert.Contains("Channel.CreateBounded<PlayerInputCommand>", world, StringComparison.Ordinal);
        Assert.Contains("DefaultOutputByteCapacity", world, StringComparison.Ordinal);
        Assert.Contains("WorldInputRejected", world, StringComparison.Ordinal);

        string ai = Read(root, "GameSvr.Simulation", "BoundedPathfindingService.cs");
        Assert.Contains("new PathfindingRequest[requestCapacity]", ai, StringComparison.Ordinal);
        Assert.Contains("new PathfindingResult[resultCapacity]", ai, StringComparison.Ordinal);
        Assert.Contains("_requestsRejected", ai, StringComparison.Ordinal);

        string robotControl = Read(root, "GameSvr", "GameAdminRobotControlService.cs");
        Assert.Contains("BoundedPayloadChannel<QueuedRobotControlWorkItem>", robotControl, StringComparison.Ordinal);
        Assert.Contains("RobotControlQueueCapacity", robotControl, StringComparison.Ordinal);
        Assert.Contains("TaskStatus = accepted ? \"Queued\" : \"Rejected\"", robotControl, StringComparison.Ordinal);

        string persistence = Read(root, "GameSvr", "Persistence", "PersistenceWriteQueues.cs");
        Assert.Contains("_items.Count >= Capacity", persistence, StringComparison.Ordinal);
        Assert.Contains("_rejectedCapacity", persistence, StringComparison.Ordinal);
    }

    private static void AssertBoundedPayloadQueue(string root, params string[] path)
    {
        string source = Read(root, path);
        Assert.Contains("BoundedPayloadChannel<", source, StringComparison.Ordinal);
        Assert.Contains("QueueCapacity", source, StringComparison.Ordinal);
        Assert.Contains("QueueByteCapacity", source, StringComparison.Ordinal);
        Assert.Contains("TryWrite", source, StringComparison.Ordinal);
    }

    private static string Read(string root, params string[] path) =>
        File.ReadAllText(Path.Combine([root, .. path]));

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory != null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("未找到 LyoMir2.sln。");
    }
}
