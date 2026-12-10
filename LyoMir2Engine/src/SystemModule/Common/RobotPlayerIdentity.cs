using System;
using System.Globalization;
using System.Text;

namespace SystemModule.Common
{
    public static class RobotPlayerIdentity
    {
        public const string PlaceholderAccountName = "假人";
        public const int GeneratedAccountLength = 10;

        public static string ResolveAccountName(string characterName, string preferredAccount = null)
        {
            var account = (preferredAccount ?? string.Empty).Trim();
            if (account.Length > 0
                && !string.Equals(account, PlaceholderAccountName, StringComparison.OrdinalIgnoreCase))
            {
                return account;
            }

            return "rb" + ComputeStableHash(characterName).ToString("x8", CultureInfo.InvariantCulture);
        }

        public static int ResolveSessionId(string characterName, int preferredSessionId = 0)
        {
            if (preferredSessionId >= 2)
            {
                return preferredSessionId;
            }

            var value = (int)(ComputeStableHash(characterName) & 0x7FFFFFFF);
            return value < 2 ? value + 2 : value;
        }

        public static bool IsGeneratedRobotIdentity(string characterName, string account, int sessionId)
        {
            return !string.IsNullOrWhiteSpace(characterName)
                && string.Equals(
                    ResolveAccountName(characterName),
                    (account ?? string.Empty).Trim(),
                    StringComparison.OrdinalIgnoreCase)
                && sessionId == ResolveSessionId(characterName);
        }

        private static uint ComputeStableHash(string value)
        {
            const uint offset = 2166136261;
            const uint prime = 16777619;
            var normalized = string.IsNullOrWhiteSpace(value)
                ? "robot"
                : value.Trim().ToUpperInvariant();
            var hash = offset;
            foreach (var b in Encoding.UTF8.GetBytes(normalized))
            {
                hash ^= b;
                hash *= prime;
            }

            return hash;
        }
    }
}
