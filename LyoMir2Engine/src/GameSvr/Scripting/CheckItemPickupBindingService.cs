using System.Globalization;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal static class CheckItemPickupBindingService
    {
        internal const int BindDurationHours = 48;

        private const string TimedCharacterBindPrefix = "CheckItem48h";
        private const char TimedCharacterBindSeparator = '|';

        public static bool ShouldBindOnPickup(GoodItem stdItem)
        {
            return stdItem != null
                && EnvirRuntimeDataService.GetCheckItemFlag(
                    EnvirRuntimeDataService.CheckItemBind48HourFlagIndex,
                    stdItem.Name);
        }

        public static bool ApplyPickupBinding(
            TPlayObject player,
            TUserItem userItem,
            GoodItem stdItem,
            DateTimeOffset? now = null,
            bool persistent = true)
        {
            return ApplyPickupBinding(player?.m_sCharName, userItem, stdItem, now, persistent);
        }

        internal static bool ApplyPickupBinding(
            string characterName,
            TUserItem userItem,
            GoodItem stdItem,
            DateTimeOffset? now = null,
            bool persistent = true)
        {
            if (!ShouldBindOnPickup(stdItem)
                || userItem == null
                || userItem.wIndex <= 0
                || userItem.MakeIndex <= 0)
            {
                return false;
            }

            var normalizedCharacterName = (characterName ?? string.Empty).Trim();
            if (normalizedCharacterName.Length == 0)
            {
                return false;
            }

            var expiresAt = (now ?? DateTimeOffset.UtcNow).ToUniversalTime().AddHours(BindDurationHours);
            var bindName = EncodeTimedCharacterBindName(normalizedCharacterName, expiresAt);

            M2Share.g_ItemBindCharName ??= new List<TItemBind>();
            HUtil32.EnterCriticalSection(M2Share.g_ItemBindCharName);
            try
            {
                for (var i = M2Share.g_ItemBindCharName.Count - 1; i >= 0; i--)
                {
                    var existing = M2Share.g_ItemBindCharName[i];
                    if (existing.nItemIdx != userItem.wIndex || existing.nMakeIdex != userItem.MakeIndex)
                    {
                        continue;
                    }

                    if (TryDecodeTimedCharacterBindName(existing.sBindName, out _, out _))
                    {
                        M2Share.g_ItemBindCharName.RemoveAt(i);
                        continue;
                    }

                    return false;
                }

                M2Share.g_ItemBindCharName.Insert(0, new TItemBind
                {
                    nItemIdx = userItem.wIndex,
                    nMakeIdex = userItem.MakeIndex,
                    sBindName = bindName
                });
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.g_ItemBindCharName);
            }

            return !persistent || M2Share.SaveItemBindCharName();
        }

        public static bool IsCharacterBindingAllowed(
            string storedBindName,
            string characterName,
            DateTimeOffset? now,
            out bool expired)
        {
            expired = false;
            var currentCharacter = (characterName ?? string.Empty).Trim();
            if (currentCharacter.Length == 0)
            {
                return false;
            }

            if (!TryDecodeTimedCharacterBindName(storedBindName, out var boundCharacter, out var expiresAt))
            {
                return string.Equals((storedBindName ?? string.Empty).Trim(), currentCharacter, StringComparison.OrdinalIgnoreCase);
            }

            if ((now ?? DateTimeOffset.UtcNow).ToUniversalTime() >= expiresAt)
            {
                expired = true;
                return false;
            }

            return string.Equals(boundCharacter, currentCharacter, StringComparison.OrdinalIgnoreCase);
        }

        internal static string EncodeTimedCharacterBindName(string characterName, DateTimeOffset expiresAt)
        {
            var nameBytes = Encoding.UTF8.GetBytes((characterName ?? string.Empty).Trim());
            return TimedCharacterBindPrefix
                + TimedCharacterBindSeparator
                + Convert.ToBase64String(nameBytes)
                + TimedCharacterBindSeparator
                + expiresAt.ToUniversalTime().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        }

        internal static bool TryDecodeTimedCharacterBindName(
            string storedBindName,
            out string characterName,
            out DateTimeOffset expiresAt)
        {
            characterName = string.Empty;
            expiresAt = default;

            var value = (storedBindName ?? string.Empty).Trim();
            var parts = value.Split(TimedCharacterBindSeparator);
            if (parts.Length != 3
                || !string.Equals(parts[0], TimedCharacterBindPrefix, StringComparison.Ordinal)
                || !long.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var unixSeconds))
            {
                return false;
            }

            try
            {
                var bytes = Convert.FromBase64String(parts[1]);
                characterName = Encoding.UTF8.GetString(bytes).Trim();
                expiresAt = DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
                return characterName.Length > 0;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
