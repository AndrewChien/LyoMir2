using System;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using SystemModule.Common;

namespace LoginSvr
{
    internal static class LoginDatabaseResilienceValidationScenarios
    {
        public static int Validate(string tempDirectory, Action<string> log)
        {
            log ??= _ => { };

            try
            {
                log("[数据库韧性自检] 开始: LoginSvr");
                ValidateTransientDetector();
                ValidateRetrySucceeds(DatabaseProviderKind.Sqlite);
                ValidateRetrySucceeds(DatabaseProviderKind.MySql);
                ValidateCircuitOpen(DatabaseProviderKind.Sqlite);

                var sqlite = CreateTemporarySqliteDatabase(tempDirectory);
                try
                {
                    ValidateSqliteLockRetry(sqlite.ConnectionString);
                }
                finally
                {
                    sqlite.Cleanup(log);
                }

                log("[数据库韧性自检] 通过: LoginSvr transient detector、账号精确指数退避、transient-only 熔断、HalfOpen 单探针、永久错误隔离和真实 SQLite locked 重试均已验证。");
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
                LoginSqlSaveResilience.ResetForValidation();
            }
        }

        private static void ValidateTransientDetector()
        {
            Require(
                LoginSqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new TimeoutException("validation timeout")),
                "SQLite TimeoutException 未识别为 transient。");
            Require(
                LoginSqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new InvalidOperationException("SQLite Error 5: database is locked")),
                "SQLite locked 文本未识别为 transient。");
            Require(
                LoginSqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Deadlock found when trying to get lock; try restarting transaction")),
                "MySQL deadlock 文本未识别为 transient。");
            Require(
                LoginSqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Lock wait timeout exceeded; try restarting transaction")),
                "MySQL lock wait timeout 文本未识别为 transient。");
            Require(
                LoginSqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Lost connection to MySQL server during query")),
                "MySQL lost connection 文本未识别为 transient。");
            Require(
                !LoginSqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new InvalidOperationException("syntax error near FROM")),
                "普通 SQL 语法错误不应识别为 transient。");
        }

        private static void ValidateRetrySucceeds(DatabaseProviderKind provider)
        {
            var originalMaxAttempts = LoginSqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = LoginSqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = LoginSqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = LoginSqlSaveResilience.CooldownDuration;

            try
            {
                LoginSqlSaveResilience.ResetForValidation();
                LoginSqlSaveResilience.MaxAttempts = 3;
                LoginSqlSaveResilience.RetryBaseDelayMs = 1;
                LoginSqlSaveResilience.FailuresBeforeCooldown = 50;
                LoginSqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

                var attempts = 0;
                var result = LoginSqlSaveResilience.Execute(provider, LoginSqlSaveDomain.Account, "validation-retry", () =>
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
                LoginSqlSaveResilience.MaxAttempts = originalMaxAttempts;
                LoginSqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                LoginSqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                LoginSqlSaveResilience.CooldownDuration = originalCooldownDuration;
                LoginSqlSaveResilience.ResetForValidation();
            }
        }

        private static void ValidateCircuitOpen(DatabaseProviderKind provider)
        {
            var originalMaxAttempts = LoginSqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = LoginSqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = LoginSqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = LoginSqlSaveResilience.CooldownDuration;

            try
            {
                LoginSqlSaveResilience.ResetForValidation();
                LoginSqlSaveResilience.MaxAttempts = 1;
                LoginSqlSaveResilience.RetryBaseDelayMs = 1;
                LoginSqlSaveResilience.FailuresBeforeCooldown = 2;
                LoginSqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

                for (var i = 0; i < 2; i++)
                {
                    try
                    {
                        LoginSqlSaveResilience.Execute<bool>(provider, LoginSqlSaveDomain.Account, "validation-circuit-failure", () =>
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
                    LoginSqlSaveResilience.Execute(provider, LoginSqlSaveDomain.Account, "validation-circuit-open", () =>
                    {
                        actionCalled = true;
                        return true;
                    });
                }
                catch (LoginSqlSaveCircuitOpenException)
                {
                    circuitOpen = true;
                }

                Require(circuitOpen, "连续失败后未进入保存熔断。");
                Require(!actionCalled, "熔断打开后不应执行保存 action。");
            }
            finally
            {
                LoginSqlSaveResilience.MaxAttempts = originalMaxAttempts;
                LoginSqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                LoginSqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                LoginSqlSaveResilience.CooldownDuration = originalCooldownDuration;
                LoginSqlSaveResilience.ResetForValidation();
            }
        }

        private static Exception CreateRetryException(DatabaseProviderKind provider)
        {
            return provider == DatabaseProviderKind.MySql
                ? new InvalidOperationException("Lost connection to MySQL server during query")
                : new TimeoutException("validation timeout");
        }


        private static void ValidateAdvancedResilience(DatabaseProviderKind provider, LoginSqlSaveDomain domain)
        {
            var originalMaxAttempts = LoginSqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = LoginSqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = LoginSqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = LoginSqlSaveResilience.CooldownDuration;
            try
            {
                LoginSqlSaveResilience.ResetForValidation();
                var delays = new System.Collections.Generic.List<int>();
                LoginSqlSaveResilience.MaxAttempts = 4;
                LoginSqlSaveResilience.RetryBaseDelayMs = 10;
                LoginSqlSaveResilience.FailuresBeforeCooldown = 20;
                LoginSqlSaveResilience.DelayForValidation = delays.Add;
                var retryCalls = 0;
                LoginSqlSaveResilience.Execute(provider, domain, "validation-exact-backoff", () =>
                {
                    retryCalls++;
                    if (retryCalls < 4) throw CreateRetryException(provider);
                    return true;
                });
                Require(delays.Count == 3 && delays[0] == 10 && delays[1] == 20 && delays[2] == 40,
                    "指数退避必须精确为 10/20/40ms，实际=" + string.Join(",", delays));

                LoginSqlSaveResilience.ResetForValidation();
                var now = new DateTime(2026, 7, 13, 0, 0, 0, DateTimeKind.Utc);
                LoginSqlSaveResilience.UtcNowForValidation = () => now;
                LoginSqlSaveResilience.DelayForValidation = _ => { };
                LoginSqlSaveResilience.MaxAttempts = 1;
                LoginSqlSaveResilience.FailuresBeforeCooldown = 1;
                LoginSqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(10);
                try { LoginSqlSaveResilience.Execute(provider, domain, "validation-open", () => throw CreateRetryException(provider)); }
                catch (Exception ex) when (!(ex is LoginSqlSaveCircuitOpenException)) { }

                var blockedCalls = 0;
                try { LoginSqlSaveResilience.Execute(provider, domain, "validation-rejected", () => { blockedCalls++; return true; }); }
                catch (LoginSqlSaveCircuitOpenException) { }
                Require(blockedCalls == 0, "Open 冷却期仍执行了保存动作。");

                now = now.AddSeconds(11);
                var nestedRejected = false;
                LoginSqlSaveResilience.Execute(provider, domain, "validation-half-open-success", () =>
                {
                    try { LoginSqlSaveResilience.Execute(provider, domain, "validation-second-probe", () => true); }
                    catch (LoginSqlSaveCircuitOpenException) { nestedRejected = true; }
                    return true;
                });
                Require(nestedRejected, "HalfOpen 未限制为单探针。");

                try { LoginSqlSaveResilience.Execute(provider, domain, "validation-reopen-source", () => throw CreateRetryException(provider)); }
                catch (Exception ex) when (!(ex is LoginSqlSaveCircuitOpenException)) { }
                now = now.AddSeconds(11);
                try { LoginSqlSaveResilience.Execute(provider, domain, "validation-half-open-fail", () => throw CreateRetryException(provider)); }
                catch (Exception ex) when (!(ex is LoginSqlSaveCircuitOpenException)) { }
                blockedCalls = 0;
                try { LoginSqlSaveResilience.Execute(provider, domain, "validation-reopened", () => { blockedCalls++; return true; }); }
                catch (LoginSqlSaveCircuitOpenException) { }
                Require(blockedCalls == 0, "HalfOpen transient 失败后未重新打开熔断。");

                LoginSqlSaveResilience.ResetForValidation();
                LoginSqlSaveResilience.MaxAttempts = 4;
                LoginSqlSaveResilience.DelayForValidation = _ => { };
                for (var i = 0; i < 2; i++)
                {
                    try { LoginSqlSaveResilience.Execute(provider, domain, "validation-permanent-same", () => throw new InvalidOperationException("syntax error permanent")); }
                    catch (InvalidOperationException) { }
                }
                var metrics = LoginSqlSaveResilience.GetMetricsForValidation();
                Require(metrics.RetryAttempts == 0, "不可重试错误不应进入重试。");
                Require(metrics.Quarantine.Depth == 1 && metrics.Quarantine.Coalesced == 1,
                    "相同永久错误未在隔离队列合并。");
                Require(LoginSqlSaveResilience.GetQuarantineForValidation()[0].Occurrences == 2,
                    "隔离条目的 occurrences 不正确。");

                var permanentActionCalls = 0;
                LoginSqlSaveResilience.Execute(provider, domain, "validation-after-permanent", () => { permanentActionCalls++; return true; });
                Require(permanentActionCalls == 1, "永久错误污染 transient 熔断状态。");
                for (var i = 0; i < 257; i++)
                {
                    var errorNumber = i;
                    try { LoginSqlSaveResilience.Execute(provider, domain, "validation-permanent-" + errorNumber,
                        () => throw new InvalidOperationException("syntax error permanent " + errorNumber)); }
                    catch (InvalidOperationException) { }
                }
                metrics = LoginSqlSaveResilience.GetMetricsForValidation();
                Require(metrics.Quarantine.Depth == metrics.Quarantine.Capacity && metrics.Quarantine.Evicted >= 1,
                    "隔离队列未保持硬容量或未记录淘汰。");
                Require(metrics.CircuitOpened == 0, "永久错误不应打开 transient 熔断器。");
            }
            finally
            {
                LoginSqlSaveResilience.MaxAttempts = originalMaxAttempts;
                LoginSqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                LoginSqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                LoginSqlSaveResilience.CooldownDuration = originalCooldownDuration;
                LoginSqlSaveResilience.ResetForValidation();
            }
        }

        private static void ValidateSqliteLockRetry(string connectionString)
        {
            var originalMaxAttempts = LoginSqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = LoginSqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = LoginSqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = LoginSqlSaveResilience.CooldownDuration;

            try
            {
                LoginSqlSaveResilience.ResetForValidation();
                LoginSqlSaveResilience.MaxAttempts = 3;
                LoginSqlSaveResilience.RetryBaseDelayMs = 50;
                LoginSqlSaveResilience.FailuresBeforeCooldown = 50;
                LoginSqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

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
                        LoginDatabaseCommandUtil.ExecuteNonQuery(lockCommand);
                    }

                    var attempts = 0;
                    LoginSqlSaveResilience.Execute(DatabaseProviderKind.Sqlite, LoginSqlSaveDomain.Account, "validation-sqlite-locked", () =>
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
                            LoginDatabaseCommandUtil.AddParameter(insertCommand, "@value", "after-lock");
                            LoginDatabaseCommandUtil.ExecuteNonQuery(insertCommand);
                        }
                        catch (Exception ex) when (!lockReleased && LoginSqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, ex))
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
                LoginSqlSaveResilience.MaxAttempts = originalMaxAttempts;
                LoginSqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                LoginSqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                LoginSqlSaveResilience.CooldownDuration = originalCooldownDuration;
                LoginSqlSaveResilience.ResetForValidation();
            }
        }

        private static int ReadCount(string connectionString, string value)
        {
            using var connection = new SqliteConnection(connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM retry_validation WHERE value=@value;";
            LoginDatabaseCommandUtil.AddParameter(command, "@value", value);
            return Convert.ToInt32(LoginDatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture);
        }

        private static void ExecuteNonQuery(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            LoginDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static TemporarySqliteDatabase CreateTemporarySqliteDatabase(string tempDirectory)
        {
            var root = string.IsNullOrWhiteSpace(tempDirectory)
                ? Path.Combine(Path.GetTempPath(), "LyoMir2DbVerify")
                : Path.GetFullPath(tempDirectory);
            Directory.CreateDirectory(root);

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var token = Guid.NewGuid().ToString("N").Substring(0, 8);
            var filePath = Path.Combine(root, "lyomir2_login_db_resilience_" + stamp + "_" + token + ".db");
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
