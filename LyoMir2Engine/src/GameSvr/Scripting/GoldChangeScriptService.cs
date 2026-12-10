namespace GameSvr
{
    internal static class GoldChangeScriptService
    {
        public static void SyncSnapshot(TPlayObject player)
        {
            if (player == null)
            {
                return;
            }

            player.m_nLastScriptGold = player.m_nGold;
            player.m_nLastScriptGameGold = player.m_nGameGold;
            player.m_nLastScriptGamePoint = player.m_nGamePoint;
            player.m_boScriptGoldChangeSnapshotInitialized = true;
        }

        public static void NotifyChanged(TPlayObject player)
        {
            if (player == null)
            {
                return;
            }

            if (!player.m_boScriptGoldChangeSnapshotInitialized)
            {
                SyncSnapshot(player);
                return;
            }

            NotifyCurrency(player, player.m_nLastScriptGold, player.m_nGold, () => player.m_nLastScriptGold = player.m_nGold);
            NotifyCurrency(player, player.m_nLastScriptGameGold, player.m_nGameGold, () => player.m_nLastScriptGameGold = player.m_nGameGold);
            NotifyCurrency(player, player.m_nLastScriptGamePoint, player.m_nGamePoint, () => player.m_nLastScriptGamePoint = player.m_nGamePoint);
        }

        private static void NotifyCurrency(TPlayObject player, int oldMoney, int newMoney, Action syncSnapshot)
        {
            if (oldMoney == newMoney)
            {
                return;
            }

            syncSnapshot();
            if (M2Share.g_FunctionNPC == null || player.m_nScriptGoldChangeTriggerDepth > 0)
            {
                return;
            }

            var oldContext = player.m_boGoldChangeScriptContext;
            var oldScriptOldMoney = player.m_nScriptOldMoney;
            var oldScriptNewMoney = player.m_nScriptNewMoney;

            player.m_boGoldChangeScriptContext = true;
            player.m_nScriptOldMoney = oldMoney;
            player.m_nScriptNewMoney = newMoney;
            try
            {
                player.m_nScriptGoldChangeTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(player, "@GoldChange", false);
            }
            finally
            {
                player.m_nScriptGoldChangeTriggerDepth = Math.Max(0, player.m_nScriptGoldChangeTriggerDepth - 1);
                player.m_boGoldChangeScriptContext = oldContext;
                player.m_nScriptOldMoney = oldScriptOldMoney;
                player.m_nScriptNewMoney = oldScriptNewMoney;
            }
        }
    }
}
