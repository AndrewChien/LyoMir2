using System;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using SystemModule.Common;

namespace DBSvr
{
    internal static class DatabaseResilienceValidationScenarios
    {
        public static int Validate(
            DatabaseProviderKind activeProvider,
            string tempDirectory,
            Action<string> log)
        {
            log ??= _ => { };

            try
            {
                log("[数据库韧性自检] 开始: activeProvider=" + activeProvider);
                ValidateTransientDetector();
                ValidateRetrySucceeds(DatabaseProviderKind.Sqlite, SqlSaveDomain.Character);
                ValidateRetrySucceeds(DatabaseProviderKind.MySql, SqlSaveDomain.HumRecord);
                ValidateCircuitOpen(DatabaseProviderKind.Sqlite, SqlSaveDomain.Character);
                ValidateAdvancedResilience(DatabaseProviderKind.Sqlite, SqlSaveDomain.HumRecord);

                var sqlite = CreateTemporarySqliteDatabase(tempDirectory);
                try
                {
                    ValidateSqliteLockRetry(sqlite.ConnectionString);
                }
                finally
                {
                    sqlite.Cleanup(log);
                }

                log("[数据库韧性自检] 通过: transient detector、精确指数退避、transient-only 熔断、HalfOpen 单探针、永久错误隔离和真实 SQLite locked 重试均已验证。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[数据库韧性自检] 失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
            finally
            {
                SqlSaveResilience.ResetForValidation();
            }
        }

        private static void ValidateTransientDetector()
        {
            Require(
                SqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new TimeoutException("validation timeout")),
                "SQLite TimeoutException 未识别为 transient。");
            Require(
                SqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new InvalidOperationException("SQLite Error 5: database is locked")),
                "SQLite locked 文本未识别为 transient。");
            Require(
                SqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Deadlock found when trying to get lock; try restarting transaction")),
                "MySQL deadlock 文本未识别为 transient。");
            Require(
                SqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Lock wait timeout exceeded; try restarting transaction")),
                "MySQL lock wait timeout 文本未识别为 transient。");
            Require(
                SqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Lost connection to MySQL server during query")),
                "MySQL lost connection 文本未识别为 transient。");
            Require(
                !SqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new InvalidOperationException("syntax error near FROM")),
                "普通 SQL 语法错误不应识别为 transient。");
        }

        private static void ValidateRetrySucceeds(DatabaseProviderKind provider, SqlSaveDomain domain)
        {
            var originalMaxAttempts = SqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = SqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = SqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = SqlSaveResilience.CooldownDuration;

            try
            {
                SqlSaveResilience.ResetForValidation();
                SqlSaveResilience.MaxAttempts = 3;
                SqlSaveResilience.RetryBaseDelayMs = 1;
                SqlSaveResilience.FailuresBeforeCooldown = 50;
                SqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

                var attempts = 0;
                var result = SqlSaveResilience.Execute(provider, domain, "validation-retry", () =>
                {
                    attempts++;
                    if (attempts == 1)
                    {
                        throw CreateRetryException(provider);
                    }

                    return 17;
                });

                Require(result == 17, "保存重试成功后的返回值不正确。");
                Require(attempts == 2, "保存重试次数不正确，实际 attempts=" + attempts);
            }
            finally
            {
                SqlSaveResilience.MaxAttempts = originalMaxAttempts;
                SqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                SqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                SqlSaveResilience.CooldownDuration = originalCooldownDuration;
                SqlSaveResilience.ResetForValidation();
            }
        }

        private static void ValidateCircuitOpen(DatabaseProviderKind provider, SqlSaveDomain domain)
        {
            var originalMaxAttempts = SqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = SqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = SqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = SqlSaveResilience.CooldownDuration;

            try
            {
                SqlSaveResilience.ResetForValidation();
                SqlSaveResilience.MaxAttempts = 1;
                SqlSaveResilience.RetryBaseDelayMs = 1;
                SqlSaveResilience.FailuresBeforeCooldown = 2;
                SqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

                for (var i = 0; i < 2; i++)
                {
                    try
                    {
                        SqlSaveResilience.Execute(provider, domain, "validation-circuit-failure", () =>
                        {
                            throw new TimeoutException("validation timeout");
                        });
                        throw new InvalidOperationException("预期保存失败但操作成功。");
                    }
                    catch (TimeoutException)
                    {
                    }
                }

                var actionCalled = false;
                var circuitOpen = false;
                try
                {
                    SqlSaveResilience.Execute(provider, domain, "validation-circuit-open", () =>
                    {
                        actionCalled = true;
                        return true;
                    });
                }
                catch (SqlSaveCircuitOpenException)
                {
                    circuitOpen = true;
                }

                Require(circuitOpen, "连续失败后未进入保存熔断。");
                Require(!actionCalled, "熔断打开后不应执行保存 action。");
            }
            finally
            {
                SqlSaveResilience.MaxAttempts = originalMaxAttempts;
                SqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                SqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                SqlSaveResilience.CooldownDuration = originalCooldownDuration;
                SqlSaveResilience.ResetForValidation();
            }
        }

        private static Exception CreateRetryException(DatabaseProviderKind provider)
        {
            return provider == DatabaseProviderKind.MySql
                ? new InvalidOperationException("Lost connection to MySQL server during query")
                : new TimeoutException("validation timeout");
        }


        private static void ValidateAdvancedResilience(DatabaseProviderKind provider, SqlSaveDomain domain)
        {
            var originalMaxAttempts = SqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = SqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = SqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = SqlSaveResilience.CooldownDuration;
            try
            {
                SqlSaveResilience.ResetForValidation();
                var delays = new System.Collections.Generic.List<int>();
                SqlSaveResilience.MaxAttempts = 4;
                SqlSaveResilience.RetryBaseDelayMs = 10;
                SqlSaveResilience.FailuresBeforeCooldown = 20;
                SqlSaveResilience.DelayForValidation = delays.Add;
                var retryCalls = 0;
                SqlSaveResilience.Execute(provider, domain, "validation-exact-backoff", () =>
                {
                    retryCalls++;
                    if (retryCalls < 4) throw CreateRetryException(provider);
                    return true;
                });
                Require(delays.Count == 3 && delays[0] == 10 && delays[1] == 20 && delays[2] == 40,
                    "指数退避必须精确为 10/20/40ms，实际=" + string.Join(",", delays));

                SqlSaveResilience.ResetForValidation();
                var now = new DateTime(2026, 7, 13, 0, 0, 0, DateTimeKind.Utc);
                SqlSaveResilience.UtcNowForValidation = () => now;
                SqlSaveResilience.DelayForValidation = _ => { };
                SqlSaveResilience.MaxAttempts = 1;
                SqlSaveResilience.FailuresBeforeCooldown = 1;
                SqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(10);
                try { SqlSaveResilience.Execute(provider, domain, "validation-open", () => throw CreateRetryException(provider)); }
                catch (Exception ex) when (!(ex is SqlSaveCircuitOpenException)) { }

                var blockedCalls = 0;
                try { SqlSaveResilience.Execute(provider, domain, "validation-rejected", () => { blockedCalls++; return true; }); }
                catch (SqlSaveCircuitOpenException) { }
                Require(blockedCalls == 0, "Open 冷却期仍执行了保存动作。");

                now = now.AddSeconds(11);
                var nestedRejected = false;
                SqlSaveResilience.Execute(provider, domain, "validation-half-open-success", () =>
                {
                    try { SqlSaveResilience.Execute(provider, domain, "validation-second-probe", () => true); }
                    catch (SqlSaveCircuitOpenException) { nestedRejected = true; }
                    return true;
                });
                Require(nestedRejected, "HalfOpen 未限制为单探针。");

                try { SqlSaveResilience.Execute(provider, domain, "validation-reopen-source", () => throw CreateRetryException(provider)); }
                catch (Exception ex) when (!(ex is SqlSaveCircuitOpenException)) { }
                now = now.AddSeconds(11);
                try { SqlSaveResilience.Execute(provider, domain, "validation-half-open-fail", () => throw CreateRetryException(provider)); }
                catch (Exception ex) when (!(ex is SqlSaveCircuitOpenException)) { }
                blockedCalls = 0;
                try { SqlSaveResilience.Execute(provider, domain, "validation-reopened", () => { blockedCalls++; return true; }); }
                catch (SqlSaveCircuitOpenException) { }
                Require(blockedCalls == 0, "HalfOpen transient 失败后未重新打开熔断。");

                SqlSaveResilience.ResetForValidation();
                SqlSaveResilience.MaxAttempts = 4;
                SqlSaveResilience.DelayForValidation = _ => { };
                for (var i = 0; i < 2; i++)
                {
                    try { SqlSaveResilience.Execute(provider, domain, "validation-permanent-same", () => throw new InvalidOperationException("syntax error permanent")); }
                    catch (InvalidOperationException) { }
                }
                var metrics = SqlSaveResilience.GetMetricsForValidation();
                Require(metrics.RetryAttempts == 0, "不可重试错误不应进入重试。");
                Require(metrics.Quarantine.Depth == 1 && metrics.Quarantine.Coalesced == 1,
                    "相同永久错误未在隔离队列合并。");
                Require(SqlSaveResilience.GetQuarantineForValidation()[0].Occurrences == 2,
                    "隔离条目的 occurrences 不正确。");

                var permanentActionCalls = 0;
                SqlSaveResilience.Execute(provider, domain, "validation-after-permanent", () => { permanentActionCalls++; return true; });
                Require(permanentActionCalls == 1, "永久错误污染 transient 熔断状态。");
                for (var i = 0; i < 257; i++)
                {
                    var errorNumber = i;
                    try { SqlSaveResilience.Execute(provider, domain, "validation-permanent-" + errorNumber,
                        () => throw new InvalidOperationException("syntax error permanent " + errorNumber)); }
                    catch (InvalidOperationException) { }
                }
                metrics = SqlSaveResilience.GetMetricsForValidation();
                Require(metrics.Quarantine.Depth == metrics.Quarantine.Capacity && metrics.Quarantine.Evicted >= 1,
                    "隔离队列未保持硬容量或未记录淘汰。");
                Require(metrics.CircuitOpened == 0, "永久错误不应打开 transient 熔断器。");
            }
            finally
            {
                SqlSaveResilience.MaxAttempts = originalMaxAttempts;
                SqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                SqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                SqlSaveResilience.CooldownDuration = originalCooldownDuration;
                SqlSaveResilience.ResetForValidation();
            }
        }

        private static void ValidateSqliteLockRetry(string connectionString)
        {
            var originalMaxAttempts = SqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = SqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = SqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = SqlSaveResilience.CooldownDuration;

            try
            {
                SqlSaveResilience.ResetForValidation();
                SqlSaveResilience.MaxAttempts = 3;
                SqlSaveResilience.RetryBaseDelayMs = 50;
                SqlSaveResilience.FailuresBeforeCooldown = 50;
                SqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

                using (var setupConnection = new SqliteConnection(connectionString))
                {
                    setupConnection.Open();
                    ExecuteNonQuery(setupConnection, "PRAGMA journal_mode=DELETE;");
                    ExecuteNonQuery(setupConnection, "PRAGMA busy_timeout=1;");
                    ExecuteNonQuery(setupConnection, "CREATE TABLE retry_validation (id INTEGER PRIMARY KEY AUTOINCREMENT, value TEXT NOT NULL);");
                }

                using var lockConnection = new SqliteConnection(connectionString);
                lockConnection.Open();
                ExecuteNonQuery(lockConnection, "PRAGMA busy_timeout=1;");
                SqliteTransaction lockTransaction = null;
                var lockReleased = false;

                try
                {
                    lockTransaction = lockConnection.BeginTransaction();
                    using (var lockCommand = lockConnection.CreateCommand())
                    {
                        lockCommand.Transaction = lockTransaction;
                        lockCommand.CommandText = "INSERT INTO retry_validation (value) VALUES ('held-lock');";
                        DatabaseCommandUtil.ExecuteNonQuery(lockCommand);
                    }

                    var attempts = 0;
                    SqlSaveResilience.Execute(DatabaseProviderKind.Sqlite, SqlSaveDomain.Character, "validation-sqlite-locked", () =>
                    {
                        attempts++;
                        using var blockedConnection = new SqliteConnection(connectionString);
                        blockedConnection.Open();
                        ExecuteNonQuery(blockedConnection, "PRAGMA busy_timeout=1;");

                        try
                        {
                            using var insertCommand = blockedConnection.CreateCommand();
                            insertCommand.CommandTimeout = 1;
                            insertCommand.CommandText = "INSERT INTO retry_validation (value) VALUES (@value);";
                            DatabaseCommandUtil.AddParameter(insertCommand, "@value", "after-lock");
                            DatabaseCommandUtil.ExecuteNonQuery(insertCommand);
                        }
                        catch (Exception ex) when (!lockReleased && SqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, ex))
                        {
                            lockTransaction.Rollback();
                            lockReleased = true;
                            throw;
                        }

                        return true;
                    });

                    Require(lockReleased, "SQLite locked 失败后未释放验证锁。");
                    Require(attempts >= 2, "SQLite locked 场景未发生重试，attempts=" + attempts);
                    Require(ReadCount(connectionString, "after-lock") == 1, "SQLite locked 重试后未写入目标记录。");
                }
                finally
                {
                    if (!lockReleased)
                    {
                        try
                        {
                            lockTransaction?.Rollback();
                        }
                        catch
                        {
                        }
                    }

                    lockTransaction?.Dispose();
                }
            }
            finally
            {
                SqlSaveResilience.MaxAttempts = originalMaxAttempts;
                SqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                SqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                SqlSaveResilience.CooldownDuration = originalCooldownDuration;
                SqlSaveResilience.ResetForValidation();
            }
        }

        private static int ReadCount(string connectionString, string value)
        {
            using var connection = new SqliteConnection(connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM retry_validation WHERE value=@value;";
            DatabaseCommandUtil.AddParameter(command, "@value", value);
            return Convert.ToInt32(DatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture);
        }

        private static void ExecuteNonQuery(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static TemporarySqliteDatabase CreateTemporarySqliteDatabase(string tempDirectory)
        {
            var root = string.IsNullOrWhiteSpace(tempDirectory)
                ? Path.Combine(Path.GetTempPath(), "LyoMir2DbVerify")
                : Path.GetFullPath(tempDirectory);
            Directory.CreateDirectory(root);

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var token = Guid.NewGuid().ToString("N").Substring(0, 8);
            var filePath = Path.Combine(root, "lyomir2_db_resilience_" + stamp + "_" + token + ".db");
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = filePath,
                Cache = SqliteCacheMode.Shared,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = false
            };

            return new TemporarySqliteDatabase(builder.ConnectionString, filePath);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private sealed class TemporarySqliteDatabase
        {
            public TemporarySqliteDatabase(string connectionString, string filePath)
            {
                ConnectionString = connectionString;
                FilePath = filePath;
            }

            public string ConnectionString { get; }

            private string FilePath { get; }

            public void Cleanup(Action<string> log)
            {
                SqliteConnection.ClearAllPools();
                foreach (var path in new[] { FilePath, FilePath + "-wal", FilePath + "-shm" })
                {
                    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                    {
                        continue;
                    }

                    try
                    {
                        File.Delete(path);
                    }
                    catch (Exception ex)
                    {
                        log("[数据库韧性自检] 临时 SQLite 文件清理失败: " + path + " Error=" + ex.Message);
                    }
                }
            }
        }
    }
}
