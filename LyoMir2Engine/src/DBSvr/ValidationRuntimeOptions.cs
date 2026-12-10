using System;
using System.IO;
using System.Linq;
using SystemModule.Common;

namespace DBSvr
{
    public static class ValidationRuntimeOptions
    {
        private static int _validationMySqlHoldSaveConnections;
        private static string _validationLoginSessionAccount;
        private static int _validationLoginSessionId;
        private static string _validationLoginSessionIpAddress;

        public static void ApplySqlOptions(string[] args)
        {
            if (args == null)
            {
                return;
            }

            var maxAttempts = GetOptionNullableInt(args, "--validation-sql-save-max-attempts");
            if (maxAttempts.HasValue)
            {
                SqlSaveResilience.MaxAttempts = Math.Max(1, maxAttempts.Value);
            }

            var retryBaseDelayMs = GetOptionNullableInt(args, "--validation-sql-save-retry-base-delay-ms");
            if (retryBaseDelayMs.HasValue)
            {
                SqlSaveResilience.RetryBaseDelayMs = Math.Max(1, retryBaseDelayMs.Value);
            }

            var failuresBeforeCooldown = GetOptionNullableInt(args, "--validation-sql-save-failures-before-cooldown");
            if (failuresBeforeCooldown.HasValue)
            {
                SqlSaveResilience.FailuresBeforeCooldown = Math.Max(1, failuresBeforeCooldown.Value);
            }

            var sqliteBusyTimeoutMs = GetOptionNullableInt(args, "--validation-sqlite-busy-timeout-ms");
            if (sqliteBusyTimeoutMs.HasValue)
            {
                SqliteDbUtil.BusyTimeoutOverrideMsForValidation = Math.Max(1, sqliteBusyTimeoutMs.Value);
            }

            var mySqlLockWaitTimeoutSeconds = GetOptionNullableInt(args, "--validation-mysql-lock-wait-timeout-seconds");
            if (mySqlLockWaitTimeoutSeconds.HasValue)
            {
                MySqlPlayDataService.LockWaitTimeoutSecondsOverrideForValidation = Math.Max(1, mySqlLockWaitTimeoutSeconds.Value);
            }

            var mySqlHoldSaveConnections = GetOptionNullableInt(args, "--validation-mysql-hold-save-connections");
            if (mySqlHoldSaveConnections.HasValue)
            {
                _validationMySqlHoldSaveConnections = Math.Max(1, mySqlHoldSaveConnections.Value);
                AppDomain.CurrentDomain.ProcessExit += (_, _) => MySqlPlayDataService.ReleaseSaveConnectionsForValidation();
            }

            var mySqlSaveConnectionReadyFile = GetOptionValue(args, "--validation-mysql-save-connection-ready-file");
            var mySqlSaveConnectionReleaseFile = GetOptionValue(args, "--validation-mysql-save-connection-release-file");
            if (!string.IsNullOrWhiteSpace(mySqlSaveConnectionReadyFile) &&
                !string.IsNullOrWhiteSpace(mySqlSaveConnectionReleaseFile))
            {
                MySqlPlayDataService.SaveConnectionReadyFileForValidation = Path.GetFullPath(mySqlSaveConnectionReadyFile);
                MySqlPlayDataService.SaveConnectionReleaseFileForValidation = Path.GetFullPath(mySqlSaveConnectionReleaseFile);
            }

            var saveBeginReadyFile = GetOptionValue(args, "--validation-save-begin-ready-file");
            var saveBeginReleaseFile = GetOptionValue(args, "--validation-save-begin-release-file");
            if (!string.IsNullOrWhiteSpace(saveBeginReadyFile) &&
                !string.IsNullOrWhiteSpace(saveBeginReleaseFile))
            {
                HumDataService.SaveBeginReadyFileForValidation = Path.GetFullPath(saveBeginReadyFile);
                HumDataService.SaveBeginReleaseFileForValidation = Path.GetFullPath(saveBeginReleaseFile);
            }

            var validationSessionAccount = GetOptionValue(args, "--validation-login-session-account");
            var validationSessionId = GetOptionNullableInt(args, "--validation-login-session-id");
            if (!string.IsNullOrWhiteSpace(validationSessionAccount) && validationSessionId.HasValue)
            {
                _validationLoginSessionAccount = validationSessionAccount;
                _validationLoginSessionId = Math.Max(1, validationSessionId.Value);
                _validationLoginSessionIpAddress = GetOptionValue(args, "--validation-login-session-ip") ?? "127.0.0.1";
            }
        }

        public static void ApplyPendingSaveDrainPolicy(string[] args, Action<string> log)
        {
            var timeoutMs = GetOptionNullableInt(args, "--pending-save-drain-timeout-ms")
                ?? GetOptionNullableInt(args, "--shutdown-drain-timeout-ms");
            if (timeoutMs.HasValue)
            {
                PendingSaveDrainPolicy.TrySetProcessTimeout(TimeSpan.FromMilliseconds(Math.Max(1, timeoutMs.Value)), log);
                return;
            }

            var timeoutSeconds = GetOptionNullableInt(args, "--pending-save-drain-timeout-seconds")
                ?? GetOptionNullableInt(args, "--shutdown-drain-timeout-seconds");
            if (timeoutSeconds.HasValue)
            {
                PendingSaveDrainPolicy.TrySetProcessTimeout(TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds.Value)), log);
            }
        }

        public static void ApplyLoginSession(LoginSvrService loginSvrService)
        {
            if (loginSvrService == null ||
                string.IsNullOrWhiteSpace(_validationLoginSessionAccount) ||
                _validationLoginSessionId <= 0)
            {
                return;
            }

            loginSvrService.AddSessionForValidation(
                _validationLoginSessionAccount,
                _validationLoginSessionId,
                string.IsNullOrWhiteSpace(_validationLoginSessionIpAddress) ? "127.0.0.1" : _validationLoginSessionIpAddress);
        }

        public static void StartSqlBackgroundOptions()
        {
            if (_validationMySqlHoldSaveConnections > 0 &&
                DatabaseConfig.ParseProvider(DBShare.DbType) == DatabaseProviderKind.MySql)
            {
                MySqlPlayDataService.HoldSaveConnectionsForValidation(_validationMySqlHoldSaveConnections);
            }
        }

        private static string GetOptionValue(string[] args, params string[] names)
        {
            if (args == null || names == null || names.Length == 0)
            {
                return null;
            }

            for (var i = 0; i < args.Length; i++)
            {
                foreach (var name in names)
                {
                    if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    {
                        return i + 1 < args.Length ? args[i + 1] : null;
                    }

                    var prefix = name + "=";
                    if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        return args[i].Substring(prefix.Length);
                    }
                }
            }

            return null;
        }

        private static int? GetOptionNullableInt(string[] args, string name)
        {
            var value = GetOptionValue(args, name);
            return int.TryParse(value, out var parsed) && parsed >= 0 ? parsed : null;
        }
    }
}
