using System.Globalization;
using SystemModule;

namespace GameSvr
{
    internal static class ScriptGroupItemRuntimeService
    {
        private static readonly string[] GroupIdFields =
        {
            "GROUPITEM",
            "GROUPITEMID",
            "GROUPITEMNO",
            "GROUPID",
            "ITEMGROUP",
            "SUITID",
            "SUITNO",
            "SETID",
            "SETNO"
        };

        private static readonly string[] RequiredCountFields =
        {
            "GROUPITEMCOUNT",
            "GROUPITEMNEED",
            "GROUPITEMNUM",
            "GROUPCOUNT",
            "GROUPNEED",
            "SUITCOUNT",
            "SUITNEED",
            "SETCOUNT",
            "SETNEED"
        };

        public static void RecomputeAndTrigger(TPlayObject itemOwner)
        {
            if (itemOwner?.m_UseItems == null || itemOwner.m_nScriptGroupItemTriggerDepth > 0)
            {
                return;
            }

            var activeIds = ComputeActiveGroupIds(itemOwner);
            var previousIds = itemOwner.m_ScriptGroupItemActiveIds ?? new HashSet<int>();
            var enabledIds = activeIds.Except(previousIds).OrderBy(id => id).ToArray();
            var disabledIds = previousIds.Except(activeIds).OrderBy(id => id).ToArray();
            itemOwner.m_ScriptGroupItemActiveIds = activeIds;

            if (enabledIds.Length == 0 && disabledIds.Length == 0)
            {
                return;
            }

            var scriptRoot = ResolveScriptRoot(itemOwner);
            if (scriptRoot == null || M2Share.g_FunctionNPC == null)
            {
                return;
            }

            var heroItem = !ReferenceEquals(scriptRoot, itemOwner);
            try
            {
                itemOwner.m_nScriptGroupItemTriggerDepth++;
                foreach (var id in disabledIds)
                {
                    RunGroupItemLabel(scriptRoot, heroItem, false, id);
                }

                foreach (var id in enabledIds)
                {
                    RunGroupItemLabel(scriptRoot, heroItem, true, id);
                }
            }
            finally
            {
                itemOwner.m_nScriptGroupItemTriggerDepth = Math.Max(0, itemOwner.m_nScriptGroupItemTriggerDepth - 1);
            }
        }

        internal static HashSet<int> ComputeActiveGroupIdsForValidation(TPlayObject itemOwner)
        {
            return itemOwner == null ? new HashSet<int>() : ComputeActiveGroupIds(itemOwner);
        }

        private static HashSet<int> ComputeActiveGroupIds(TPlayObject itemOwner)
        {
            var counts = new Dictionary<int, int>();
            var requirements = new Dictionary<int, int>();
            if (itemOwner?.m_UseItems == null || M2Share.UserEngine == null)
            {
                return new HashSet<int>();
            }

            foreach (var userItem in itemOwner.m_UseItems)
            {
                if (userItem == null || userItem.wIndex <= 0)
                {
                    continue;
                }

                var stdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
                if (!TryGetGroupDefinition(stdItem, out var groupId, out var requiredCount))
                {
                    continue;
                }

                counts[groupId] = counts.TryGetValue(groupId, out var count) ? count + 1 : 1;
                requirements[groupId] = requirements.TryGetValue(groupId, out var existing)
                    ? Math.Max(existing, requiredCount)
                    : requiredCount;
            }

            var activeIds = new HashSet<int>();
            foreach (var pair in counts)
            {
                var requiredCount = requirements.TryGetValue(pair.Key, out var value) ? value : 0;
                if (requiredCount > 0 && pair.Value >= requiredCount)
                {
                    activeIds.Add(pair.Key);
                }
            }

            return activeIds;
        }

        private static bool TryGetGroupDefinition(GoodItem stdItem, out int groupId, out int requiredCount)
        {
            groupId = -1;
            requiredCount = 0;
            if (stdItem == null)
            {
                return false;
            }

            if (!TryGetFirstNumericField(stdItem, GroupIdFields, out groupId)
                || !TryGetFirstNumericField(stdItem, RequiredCountFields, out requiredCount))
            {
                return false;
            }

            return groupId >= 0 && requiredCount > 0;
        }

        private static bool TryGetFirstNumericField(GoodItem stdItem, IEnumerable<string> fieldNames, out int value)
        {
            foreach (var fieldName in fieldNames)
            {
                if (stdItem.TryGetDatabaseNumericField(fieldName, out value))
                {
                    return true;
                }
            }

            value = 0;
            return false;
        }

        private static TPlayObject ResolveScriptRoot(TPlayObject itemOwner)
        {
            if (itemOwner?.m_Master is TPlayObject owner)
            {
                return owner;
            }

            return itemOwner;
        }

        private static void RunGroupItemLabel(TPlayObject scriptRoot, bool heroItem, bool enabled, int groupId)
        {
            var label = "@" + (heroItem ? "Hero" : string.Empty)
                + "GroupItem"
                + (enabled ? "On" : "Off")
                + groupId.ToString(CultureInfo.InvariantCulture);
            M2Share.g_FunctionNPC?.GotoLableIfExists(scriptRoot, label, false);
        }
    }
}