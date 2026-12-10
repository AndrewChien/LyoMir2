using System;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfGetUpgradeCount(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var selector = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            var resultVar = NormalizeScriptVariableTargetName(GetActionArg(QuestActionInfo, 1));
            if (PlayObject == null
                || string.IsNullOrWhiteSpace(selector)
                || string.IsNullOrWhiteSpace(resultVar)
                || !TryResolveUpgradeCountSelector(PlayObject, selector, out var upgradeCount)
                || !SetMovDataValNameValue(PlayObject, resultVar, upgradeCount.ToString(), upgradeCount, 1))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_GETUPGRADECOUNT);
                return false;
            }

            return true;
        }

        private bool TryResolveUpgradeCountSelector(TPlayObject PlayObject, string selector, out int upgradeCount)
        {
            upgradeCount = 0;
            if (PlayObject == null || string.IsNullOrWhiteSpace(selector))
            {
                return false;
            }

            if (IsUpgradeCountAllSelector(selector))
            {
                upgradeCount = GetUseItemsStarsLevel(PlayObject.m_UseItems);
                return true;
            }

            if (!TryGetUpgradeCountItemBySelector(PlayObject, selector, out var userItem))
            {
                return false;
            }

            upgradeCount = GetUserItemStarsLevel(userItem);
            return true;
        }

        private bool TryGetUpgradeCountItemBySelector(TPlayObject PlayObject, string selector, out TUserItem userItem)
        {
            userItem = null;
            var value = (selector ?? string.Empty).Trim();
            if (PlayObject == null || value.Length == 0)
            {
                return false;
            }

            if (IsSelectedDlgUpgradeCountSelector(value))
            {
                userItem = GetSelectedDlgItem(PlayObject);
                return userItem != null && userItem.wIndex > 0;
            }

            if (!int.TryParse(value, out var where))
            {
                return false;
            }

            return TryGetUpgradeCountItemByPosition(PlayObject, null, where, out userItem);
        }

        private static bool IsUpgradeCountAllSelector(string selector)
        {
            var value = (selector ?? string.Empty).Trim();
            return string.Equals(value, "ALL", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "*", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSelectedDlgUpgradeCountSelector(string selector)
        {
            var value = (selector ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return false;
            }

            if (string.Equals(value, "-1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "OK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "DLG", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "SELECTED", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            const string boxItemPrefix = "BOXITEM";
            if (!value.StartsWith(boxItemPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (value.Length == boxItemPrefix.Length)
            {
                return true;
            }

            var suffix = value[boxItemPrefix.Length..];
            return suffix[0] == '[' || char.IsDigit(suffix[0]);
        }

        private static int GetUseItemsStarsLevel(TUserItem[] useItems)
        {
            if (useItems == null || useItems.Length == 0)
            {
                return 0;
            }

            var result = 0;
            for (var i = 0; i < useItems.Length; i++)
            {
                var item = useItems[i];
                if (item == null || item.wIndex <= 0)
                {
                    continue;
                }

                result += GetUserItemStarsLevel(item);
            }

            return result;
        }

        private bool TryGetUpgradeCountScriptVariableValue(TPlayObject PlayObject, string sVariable, out string sValue, out int nValue, out int nDataType)
        {
            sValue = string.Empty;
            nValue = 0;
            nDataType = -1;
            if (string.IsNullOrWhiteSpace(sVariable))
            {
                return false;
            }

            if (string.Equals(sVariable, SctiptDef.sVAR_UPGRADECOUNT, StringComparison.OrdinalIgnoreCase))
            {
                nValue = GetUseItemsStarsLevel(PlayObject?.m_UseItems);
            }
            else if (TryParseBoxItemScriptVariable(sVariable, out var boxIndex, out var fieldName)
                && string.Equals(NormalizeScriptItemFieldName(fieldName), "UPGRADECOUNT", StringComparison.OrdinalIgnoreCase))
            {
                nValue = GetUserItemStarsLevel(GetScriptDlgBoxItem(PlayObject, boxIndex));
            }
            else
            {
                return false;
            }

            sValue = nValue.ToString();
            nDataType = 1;
            return true;
        }

        private static bool TryResolveHeroUpgradeCount(TPlayObject PlayObject, out int upgradeCount)
        {
            upgradeCount = 0;
            if (PlayObject == null)
            {
                return false;
            }

            if (PlayObject.m_Master is TPlayObject owner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(owner, PlayObject, out _))
            {
                upgradeCount = GetUseItemsStarsLevel(PlayObject.m_UseItems);
                return true;
            }

            if (TryGetScriptAttachedHero(PlayObject, out var hero))
            {
                upgradeCount = GetUseItemsStarsLevel(hero.m_UseItems);
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(PlayObject);
            if (snapshot == null)
            {
                return false;
            }

            upgradeCount = GetUseItemsStarsLevel(snapshot.HumItems);
            return true;
        }

    }
}
