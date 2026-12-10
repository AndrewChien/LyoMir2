using System.Text.Json;
using AdminContracts;
using RobotSvr.Host;

namespace Robot.Core.Tests;

[Collection(TimingSensitiveTestsCollection.Name)]
public sealed class ProtocolRobotTelemetryPublisherTests
{
    [Fact]
    public async Task PublisherWritesCompleteDocumentAtomicallyAndCleansTemporaryFiles()
    {
        string directory = CreateTemporaryDirectory();
        string path = Path.Combine(directory, "robot-status.json");
        try
        {
            var publisher = new ProtocolRobotTelemetryPublisher(path);
            DateTimeOffset now = DateTimeOffset.UtcNow;
            var expected = new ProtocolRobotTelemetryDocument
            {
                ProcessId = 1234,
                State = "Faulted",
                WorkloadKind = "Combat",
                StartedAtUtc = now.AddMinutes(-1),
                HeartbeatAtUtc = now,
                FinishedAtUtc = now,
                Endpoint = "127.0.0.1:7000",
                RequestedCount = 100,
                MaxConnections = 200,
                LoginRatePerSecond = 25,
                ActionRatePerSecond = 50,
                QueueCapacity = 512,
                ShutdownGraceSeconds = 15,
                ConnectedCount = 90,
                CompletedCount = 89,
                FailedCount = 1,
                CommandCount = 5000,
                GracefulShutdownCompleted = true,
                PeakLoginQueueDepth = 20,
                PeakActionQueueDepth = 30,
                ThrottledLoginCount = 4,
                ThrottledActionCount = 8,
                LastError = "session failed",
                SessionFaults =
                [
                    new ProtocolRobotTelemetrySessionFaultDto
                    {
                        Ordinal = 9,
                        RobotId = 1009,
                        Account = "robot9",
                        Character = "角色9",
                        Error = "session failed"
                    }
                ]
            };

            await publisher.PublishAsync(expected);

            Assert.Equal(Path.GetFullPath(path), publisher.StatusFilePath);
            byte[] payload = await File.ReadAllBytesAsync(path);
            ProtocolRobotTelemetryDocument actual = JsonSerializer.Deserialize<ProtocolRobotTelemetryDocument>(
                payload,
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            Assert.Equal(expected with { SessionFaults = Array.Empty<ProtocolRobotTelemetrySessionFaultDto>() }, actual with { SessionFaults = Array.Empty<ProtocolRobotTelemetrySessionFaultDto>() });
            ProtocolRobotTelemetrySessionFaultDto fault = Assert.Single(actual.SessionFaults);
            Assert.Equal("角色9", fault.Character);
            Assert.Equal("session failed", fault.Error);
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task HeartbeatRefreshesTimestampWithoutChangingRuntimeBudget()
    {
        string directory = CreateTemporaryDirectory();
        string path = Path.Combine(directory, "heartbeat.json");
        try
        {
            var publisher = new ProtocolRobotTelemetryPublisher(path);
            DateTimeOffset initial = DateTimeOffset.UtcNow.AddMinutes(-1);
            var running = new ProtocolRobotTelemetryDocument
            {
                ProcessId = 42,
                State = "Running",
                StartedAtUtc = initial,
                HeartbeatAtUtc = initial,
                RequestedCount = 20,
                MaxConnections = 40,
                LoginRatePerSecond = 10,
                ActionRatePerSecond = 30,
                QueueCapacity = 64
            };
            using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(650));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                publisher.RunHeartbeatAsync(running, TimeSpan.FromMilliseconds(250), cancellation.Token));

            ProtocolRobotTelemetryDocument actual = JsonSerializer.Deserialize<ProtocolRobotTelemetryDocument>(
                await File.ReadAllBytesAsync(path),
                new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
            Assert.True(actual.HeartbeatAtUtc > initial);
            Assert.Equal(20, actual.RequestedCount);
            Assert.Equal(40, actual.MaxConnections);
            Assert.Equal("Running", actual.State);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ContractUsesExplicitPathAndBoundedStaleWindow()
    {
        string directory = CreateTemporaryDirectory();
        try
        {
            string relative = Path.Combine(directory, "..", Path.GetFileName(directory), "status.json");
            Assert.Equal(Path.GetFullPath(relative), ProtocolRobotTelemetryContract.ResolveStatusFilePath(relative));
            Assert.Equal(TimeSpan.FromSeconds(3), ProtocolRobotTelemetryContract.ResolveStaleAfter("3"));
            Assert.Equal(TimeSpan.FromSeconds(300), ProtocolRobotTelemetryContract.ResolveStaleAfter("300"));
            Assert.Equal(TimeSpan.FromSeconds(10), ProtocolRobotTelemetryContract.ResolveStaleAfter("301"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "lyomir2-protocol-telemetry-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
