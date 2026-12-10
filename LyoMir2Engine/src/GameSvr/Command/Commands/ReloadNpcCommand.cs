using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 重新加载当前12格范围内NPC
    /// </summary>
    [GameCommand("ReloadNpc", "重新加载当前9格范围内NPC", 10)]
    public class ReloadNpcCommand : BaseCommond
    {
        [DefaultCommand]
        public void ReloadNpc(string[] @Params, TPlayObject PlayObject)
        {
            var sParam = @Params != null && @Params.Length > 0 ? @Params[0] : string.Empty;
            if (string.Compare("all", sParam, StringComparison.CurrentCultureIgnoreCase) == 0)
            {
                M2Share.LocalDB.ReLoadMerchants();
                var merchantCount = M2Share.UserEngine.ReloadMerchantList(PlayObject);
                PlayObject.SysMsg("交易NPC重载已提交: " + merchantCount, MsgColor.Red, MsgType.Hint);
                var npcCount = M2Share.UserEngine.ReloadNpcList(PlayObject);
                PlayObject.SysMsg("管理NPC重载已提交: " + npcCount, MsgColor.Red, MsgType.Hint);
                return;
            }

            var merchants = new List<TBaseObject>();
            if (M2Share.UserEngine.GetMerchantList(
                    PlayObject.m_PEnvir,
                    PlayObject.m_nCurrX,
                    PlayObject.m_nCurrY,
                    9,
                    merchants) > 0)
            {
                for (var i = 0; i < merchants.Count; i++)
                {
                    var merchant = (Merchant)merchants[i];
                    var accepted = M2Share.UserEngine.QueueLegacyScriptReload(
                        merchant,
                        PlayObject,
                        merchant.m_sCharName);
                    PlayObject.SysMsg(
                        merchant.m_sCharName + (accepted ? "重载已提交..." : "重载队列已满..."),
                        accepted ? MsgColor.Green : MsgColor.Red,
                        MsgType.Hint);
                }
            }
            else
            {
                PlayObject.SysMsg("附近未发现任何交易NPC!!!", MsgColor.Red, MsgType.Hint);
            }

            var npcs = new List<TBaseObject>();
            if (M2Share.UserEngine.GetNpcList(
                    PlayObject.m_PEnvir,
                    PlayObject.m_nCurrX,
                    PlayObject.m_nCurrY,
                    9,
                    npcs) > 0)
            {
                for (var i = 0; i < npcs.Count; i++)
                {
                    var npc = (NormNpc)npcs[i];
                    var accepted = M2Share.UserEngine.QueueLegacyScriptReload(npc, PlayObject, npc.m_sCharName);
                    PlayObject.SysMsg(
                        npc.m_sCharName + (accepted ? "重载已提交..." : "重载队列已满..."),
                        accepted ? MsgColor.Green : MsgColor.Red,
                        MsgType.Hint);
                }
            }
            else
            {
                PlayObject.SysMsg("附近未发现任何管理NPC!!!", MsgColor.Red, MsgType.Hint);
            }
        }
    }
}
