using System.Text;
using System.Text.RegularExpressions;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ObjectPoolArchitectureTests
{
    [Fact]
    public void CustomObjectPoolsAreBoundedResettableAndRejectDuplicateReturns()
    {
        string root = FindRepositoryRoot();
        string socketPool = Read(root, "SystemModule", "Sockets", "SocketAsyncEventArgPool.cs");
        string socketServer = Read(root, "SystemModule", "Sockets", "AsyncSocketServer", "IServerSocket.cs");
        string aoe = Read(root, "GameSvr", "Simulation", "AoeSpatialBridge.cs");

        Assert.Contains("m_capacity", socketPool, StringComparison.Ordinal);
        Assert.Contains("m_owned", socketPool, StringComparison.Ordinal);
        Assert.Contains("m_available", socketPool, StringComparison.Ordinal);
        Assert.Contains("m_reset(item);", socketPool, StringComparison.Ordinal);
        Assert.Contains("m_pool.Count >= m_capacity", socketPool, StringComparison.Ordinal);
        Assert.DoesNotContain("public void Push", socketPool, StringComparison.Ordinal);
        Assert.DoesNotContain("public SocketAsyncEventArgs Pop", socketPool, StringComparison.Ordinal);
        Assert.Contains("TryRent", socketServer, StringComparison.Ordinal);
        Assert.Contains("TryReturn", socketServer, StringComparison.Ordinal);
        Assert.Contains("ResetReadEventArgs", socketServer, StringComparison.Ordinal);
        Assert.Contains("ResetWriteEventArgs", socketServer, StringComparison.Ordinal);
        Assert.Contains("TryBeginReceive", socketServer, StringComparison.Ordinal);
        Assert.Contains("CompleteReceive", socketServer, StringComparison.Ordinal);

        Assert.Contains("leaseToken", aoe, StringComparison.Ordinal);
        Assert.Contains("ReleasingState", aoe, StringComparison.Ordinal);
        Assert.Contains("Interlocked.CompareExchange", aoe, StringComparison.Ordinal);
        Assert.Contains("_batches[index].Clear();", aoe, StringComparison.Ordinal);
    }

    [Fact]
    public void ProductionDoesNotIntroduceUnboundedConcurrentBagObjectPools()
    {
        string root = FindRepositoryRoot();
        string[] excluded =
        {
            Path.Combine(root, "00-LyoCrystalServer禁止修改"),
            Path.Combine(root, "01-OpenMir2-C禁止修改"),
            Path.Combine(root, "tests", "Robot.Core.Tests"),
            Path.Combine(root, "tests", "GameSvr.Simulation.Tests"),
            Path.Combine(root, "tests", "GameSvr.ScriptCompatibilityTests")
        };
        var violations = new List<string>();
        foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            if (excluded.Any(path => file.StartsWith(path, StringComparison.OrdinalIgnoreCase))
                || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            string source = File.ReadAllText(file, Encoding.UTF8);
            if (Regex.IsMatch(source, @"ConcurrentBag\s*<", RegexOptions.CultureInvariant))
            {
                violations.Add(Path.GetRelativePath(root, file));
            }
        }
        Assert.Empty(violations);
    }

    [Fact]
    public void SensitiveProtocolPoolBuffersAreClearedBeforeReturn()
    {
        string root = FindRepositoryRoot();
        string codec = Read(root, "SystemModule", "EDcode.cs");
        string pooledBytes = Read(root, "SystemModule", "Common", "PooledByteBuffer.cs");
        string robotGateway = Read(root, "RobotSvr", "Host", "ProtocolGatewayConnection.cs");
        string broadcast = Read(root, "GameSvr", "Simulation", "BroadcastOutputPipeline.cs");

        Assert.Contains("ReturnProtocolBytes", codec, StringComparison.Ordinal);
        Assert.Contains("MaximumProtocolTextBytes = 64 * 1024", codec, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", codec, StringComparison.Ordinal);
        Assert.Contains("buffer.AsSpan(0, clearLength).Clear();", pooledBytes, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", robotGateway, StringComparison.Ordinal);
        Assert.Contains("MaximumFrameBytes = 1024 * 1024", robotGateway, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", broadcast, StringComparison.Ordinal);
        Assert.Contains("Array.Clear(outputs, 0, _outputCount);", broadcast, StringComparison.Ordinal);
        Assert.Contains("_outputPool.Return(outputs, clearArray: false);", broadcast, StringComparison.Ordinal);
        Assert.DoesNotContain("ClearLength = Math.Max", broadcast, StringComparison.Ordinal);
        Assert.DoesNotContain("output.Payload.Body.CopyTo", broadcast, StringComparison.Ordinal);
        Assert.Contains("Tick = 0;", broadcast, StringComparison.Ordinal);
        Assert.Contains("MessageType = 0;", broadcast, StringComparison.Ordinal);
    }

    private static string Read(string root, params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { root }.Concat(segments).ToArray()), Encoding.UTF8);

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }
}
