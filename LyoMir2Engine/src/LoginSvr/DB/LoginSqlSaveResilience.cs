using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using SystemModule.Common;

namespace LoginSvr
{
    internal enum LoginSqlSaveDomain
    {
        Account = 1
    }

    internal enum LoginSqlSaveCircuitState
    {
        Closed = 0,
        Open = 1,
        HalfOpen = 2
    }

    internal sealed class LoginSqlSaveCircuitOpenException : Exception
    {
        public LoginSqlSaveCircuitOpenException(LoginSqlSaveDomain domain, int remainingSeconds)
            : base($"数据库保存熔断中，domain={domain}，remainingSeconds={remainingSeconds}")
        {
            Domain = domain;
            RemainingSeconds = remainingSeconds;
        }

        public LoginSqlSaveDomain Domain { get; }
        public int RemainingSeconds { get; }
    }

    internal sealed class LoginSqlSaveDomainFailureState
    {
        public int ConsecutiveTransientFailures;
        public DateTime LastFailureUtc;
        public DateTime LastSuccessUtc;
        public DateTime CooldownUntilUtc;
        public string LastError;
        public DatabaseProviderKind LastProvider;
        public LoginSqlSaveCircuitState CircuitState;
        public bool HalfOpenProbeInFlight;
        public bool CircuitOpenLogged;
    }

    internal readonly struct LoginSqlSaveResilienceMetrics
    {
        public LoginSqlSaveResilienceMetrics(long retryAttempts, long retryDelayTotalMs, long circuitOpened,
            long circuitRejected, long halfOpenProbes, long halfOpenRecovered, long quarantined,
            DatabaseSaveQuarantineMetrics quarantine)
        {
            RetryAttempts = retryAttempts;
            RetryDelayTotalMs = retryDelayTotalMs;
            CircuitOpened = circuitOpened;
            CircuitRejected = circuitRejected;
            HalfOpenProbes = halfOpenProbes;
            HalfOpenRecovered = halfOpenRecovered;
            Quarantined = quarantined;
            Quarantine = quarantine;
        }

        public long RetryAttempts { get; }
        public long RetryDelayTotalMs { get; }
        public long CircuitOpened { get; }
        public long CircuitRejected { get; }
        public long HalfOpenProbes { get; }
        public long HalfOpenRecovered { get; }
        public long Quarantined { get; }
        public DatabaseSaveQuarantineMetrics Quarantine { get; }
    }

    internal static class LoginSqlSaveResilience
    {
        private const int QuarantineCapacity = 256;
        private static readonly ConcurrentDictionary<LoginSqlSaveDomain, LoginSqlSaveDomainFailureState> States = new();
        private static readonly DatabaseSaveQuarantineQueue Quarantine = new(QuarantineCapacity);
        private static long _retryAttempts;
        private static long _retryDelayTotalMs;
        private static long _circuitOpened;
        private static long _circuitRejected;
        private static long _halfOpenProbes;
        private static long _halfOpenRecovered;
        private static long _quarantined;

        public static int MaxAttempts { get; set; } = 3;
        public static int RetryBaseDelayMs { get; set; } = 150;
        public static int FailuresBeforeCooldown { get; set; } = 5;
        public static TimeSpan CooldownDuration { get; set; } = TimeSpan.FromSeconds(30);
        internal static Func<DateTime> UtcNowForValidation { get; set; } = () => DateTime.UtcNow;
        internal static Action<int> DelayForValidation { get; set; } = Thread.Sleep;

        internal static LoginSqlSaveResilienceMetrics GetMetricsForValidation() => new(
            Interlocked.Read(ref _retryAttempts), Interlocked.Read(ref _retryDelayTotalMs),
            Interlocked.Read(ref _circuitOpened), Interlocked.Read(ref _circuitRejected),
            Interlocked.Read(ref _halfOpenProbes), Interlocked.Read(ref _halfOpenRecovered),
            Interlocked.Read(ref _quarantined), Quarantine.GetMetrics());

        internal static System.Collections.Generic.IReadOnlyList<DatabaseSaveQuarantineEntry> GetQuarantineForValidation() => Quarantine.Snapshot();

        internal static void ResetForValidation()
        {
            States.Clear();
            Quarantine.Reset();
            Interlocked.Exchange(ref _retryAttempts, 0);
            Interlocked.Exchange(ref _retryDelayTotalMs, 0);
            Interlocked.Exchange(ref _circuitOpened, 0);
            Interlocked.Exchange(ref _circuitRejected, 0);
            Interlocked.Exchange(ref _halfOpenProbes, 0);
            Interlocked.Exchange(ref _halfOpenRecovered, 0);
            Interlocked.Exchange(ref _quarantined, 0);
            UtcNowForValidation = () => DateTime.UtcNow;
            DelayForValidation = Thread.Sleep;
        }

        public static T Execute<T>(DatabaseProviderKind provider, LoginSqlSaveDomain domain, string operation, Func<T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            var halfOpenProbe = EnterCircuit(provider, domain, operation);
            var attempts = Math.Max(1, MaxAttempts);
            var stopwatch = Stopwatch.StartNew();

            for (var attempt = 1; attempt <= attempts; attempt++)
            {
                try
                {
                    var result = action();
                    ReportSuccess(provider, domain, halfOpenProbe);
                    return result;
                }
                catch (Exception ex) when (attempt < attempts && LoginSqlTransientDetector.IsTransient(provider, ex))
                {
                    var delayMs = GetRetryDelayMs(attempt);
                    Interlocked.Increment(ref _retryAttempts);
                    Interlocked.Add(ref _retryDelayTotalMs, delayMs);
                    LogQueue.Instance.EnqueueStructured(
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
                    DelayForValidation(delayMs);
                }
                catch (Exception ex)
                {
                    var transient = LoginSqlTransientDetector.IsTransient(provider, ex);
                    ReportFailure(provider, domain, ex, operation, transient, attempt, stopwatch.ElapsedMilliseconds, halfOpenProbe);
                    throw;
                }
            }

            throw new InvalidOperationException("保存重试流程异常结束。");
        }

        public static void Execute(DatabaseProviderKind provider, LoginSqlSaveDomain domain, string operation, Action action)
        {
            Execute(provider, domain, operation, () => { action(); return true; });
        }

        private static bool EnterCircuit(DatabaseProviderKind provider, LoginSqlSaveDomain domain, string operation)
        {
            var state = States.GetOrAdd(domain, _ => new LoginSqlSaveDomainFailureState());
            var now = UtcNowForValidation();
            var shouldLog = false;
            var halfOpen = false;
            var remainingSeconds = 0;
            string circuitState = null;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state, 78, "LoginSvr/DB/LoginSqlSaveResilience.cs :: state"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (state.CircuitState == LoginSqlSaveCircuitState.Closed)
                    {
                        return false;
                    }

                    if (state.CircuitState == LoginSqlSaveCircuitState.Open && state.CooldownUntilUtc <= now)
                    {
                        state.CircuitState = LoginSqlSaveCircuitState.HalfOpen;
                        state.HalfOpenProbeInFlight = true;
                        state.CircuitOpenLogged = false;
                        Interlocked.Increment(ref _halfOpenProbes);
                        halfOpen = true;
                        shouldLog = true;
                        circuitState = LoginSqlSaveCircuitState.HalfOpen.ToString();
                    }
                    else
                    {
                        Interlocked.Increment(ref _circuitRejected);
                        remainingSeconds = state.CircuitState == LoginSqlSaveCircuitState.Open
                            ? Math.Max(0, (int)Math.Ceiling((state.CooldownUntilUtc - now).TotalSeconds)) : 0;
                        if (!state.CircuitOpenLogged)
                        {
                            state.CircuitOpenLogged = true;
                            shouldLog = true;
                            circuitState = state.CircuitState.ToString();
                        }
                    }
                }
            }

            if (shouldLog)
            {
                LogQueue.Instance.EnqueueStructured(
                    halfOpen ? StructuredLogSeverity.Information : StructuredLogSeverity.Warning,
                    "Database.Save",
                    halfOpen ? "Save.CircuitHalfOpen" : "Save.CircuitRejected",
                    halfOpen
                        ? "熔断冷却结束，开始单探针。"
                        : "数据库保存熔断中，本次操作已跳过。",
                    new StructuredLogFields(
                        StructuredLogField.Text("provider", provider.ToString()),
                        StructuredLogField.Text("domain", domain.ToString()),
                        StructuredLogField.Text("operation", operation),
                        StructuredLogField.Text("circuitState", circuitState),
                        StructuredLogField.Integer("remainingSeconds", remainingSeconds)));
            }

            if (halfOpen)
            {
                return true;
            }

            throw new LoginSqlSaveCircuitOpenException(domain, remainingSeconds);
        }

        private static void ReportSuccess(DatabaseProviderKind provider, LoginSqlSaveDomain domain, bool halfOpenProbe)
        {
            var state = States.GetOrAdd(domain, _ => new LoginSqlSaveDomainFailureState());
            var now = UtcNowForValidation();
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state, 78, "LoginSvr/DB/LoginSqlSaveResilience.cs :: state"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.ConsecutiveTransientFailures = 0;
                    state.LastSuccessUtc = now;
                    state.CooldownUntilUtc = DateTime.MinValue;
                    state.LastError = null;
                    state.LastProvider = provider;
                    state.CircuitState = LoginSqlSaveCircuitState.Closed;
                    state.HalfOpenProbeInFlight = false;
                    state.CircuitOpenLogged = false;
                }
            }
            if (halfOpenProbe)
            {
                Interlocked.Increment(ref _halfOpenRecovered);
                LogQueue.Instance.EnqueueStructured(
                    StructuredLogSeverity.Information,
                    "Database.Save",
                    "Save.CircuitRecovered",
                    "HalfOpen 探针成功，熔断已关闭。",
                    new StructuredLogFields(
                        StructuredLogField.Text("provider", provider.ToString()),
                        StructuredLogField.Text("domain", domain.ToString())));
            }
        }

        private static void ReportFailure(DatabaseProviderKind provider, LoginSqlSaveDomain domain, Exception exception,
            string operation, bool transient, int attempts, long durationMs, bool halfOpenProbe)
        {
            var state = States.GetOrAdd(domain, _ => new LoginSqlSaveDomainFailureState());
            var normalized = NormalizeException(exception);
            int consecutive;
            bool opened = false;
            var now = UtcNowForValidation();

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state, 78, "LoginSvr/DB/LoginSqlSaveResilience.cs :: state"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.LastFailureUtc = now;
                    state.LastProvider = provider;
                    state.LastError = normalized;
                    if (transient)
                    {
                        state.ConsecutiveTransientFailures = halfOpenProbe ? Math.Max(1, FailuresBeforeCooldown) : state.ConsecutiveTransientFailures + 1;
                        consecutive = state.ConsecutiveTransientFailures;
                        var cooldown = CooldownDuration < TimeSpan.Zero ? TimeSpan.Zero : CooldownDuration;
                        if ((halfOpenProbe || consecutive >= Math.Max(1, FailuresBeforeCooldown)) && cooldown > TimeSpan.Zero)
                        {
                            state.CircuitState = LoginSqlSaveCircuitState.Open;
                            state.CooldownUntilUtc = now.Add(cooldown);
                            state.HalfOpenProbeInFlight = false;
                            state.CircuitOpenLogged = false;
                            opened = true;
                        }
                    }
                    else
                    {
                        consecutive = state.ConsecutiveTransientFailures;
                        if (halfOpenProbe)
                        {
                            state.ConsecutiveTransientFailures = 0;
                            consecutive = 0;
                            state.CircuitState = LoginSqlSaveCircuitState.Closed;
                            state.CooldownUntilUtc = DateTime.MinValue;
                            state.HalfOpenProbeInFlight = false;
                            state.CircuitOpenLogged = false;
                        }
                    }
                }
            }

            if (!transient)
            {
                var entry = Quarantine.Enqueue(now, provider.ToString(), domain.ToString(), operation,
                    exception.GetType().Name, normalized);
                var metrics = Quarantine.GetMetrics();
                Interlocked.Increment(ref _quarantined);
                LogQueue.Instance.EnqueueStructured(
                    StructuredLogSeverity.Error,
                    "Database.Save",
                    "Save.Quarantined",
                    normalized,
                    new StructuredLogFields(
                        StructuredLogField.Text("provider", provider.ToString()),
                        StructuredLogField.Text("domain", domain.ToString()),
                        StructuredLogField.Text("operation", operation),
                        StructuredLogField.Integer("sequence", entry.Sequence),
                        StructuredLogField.Integer("depth", metrics.Depth),
                        StructuredLogField.Integer("evicted", metrics.Evicted)));
            }

            LogQueue.Instance.EnqueueStructured(
                StructuredLogSeverity.Error,
                "Database.Save",
                "Save.Failed",
                normalized,
                new StructuredLogFields(
                    StructuredLogField.Text("provider", provider.ToString()),
                    StructuredLogField.Text("domain", domain.ToString()),
                    StructuredLogField.Text("operation", operation),
                    StructuredLogField.Boolean("transient", transient),
                    StructuredLogField.Integer("attempts", attempts),
                    StructuredLogField.Integer("durationMs", durationMs)));
            if (opened)
            {
                Interlocked.Increment(ref _circuitOpened);
                LogQueue.Instance.EnqueueStructured(
                    StructuredLogSeverity.Error,
                    "Database.Save",
                    "Save.CircuitOpened",
                    "瞬时保存失败触发熔断。",
                    new StructuredLogFields(
                        StructuredLogField.Text("provider", provider.ToString()),
                        StructuredLogField.Text("domain", domain.ToString()),
                        StructuredLogField.Text("operation", operation),
                        StructuredLogField.Integer("consecutiveTransient", consecutive),
                        StructuredLogField.Integer(
                            "cooldownSeconds",
                            (long)Math.Ceiling(Math.Max(0, CooldownDuration.TotalSeconds)))));
            }
        }

        private static int GetRetryDelayMs(int previousAttempt)
        {
            var multiplier = 1L << Math.Min(Math.Max(0, previousAttempt - 1), 4);
            return (int)Math.Min(2000L, (long)Math.Max(1, RetryBaseDelayMs) * multiplier);
        }

        private static string NormalizeException(Exception exception)
        {
            if (exception == null) return string.Empty;
            var text = $"{exception.GetType().Name}: {exception.Message}".Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            while (text.Contains("  ", StringComparison.Ordinal)) text = text.Replace("  ", " ", StringComparison.Ordinal);
            return text.Length > 600 ? text.Substring(0, 600) + "..." : text;
        }
    }
}
