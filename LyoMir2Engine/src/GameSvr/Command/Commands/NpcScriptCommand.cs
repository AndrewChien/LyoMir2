using GameSvr.CommandSystem;
using GameSvr.Scripting;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    [GameCommand("NpcScript", "重新读取面对面NPC脚本", "重新读取面对面NPC脚本", 10)]
    public class NpcScriptCommand : BaseCommond
    {
        [DefaultCommand]
        public void NpcScript(TPlayObject PlayObject)
        {
            var sScriptFileName = string.Empty;
            var legacyLogicKey = string.Empty;
            Merchant Merchant;
            NormNpc NormNpc;
            StringList LoadList;
            string sScriptLine;
            var nNPCType = -1;
            var BaseObject = PlayObject.GetPoseCreate();
            if (BaseObject != null)
            {
                for (var i = 0; i < M2Share.UserEngine.m_MerchantList.Count; i++)
                {
                    if (M2Share.UserEngine.m_MerchantList[i] == BaseObject)
                    {
                        nNPCType = 0;
                        break;
                    }
                }
                for (var i = 0; i < M2Share.UserEngine.QuestNPCList.Count; i++)
                {
                    if (M2Share.UserEngine.QuestNPCList[i] == BaseObject)
                    {
                        nNPCType = 1;
                        break;
                    }
                }
            }
            if (nNPCType < 0)
            {
                PlayObject.SysMsg("命令使用方法不正确，必须与NPC面对面，才能使用此命令!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (nNPCType == 0)
            {
                Merchant = (Merchant)BaseObject;
                legacyLogicKey = LegacyScriptKey.Build(M2Share.sMarket_Def, Merchant.m_sScript + "-" + Merchant.m_sMapName);
                sScriptFileName = LegacyScriptKey.BuildFilePath(M2Share.sMarket_Def, Merchant.m_sScript + "-" + Merchant.m_sMapName);
            }
            if (nNPCType == 1)
            {
                NormNpc = (NormNpc)BaseObject;
                legacyLogicKey = LegacyScriptKey.Build(M2Share.sNpc_def, NormNpc.m_sCharName + "-" + NormNpc.m_sMapName);
                sScriptFileName = LegacyScriptKey.BuildFilePath(M2Share.sNpc_def, NormNpc.m_sCharName + "-" + NormNpc.m_sMapName);
            }
            if (!ScriptModePolicy.CanRunTxtScript(legacyLogicKey))
            {
                TxtUsageTracker.RecordBlockedRead(sScriptFileName, "NpcScriptCommand");
                PlayObject.SysMsg("当前模式为仅 C#，不读取旧 txt 脚本: " + legacyLogicKey, MsgColor.Red, MsgType.Hint);
                return;
            }
            if (File.Exists(sScriptFileName))
            {
                TxtUsageTracker.RecordRead(sScriptFileName, "NpcScriptCommand");
                LoadList = new StringList();
                try
                {
                    LoadList.LoadFromFile(sScriptFileName);
                }
                catch
                {
                    PlayObject.SysMsg("读取脚本文件错误: " + sScriptFileName, MsgColor.Red, MsgType.Hint);
                }
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sScriptLine = LoadList[i].Trim();
                    sScriptLine = HUtil32.ReplaceChar(sScriptLine, ' ', ',');
                    PlayObject.SysMsg(i + "," + sScriptLine, MsgColor.Blue, MsgType.Hint);
                }
                LoadList = null;
            }
        }
    }
}
