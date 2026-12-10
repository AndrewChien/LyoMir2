using System;
using System.Collections.Generic;
using System.Linq;
using SystemModule.Common;

namespace GameSvr
{
    internal static class GameBasicDataSql
    {
        public static string SelectStdItems(DatabaseProviderKind provider, ISet<string> availableColumns = null)
        {
            var columns = new List<(string Column, string Alias, string DefaultExpression)>
            {
                ("Idx", "Idx", null),
                ("Name", "Name", null),
                ("StdMode", "StdMode", null),
                ("Shape", "Shape", null),
                ("Weight", "Weight", null),
                ("AniCount", "AniCount", null),
                ("Source", "Source", null),
                ("Reserved", "Reserved", null),
                ("Looks", "Looks", null),
                ("DuraMax", "DuraMax", null),
                ("AC", "AC", null),
                ("AC2", "AC2", null),
                ("MAC", "MAC", null),
                ("MAC2", "MAC2", null),
                ("DC", "DC", null),
                ("DC2", "DC2", null),
                ("MC", "MC", null),
                ("MC2", "MC2", null),
                ("SC", "SC", null),
                ("SC2", "SC2", null),
                ("Need", "Need", null),
                ("NeedLevel", "NeedLevel", null),
                ("Price", "Price", null),
                ("Stock", "Stock", "0"),
                ("HP", "HP", "0"),
                ("MP", "MP", "0"),
                ("MX", "MX", "0"),
                ("Attach", "Attach", "0"),
                ("Attach1", "Attach1", "0"),
                ("Heart", "Heart", "0"),
                ("Heart2", "Heart2", "0"),
                ("Tc", "Tc", "0"),
                ("Tc2", "Tc2", "0"),
                ("Job", "Job", "0"),
                ("Color", "Color", "0"),
                ("NH", "NH", "0"),
                ("Main", "Main", "0"),
                ("InsuranceCurrency", "InsuranceCurrency", "0"),
                ("InsuranceGold", "InsuranceGold", "0")
            };
            if (availableColumns != null)
            {
                var knownColumns = new HashSet<string>(columns.Select(column => column.Column), StringComparer.OrdinalIgnoreCase);
                foreach (var column in availableColumns
                             .Where(column => !knownColumns.Contains(column))
                             .OrderBy(column => column, StringComparer.OrdinalIgnoreCase))
                {
                    columns.Add((column, column, null));
                }
            }

            return Select(
                provider,
                "TBL_StdItems",
                columns,
                "Idx",
                availableColumns);
        }

        public static string SelectStdItemExtMeta(DatabaseProviderKind provider, ISet<string> availableColumns = null)
        {
            return Select(
                provider,
                "TBL_StdItemExtMeta",
                new (string Column, string Alias, string DefaultExpression)[]
                {
                    ("Idx", "Idx", "0"),
                    ("ReferenceItemType", "ReferenceItemType", "0"),
                    ("ReferenceRequiredType", "ReferenceRequiredType", "-1"),
                    ("ReferenceRequiredAmount", "ReferenceRequiredAmount", "0"),
                    ("RequiredClass", "RequiredClass", "0"),
                    ("RequiredGender", "RequiredGender", "0"),
                    ("BindMode", "BindMode", "0"),
                    ("UniqueMode", "UniqueMode", "0"),
                    ("RandomStatsId", "RandomStatsId", "255"),
                    ("Slots", "Slots", "0"),
                    ("StackSize", "StackSize", "1"),
                    ("ReferenceLight", "ReferenceLight", "0"),
                    ("ReferenceEffect", "ReferenceEffect", "0"),
                    ("StartItem", "StartItem", "0"),
                    ("ClassBased", "ClassBased", "0"),
                    ("LevelBased", "LevelBased", "0"),
                    ("CanMine", "CanMine", "0"),
                    ("CanFastRun", "CanFastRun", "0"),
                    ("CanAwakening", "CanAwakening", "0"),
                    ("ShowGroupPickup", "ShowGroupPickup", "0"),
                    ("GlobalDropNotify", "GlobalDropNotify", "0")
                },
                "Idx",
                availableColumns);
        }

        public static string SelectStdItemExtStats(DatabaseProviderKind provider)
        {
            return Select(
                provider,
                "TBL_StdItemExtStats",
                new (string Column, string Alias)[]
                {
                    ("Idx", "Idx"),
                    ("Stat", "Stat"),
                    ("Value", "Value")
                },
                "Idx");
        }

        public static string SelectMagics(DatabaseProviderKind provider)
        {
            return Select(
                provider,
                "TBL_Magics",
                new (string Column, string Alias)[]
                {
                    ("MagID", "MagId"),
                    ("MagName", "MagName"),
                    ("EffectType", "EffectType"),
                    ("Effect", "Effect"),
                    ("Spell", "Spell"),
                    ("Power", "Power"),
                    ("MaxPower", "MaxPower"),
                    ("Job", "Job"),
                    ("NeedL1", "NeedL1"),
                    ("NeedL2", "NeedL2"),
                    ("NeedL3", "NeedL3"),
                    ("L1Train", "L1Train"),
                    ("L2Train", "L2Train"),
                    ("L3Train", "L3Train"),
                    ("Delay", "Delay"),
                    ("DefSpell", "DefSpell"),
                    ("DefPower", "DefPower"),
                    ("DefMaxPower", "DefMaxPower"),
                    ("Descr", "Descr")
                },
                "MagID");
        }

        public static string SelectMonsters(DatabaseProviderKind provider)
        {
            return Select(
                provider,
                "TBL_Monsters",
                new (string Column, string Alias)[]
                {
                    ("Idx", "Idx"),
                    ("Name", "Name"),
                    ("Race", "Race"),
                    ("RaceImg", "RaceImg"),
                    ("Appr", "Appr"),
                    ("Lvl", "Lvl"),
                    ("Undead", "Undead"),
                    ("CoolEye", "CoolEye"),
                    ("Exp", "Exp"),
                    ("HP", "HP"),
                    ("MP", "MP"),
                    ("AC", "AC"),
                    ("MAC", "MAC"),
                    ("DC", "DC"),
                    ("DCMAX", "DCMAX"),
                    ("MC", "MC"),
                    ("SC", "SC"),
                    ("SPEED", "SPEED"),
                    ("HIT", "HIT"),
                    ("WALK_SPD", "WALK_SPD"),
                    ("WalkStep", "WalkStep"),
                    ("WalkWait", "WalkWait"),
                    ("ATTACK_SPD", "ATTACK_SPD")
                },
                "Idx");
        }

        public static string SelectGoldSales(DatabaseProviderKind provider, ISet<string> availableColumns = null)
        {
            return Select(
                provider,
                "TBL_GOLDSALES",
                new (string Column, string Alias, string DefaultExpression)[]
                {
                    ("DealCharName", "DealCharName", null),
                    ("BuyCharName", "BuyCharName", null),
                    ("SellDateTime", "SellDateTime", null),
                    ("State", "State", null),
                    ("SellGold", "SellGold", null),
                    ("MoneyType", "MoneyType", "0"),
                    ("UseItems", "UseItems", null)
                },
                "SellDateTime",
                availableColumns);
        }

        private static string Select(
            DatabaseProviderKind provider,
            string tableName,
            IReadOnlyList<(string Column, string Alias)> columns,
            string orderByColumn)
        {
            var columnSql = string.Join(", ", columns.Select(column => Column(provider, column.Column, column.Alias)));
            return "SELECT " + columnSql + " FROM " + Quote(provider, tableName) + " ORDER BY " + Quote(provider, orderByColumn);
        }

        private static string Select(
            DatabaseProviderKind provider,
            string tableName,
            IReadOnlyList<(string Column, string Alias, string DefaultExpression)> columns,
            string orderByColumn,
            ISet<string> availableColumns)
        {
            var columnSql = string.Join(", ", columns.Select(column =>
                string.IsNullOrEmpty(column.DefaultExpression)
                || availableColumns == null
                || availableColumns.Contains(column.Column)
                    ? Column(provider, column.Column, column.Alias)
                    : column.DefaultExpression + " AS " + Quote(provider, column.Alias)));
            return "SELECT " + columnSql + " FROM " + Quote(provider, tableName) + " ORDER BY " + Quote(provider, orderByColumn);
        }

        private static string Column(DatabaseProviderKind provider, string column, string alias)
        {
            return Quote(provider, column) + " AS " + Quote(provider, alias);
        }

        private static string Quote(DatabaseProviderKind provider, string identifier)
        {
            return provider == DatabaseProviderKind.MySql
                ? "`" + identifier.Replace("`", "``") + "`"
                : "\"" + identifier.Replace("\"", "\"\"") + "\"";
        }
    }
}
