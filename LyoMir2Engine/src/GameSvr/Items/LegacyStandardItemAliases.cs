using System;
using System.Collections.Generic;

namespace GameSvr
{
    /// <summary>
    /// 本项目旧 txt/C# 过渡脚本中仍存在的少量旧物品名别名。
    /// 这里只维护已能在当前基础库中唯一落到同一语义物品的显式映射，不做泛化模糊匹配。
    /// </summary>
    public static class LegacyStandardItemAliases
    {
        private static readonly IReadOnlyDictionary<string, string> AliasToCanonical =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["沃玛的号角"] = "沃玛号角",
                ["灰色药粉"] = "灰色药粉(少量)",
                ["黄色药粉"] = "黄色药粉(少量)",
                ["SolidBronzeAxe"] = "青铜斧",
                ["旧布鞋"] = "布鞋",
                ["青铜束带"] = "青铜腰带",
                ["琥珀吊坠"] = "琥珀项链",
                ["蓝翡翠挂坠"] = "蓝翡翠项链",
                ["幽灵吊坠"] = "幽灵项链",
                ["凤凰珍珠"] = "凤凰明珠",
                ["坚韧手套"] = "坚固手套",
                ["道德之戒"] = "道德戒指",
                ["黑檀神镯"] = "黑檀手镯",
                ["道士神镯"] = "道士手镯",
                ["魔法神镯"] = "魔法手镯",
                ["血匕"] = "火血匕"
            };

        public static bool TryGetCanonicalName(string itemName, out string canonicalName)
        {
            canonicalName = string.Empty;
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            return AliasToCanonical.TryGetValue(itemName.Trim(), out canonicalName);
        }
    }
}
