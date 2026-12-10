using System;
using System.Globalization;

namespace SystemModule.Common
{
    public static class PendingSaveDrainPolicy
    {
        public const int DefaultTimeoutSeconds = 30;
        public const int MaximumTimeoutSeconds = 3600;
        public const string TimeoutEnvironmentVariable = "LYOMIR2_PENDING_SAVE_DRAIN_TIMEOUT_SECONDS";

        public static TimeSpan? TimeoutOverrideForProcess { get; set; }

        public static TimeSpan ResolveTimeout(Action<string> log = null)
        {
            if (TimeoutOverrideForProcess.HasValue)
            {
                return NormalizeTimeout(TimeoutOverrideForProcess.Value);
            }

            var environmentValue = Environment.GetEnvironmentVariable(TimeoutEnvironmentVariable);
            if (string.IsNullOrWhiteSpace(environmentValue))
            {
                return TimeSpan.FromSeconds(DefaultTimeoutSeconds);
            }

            if (int.TryParse(environmentValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) &&
                seconds > 0)
            {
                return NormalizeTimeout(TimeSpan.FromSeconds(seconds));
            }

            log?.Invoke("[DBSave] 忽略无效停服 drain 超时环境变量 "
                + TimeoutEnvironmentVariable
                + "="
                + environmentValue
                + "，使用默认 "
                + DefaultTimeoutSeconds
                + "s。");
            return TimeSpan.FromSeconds(DefaultTimeoutSeconds);
        }

        public static bool TrySetProcessTimeout(TimeSpan timeout, Action<string> log = null)
        {
            if (timeout <= TimeSpan.Zero)
            {
                log?.Invoke("[DBSave] 忽略无效停服 drain 超时配置: " + FormatDuration(timeout));
                return false;
            }

            TimeoutOverrideForProcess = NormalizeTimeout(timeout);
            log?.Invoke("[DBSave] 停服 drain 超时策略已设置为 " + FormatDuration(TimeoutOverrideForProcess.Value) + "。");
            return true;
        }

        public static string FormatPolicyLine(string serviceName, TimeSpan timeout)
        {
            return "[DBSave] " + NormalizeServiceName(serviceName)
                + " 停服 drain 策略: timeout="
                + FormatDuration(NormalizeTimeout(timeout))
                + "，超时或明确失败时停止接入新保存请求并输出失败明细。";
        }

        public static string FormatFailureGuidance(string serviceName, TimeSpan timeout)
        {
            return "[DBSave] " + NormalizeServiceName(serviceName)
                + " 停服 drain 失败处置: timeout="
                + FormatDuration(NormalizeTimeout(timeout))
                + "；请保留本次失败明细，先排查数据库连接、锁等待、磁盘与进程状态，确认失败账号/角色已补偿或可恢复后再重启服务。";
        }

        public static string FormatDuration(TimeSpan timeout)
        {
            var normalized = NormalizeTimeout(timeout);
            if (normalized.TotalMilliseconds < 1000)
            {
                return Math.Ceiling(normalized.TotalMilliseconds).ToString(CultureInfo.InvariantCulture) + "ms";
            }

            if (Math.Abs(normalized.TotalSeconds - Math.Round(normalized.TotalSeconds)) < 0.001)
            {
                return ((int)Math.Round(normalized.TotalSeconds)).ToString(CultureInfo.InvariantCulture) + "s";
            }

            return normalized.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture) + "s";
        }

        private static TimeSpan NormalizeTimeout(TimeSpan timeout)
        {
            if (timeout <= TimeSpan.Zero)
            {
                return TimeSpan.FromSeconds(DefaultTimeoutSeconds);
            }

            var max = TimeSpan.FromSeconds(MaximumTimeoutSeconds);
            return timeout > max ? max : timeout;
        }

        private static string NormalizeServiceName(string serviceName)
        {
            return string.IsNullOrWhiteSpace(serviceName) ? "Service" : serviceName.Trim();
        }
    }
}
