using SystemModule;

namespace GameSvr.Scripting
{
    public static class CSharpDropTableProvider
    {
        public static bool TryLoad(
            DropRegistry registry,
            string monsterName,
            out IList<TMonItem> itemList,
            out string resolvedKey,
            out string error)
        {
            itemList = null;
            resolvedKey = string.Empty;
            error = string.Empty;

            if (registry == null || string.IsNullOrWhiteSpace(monsterName))
            {
                return false;
            }

            if (!TryResolveDropTable(registry, monsterName, out var table, out resolvedKey, out error))
            {
                resolvedKey = string.Empty;
                return false;
            }

            var result = new List<TMonItem>();
            if (!TryConvertEntries(
                    table.Key,
                    table.Drops,
                    1L,
                    Array.Empty<Func<DropAttemptContext, bool>>(),
                    result,
                    out error))
            {
                itemList = null;
                return false;
            }

            itemList = result;
            return true;
        }

        public static bool TryResolveDropTable(
            DropRegistry registry,
            string monsterNameOrKey,
            out DropTableDefinition table,
            out string resolvedKey,
            out string error)
        {
            table = null;
            resolvedKey = string.Empty;
            error = string.Empty;

            if (registry == null || string.IsNullOrWhiteSpace(monsterNameOrKey))
            {
                return false;
            }

            foreach (var candidate in EnumerateCandidateKeys(monsterNameOrKey))
            {
                if (!LogicKey.TryNormalize(candidate, out var normalizedKey))
                {
                    continue;
                }

                if (registry.TryGet(normalizedKey, out table) && table != null)
                {
                    resolvedKey = normalizedKey;
                    return true;
                }
            }

            if (!TryGetPlainMonsterName(monsterNameOrKey, out var plainMonsterName) ||
                !LogicKey.TryNormalize(plainMonsterName, out var normalizedMonsterName))
            {
                return false;
            }

            var matches = new List<DropTableDefinition>();
            var matchedKeys = new List<string>();
            foreach (var definition in registry.Definitions.Values)
            {
                if (definition == null ||
                    !TryGetDropTableName(definition.Key, out var tableName) ||
                    !string.Equals(tableName, normalizedMonsterName, StringComparison.Ordinal))
                {
                    continue;
                }

                matches.Add(definition);
                matchedKeys.Add(definition.Key);
            }

            if (matches.Count == 1)
            {
                table = matches[0];
                resolvedKey = table.Key;
                return true;
            }

            if (matches.Count > 1)
            {
                error = "怪物名掉落表匹配存在多个候选: monster=" + monsterNameOrKey.Trim()
                    + " candidates=" + string.Join(",", matchedKeys);
            }

            return false;
        }

        private static IEnumerable<string> EnumerateCandidateKeys(string monsterNameOrKey)
        {
            var value = (monsterNameOrKey ?? string.Empty).Trim().Replace('\\', '/');
            if (value.Length == 0)
            {
                yield break;
            }

            yield return value;

            while (value.StartsWith("../", StringComparison.Ordinal))
            {
                value = value.Substring(3);
                yield return value;
            }

            if (value.StartsWith("./", StringComparison.Ordinal))
            {
                value = value.Substring(2);
                yield return value;
            }

            var dropsIndex = value.IndexOf("Drops/", StringComparison.OrdinalIgnoreCase);
            if (dropsIndex >= 0)
            {
                yield return value.Substring(dropsIndex);
                yield break;
            }

            var monItemsIndex = value.IndexOf("MonItems/", StringComparison.OrdinalIgnoreCase);
            if (monItemsIndex >= 0)
            {
                yield return "Drops/" + value.Substring(monItemsIndex + "MonItems/".Length);
                yield break;
            }

            if (!value.StartsWith("Drops/", StringComparison.OrdinalIgnoreCase))
            {
                yield return "Drops/" + value;
            }
        }

        private static bool TryGetPlainMonsterName(string monsterNameOrKey, out string monsterName)
        {
            monsterName = string.Empty;
            var value = (monsterNameOrKey ?? string.Empty).Trim().Replace('\\', '/');
            if (value.Length == 0 ||
                value.Contains("/", StringComparison.Ordinal) ||
                value.StartsWith("Drops/", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("MonItems/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (value.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(0, value.Length - 4);
            }
            else if (value.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                value = value.Substring(0, value.Length - 3);
            }

            if (value.Length == 0)
            {
                return false;
            }

            monsterName = value;
            return true;
        }

        private static bool TryGetDropTableName(string key, out string tableName)
        {
            tableName = string.Empty;
            if (!LogicKey.TryNormalize(key, out var normalizedKey))
            {
                return false;
            }

            const string prefix = "drops/";
            if (!normalizedKey.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }

            var slashIndex = normalizedKey.LastIndexOf('/');
            if (slashIndex < 0 || slashIndex >= normalizedKey.Length - 1)
            {
                return false;
            }

            tableName = normalizedKey.Substring(slashIndex + 1);
            return true;
        }

        private static bool TryConvertEntries(
            string dropTableKey,
            IReadOnlyList<DropEntryDefinition> entries,
            long parentChance,
            IReadOnlyList<Func<DropAttemptContext, bool>> inheritedConditions,
            IList<TMonItem> itemList,
            out string error)
        {
            error = string.Empty;

            if (entries == null)
            {
                return true;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                if (!TryConvertRuntimeEntry(
                        dropTableKey,
                        entries[i],
                        parentChance,
                        inheritedConditions,
                        out var runtimeItem,
                        out error))
                {
                    error = $"entry[{i}] {error}";
                    return false;
                }

                if (runtimeItem != null)
                {
                    itemList.Add(runtimeItem);
                }
            }

            return true;
        }

        private static bool TryConvertRuntimeEntries(
            string dropTableKey,
            IReadOnlyList<DropEntryDefinition> entries,
            IList<CSharpDropRuntimeItem> itemList,
            out string error)
        {
            error = string.Empty;

            if (entries == null)
            {
                return true;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                if (!TryConvertRuntimeEntry(
                        dropTableKey,
                        entries[i],
                        1L,
                        Array.Empty<Func<DropAttemptContext, bool>>(),
                        out var runtimeItem,
                        out error))
                {
                    error = $"entry[{i}] {error}";
                    return false;
                }

                if (runtimeItem != null)
                {
                    itemList.Add(runtimeItem);
                }
            }

            return true;
        }

        private static bool TryConvertRuntimeEntry(
            string dropTableKey,
            DropEntryDefinition entry,
            long parentChance,
            IReadOnlyList<Func<DropAttemptContext, bool>> inheritedConditions,
            out CSharpDropRuntimeItem runtimeItem,
            out string error)
        {
            runtimeItem = null;
            error = string.Empty;

            if (entry == null)
            {
                return true;
            }

            if (entry.Weight <= 0)
            {
                error = $"Weight={entry.Weight} 非法。";
                return false;
            }

            if (entry.Chance <= 0)
            {
                error = $"Chance={entry.Chance} 非法。";
                return false;
            }

            if (entry.SelPoint < 0)
            {
                error = $"SelPoint={entry.SelPoint} 非法。";
                return false;
            }

            var hasItem = !string.IsNullOrWhiteSpace(entry.ItemName);
            var hasGold = entry.Gold > 0;
            var hasGroup = entry.Group != null;
            var kindCount = (hasItem ? 1 : 0) + (hasGold ? 1 : 0) + (hasGroup ? 1 : 0);
            if (kindCount != 1)
            {
                error = "掉落项必须且只能指定 Group、ItemName、Gold 三者之一。";
                return false;
            }

            var conditions = AppendCondition(inheritedConditions, entry.Condition);
            var combinedChance = parentChance * entry.Chance;
            if (combinedChance <= 0 || combinedChance > int.MaxValue)
            {
                error = $"组合概率分母超出范围：{combinedChance}";
                return false;
            }

            if (entry.Group != null)
            {
                if (entry.Group.Drops == null)
                {
                    error = "Group.Drops 不能为空。";
                    return false;
                }

                var children = new List<CSharpDropRuntimeItem>();
                if (!TryConvertRuntimeEntries(dropTableKey, entry.Group.Drops, children, out error))
                {
                    return false;
                }

                if (children.Count == 0)
                {
                    error = "Group.Drops 为空。";
                    return false;
                }

                runtimeItem = new CSharpDropGroupRuntimeItem(
                    dropTableKey,
                    entry,
                    conditions,
                    children,
                    entry.Group.Random,
                    entry.Group.First)
                {
                    SelPoint = entry.SelPoint,
                    MaxPoint = (int)combinedChance
                };
                return true;
            }

            if (entry.Gold > 0)
            {
                runtimeItem = new CSharpDropRuntimeItem(dropTableKey, entry, conditions)
                {
                    SelPoint = entry.SelPoint,
                    MaxPoint = (int)combinedChance,
                    ItemName = Grobal2.sSTRING_GOLDNAME,
                    Count = checked((int)entry.Gold)
                };
                return true;
            }

            if (entry.Count <= 0)
            {
                error = $"Count={entry.Count} 非法。";
                return false;
            }

            runtimeItem = new CSharpDropRuntimeItem(dropTableKey, entry, conditions)
            {
                SelPoint = entry.SelPoint,
                MaxPoint = (int)combinedChance,
                ItemName = entry.ItemName.Trim(),
                Count = entry.Count
            };
            return true;
        }

        private static IReadOnlyList<Func<DropAttemptContext, bool>> AppendCondition(
            IReadOnlyList<Func<DropAttemptContext, bool>> inheritedConditions,
            Func<DropAttemptContext, bool> condition)
        {
            if (condition == null)
            {
                return inheritedConditions ?? Array.Empty<Func<DropAttemptContext, bool>>();
            }

            if (inheritedConditions == null || inheritedConditions.Count == 0)
            {
                return new[] { condition };
            }

            var conditions = new List<Func<DropAttemptContext, bool>>(inheritedConditions.Count + 1);
            conditions.AddRange(inheritedConditions);
            conditions.Add(condition);
            return conditions;
        }
    }
}
