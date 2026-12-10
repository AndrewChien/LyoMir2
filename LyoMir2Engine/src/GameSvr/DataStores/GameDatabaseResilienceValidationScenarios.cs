using System;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using SystemModule.Common;

namespace GameSvr
{
    internal static class GameDatabaseResilienceValidationScenarios
    {
        public static int Validate(string tempDirectory, Action<string> log)
        {
            log ??= _ => { };

            try
            {
                log("[数据库韧性自检] 开始: GameSvr");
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

                log("[数据库韧性自检] 通过: GameSvr transient detector、寄售保存重试、熔断和真实 SQLite locked 重试均已验证。");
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
                GameSqlSaveResilience.ResetForValidation();
            }
        }

        private static void ValidateTransientDetector()
        {
            Require(
                GameSqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new TimeoutException("validation timeout")),
                "SQLite TimeoutException 未识别为 transient。");
            Require(
                GameSqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new InvalidOperationException("SQLite Error 5: database is locked")),
                "SQLite locked 文本未识别为 transient。");
            Require(
                GameSqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Deadlock found when trying to get lock; try restarting transaction")),
                "MySQL deadlock 文本未识别为 transient。");
            Require(
                GameSqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Lock wait timeout exceeded; try restarting transaction")),
                "MySQL lock wait timeout 文本未识别为 transient。");
            Require(
                GameSqlTransientDetector.IsTransient(DatabaseProviderKind.MySql, new InvalidOperationException("Lost connection to MySQL server during query")),
                "MySQL lost connection 文本未识别为 transient。");
            Require(
                !GameSqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, new InvalidOperationException("syntax error near FROM")),
                "普通 SQL 语法错误不应识别为 transient。");
        }

        private static void ValidateRetrySucceeds(DatabaseProviderKind provider)
        {
            var originalMaxAttempts = GameSqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = GameSqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = GameSqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = GameSqlSaveResilience.CooldownDuration;

            try
            {
                GameSqlSaveResilience.ResetForValidation();
                GameSqlSaveResilience.MaxAttempts = 3;
                GameSqlSaveResilience.RetryBaseDelayMs = 1;
                GameSqlSaveResilience.FailuresBeforeCooldown = 50;
                GameSqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

                var attempts = 0;
                var result = GameSqlSaveResilience.Execute(provider, GameSqlSaveDomain.SellOff, "validation-retry", () =>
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
                GameSqlSaveResilience.MaxAttempts = originalMaxAttempts;
                GameSqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                GameSqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                GameSqlSaveResilience.CooldownDuration = originalCooldownDuration;
                GameSqlSaveResilience.ResetForValidation();
            }
        }

        private static void ValidateCircuitOpen(DatabaseProviderKind provider)
        {
            var originalMaxAttempts = GameSqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = GameSqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = GameSqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = GameSqlSaveResilience.CooldownDuration;

            try
            {
                GameSqlSaveResilience.ResetForValidation();
                GameSqlSaveResilience.MaxAttempts = 1;
                GameSqlSaveResilience.RetryBaseDelayMs = 1;
                GameSqlSaveResilience.FailuresBeforeCooldown = 2;
                GameSqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

                for (var i = 0; i < 2; i++)
                {
                    try
                    {
                        GameSqlSaveResilience.Execute(provider, GameSqlSaveDomain.SellOff, "validation-circuit-failure", () =>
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
                    GameSqlSaveResilience.Execute(provider, GameSqlSaveDomain.SellOff, "validation-circuit-open", () =>
                    {
                        actionCalled = true;
                        return true;
                    });
                }
                catch (GameSqlSaveCircuitOpenException)
                {
                    circuitOpen = true;
                }

                Require(circuitOpen, "连续失败后未进入保存熔断。");
                Require(!actionCalled, "熔断打开后不应执行保存 action。");
            }
            finally
            {
                GameSqlSaveResilience.MaxAttempts = originalMaxAttempts;
                GameSqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                GameSqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                GameSqlSaveResilience.CooldownDuration = originalCooldownDuration;
                GameSqlSaveResilience.ResetForValidation();
            }
        }

        private static Exception CreateRetryException(DatabaseProviderKind provider)
        {
            return provider == DatabaseProviderKind.MySql
                ? new InvalidOperationException("Lost connection to MySQL server during query")
                : new TimeoutException("validation timeout");
        }

        private static void ValidateSqliteLockRetry(string connectionString)
        {
            var originalMaxAttempts = GameSqlSaveResilience.MaxAttempts;
            var originalRetryBaseDelayMs = GameSqlSaveResilience.RetryBaseDelayMs;
            var originalFailuresBeforeCooldown = GameSqlSaveResilience.FailuresBeforeCooldown;
            var originalCooldownDuration = GameSqlSaveResilience.CooldownDuration;

            try
            {
                GameSqlSaveResilience.ResetForValidation();
                GameSqlSaveResilience.MaxAttempts = 3;
                GameSqlSaveResilience.RetryBaseDelayMs = 50;
                GameSqlSaveResilience.FailuresBeforeCooldown = 50;
                GameSqlSaveResilience.CooldownDuration = TimeSpan.FromSeconds(30);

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
                        GameDatabaseCommandUtil.ExecuteNonQuery(lockCommand);
                    }

                    var attempts = 0;
                    GameSqlSaveResilience.Execute(DatabaseProviderKind.Sqlite, GameSqlSaveDomain.SellOff, "validation-sqlite-locked", () =>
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
                            GameDatabaseCommandUtil.AddParameter(insertCommand, "@value", "after-lock");
                            GameDatabaseCommandUtil.ExecuteNonQuery(insertCommand);
                        }
                        catch (Exception ex) when (!lockReleased && GameSqlTransientDetector.IsTransient(DatabaseProviderKind.Sqlite, ex))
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
                GameSqlSaveResilience.MaxAttempts = originalMaxAttempts;
                GameSqlSaveResilience.RetryBaseDelayMs = originalRetryBaseDelayMs;
                GameSqlSaveResilience.FailuresBeforeCooldown = originalFailuresBeforeCooldown;
                GameSqlSaveResilience.CooldownDuration = originalCooldownDuration;
                GameSqlSaveResilience.ResetForValidation();
            }
        }

        private static int ReadCount(string connectionString, string value)
        {
            using var connection = new SqliteConnection(connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM retry_validation WHERE value=@value;";
            GameDatabaseCommandUtil.AddParameter(command, "@value", value);
            return Convert.ToInt32(GameDatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture);
        }

        private static void ExecuteNonQuery(SqliteConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            GameDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static TemporarySqliteDatabase CreateTemporarySqliteDatabase(string tempDirectory)
        {
            var root = string.IsNullOrWhiteSpace(tempDirectory)
                ? Path.Combine(Path.GetTempPath(), "LyoMir2DbVerify")
                : Path.GetFullPath(tempDirectory);
            Directory.CreateDirectory(root);

            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var token = Guid.NewGuid().ToString("N").Substring(0, 8);
            var filePath = Path.Combine(root, "lyomir2_game_db_resilience_" + stamp + "_" + token + ".db");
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
