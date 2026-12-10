using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        private const string ItemExpiredLabel = "@ItemExpired";
        private const string HeroItemExpiredLabel = "@HeroItemExpired";

        private bool ProcessExpiredUseItems(DateTime utcNow)
        {
            var changed = ProcessExpiredUseItemsForOwner(this, this, heroItem: false, utcNow);

            if (m_SlaveList == null)
            {
                return changed;
            }

            for (var i = 0; i < m_SlaveList.Count; i++)
            {
                if (LimitedHeroSnapshots.TryGetAttachedPlayerHero(this, m_SlaveList[i], out var hero))
                {
                    changed |= ProcessExpiredUseItemsForOwner(this, hero, heroItem: true, utcNow);
                }
            }

            return changed;
        }

        private static bool ProcessExpiredUseItemsForOwner(TPlayObject scriptRoot, TPlayObject itemOwner, bool heroItem, DateTime utcNow)
        {
            if (scriptRoot == null || itemOwner?.m_UseItems == null)
            {
                return false;
            }

            var changed = false;
            var nowTicks = utcNow.Ticks;
            for (var slot = itemOwner.m_UseItems.GetLowerBound(0); slot <= itemOwner.m_UseItems.GetUpperBound(0); slot++)
            {
                var userItem = itemOwner.m_UseItems[slot];
                if (!IsExpiredUseItem(userItem, nowTicks))
                {
                    continue;
                }

                var itemName = ResolveExpiredUseItemName(userItem);
                var makeIndex = userItem.MakeIndex;
                NotifyExpiredUseItemRemoved(scriptRoot, itemOwner, userItem, heroItem);
                itemOwner.ClearDeletedBagItemScriptReferences(userItem);
                itemOwner.m_UseItems[slot] = null;
                itemOwner.Dispose(userItem);
                RefreshExpiredUseItemOwner(scriptRoot, itemOwner, heroItem);
                TriggerExpiredUseItemScript(scriptRoot, itemOwner, heroItem, itemName, makeIndex, slot);
                changed = true;
            }

            return changed;
        }

        private static bool IsExpiredUseItem(TUserItem userItem, long nowTicks)
        {
            return userItem != null
                && userItem.wIndex > 0
                && userItem.ExpireTimeUtcTicks > 0
                && userItem.ExpireTimeUtcTicks <= nowTicks;
        }

        private static string ResolveExpiredUseItemName(TUserItem userItem)
        {
            if (userItem == null)
            {
                return string.Empty;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (!string.IsNullOrWhiteSpace(itemName))
            {
                return itemName;
            }

            return M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
        }

        private static void NotifyExpiredUseItemRemoved(TPlayObject scriptRoot, TPlayObject itemOwner, TUserItem userItem, bool heroItem)
        {
            if (userItem == null || userItem.wIndex <= 0 || M2Share.UserEngine == null)
            {
                return;
            }

            if (heroItem)
            {
                return;
            }

            itemOwner.SendDelItems(userItem);
        }

        private static void RefreshExpiredUseItemOwner(TPlayObject scriptRoot, TPlayObject itemOwner, bool heroItem)
        {
            if (itemOwner == null)
            {
                return;
            }

            if (heroItem)
            {
                RefreshLimitedHeroAbilities(itemOwner);
                scriptRoot.ClientQueryLegacyHeroUseItems();
                scriptRoot.ClientOpenLimitedHeroPanel();
                return;
            }

            itemOwner.RecalcAbilitys();
            itemOwner.SendMsg(itemOwner, Grobal2.RM_ABILITY, 0, 0, 0, 0, string.Empty);
            itemOwner.SendMsg(itemOwner, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, string.Empty);
            itemOwner.FeatureChanged();
            itemOwner.WeightChanged();
        }

        private static void TriggerExpiredUseItemScript(
            TPlayObject scriptRoot,
            TPlayObject contextOwner,
            bool heroItem,
            string itemName,
            int makeIndex,
            int slot)
        {
            var functionNpc = M2Share.g_FunctionNPC;
            if (functionNpc == null || scriptRoot == null || contextOwner == null)
            {
                return;
            }

            var oldExpiredItemScriptContext = contextOwner.m_boExpiredItemScriptContext;
            var oldScriptExpiredItemName = contextOwner.m_sScriptExpiredItemName;
            var oldScriptExpiredItemMakeIndex = contextOwner.m_nScriptExpiredItemMakeIndex;
            var oldScriptExpiredItemSlot = contextOwner.m_nScriptExpiredItemSlot;
            contextOwner.m_boExpiredItemScriptContext = true;
            contextOwner.m_sScriptExpiredItemName = itemName ?? string.Empty;
            contextOwner.m_nScriptExpiredItemMakeIndex = makeIndex;
            contextOwner.m_nScriptExpiredItemSlot = slot;
            try
            {
                functionNpc.GotoLable(scriptRoot, heroItem ? HeroItemExpiredLabel : ItemExpiredLabel, false);
            }
            finally
            {
                contextOwner.m_boExpiredItemScriptContext = oldExpiredItemScriptContext;
                contextOwner.m_sScriptExpiredItemName = oldScriptExpiredItemName;
                contextOwner.m_nScriptExpiredItemMakeIndex = oldScriptExpiredItemMakeIndex;
                contextOwner.m_nScriptExpiredItemSlot = oldScriptExpiredItemSlot;
            }
        }
    }
}
