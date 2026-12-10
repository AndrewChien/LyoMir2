using GameSvr.Runtime;
using GameSvr.Scripting;
using GameSvr.Configs;
using Microsoft.Data.Sqlite;
using System.Collections.Concurrent;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ScriptDatabaseRuntimeServiceTests
{
    [Fact]
    public async Task RealScriptSqliteWriteWaitsOnlyOnDatabaseWorkerWhileWorldAdvances()
    {
        string databasePath = Path.Combine(Path.GetTempPath(), "lyomir2-script-db-worker-" + Guid.NewGuid().ToString("N") + ".db");
        string connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            DefaultTimeout = 5
        }.ToString();
        GameSvrConfig previousConfig = M2Share.g_Config;
        var service = new ScriptDatabaseRuntimeService(
            new ScriptDatabaseRuntimeOptions
            {
                QueueCapacity = 4,
                QueueByteCapacity = 4096,
                StopTimeout = TimeSpan.FromSeconds(2)
            },
            _ => { },
            (_, _, _) => true);
        UserEngine? world = null;

        try
        {
            using (var setup = new SqliteConnection(connectionString))
            {
                setup.Open();
                using var command = setup.CreateCommand();
                command.CommandText = "CREATE TABLE script_gate (id INTEGER PRIMARY KEY, value TEXT NOT NULL);";
                command.ExecuteNonQuery();
            }

            M2Share.g_Config = new GameSvrConfig
            {
                sDBType = "Sqlite",
                sSqliteConnctionString = connectionString
            };
            using IDisposable runtimeScope = M2Share.PushRuntimeServicesForTesting(
                M2Share.RuntimeServices.WithScriptDatabase(service));
            await service.StartAsync(CancellationToken.None);

            using var lockConnection = new SqliteConnection(connectionString);
            lockConnection.Open();
            using var lockTransaction = lockConnection.BeginTransaction();
            using (var lockCommand = lockConnection.CreateCommand())
            {
                lockCommand.Transaction = lockTransaction;
                lockCommand.CommandText = "INSERT INTO script_gate (id, value) VALUES (1, 'lock');";
                lockCommand.ExecuteNonQuery();
            }

            using (ScriptMainTickIsolation.EnterWorldTick())
            {
                Assert.True(ScriptSqlExecutor.ExecuteNonQuery(
                    "INSERT INTO script_gate (id, value) VALUES (2, 'queued');",
                    out int affectedRows));
                Assert.Equal(0, affectedRows);
            }
            Assert.True(SpinWait.SpinUntil(() => service.Metrics.InFlight == 1, TimeSpan.FromSeconds(2)));

            world = new UserEngine();
            UserEngine activeWorld = world;
            Task worldTicks = Task.Run(() =>
            {
                for (int i = 0; i < 5; i++)
                {
                    activeWorld.ProcessWorldTickForValidation();
                }
            });
            Assert.Same(worldTicks, await Task.WhenAny(worldTicks, Task.Delay(TimeSpan.FromSeconds(2))));
            await worldTicks;
            Assert.Equal(5, activeWorld.CurrentWorldTick);
            Assert.Equal(1, service.Metrics.InFlight);

            lockTransaction.Rollback();
            Assert.True(SpinWait.SpinUntil(() => service.Metrics.Completed == 1, TimeSpan.FromSeconds(6)));

            using var verify = new SqliteConnection(connectionString);
            verify.Open();
            using var count = verify.CreateCommand();
            count.CommandText = "SELECT COUNT(*) FROM script_gate WHERE id=2 AND value='queued';";
            Assert.Equal(1L, (long)count.ExecuteScalar()!);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
            service.Dispose();
            world?.Stop();
            M2Share.g_Config = previousConfig;
            SqliteConnection.ClearAllPools();
            if (File.Exists(databasePath))
            {
                File.Delete(databasePath);
            }
        }
    }

    [Fact]
    public async Task BlockedScriptDatabaseIsBoundedAndCannotStopWorldTicksThenRecovers()
    {
        using var databaseStarted = new ManualResetEventSlim(false);
        using var releaseDatabase = new ManualResetEventSlim(false);
        var completions = new ConcurrentQueue<Action>();
        var service = new ScriptDatabaseRuntimeService(
            new ScriptDatabaseRuntimeOptions
            {
                QueueCapacity = 2,
                QueueByteCapacity = 512,
                StopTimeout = TimeSpan.FromSeconds(2)
            },
            _ => { },
            (_, _, completion) =>
            {
                completions.Enqueue(completion);
                return true;
            });
        UserEngine? world = null;

        await service.StartAsync(CancellationToken.None);
        try
        {
            Assert.True(service.TryEnqueue(
                "validation",
                "blocked",
                128,
                () =>
                {
                    databaseStarted.Set();
                    return releaseDatabase.Wait(TimeSpan.FromSeconds(5))
                        ? ScriptDatabaseWorkResult.Succeeded("recovered")
                        : ScriptDatabaseWorkResult.Failed("timeout");
                },
                _ => { }));
            Assert.True(databaseStarted.Wait(TimeSpan.FromSeconds(2)), "脚本数据库故障注入未进入专用工作线程。");

            Assert.True(service.TryEnqueue(
                "validation",
                "disconnected",
                128,
                () => ScriptDatabaseWorkResult.Failed("database unavailable"),
                _ => { }));
            Assert.True(service.TryEnqueue(
                "validation",
                "recovery",
                128,
                () => ScriptDatabaseWorkResult.Succeeded("ok"),
                _ => { }));
            Assert.False(service.TryEnqueue(
                "validation",
                "overflow-count",
                128,
                () => ScriptDatabaseWorkResult.Succeeded()));
            Assert.False(service.TryEnqueue(
                "validation",
                "overflow-bytes",
                513,
                () => ScriptDatabaseWorkResult.Succeeded()));

            world = new UserEngine();
            UserEngine activeWorld = world;
            Task worldTicks = Task.Run(() =>
            {
                for (int i = 0; i < 5; i++)
                {
                    activeWorld.ProcessWorldTickForValidation();
                }
            });
            Assert.Same(worldTicks, await Task.WhenAny(worldTicks, Task.Delay(TimeSpan.FromSeconds(2))));
            await worldTicks;
            Assert.Equal(5, activeWorld.CurrentWorldTick);
            Assert.False(releaseDatabase.IsSet);

            ScriptDatabaseRuntimeMetrics blocked = service.Metrics;
            Assert.Equal(2, blocked.QueueCapacity);
            Assert.Equal(512, blocked.QueueByteCapacity);
            Assert.Equal(2, blocked.Pending);
            Assert.Equal(256, blocked.PendingBytes);
            Assert.Equal(1, blocked.InFlight);
            Assert.Equal(128, blocked.InFlightBytes);
            Assert.Equal(2, blocked.RejectedCapacity);
            Assert.NotEqual(Environment.CurrentManagedThreadId, blocked.WorkerThreadId);

            releaseDatabase.Set();
            Assert.True(SpinWait.SpinUntil(
                () => service.Metrics.Completed == 2 && service.Metrics.Failed == 1,
                TimeSpan.FromSeconds(2)));
            Assert.True(SpinWait.SpinUntil(() => completions.Count == 3, TimeSpan.FromSeconds(2)));
            while (completions.TryDequeue(out Action? completion))
            {
                completion();
            }

            ScriptDatabaseRuntimeMetrics recovered = service.Metrics;
            Assert.Equal(0, recovered.Pending);
            Assert.Equal(0, recovered.PendingBytes);
            Assert.Equal(0, recovered.InFlight);
            Assert.Equal(0, recovered.InFlightBytes);
            Assert.Equal(3, recovered.Accepted);
            Assert.Equal(2, recovered.Completed);
            Assert.Equal(1, recovered.Failed);
            Assert.Equal(0, recovered.CompletionRejected);
        }
        finally
        {
            releaseDatabase.Set();
            await service.StopAsync(CancellationToken.None);
            Assert.False(service.TryEnqueue(
                "validation",
                "after-stop",
                1,
                () => ScriptDatabaseWorkResult.Succeeded()));
            Assert.Equal(1, service.Metrics.RejectedStopped);
            world?.Stop();
            service.Dispose();
        }
    }

    [Fact]
    public void WorldReachableScriptDatabaseEntrypointsDeclareAsynchronousBoundaries()
    {
        string root = FindRepositoryRoot();
        string sql = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptSqlExecutor.cs"));
        string account = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptAccountProfileService.cs"));
        string parcel = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "NpcParcelService.cs"));
        string world = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string commonDb = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "DataStores", "CommonDB.cs"));
        string reloadItems = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Command", "Commands", "ReloadGameItemCommand.cs"));
        string reloadMagic = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Command", "Commands", "ReloadMagicDBCommand.cs"));

        Assert.Contains("ScriptMainTickIsolation.IsInWorldTick", sql, StringComparison.Ordinal);
        Assert.Contains("ScriptDatabase.TryEnqueue", sql, StringComparison.Ordinal);
        Assert.Contains("TryQueueScalar", sql, StringComparison.Ordinal);
        Assert.Contains("ScriptMainTickIsolation.IsInWorldTick", account, StringComparison.Ordinal);
        Assert.Contains("TryQueueRefresh", account, StringComparison.Ordinal);
        Assert.Contains("ScriptMainTickIsolation.IsInWorldTick", parcel, StringComparison.Ordinal);
        Assert.Contains("TryQueuePersistentSend", parcel, StringComparison.Ordinal);
        Assert.Contains("TryQueuePersistentCollect", parcel, StringComparison.Ordinal);
        Assert.Contains("EnqueueWorldDomainCommand", world, StringComparison.Ordinal);
        Assert.Contains("ScriptMainTickIsolation.IsInWorldTick", commonDb, StringComparison.Ordinal);
        Assert.Contains("ScriptMainTickIsolation.IsInWorldTick", reloadItems, StringComparison.Ordinal);
        Assert.Contains("ScriptMainTickIsolation.IsInWorldTick", reloadMagic, StringComparison.Ordinal);
        Assert.DoesNotContain(".Wait()", sql, StringComparison.Ordinal);
        Assert.DoesNotContain(".Result", sql, StringComparison.Ordinal);
        Assert.DoesNotContain(".Wait()", account, StringComparison.Ordinal);
        Assert.DoesNotContain(".Result", account, StringComparison.Ordinal);
        Assert.DoesNotContain(".Wait()", parcel, StringComparison.Ordinal);
        Assert.DoesNotContain(".Result", parcel, StringComparison.Ordinal);
    }

    [Fact]
    public void DatabaseCommandHardGuardRejectsBeforeProviderExecutionInsideWorldTick()
    {
        long rejectedBefore = ScriptMainTickIsolationMetrics.Snapshot().DatabaseIoRejected;
        using (ScriptMainTickIsolation.EnterWorldTick())
        {
            WorldDatabaseIoRejectedException exception = Assert.Throws<WorldDatabaseIoRejectedException>(
                () => GameDatabaseCommandUtil.ExecuteNonQuery(null!));
            Assert.Equal("ExecuteNonQuery", exception.Operation);
        }

        Assert.True(ScriptMainTickIsolationMetrics.Snapshot().DatabaseIoRejected >= rejectedBefore + 1);
    }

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

        throw new DirectoryNotFoundException("Unable to locate repository root.");
    }
}
