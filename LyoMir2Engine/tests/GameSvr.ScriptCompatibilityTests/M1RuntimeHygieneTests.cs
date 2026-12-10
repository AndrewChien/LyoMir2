using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class M1RuntimeHygieneTests
{
    private static readonly string[][] GatewayLogSources =
    [
        ["GameGate", "LogQueue.cs"],
        ["LoginGate", "LogQueue.cs"],
        ["LoginSvr", "LogQueue.cs"],
        ["SelGate", "LogQueue.cs"]
    ];

    [Fact]
    public void BoundedQueueRejectsOverflowAndPreservesFifo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BoundedConcurrentQueue<int>(0));
        var queue = new BoundedConcurrentQueue<int>(2);

        Assert.True(queue.TryEnqueue(10));
        Assert.True(queue.TryEnqueue(20));
        Assert.False(queue.TryEnqueue(30));
        Assert.Equal(2, queue.Count);
        Assert.Equal(1, queue.DroppedCount);
        Assert.True(queue.TryDequeue(out int first));
        Assert.True(queue.TryDequeue(out int second));
        Assert.Equal(10, first);
        Assert.Equal(20, second);
        Assert.False(queue.TryDequeue(out _));
        Assert.Equal(0, queue.Count);
        Assert.True(queue.IsEmpty);
    }

    [Fact]
    public void ConcurrentAdmissionNeverExceedsHardCapacity()
    {
        const int capacity = 32;
        const int attempts = 4_096;
        var queue = new BoundedConcurrentQueue<int>(capacity);
        int accepted = 0;

        Parallel.For(0, attempts, value =>
        {
            if (queue.TryEnqueue(value))
            {
                Interlocked.Increment(ref accepted);
            }
        });

        Assert.Equal(capacity, accepted);
        Assert.Equal(capacity, queue.Count);
        Assert.Equal(attempts - capacity, queue.DroppedCount);
        int drained = 0;
        while (queue.TryDequeue(out _))
        {
            drained++;
        }
        Assert.Equal(capacity, drained);
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void GatewayLogsUseTheSameHardCapacityAndExposeDrops()
    {
        foreach (string[] segments in GatewayLogSources)
        {
            string source = Read(segments);
            Assert.Contains("public const int QueueCapacity = 100;", source, StringComparison.Ordinal);
            Assert.Contains("StructuredConsoleLogQueue", source, StringComparison.Ordinal);
            Assert.Contains("_pipeline.Write", source, StringComparison.Ordinal);
            Assert.Contains("_pipeline.DroppedCount", source, StringComparison.Ordinal);
            Assert.Contains("TryReadDroppedDelta", source, StringComparison.Ordinal);
            Assert.DoesNotContain("BoundedConcurrentQueue<string>", source, StringComparison.Ordinal);
            Assert.DoesNotContain("new ConcurrentQueue<string>", source, StringComparison.Ordinal);
            Assert.DoesNotContain("Count < 100", source, StringComparison.Ordinal);
        }

        string loginLog = Read("src", "LoginSvr", "LogQueue.cs");
        Assert.DoesNotContain("ex.TargetSite", loginLog, StringComparison.Ordinal);
        Assert.Contains("_pipeline.WriteException", loginLog, StringComparison.Ordinal);
        string sharedLogging = Read("src", "SystemModule", "Common", "StructuredLogging.cs");
        Assert.Contains("exception.GetType().FullName", sharedLogging, StringComparison.Ordinal);
    }

    [Fact]
    public void GatewayConsumersReportDropDeltasWithoutRecursiveEnqueue()
    {
        foreach (string service in new[] { "GameGate", "LoginGate", "LoginSvr", "SelGate" })
        {
            string source = Read(service, "TimedService.cs");
            Assert.Contains("TryReadDroppedDelta", source, StringComparison.Ordinal);
            Assert.Contains("EnqueueDropSummary", source, StringComparison.Ordinal);
            Assert.DoesNotContain("[LOG-DROPPED]", source, StringComparison.Ordinal);
            Assert.DoesNotContain("Console.WriteLine", source, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void M1KeepsAllocationAndNetworkPoolEvidenceAuditable()
    {
        string allocation = Read("tests", "Performance", "Baselines", "hot-path-allocations-20260712.md");
        Assert.Contains("DirectMagicMembership | 591.139 ns | 0 B", allocation, StringComparison.Ordinal);
        Assert.Contains("StructLogQueue | 20.132", allocation, StringComparison.Ordinal);
        Assert.Contains("0 B", allocation, StringComparison.Ordinal);

        string poolReport = Read("tests", "Performance", "Baselines", "bounded-object-pools-20260713.md");
        Assert.Contains("SocketAsyncEventArgsPool", poolReport, StringComparison.Ordinal);
        Assert.Contains("100,000 次 rent/return 当前线程分配为 0 B", poolReport, StringComparison.Ordinal);
        Assert.Contains("敏感协议 ArrayPool", poolReport, StringComparison.Ordinal);

        string socketPool = Read("src", "SystemModule", "Sockets", "SocketAsyncEventArgPool.cs");
        string codec = Read("src", "SystemModule", "EDcode.cs");
        string pooledBytes = Read("src", "SystemModule", "Common", "PooledByteBuffer.cs");
        Assert.Contains("public int Capacity", socketPool, StringComparison.Ordinal);
        Assert.Contains("TryRent", socketPool, StringComparison.Ordinal);
        Assert.Contains("TryReturn", socketPool, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.Rent", codec, StringComparison.Ordinal);
        Assert.Contains("PooledByteBuffer.ClearAndReturn", codec, StringComparison.Ordinal);
        Assert.Contains("buffer.AsSpan(0, clearLength).Clear()", pooledBytes, StringComparison.Ordinal);
        Assert.Contains("pool.Return(buffer, clearArray: false)", pooledBytes, StringComparison.Ordinal);
    }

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
