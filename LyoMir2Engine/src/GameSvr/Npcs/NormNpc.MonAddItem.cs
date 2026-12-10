using System;
using System.Collections.Generic;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfMonAddItem(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            if (!TryResolveMonAddItemArgs(
                PlayObject,
                QuestActionInfo,
                out var envir,
                out var anchorX,
                out var anchorY,
                out var range,
                out var useAnchor,
                out var matchAll,
                out var monNames,
                out var itemName,
                out var itemCount))
            {
                ScriptActionError(PlayObject, "怪物或物品参数不正确", QuestActionInfo, M2Share.sSC_MONADDITEM);
                return false;
            }

            if (!TryFindMonAddItemTarget(envir, anchorX, anchorY, range, useAnchor, matchAll, monNames, out var target))
            {
                ScriptActionError(PlayObject, "未找到目标怪物", QuestActionInfo, M2Share.sSC_MONADDITEM);
                return false;
            }

            for (var i = 0; i < itemCount; i++)
            {
                if (!TryCreateMonsterCarryItem(itemName, out var userItem))
                {
                    ScriptActionError(PlayObject, "物品生成失败", QuestActionInfo, M2Share.sSC_MONADDITEM);
                    return false;
                }

                target.m_ItemList ??= new List<TUserItem>();
                target.m_ItemList.Add(userItem);
            }

            return true;
        }

        private bool TryResolveMonAddItemArgs(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            out Envirnoment envir,
            out int anchorX,
            out int anchorY,
            out int range,
            out bool useAnchor,
            out bool matchAll,
            out HashSet<string> monNames,
            out string itemName,
            out int itemCount)
        {
            envir = null;
            anchorX = 0;
            anchorY = 0;
            range = int.MaxValue;
            useAnchor = false;
            matchAll = false;
            monNames = null;
            itemName = string.Empty;
            itemCount = 1;

            var argCount = GetActionArgCount(QuestActionInfo);
            if (argCount < 2)
            {
                return false;
            }

            var firstArg = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            var firstArgMap = M2Share.MapManager.FindMap(firstArg);

            if (argCount >= 6)
            {
                envir = firstArgMap;
                if (envir == null
                    || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), out anchorX)
                    || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 2), out anchorY)
                    || !TryResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 3), out range))
                {
                    return false;
                }

                useAnchor = true;
                if (range < 0)
                {
                    return false;
                }

                return TryResolveMonAddItemNameAndCount(
                    PlayObject,
                    QuestActionInfo,
                    4,
                    5,
                    6,
                    out matchAll,
                    out monNames,
                    out itemName,
                    out itemCount);
            }

            if (argCount >= 4 && firstArgMap != null)
            {
                envir = firstArgMap;
                return TryResolveMonAddItemNameAndCount(
                    PlayObject,
                    QuestActionInfo,
                    1,
                    2,
                    3,
                    out matchAll,
                    out monNames,
                    out itemName,
                    out itemCount);
            }

            envir = PlayObject?.m_PEnvir ?? M2Share.MapManager.FindMap(PlayObject?.m_sMapName ?? string.Empty) ?? m_PEnvir;
            if (envir == null)
            {
                return false;
            }

            anchorX = PlayObject?.m_nCurrX ?? m_nCurrX;
            anchorY = PlayObject?.m_nCurrY ?? m_nCurrY;
            useAnchor = true;
            return TryResolveMonAddItemNameAndCount(
                PlayObject,
                QuestActionInfo,
                0,
                1,
                2,
                out matchAll,
                out monNames,
                out itemName,
                out itemCount);
        }

        private bool TryResolveMonAddItemNameAndCount(
            TPlayObject PlayObject,
            TQuestActionInfo QuestActionInfo,
            int monNameIndex,
            int itemNameIndex,
            int countIndex,
            out bool matchAll,
            out HashSet<string> monNames,
            out string itemName,
            out int itemCount)
        {
            matchAll = false;
            monNames = null;
            itemName = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, itemNameIndex)).Trim();
            itemCount = 1;

            var monNamesText = ResolveActionText(PlayObject, GetActionArg(QuestActionInfo, monNameIndex)).Trim();
            if (string.IsNullOrWhiteSpace(itemName) || !TryParseMonAddItemNames(monNamesText, out matchAll, out monNames))
            {
                return false;
            }

            var countArg = GetActionArg(QuestActionInfo, countIndex);
            if (!string.IsNullOrWhiteSpace(countArg))
            {
                itemCount = ResolveActionInt(PlayObject, countArg, int.MinValue, int.MinValue);
            }

            return itemCount > 0 && itemCount <= Grobal2.MAXBAGITEM;
        }

        private static bool TryParseMonAddItemNames(string monNamesText, out bool matchAll, out HashSet<string> monNames)
        {
            monNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var monName in monNamesText.Split(new[] { '|', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                monNames.Add(monName);
            }

            matchAll = monNames.Contains("*") || monNames.Contains("ALL");
            return matchAll || monNames.Count > 0;
        }

        private bool TryFindMonAddItemTarget(
            Envirnoment envir,
            int anchorX,
            int anchorY,
            int range,
            bool useAnchor,
            bool matchAll,
            HashSet<string> monNames,
            out TBaseObject target)
        {
            target = null;
            if (M2Share.UserEngine == null || envir == null)
            {
                return false;
            }

            IList<TBaseObject> monList = new List<TBaseObject>();
            var monsterCount = useAnchor && range != int.MaxValue
                ? M2Share.UserEngine.GetMapRangeMonster(envir, anchorX, anchorY, range, monList)
                : M2Share.UserEngine.GetMapMonster(envir, monList);
            var bestDistance = int.MaxValue;

            for (var i = 0; i < monsterCount; i++)
            {
                var mon = monList[i];
                if (!IsChangeMonsterTarget(mon, matchAll, monNames))
                {
                    continue;
                }

                var distance = useAnchor
                    ? Math.Abs(mon.m_nCurrX - anchorX) + Math.Abs(mon.m_nCurrY - anchorY)
                    : 0;
                if (target != null && distance >= bestDistance)
                {
                    continue;
                }

                target = mon;
                bestDistance = distance;
            }

            return target != null;
        }

        private bool TryCreateMonsterCarryItem(string itemName, out TUserItem userItem)
        {
            userItem = null;
            if (M2Share.UserEngine == null || !M2Share.UserEngine.CopyToUserItemFromName(itemName, ref userItem) || userItem == null || userItem.wIndex <= 0)
            {
                if (userItem != null)
                {
                    Dispose(userItem);
                    userItem = null;
                }

                return false;
            }

            ApplyMonsterCarryItemDropStats(userItem);
            return true;
        }

        private void ApplyMonsterCarryItemDropStats(TUserItem userItem)
        {
            if (userItem == null)
            {
                return;
            }

            userItem.Dura = (ushort)HUtil32.Round(userItem.DuraMax / 100 * (20 + M2Share.RandomNumber.Random(80)));
            var stdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
            if (stdItem == null)
            {
                return;
            }

            if (!stdItem.HandleReferenceRandomStats(userItem)
                && M2Share.RandomNumber.Random(M2Share.g_Config.nMonRandomAddValue) == 0)
            {
                stdItem.RandomUpgradeItem(userItem);
            }

            if (IsMonsterCarryUnknownRandomItem(stdItem))
            {
                stdItem.RandomUpgradeUnknownItem(userItem);
            }
        }

        private static bool IsMonsterCarryUnknownRandomItem(GoodItem stdItem)
        {
            if (stdItem == null)
            {
                return false;
            }

            if (stdItem.Shape != 130 && stdItem.Shape != 131 && stdItem.Shape != 132)
            {
                return false;
            }

            return stdItem.StdMode is 15 or 19 or 20 or 21 or 22 or 23 or 24 or 26;
        }
    }
}
