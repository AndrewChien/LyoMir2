using System.Text;
using System.Text.Json;
using AdminContracts;
using GameSvr;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GameOverloadAuditLedgerTests
{
    [Fact]
    public void BoundedQueueRejectsWithoutBlockingWhenWriterCannotKeepUp()
    {
        string directory = TemporaryDirectory();
        try
        {
            using var ledger = new GameOverloadAuditLedger(new GameOverloadAuditOptions
            {
                DirectoryPath = directory,
                QueueCapacity = 2,
                RecentCapacity = 16,
                MaxFileBytes = 2048,
                RetainedFileCount = 3
            });
            Assert.True(ledger.TryEnqueue(Event(ledger, 1, GameOverloadLevel.Normal, GameOverloadLevel.LightDegradation)));
            Assert.True(ledger.TryEnqueue(Event(ledger, 2, GameOverloadLevel.LightDegradation, GameOverloadLevel.HeavyThrottling)));
            Assert.False(ledger.TryEnqueue(Event(ledger, 3, GameOverloadLevel.HeavyThrottling, GameOverloadLevel.ProtectiveLoginRejection)));

            GameServerOverloadAuditSnapshotDto snapshot = ledger.GetSnapshot(10);
            Assert.Equal(2, snapshot.QueueDepth);
            Assert.Equal(1, snapshot.DroppedTotal);
            Assert.Equal("Starting", snapshot.Status);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public async Task JsonLinesRotateRecoverAndPreserveRequestedAppliedRecoveryEvidence()
    {
        string directory = TemporaryDirectory();
        var options = new GameOverloadAuditOptions
        {
            DirectoryPath = directory,
            QueueCapacity = 32,
            RecentCapacity = 32,
            MaxFileBytes = 4096,
            RetainedFileCount = 3
        };
        try
        {
            using (var ledger = new GameOverloadAuditLedger(options))
            {
                await ledger.StartAsync(CancellationToken.None);
                await WaitUntilAsync(() => ledger.GetSnapshot(1).LoadedExistingRecords);

                var timeProvider = new ManualTimeProvider();
                var protection = new GameOverloadProtection(new GameOverloadOptions
                {
                    LightEntryDelay = TimeSpan.Zero,
                    RecoveryStepDelay = TimeSpan.FromSeconds(1)
                }, timeProvider, ledger);
                GameServerAdminMetricsSnapshotDto warning = Metrics(
                    Alert("tick_latency_p99", "Warning", active: true));
                Assert.True(protection.Evaluate(warning).Changed);
                Assert.True(protection.TryApplyPending(
                    501,
                    profile => GameOverloadProtection.ComputeEffectiveValues(
                        new GameSvr.Runtime.GameRuntimeTuningValues(256, 64 * 1024, 256, 0),
                        profile),
                    out _));

                GameServerAdminMetricsSnapshotDto normal = Metrics();
                Assert.False(protection.Evaluate(normal).Changed);
                timeProvider.Advance(TimeSpan.FromSeconds(1));
                Assert.True(protection.Evaluate(normal).Changed);
                Assert.True(protection.TryApplyPending(
                    502,
                    profile => GameOverloadProtection.ComputeEffectiveValues(
                        new GameSvr.Runtime.GameRuntimeTuningValues(256, 64 * 1024, 256, 0),
                        profile),
                    out _));

                await WaitUntilAsync(() => ledger.GetSnapshot(16).WrittenTotal >= 4);
                GameServerOverloadAuditSnapshotDto transitions = ledger.GetSnapshot(16);
                Assert.Contains(transitions.Items, item => item.Stage == "Requested" && item.Recovery);
                Assert.Contains(transitions.Items, item => item.Stage == "Applied" && item.Recovery && item.WorldTick == 502);

                string longReason = new('审', 320);
                for (int index = 0; index < 8; index++)
                {
                    Assert.True(ledger.TryEnqueue(ledger.CreateEvent(
                        "Requested",
                        100 + index,
                        GameOverloadLevel.Normal,
                        GameOverloadLevel.LightDegradation,
                        0,
                        longReason + index,
                        new[] { "rotation-validation-" + index })));
                }

                await WaitUntilAsync(() => ledger.GetSnapshot(32).WrittenTotal >= 12);
                await ledger.StopAsync(CancellationToken.None);

                string[] files = Directory.GetFiles(directory, "overload-audit-*.jsonl");
                Assert.InRange(files.Length, 1, options.RetainedFileCount);
                Assert.All(files, path => Assert.InRange(new FileInfo(path).Length, 1, options.MaxFileBytes));
                foreach (string path in files)
                {
                    foreach (string line in File.ReadLines(path, Encoding.UTF8))
                    {
                        Assert.NotNull(JsonSerializer.Deserialize<GameServerOverloadAuditEventDto>(
                            line,
                            new JsonSerializerOptions(JsonSerializerDefaults.Web)));
                    }
                }
            }

            string activePath = Path.Combine(directory, "overload-audit-current.jsonl");
            File.AppendAllText(activePath, "{incomplete\n", new UTF8Encoding(false));

            using var recoveredLedger = new GameOverloadAuditLedger(options);
            await recoveredLedger.StartAsync(CancellationToken.None);
            await WaitUntilAsync(() => recoveredLedger.GetSnapshot(32).LoadedExistingRecords);
            GameServerOverloadAuditSnapshotDto recovered = recoveredLedger.GetSnapshot(32);
            Assert.True(recovered.MalformedRecordsTotal >= 1);
            Assert.NotEmpty(recovered.Items);
            Assert.Contains(recovered.Items, item => item.Stage == "Requested");
            await recoveredLedger.StopAsync(CancellationToken.None);
        }
        finally
        {
            DeleteDirectory(directory);
        }
    }

    [Fact]
    public async Task PersistenceFailureIsVisibleButDoesNotBlockProtectionTransition()
    {
        string root = TemporaryDirectory();
        Directory.CreateDirectory(root);
        string invalidDirectory = Path.Combine(root, "not-a-directory");
        File.WriteAllText(invalidDirectory, "occupied", new UTF8Encoding(false));
        try
        {
            using var ledger = new GameOverloadAuditLedger(new GameOverloadAuditOptions
            {
                DirectoryPath = invalidDirectory,
                QueueCapacity = 16,
                RecentCapacity = 16,
                MaxFileBytes = 4096,
                RetainedFileCount = 3
            });
            await ledger.StartAsync(CancellationToken.None);
            await WaitUntilAsync(() => ledger.GetSnapshot(16).LoadedExistingRecords);

            var protection = new GameOverloadProtection(new GameOverloadOptions
            {
                LightEntryDelay = TimeSpan.Zero
            }, new ManualTimeProvider(), ledger);
            Assert.True(protection.Evaluate(Metrics(
                Alert("tick_latency_p99", "Warning", active: true))).Changed);
            await WaitUntilAsync(() => ledger.GetSnapshot(16).WriteFailuresTotal >= 2);

            GameServerOverloadAuditSnapshotDto snapshot = ledger.GetSnapshot(16);
            Assert.Equal("Degraded", snapshot.Status);
            Assert.NotEmpty(snapshot.LastFailure);
            Assert.Equal("LightDegradation", protection.GetSnapshot().RequestedState);
            await ledger.StopAsync(CancellationToken.None);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void AuditRoutesRemainAuthenticatedAndPageAccessProtected()
    {
        string root = FindRepositoryRoot();
        string hosted = Read(root, "GameSvr", "GameAdminHostedService.cs");
        string gameProgram = Read(root, "GameSvr", "Program.cs");
        string proxy = Read(root, "AdminWeb", "GameServerRuntimeProxyService.cs");
        string adminProgram = Read(root, "AdminWeb", "Program.cs");

        Assert.Contains("MapGet(\"/overload/audit\"", hosted, StringComparison.Ordinal);
        Assert.Contains("IsLoopback(context)", hosted, StringComparison.Ordinal);
        Assert.Contains("IsAuthorized(context, adminToken)", hosted, StringComparison.Ordinal);
        Assert.Contains("GetAsync<GameServerOverloadAuditSnapshotDto>", proxy, StringComparison.Ordinal);
        Assert.Contains("AddHostedService", gameProgram, StringComparison.Ordinal);
        Assert.Contains("GetRequiredService<GameOverloadAuditLedger>", gameProgram, StringComparison.Ordinal);

        const string routeText = "MapGet(\"/api/admin/observability/overload/audit\"";
        int route = adminProgram.IndexOf(routeText, StringComparison.Ordinal);
        int authorization = adminProgram.IndexOf(
            ").RequireAuthorization(AdminPermissionNames.PageAccess);",
            route,
            StringComparison.Ordinal);
        Assert.True(route >= 0 && authorization > route);
    }

    private static GameServerOverloadAuditEventDto Event(
        GameOverloadAuditLedger ledger,
        long version,
        GameOverloadLevel before,
        GameOverloadLevel after) =>
        ledger.CreateEvent("Requested", version, before, after, 0, "validation", Array.Empty<string>());

    private static GameServerAdminMetricsSnapshotDto Metrics(params GameServerAdminAlertDto[] alerts) => new()
    {
        Alerts = new GameServerAdminAlertsDto
        {
            ActiveCount = alerts.Count(item => item.IsActive),
            PendingCount = alerts.Count(item => item.State == "Pending"),
            Items = alerts
        }
    };

    private static GameServerAdminAlertDto Alert(string id, string severity, bool active) => new()
    {
        Id = id,
        Severity = severity,
        State = active ? "Firing" : "Normal",
        IsActive = active,
        ObservedValue = 1,
        Threshold = 1,
        ObservedSampleCount = 1,
        RequiredSampleCount = 1
    };

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTimeOffset.UtcNow >= deadline)
            {
                throw new TimeoutException("等待过载审计状态超时。");
            }
            await Task.Delay(10);
        }
    }

    private static string Read(string root, params string[] path) =>
        File.ReadAllText(Path.Combine(new[] { root }.Concat(path).ToArray()), Encoding.UTF8);

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("未找到 LyoMir2.sln。");
    }

    private static string TemporaryDirectory() => Path.Combine(
        Path.GetTempPath(),
        "lyomir2-overload-audit-" + Guid.NewGuid().ToString("N"));

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 7, 14, 0, 0, 0, TimeSpan.Zero);
        private long _timestamp = 1;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan duration)
        {
            _utcNow += duration;
            _timestamp += duration.Ticks;
        }
    }
}
