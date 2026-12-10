using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class BoundedPathfindingServiceTests
{
    [Fact]
    public void FindsBoundedRouteAroundStaticObstacle()
    {
        byte[] cells = CreateWalkable(5, 5);
        cells[1 * 5] = 0;
        var map = new PathNavigationSnapshot(1, 7, 5, 5, cells);
        using var service = new BoundedPathfindingService(8, 8, 4, 16, 64, startWorker: false);
        EntityId entity = new(1, 1);

        Assert.True(service.TryEnqueue(new PathfindingRequest(entity, 1, map, 0, 0, 2, 0)));
        Assert.Equal(1, service.ProcessBatchForTests());
        Assert.True(service.TryDequeueResult(out PathfindingResult result));

        Assert.True(result.Found);
        Assert.NotEqual((byte)2, result.Direction);
        Assert.False(result.FromCache);
        Assert.InRange(service.Metrics.NodesExpanded, 2, 64);
    }

    [Fact]
    public void EnforcesRequestBatchAndResultLimits()
    {
        byte[] cells = CreateWalkable(4, 4);
        var map = new PathNavigationSnapshot(1, 1, 4, 4, cells);
        using var service = new BoundedPathfindingService(2, 1, 1, 8, 32, startWorker: false);

        Assert.True(service.TryEnqueue(new PathfindingRequest(new EntityId(1, 1), 1, map, 0, 0, 3, 3)));
        Assert.True(service.TryEnqueue(new PathfindingRequest(new EntityId(2, 1), 2, map, 0, 1, 3, 3)));
        Assert.False(service.TryEnqueue(new PathfindingRequest(new EntityId(3, 1), 3, map, 0, 2, 3, 3)));
        Assert.Equal(1, service.ProcessBatchForTests());
        Assert.Equal(1, service.PendingRequestCount);
        Assert.Equal(1, service.ProcessBatchForTests());
        Assert.Equal(1, service.PendingResultCount);
        Assert.Equal(1, service.Metrics.RequestsRejected);
        Assert.Equal(1, service.Metrics.ResultsDropped);
    }

    [Fact]
    public void ReusesCacheOnlyForSameMapVersion()
    {
        byte[] cells = CreateWalkable(8, 8);
        using var service = new BoundedPathfindingService(8, 8, 4, 16, 128, startWorker: false);
        var versionOne = new PathNavigationSnapshot(3, 10, 8, 8, cells);
        var versionTwo = new PathNavigationSnapshot(3, 11, 8, 8, cells);

        Assert.True(service.TryEnqueue(new PathfindingRequest(new EntityId(1, 1), 1, versionOne, 1, 1, 6, 6)));
        service.ProcessBatchForTests();
        Assert.True(service.TryDequeueResult(out PathfindingResult first));
        Assert.False(first.FromCache);

        Assert.True(service.TryEnqueue(new PathfindingRequest(new EntityId(2, 1), 2, versionOne, 1, 1, 6, 6)));
        service.ProcessBatchForTests();
        Assert.True(service.TryDequeueResult(out PathfindingResult cached));
        Assert.True(cached.FromCache);

        Assert.True(service.TryEnqueue(new PathfindingRequest(new EntityId(3, 1), 3, versionTwo, 1, 1, 6, 6)));
        service.ProcessBatchForTests();
        Assert.True(service.TryDequeueResult(out PathfindingResult invalidated));
        Assert.False(invalidated.FromCache);
        Assert.Equal(1, service.Metrics.CacheHits);
        Assert.Equal(2, service.Metrics.Searches);
    }

    [Fact]
    public void SteadyStateCachedBatchAllocatesZeroBytesOnCallerThread()
    {
        byte[] cells = CreateWalkable(8, 8);
        var map = new PathNavigationSnapshot(5, 1, 8, 8, cells);
        using var service = new BoundedPathfindingService(8, 8, 4, 16, 128, startWorker: false);
        EntityId entity = new(1, 1);
        Assert.True(service.TryEnqueue(new PathfindingRequest(entity, 1, map, 1, 1, 6, 6)));
        service.ProcessBatchForTests();
        Assert.True(service.TryDequeueResult(out _));

        for (uint requestId = 2; requestId < 20; requestId++)
        {
            Assert.True(service.TryEnqueue(new PathfindingRequest(entity, requestId, map, 1, 1, 6, 6)));
            service.ProcessBatchForTests();
            Assert.True(service.TryDequeueResult(out _));
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (uint requestId = 20; requestId < 1_020; requestId++)
        {
            Assert.True(service.TryEnqueue(new PathfindingRequest(entity, requestId, map, 1, 1, 6, 6)));
            service.ProcessBatchForTests();
            Assert.True(service.TryDequeueResult(out _));
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void WorkerOwnedServiceRejectsDirectBatchExecution()
    {
        using var service = new BoundedPathfindingService(8, 8, 4, 16, 64, startWorker: true);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => service.ProcessBatchForTests());

        Assert.Contains("background path worker", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] CreateWalkable(int width, int height)
    {
        byte[] cells = new byte[width * height];
        Array.Fill(cells, (byte)1);
        return cells;
    }
}
