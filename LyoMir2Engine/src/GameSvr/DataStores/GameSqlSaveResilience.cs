using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using SystemModule.Common;

namespace GameSvr
{
    internal enum GameSqlSaveDomain
    {
        SellOff = 1
    }

    internal sealed class GameSqlSaveCircuitOpenException : Exception
    {
        public GameSqlSaveCircuitOpenException(GameSqlSaveDomain domain, int remainingSeconds)
            : base($"数据库保存熔断中，domain={domain}，remainingSeconds={remainingSeconds}")
        {
            Domain = domain;
            RemainingSeconds = remainingSeconds;
        }

        public GameSqlSaveDomain Domain { get; }

        public int RemainingSeconds { get; }
    }

    internal sealed class GameSqlSaveDomainFailureState
    {
        public int ConsecutiveFailures;

        public DateTime LastFailureUtc;

        public DateTime LastSuccessUtc;

        public DateTime CooldownUntilUtc;

        public string LastError;

        public DatabaseProviderKind LastProvider;

        public bool CircuitOpenLogged;
    }

    internal static class GameSqlSaveResilience
    {
        private static readonly ConcurrentDictionary<GameSqlSaveDomain, GameSqlSaveDomainFailureState> States = new();

        public static int MaxAttempts { get; set; } = 3;

        public static int RetryBaseDelayMs { get; set; } = 150;

        public static int FailuresBeforeCooldown { get; set; } = 5;

        public static TimeSpan CooldownDuration { get; set; } = TimeSpan.FromSeconds(30);

        internal static void ResetForValidation()
        {
            States.Clear();
        }

        public static T Execute<T>(
            DatabaseProviderKind provider,
            GameSqlSaveDomain domain,
            string operation,
            Func<T> action)
        {
            if (action == null)
            {
                throw new ArgumentNullException(nameof(action));
            }

            ThrowIfCircuitOpen(provider, domain, operation);

            var attempts = Math.Max(1, MaxAttempts);
            var stopwatch = Stopwatch.StartNew();
            for (var attempt = 1; attempt <= attempts; attempt++)
            {
                try
                {
                    var result = action();
                    ReportSuccess(provider, domain);
                    return result;
                }
                catch (Exception ex) when (attempt < attempts && GameSqlTransientDetector.IsTransient(provider, ex))
                {
                    var delayMs = GetRetryDelayMs(attempt);
                    M2Share.LogStructured(
                        StructuredLogSeverity.Warning,
                        "Database.Save",
                        "Save.RetryScheduled",
                        NormalizeException(ex),
                        new StructuredLogFields(
                            StructuredLogField.Text("provider", provider.ToString()),
                            StructuredLogField.Text("domain", domain.ToString()),
                            StructuredLogField.Text("operation", operation),
                            StructuredLogField.Integer("delayMs", delayMs),
                            StructuredLogField.Integer("nextAttempt", attempt + 1),
                            StructuredLogField.Integer("maxAttempts", attempts)));
                    Thread.Sleep(delayMs);
                }
                catch (Exception ex)
                {
                    var transient = GameSqlTransientDetector.IsTransient(provider, ex);
                    ReportFailure(provider, domain, ex, operation, transient, attempt, stopwatch.ElapsedMilliseconds);
                    throw;
                }
            }

            throw new InvalidOperationException("保存重试流程异常结束。");
        }

        public static void Execute(
            DatabaseProviderKind provider,
            GameSqlSaveDomain domain,
            string operation,
            Action action)
        {
            Execute(provider, domain, operation, () =>
            {
                action();
                return true;
            });
        }

        private static void ThrowIfCircuitOpen(DatabaseProviderKind provider, GameSqlSaveDomain domain, string operation)
        {
            var state = States.GetOrAdd(domain, _ => new GameSqlSaveDomainFailureState());
            var now = DateTime.UtcNow;
            var logCircuitOpen = false;
            int remainingSeconds;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state, 15, "GameSvr/DataStores/GameSqlSaveResilience.cs :: state"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (state.CooldownUntilUtc <= now)
                    {
                        return;
                    }

                    remainingSeconds = Math.Max(0, (int)Math.Ceiling((state.CooldownUntilUtc - now).TotalSeconds));
                    if (!state.CircuitOpenLogged)
                    {
                        state.CircuitOpenLogged = true;
                        logCircuitOpen = true;
                    }
                }
            }

            if (logCircuitOpen)
            {
                M2Share.LogStructured(
                    StructuredLogSeverity.Warning,
                    "Database.Save",
                    "Save.CircuitRejected",
                    "数据库保存熔断中，本次操作已跳过。",
                    new StructuredLogFields(
                        StructuredLogField.Text("provider", provider.ToString()),
                        StructuredLogField.Text("domain", domain.ToString()),
                        StructuredLogField.Text("operation", operation),
                        StructuredLogField.Integer("remainingSeconds", remainingSeconds)));
            }

            throw new GameSqlSaveCircuitOpenException(domain, remainingSeconds);
        }

        private static void ReportSuccess(DatabaseProviderKind provider, GameSqlSaveDomain domain)
        {
            var state = States.GetOrAdd(domain, _ => new GameSqlSaveDomainFailureState());
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state, 15, "GameSvr/DataStores/GameSqlSaveResilience.cs :: state"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.ConsecutiveFailures = 0;
                    state.LastSuccessUtc = DateTime.UtcNow;
                    state.CooldownUntilUtc = DateTime.MinValue;
                    state.LastError = null;
                    state.LastProvider = provider;
                    state.CircuitOpenLogged = false;
                }
            }
        }

        private static void ReportFailure(
            DatabaseProviderKind provider,
            GameSqlSaveDomain domain,
            Exception exception,
            string operation,
            bool transient,
            int attempts,
            long durationMs)
        {
            var state = States.GetOrAdd(domain, _ => new GameSqlSaveDomainFailureState());
            int consecutiveFailures;
            bool cooldownStarted = false;
            var threshold = Math.Max(1, FailuresBeforeCooldown);
            var cooldown = CooldownDuration < TimeSpan.Zero ? TimeSpan.Zero : CooldownDuration;

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state, 15, "GameSvr/DataStores/GameSqlSaveResilience.cs :: state"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.ConsecutiveFailures++;
                    state.LastFailureUtc = DateTime.UtcNow;
                    state.LastProvider = provider;
                    state.LastError = NormalizeException(exception);
                    consecutiveFailures = state.ConsecutiveFailures;

                    if (cooldown > TimeSpan.Zero && consecutiveFailures >= threshold)
                    {
                        state.CooldownUntilUtc = DateTime.UtcNow.Add(cooldown);
                        state.CircuitOpenLogged = false;
                        cooldownStarted = consecutiveFailures == threshold;
                    }
                }
            }

            M2Share.LogStructured(
                StructuredLogSeverity.Error,
                "Database.Save",
                "Save.Failed",
                NormalizeException(exception),
                new StructuredLogFields(
                    StructuredLogField.Text("provider", provider.ToString()),
                    StructuredLogField.Text("domain", domain.ToString()),
                    StructuredLogField.Text("operation", operation),
                    StructuredLogField.Boolean("transient", transient),
                    StructuredLogField.Integer("attempts", attempts),
                    StructuredLogField.Integer("durationMs", durationMs)));

            if (cooldownStarted)
            {
                M2Share.LogStructured(
                    StructuredLogSeverity.Error,
                    "Database.Save",
                    "Save.CircuitOpened",
                    "连续保存失败达到阈值，熔断已打开。",
                    new StructuredLogFields(
                        StructuredLogField.Text("provider", provider.ToString()),
                        StructuredLogField.Text("domain", domain.ToString()),
                        StructuredLogField.Text("operation", operation),
                        StructuredLogField.Integer("failureThreshold", threshold),
                        StructuredLogField.Integer("consecutiveFailures", consecutiveFailures),
                        StructuredLogField.Integer("cooldownSeconds", (long)Math.Ceiling(cooldown.TotalSeconds))));
            }
        }

        private static int GetRetryDelayMs(int previousAttempt)
        {
            var baseDelay = Math.Max(1, RetryBaseDelayMs);
            var multiplier = 1 << Math.Min(previousAttempt - 1, 4);
            return Math.Min(2000, baseDelay * multiplier);
        }

        private static string NormalizeException(Exception exception)
        {
            if (exception == null)
            {
                return string.Empty;
            }

            var text = $"{exception.GetType().Name}: {exception.Message}";
            text = text.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            while (text.Contains("  ", StringComparison.Ordinal))
            {
                text = text.Replace("  ", " ", StringComparison.Ordinal);
            }

            return text.Length > 600 ? text.Substring(0, 600) + "..." : text;
        }
    }
}
