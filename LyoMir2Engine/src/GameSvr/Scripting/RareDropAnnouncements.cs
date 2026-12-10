using System.Globalization;
using System.Text;
using SystemModule;

namespace GameSvr.Scripting
{
    internal static class RareDropAnnouncements
    {
        private static readonly SystemModule.Common.BoundedSerialExecutor IoExecutor = new SystemModule.Common.BoundedSerialExecutor(128);
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        private static bool _logWriteErrorLogged;

        internal static Action<string> BroadcastOverride { get; set; }

        internal static string LogDirectoryOverride { get; set; }

        public static DropAttemptContext CreateDropContext(TBaseObject dropper, TBaseObject owner, GoodItem item)
        {
            var itemName = item?.Name ?? string.Empty;
            var monster = dropper != null && dropper.m_btRaceServer != Grobal2.RC_PLAYOBJECT
                ? dropper
                : null;
            var player = owner as TPlayObject ?? dropper as TPlayObject;
            var source = monster != null
                ? "monster:" + (monster.m_sCharName ?? string.Empty) + "/" + itemName
                : player != null
                    ? "player:" + (player.m_sCharName ?? string.Empty) + "/" + itemName
                    : "drop:" + itemName;

            return new DropAttemptContext(source, player, monster);
        }

        public static void Notify(TUserItem userItem, GoodItem item, DropAttemptContext context)
        {
            if (userItem == null || item == null || context == null || !ShouldNotify(item))
            {
                return;
            }

            TryBroadcast(userItem, item, context);
            TryLog(userItem, item, context);
        }

        private static bool ShouldNotify(GoodItem item)
        {
            return item != null
                && (item.GlobalDropNotify || EnvirRuntimeDataService.IsHintItem(item.Name));
        }

        private static void TryBroadcast(TUserItem userItem, GoodItem item, DropAttemptContext context)
        {
            try
            {
                var message = BuildBroadcastMessage(userItem, item, context);
                if (string.IsNullOrWhiteSpace(message))
                {
                    return;
                }

                var sink = BroadcastOverride;
                if (sink != null)
                {
                    sink(message);
                    return;
                }

                M2Share.UserEngine?.SendBroadCastMsg(message, MsgType.System);
            }
            catch
            {
                // 公告失败不能影响掉落主流程。
            }
        }

        private static string BuildBroadcastMessage(TUserItem userItem, GoodItem item, DropAttemptContext context)
        {
            var itemName = item?.Name ?? string.Empty;
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return string.Empty;
            }

            var source = context?.Source ?? string.Empty;
            var playerName = context?.Player?.m_sCharName ?? string.Empty;
            var monsterName = context?.Monster?.m_sCharName ?? string.Empty;

            if (source.StartsWith("monster:", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(monsterName))
            {
                return monsterName + " 掉落 " + itemName + ".";
            }

            if (source.StartsWith("player:", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(playerName))
            {
                return playerName + " 掉落 " + itemName + ".";
            }

            if (!string.IsNullOrWhiteSpace(playerName))
            {
                return playerName + " 获得 " + itemName + ".";
            }

            if (!string.IsNullOrWhiteSpace(monsterName))
            {
                return monsterName + " 掉落 " + itemName + ".";
            }

            return itemName + " 已掉落.";
        }

        private static void TryLog(TUserItem userItem, GoodItem item, DropAttemptContext context)
        {
            try
            {
                var dir = ResolveLogDirectory();
                Directory.CreateDirectory(dir);

                var filePath = Path.Combine(dir, "rare-drops-" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log");
                var actor = context.Monster ?? (TBaseObject)context.Player;
                var line =
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "\t" +
                    "source=" + Escape(context.Source) + "\t" +
                    "key=" + Escape(context.DropTableKey) + "\t" +
                    "player=" + Escape(context.Player?.m_sCharName) + "\t" +
                    "monster=" + Escape(context.Monster?.m_sCharName) + "\t" +
                    "map=" + Escape(actor?.m_sMapName) + "\t" +
                    "x=" + (actor?.m_nCurrX ?? 0).ToString(CultureInfo.InvariantCulture) + "\t" +
                    "y=" + (actor?.m_nCurrY ?? 0).ToString(CultureInfo.InvariantCulture) + "\t" +
                    "item=" + Escape(item.Name) + "\t" +
                    "itemIndex=" + userItem.wIndex.ToString(CultureInfo.InvariantCulture) + "\t" +
                    "uid=" + userItem.MakeIndex.ToString(CultureInfo.InvariantCulture);

                IoExecutor.Execute(() =>
                {
                    File.AppendAllText(filePath, line + Environment.NewLine, Utf8NoBom);
                });
            }
            catch (Exception ex)
            {
                if (_logWriteErrorLogged)
                {
                    return;
                }

                _logWriteErrorLogged = true;
                M2Share.ErrorMessage("[Drops] 稀有掉落日志写入失败: " + ex.Message);
            }
        }

        private static string ResolveLogDirectory()
        {
            return string.IsNullOrWhiteSpace(LogDirectoryOverride)
                ? Path.Combine(AppContext.BaseDirectory, "Logs", "Drops")
                : Path.GetFullPath(LogDirectoryOverride);
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty)
                .Replace("\t", " ", StringComparison.Ordinal)
                .Replace("\r", " ", StringComparison.Ordinal)
                .Replace("\n", " ", StringComparison.Ordinal);
        }
    }
}
