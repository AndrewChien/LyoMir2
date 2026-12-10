using OpenMir2;
using OpenMir2.Data;
using OpenMir2.Enums;
using OpenMir2.Packets.ClientPackets;
using ScriptSystem.Consts;
using SystemModule;
using SystemModule.Actors;
using SystemModule.Castles;

namespace ScriptSystem.Processings
{
    /// <summary>
    /// 全局变量脚本处理模块
    /// </summary>
    public class GrobalVarProcessingSys
    {
        /// <summary>
        /// 全局变量消息处理列表
        /// </summary>
        private static Dictionary<int, HandleGrobalMessage> ProcessGrobalMessage;

        private delegate void HandleGrobalMessage(IPlayerActor playerActor, string sVariable, ref string sMsg);

        /// <summary>
        /// 初始化全局变量脚本处理列表
        /// </summary>
        public GrobalVarProcessingSys()
        {
            ProcessGrobalMessage = new Dictionary<int, HandleGrobalMessage>();
            ProcessGrobalMessage[GrobalVarCode.nVAR_SERVERNAME] = GetServerName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SERVERIP] = GetServerIp;
            ProcessGrobalMessage[GrobalVarCode.nVAR_WEBSITE] = GetWebSite;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BBSSITE] = GetBbsWeiSite;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CLIENTDOWNLOAD] = GetCilentDownLoad;
            ProcessGrobalMessage[GrobalVarCode.nVAR_QQ] = GetQQ;
            ProcessGrobalMessage[GrobalVarCode.nVAR_PHONE] = GetPhone;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT0] = GetBankAccount0;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT1] = GetBankAccount1;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT2] = GetBankAccount2;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT3] = GetBankAccount3;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT4] = GetBankAccount4;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT5] = GetBankAccount5;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT6] = GetBankAccount6;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT7] = GetBankAccount7;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT8] = GetBankAccount8;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BANKACCOUNT9] = GetBankAccount9;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GAMEGOLDNAME] = GetGameGoldName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GAMEPOINTNAME] = GetPointName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_USERCOUNT] = GetUserCount;
            ProcessGrobalMessage[GrobalVarCode.nVAR_DATETIME] = GetDateTime;
            ProcessGrobalMessage[GrobalVarCode.nVAR_YEAR] = GetYear;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MONTH] = GetMonth;
            ProcessGrobalMessage[GrobalVarCode.nVAR_DAY] = GetDay;
            ProcessGrobalMessage[GrobalVarCode.nVAR_HOUR] = GetHour;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MINUTE] = GetMinute;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SEC] = GetSecond;
            ProcessGrobalMessage[GrobalVarCode.nVAR_USERNAME] = GetUserName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SELFNAME] = GetUserName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_ACCOUNT] = GetAccount;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAPNAME] = GetMapName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAP] = GetMapFileName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_X] = GetCurrX;
            ProcessGrobalMessage[GrobalVarCode.nVAR_Y] = GetCurrY;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUILDNAME] = GetGuilidName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_RANKNAME] = GetGuilidRankName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_LEVEL] = GetLevel;
            ProcessGrobalMessage[GrobalVarCode.nVAR_HP] = GetHP;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXHP] = GetMaxHP;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MP] = GetMP;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXMP] = GetMaxMP;
            ProcessGrobalMessage[GrobalVarCode.nVAR_AC] = GetAc;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXAC] = GetMaxAc;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAC] = GetMac;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXMAC] = GetMaxMac;
            ProcessGrobalMessage[GrobalVarCode.nVAR_DC] = GetDC;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXDC] = GetMaxDC;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MC] = GetMc;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXMC] = GetMaxMc;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SC] = GetSc;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXSC] = GetMaxSc;
            ProcessGrobalMessage[GrobalVarCode.nVAR_EXP] = GetExp;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXEXP] = GetMaxExp;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GETEXP] = GetLastGetExp;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CURRRTARGETNAME] = GetCurrentTargetName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_REVIVALTIME] = GetRevivalTime;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CURRRUSEMAGICID] = GetCurrentUseMagicId;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SCATTERITEMNAME] = GetScatterItemName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SCATTERITEMOWNERNAME] = GetScatterItemownerName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SCATTERITEMMAPNAME] = GetScatterItemMapName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SCATTERITEMMAPDESC] = GetScatterItemMapDesc;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SCATTERITEMX] = GetScatterItemX;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SCATTERITEMY] = GetScatterItemY;
            ProcessGrobalMessage[GrobalVarCode.nVAR_PKPOINT] = GetPkPoint;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CREDITPOINT] = GetCreditPoint;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GOLDCOUNT] = GetGoldCount;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GAMEGOLD] = GetGameGold;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GAMEPOINT] = GetGamePoint;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GAMEDIAMOND] = GetGameGold;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GAMEGIRD] = GetGamePoint;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GAMEGLORY] = GetGameGlory;
            ProcessGrobalMessage[GrobalVarCode.nVAR_USERGOLDCOUNT] = GetUserGoldCount;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MAXGOLDCOUNT] = GetMaxGoldCount;
            ProcessGrobalMessage[GrobalVarCode.nVAR_DEALGOLDPLAY] = GetDealGoldPlay;
            ProcessGrobalMessage[GrobalVarCode.nVAR_SHOWITEM] = GetShowItem;
            ProcessGrobalMessage[GrobalVarCode.nVAR_UPGRADEWEAPONFEE] = GetUpgradeWeaponFee;
            ProcessGrobalMessage[GrobalVarCode.nVAR_USERWEAPON] = GetUserWeapon;
            ProcessGrobalMessage[GrobalVarCode.nVAR_LOGINTIME] = GetLoginTime;
            ProcessGrobalMessage[GrobalVarCode.nVAR_LOGINLONG] = GetLoginLong;
            ProcessGrobalMessage[GrobalVarCode.nVAR_DRESS] = GetDress;
            ProcessGrobalMessage[GrobalVarCode.nVAR_WEAPON] = GetWeapon;
            ProcessGrobalMessage[GrobalVarCode.nVAR_RIGHTHAND] = GetRightHand;
            ProcessGrobalMessage[GrobalVarCode.nVAR_HELMET] = GetHelmet;
            ProcessGrobalMessage[GrobalVarCode.nVAR_NECKLACE] = GetNecklace;
            ProcessGrobalMessage[GrobalVarCode.nVAR_RING_R] = GetRing_R;
            ProcessGrobalMessage[GrobalVarCode.nVAR_RING_L] = GetRing_L;
            ProcessGrobalMessage[GrobalVarCode.nVAR_ARMRING_R] = GetArmring_R;
            ProcessGrobalMessage[GrobalVarCode.nVAR_ARMRING_L] = GetArmring_L;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BUJUK] = GetBujuk;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BELT] = GetBelt;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BOOTS] = GetBoots;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CHARM] = GetChrm;
            ProcessGrobalMessage[GrobalVarCode.nVAR_IPADDR] = GetIpAddr;
            ProcessGrobalMessage[GrobalVarCode.nVAR_IPLOCAL] = GetIpLocal;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUILDBUILDPOINT] = GeTGuildBuildPoint;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUILDAURAEPOINT] = GeTGuildAuraePoint;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUILDSTABILITYPOINT] = GeTGuildStabilityPoint;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUILDFLOURISHPOINT] = GeTGuildFlourishPoint;
            ProcessGrobalMessage[GrobalVarCode.nVAR_REQUESTCASTLEWARITEM] = GetRequestCastlewarItem;
            ProcessGrobalMessage[GrobalVarCode.nVAR_REQUESTCASTLEWARDAY] = GetRequestCastleWarday;
            ProcessGrobalMessage[GrobalVarCode.nVAR_REQUESTBUILDGUILDITEM] = GetRequestBuildGuildItem;
            ProcessGrobalMessage[GrobalVarCode.nVAR_OWNERGUILD] = GetOwnerGuild;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CASTLENAME] = GetCastleName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_LORD] = GetLord;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CASTLEGOLD] = GetCastleGold;
            ProcessGrobalMessage[GrobalVarCode.nVAR_TODAYINCOME] = GetTodayIncome;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CASTLEDOORSTATE] = GetCastleDoorState;
            ProcessGrobalMessage[GrobalVarCode.nVAR_REPAIRDOORGOLD] = GetRepairDoorGold;
            ProcessGrobalMessage[GrobalVarCode.nVAR_REPAIRWALLGOLD] = GetRepairWallGold;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUARDFEE] = GetGuardFee;
            ProcessGrobalMessage[GrobalVarCode.nVAR_ARCHERFEE] = GetArcherFee;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUARDRULE] = GetGuardRule;
            ProcessGrobalMessage[GrobalVarCode.nVAR_HUMAN] = GetHumanDynamicVar;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUILD] = GetGuildDynamicVar;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GLOBAL] = GetGlobalDynamicVar;
            ProcessGrobalMessage[GrobalVarCode.nVAR_POSENAME] = GetPoseName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_MISSIONARITHMOMETER] = GetMissionArithmometer;
            ProcessGrobalMessage[GrobalVarCode.nVAR_TEAM] = GetTeamMemberName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_ASSEMBLEITEMNAME] = GetAssembleItemName;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUILDWARFEE] = GeTGuildWarfee;
            ProcessGrobalMessage[GrobalVarCode.nVAR_BUILDGUILDFEE] = GetBuildGuildfee;
            ProcessGrobalMessage[GrobalVarCode.nVAR_GUILDMEMBERMAXLIMIT] = GetGuildMemberMaxLimit;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CASTLEWARDATE] = GetCastleWarDate;
            ProcessGrobalMessage[GrobalVarCode.nVAR_LISTOFWAR] = GetListofWar;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CASTLECHANGEDATE] = GetCastleChangeDate;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CASTLEWARLASTDATE] = GetCastlewarLastDate;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CASTLEGETDAYS] = GetCastlegetDays;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_DATE] = GetCmdDate;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_ALLOWMSG] = GetCmdAllowmsg;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_LETSHOUT] = GetCmdletshout;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_LETTRADE] = GetCmdLettrade;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_LETGuild] = GetCmdLeTGuild;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_ENDGUILD] = GetCmdEndGuild;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_BANGUILDCHAT] = GetCmdBanGuildChat;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_AUTHALLY] = GetCmdAuthally;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_AUTH] = GetCmdAuth;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_AUTHCANCEL] = GetCmdAythCcancel;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_USERMOVE] = GetCmdUserMove;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_SEARCHING] = GetCmdSearching;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_ALLOWGROUPCALL] = GetCmdAllowGroupCall;
            ProcessGrobalMessage[GrobalVarCode.nVAR_CMD_GROUPRECALLL] = GetCmdGroupCall;
            ProcessGrobalMessage[GrobalVarCode.nVAR_STR] = GetGrobalVarStr;
        }

        /// <summary>
        /// 处理脚本
        /// </summary>
        /// <param name="nIdx"></param>
        public static void Handler(IPlayerActor playerActor, int nIdx, string sVariable, ref string sMsg)
        {
            EnsureInitialized();
            if (ProcessGrobalMessage.ContainsKey(nIdx))
            {
                ProcessGrobalMessage[nIdx](playerActor, sVariable, ref sMsg);
                //if (nIdx < FProcessGrobalMessage.Count())
                //{
                //    FProcessGrobalMessage[nIdx](playerActor,sVariable, ref sMsg);
                //}
                //else
                //{
                //    LogService.Error(string.Format("未知全局变量:{0}", nIdx));
                //}
            }
        }

        public static bool TryHandleRuntimeVariable(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            if (TryHandleNumberedVariable(playerActor, sVariable, ref sMsg))
            {
                return true;
            }

            if (!TryResolveNamedRuntimeVariable(playerActor, sVariable, out string value))
            {
                return false;
            }

            sMsg = ReplaceVariableText(sMsg, sVariable, value);
            return true;
        }

        public static bool TryHandleNumberedVariable(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            if (!TryParseNumberedVariable(sVariable, out int nIdx, out _))
            {
                return false;
            }

            EnsureInitialized();
            if (!ProcessGrobalMessage.TryGetValue(nIdx, out HandleGrobalMessage handler))
            {
                return false;
            }

            handler(playerActor, sVariable, ref sMsg);
            return true;
        }

        public static bool TryParseNumberedVariable(string sVariable, out int nIdx, out string argument)
        {
            nIdx = -1;
            argument = string.Empty;
            if (string.IsNullOrEmpty(sVariable) || sVariable[0] != '$' || sVariable.Length < 2 || !char.IsDigit(sVariable[1]))
            {
                return false;
            }

            int pos = 1;
            while (pos < sVariable.Length && char.IsDigit(sVariable[pos]))
            {
                pos++;
            }

            if (!int.TryParse(sVariable.AsSpan(1, pos - 1), out nIdx))
            {
                nIdx = -1;
                return false;
            }

            if (pos == sVariable.Length)
            {
                return true;
            }

            if (sVariable[pos] != '/')
            {
                nIdx = -1;
                return false;
            }

            argument = sVariable[(pos + 1)..].Trim();
            return true;
        }

        private static void EnsureInitialized()
        {
            if (ProcessGrobalMessage == null)
            {
                _ = new GrobalVarProcessingSys();
            }
        }

        private static bool TryResolveNamedRuntimeVariable(IPlayerActor playerActor, string sVariable, out string value)
        {
            value = string.Empty;
            if (string.IsNullOrWhiteSpace(sVariable))
            {
                return false;
            }

            if (TryExtractParenthesizedArgument(sVariable, GrobalVarCode.sVAR_HUMAN, out string dynamicName))
            {
                value = GetDynamicVarText(playerActor?.DynamicVarMap, dynamicName);
                return true;
            }

            if (TryExtractParenthesizedArgument(sVariable, GrobalVarCode.sVAR_GUILD, out dynamicName))
            {
                value = GetDynamicVarText(playerActor?.MyGuild?.DynamicVarList, dynamicName);
                return true;
            }

            if (TryExtractParenthesizedArgument(sVariable, GrobalVarCode.sVAR_GLOBAL, out dynamicName))
            {
                value = GetDynamicVarText(SystemShare.DynamicVarList, dynamicName);
                return true;
            }

            if (TryExtractParenthesizedArgument(sVariable, GrobalVarCode.sVAR_STR, out string varName))
            {
                return TryResolveScriptVarText(playerActor, varName, out value);
            }

            if (TryExtractTeamArgument(sVariable, out string teamArgument))
            {
                value = ResolveTeamMemberName(playerActor, teamArgument);
                return true;
            }

            if (TryExtractParenthesizedArgument(sVariable, GrobalVarCode.sVAR_MISSIONARITHMOMETER, out string missionArgument))
            {
                value = ResolveMissionArithmometer(missionArgument);
                return true;
            }

            if (string.Equals(sVariable, GrobalVarCode.sVAR_POSENAME, StringComparison.OrdinalIgnoreCase))
            {
                value = ResolvePoseName(playerActor);
                return true;
            }

            if (string.Equals(sVariable, GrobalVarCode.sVAR_ASSEMBLEITEMNAME, StringComparison.OrdinalIgnoreCase))
            {
                value = FoundryItemHelper.GetFoundryItemName(playerActor);
                return true;
            }

            if (string.Equals(sVariable, GrobalVarCode.sVAR_CURRRUSEMAGICID, StringComparison.OrdinalIgnoreCase))
            {
                value = (playerActor?.CurrUseMagicId ?? 0).ToString();
                return true;
            }

            if (TryResolveScatterItemVariable(playerActor, sVariable, out value))
            {
                return true;
            }

            return false;
        }

        private static bool TryResolveScatterItemVariable(IPlayerActor playerActor, string sVariable, out string value)
        {
            value = string.Empty;
            if (string.Equals(sVariable, GrobalVarCode.sVAR_SCATTERITEMNAME, StringComparison.OrdinalIgnoreCase))
            {
                value = playerActor?.ScatterItemName ?? string.Empty;
                return true;
            }
            if (string.Equals(sVariable, GrobalVarCode.sVAR_SCATTERITEMOWNERNAME, StringComparison.OrdinalIgnoreCase))
            {
                value = playerActor?.ScatterItemOwnerName ?? string.Empty;
                return true;
            }
            if (string.Equals(sVariable, GrobalVarCode.sVAR_SCATTERITEMMAPNAME, StringComparison.OrdinalIgnoreCase))
            {
                value = playerActor?.ScatterItemMapName ?? string.Empty;
                return true;
            }
            if (string.Equals(sVariable, GrobalVarCode.sVAR_SCATTERITEMMAPDESC, StringComparison.OrdinalIgnoreCase))
            {
                value = playerActor?.ScatterItemMapDesc ?? string.Empty;
                return true;
            }
            if (string.Equals(sVariable, GrobalVarCode.sVAR_SCATTERITEMX, StringComparison.OrdinalIgnoreCase))
            {
                value = (playerActor?.ScatterItemX ?? 0).ToString();
                return true;
            }
            if (string.Equals(sVariable, GrobalVarCode.sVAR_SCATTERITEMY, StringComparison.OrdinalIgnoreCase))
            {
                value = (playerActor?.ScatterItemY ?? 0).ToString();
                return true;
            }
            return false;
        }

        private static bool TryExtractParenthesizedArgument(string sVariable, string prefix, out string argument)
        {
            argument = string.Empty;
            if (string.IsNullOrEmpty(sVariable) || !sVariable.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            int start = prefix.Length;
            int end = sVariable.EndsWith(')') ? sVariable.Length - 1 : sVariable.Length;
            if (end < start)
            {
                return false;
            }

            argument = sVariable[start..end].Trim();
            return true;
        }

        private static bool TryExtractTeamArgument(string sVariable, out string argument)
        {
            argument = string.Empty;
            if (string.IsNullOrEmpty(sVariable) || !sVariable.StartsWith(GrobalVarCode.sVAR_TEAM, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string suffix = sVariable[GrobalVarCode.sVAR_TEAM.Length..].Trim();
            if (string.IsNullOrEmpty(suffix))
            {
                return false;
            }

            char firstChar = suffix[0];
            if (firstChar != '(' && firstChar != '/' && firstChar != '+' && firstChar != '-' && !char.IsDigit(firstChar))
            {
                return false;
            }

            if (suffix[0] == '(')
            {
                suffix = suffix.EndsWith(')') ? suffix[1..^1] : suffix[1..];
            }
            else if (suffix[0] == '/')
            {
                suffix = suffix[1..];
            }

            argument = suffix.Trim();
            return !string.IsNullOrEmpty(argument);
        }

        private static string ReplaceVariableText(string sMsg, string sVariable, string value)
        {
            string tag = '<' + sVariable + '>';
            int index = sMsg.IndexOf(tag, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return sMsg;
            }

            return sMsg[..index] + (value ?? string.Empty) + sMsg[(index + tag.Length)..];
        }

        internal void GetGrobalVarStr(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string varName = GetNumberedVariableArgument(sVariable);
            if (TryResolveScriptVarText(playerActor, varName, out string value))
            {
                sMsg = CombineStr(sMsg, '<' + sVariable + '>', value);
            }
        }

        internal void GetHumanDynamicVar(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string dynamicName = GetNumberedVariableArgument(sVariable);
            sMsg = CombineStr(sMsg, '<' + sVariable + '>', GetDynamicVarText(playerActor?.DynamicVarMap, dynamicName));
        }

        internal void GetGuildDynamicVar(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string dynamicName = GetNumberedVariableArgument(sVariable);
            sMsg = CombineStr(sMsg, '<' + sVariable + '>', GetDynamicVarText(playerActor?.MyGuild?.DynamicVarList, dynamicName));
        }

        internal void GetGlobalDynamicVar(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string dynamicName = GetNumberedVariableArgument(sVariable);
            sMsg = CombineStr(sMsg, '<' + sVariable + '>', GetDynamicVarText(SystemShare.DynamicVarList, dynamicName));
        }

        internal void GetPoseName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, '<' + sVariable + '>', ResolvePoseName(playerActor));
        }

        internal void GetMissionArithmometer(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, '<' + sVariable + '>', ResolveMissionArithmometer(GetNumberedVariableArgument(sVariable)));
        }

        internal void GetTeamMemberName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, '<' + sVariable + '>', ResolveTeamMemberName(playerActor, GetNumberedVariableArgument(sVariable)));
        }

        internal void GetAssembleItemName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, '<' + sVariable + '>', FoundryItemHelper.GetFoundryItemName(playerActor));
        }

        private static string GetNumberedVariableArgument(string sVariable)
        {
            return TryParseNumberedVariable(sVariable, out _, out string argument) ? argument : string.Empty;
        }

        private static string GetDynamicVarText(Dictionary<string, DynamicVar> dynamicVarList, string dynamicName)
        {
            if (dynamicVarList == null || string.IsNullOrWhiteSpace(dynamicName)
                || !dynamicVarList.TryGetValue(dynamicName, out DynamicVar dynamicVar) || dynamicVar == null)
            {
                return "??";
            }

            return dynamicVar.VarType == VarType.Integer ? dynamicVar.Internet.ToString() : dynamicVar.String ?? string.Empty;
        }

        private static bool TryResolveScriptVarText(IPlayerActor playerActor, string varName, out string value)
        {
            value = string.Empty;
            varName = varName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(varName))
            {
                return false;
            }

            if (varName[0] == '$')
            {
                varName = varName[1..];
            }

            int varNo = SystemShare.GetValNameNo(varName);
            if (varNo >= 0)
            {
                return TryResolveValNameNoText(playerActor, varNo, out value);
            }

            if (playerActor != null && char.ToUpperInvariant(varName[0]) == 'S')
            {
                value = playerActor.m_StringList != null && playerActor.m_StringList.TryGetValue(varName, out string stringValue)
                    ? stringValue
                    : string.Empty;
                return true;
            }

            if (playerActor != null && char.ToUpperInvariant(varName[0]) == 'N')
            {
                value = playerActor.IntegerList != null && playerActor.IntegerList.TryGetValue(varName, out int intValue)
                    ? intValue.ToString()
                    : "-1";
                return true;
            }

            return false;
        }

        private static bool TryResolveValNameNoText(IPlayerActor playerActor, int varNo, out string value)
        {
            value = string.Empty;
            if (HUtil32.RangeInDefined(varNo, 0, 99))
            {
                value = playerActor == null ? "0" : playerActor.MNVal[varNo].ToString();
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 100, 199))
            {
                value = SystemShare.Config.GlobalVal[varNo - 100].ToString();
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 200, 299))
            {
                value = playerActor == null ? "0" : playerActor.MDyVal[varNo - 200].ToString();
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 300, 399))
            {
                value = playerActor == null ? "0" : playerActor.MNMval[varNo - 300].ToString();
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 400, 499))
            {
                value = SystemShare.Config.GlobaDyMval[varNo - 400].ToString();
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 500, 599))
            {
                value = playerActor == null ? "0" : playerActor.MNInteger[varNo - 500].ToString();
                return true;
            }
            if (M2Share.IsPlayerSValNo(varNo))
            {
                value = playerActor == null ? string.Empty : playerActor.MSString[M2Share.GetPlayerSValIndex(varNo)];
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 700, 799))
            {
                value = SystemShare.Config.GlobalAVal[varNo - 700];
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 800, 1199))
            {
                value = SystemShare.Config.GlobalVal[varNo - 700].ToString();
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 1200, 1599))
            {
                value = SystemShare.Config.GlobalAVal[varNo - 1100];
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 1600, 1699))
            {
                value = playerActor == null ? string.Empty : playerActor.ServerStrVal[varNo - 1600];
                return true;
            }
            if (HUtil32.RangeInDefined(varNo, 1700, 1799))
            {
                value = playerActor == null ? "0" : playerActor.ServerIntVal[varNo - 1700].ToString();
                return true;
            }

            return false;
        }

        private static string ResolvePoseName(IPlayerActor playerActor)
        {
            return playerActor?.GetPoseCreate()?.ChrName ?? "????";
        }

        private static string ResolveMissionArithmometer(string argument)
        {
            string key = argument?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(key))
            {
                return "????";
            }

            switch (key.ToUpperInvariant())
            {
                case "0":
                case "STATE":
                case "ENABLE":
                case "ENABLED":
                    return SystemShare.BoMission ? "1" : "0";
                case "1":
                case "MAP":
                    return SystemShare.MissionMap ?? string.Empty;
                case "MAPNAME":
                    {
                        string missionMap = SystemShare.MissionMap ?? string.Empty;
                        if (string.IsNullOrEmpty(missionMap))
                        {
                            return string.Empty;
                        }

                        SystemModule.Maps.IEnvirnoment envir = SystemShare.MapMgr?.FindMap(missionMap);
                        return string.IsNullOrEmpty(envir?.MapDesc) ? missionMap : envir.MapDesc;
                    }
                case "2":
                case "X":
                    return SystemShare.MissionX.ToString();
                case "3":
                case "Y":
                    return SystemShare.MissionY.ToString();
                default:
                    return "????";
            }
        }

        private static string ResolveTeamMemberName(IPlayerActor playerActor, string argument)
        {
            if (playerActor == null || playerActor.GroupOwner == 0 || !int.TryParse(argument, out int memberIndex))
            {
                return "????";
            }

            IPlayerActor groupOwner = playerActor.GroupOwner == playerActor.ActorId
                ? playerActor
                : SystemShare.ActorMgr.Get(playerActor.GroupOwner) as IPlayerActor;
            if (groupOwner?.GroupMembers == null || memberIndex < 0 || memberIndex >= groupOwner.GroupMembers.Count)
            {
                return "????";
            }

            return groupOwner.GroupMembers[memberIndex]?.ChrName ?? "????";
        }

        /// <summary>
        /// 取在线人数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetUserCount(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.WorldEngine.PlayObjectCount.ToString());
        }

        /// <summary>
        /// 取服务器名称
        /// </summary>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetServerName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.ServerName);
        }

        /// <summary>
        /// 取网站地址
        /// </summary>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetWebSite(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sWebSite);
        }

        /// <summary>
        /// 取服务器时间
        /// </summary>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetDateTime(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        internal void GetYear(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTime.Now.Year);
        }

        internal void GetMonth(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTime.Now.Month);
        }

        internal void GetDay(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTime.Now.Day);
        }

        internal void GetHour(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTime.Now.Hour);
        }

        internal void GetMinute(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTime.Now.Minute);
        }

        internal void GetSecond(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTime.Now.Second);
        }

        /// <summary>
        /// 取玩家名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetUserName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.ChrName);
        }

        internal void GetAccount(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.UserAccount ?? string.Empty);
        }

        /// <summary>
        /// 取行会名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetGuilidName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            if (playerActor.MyGuild != null)
            {
                sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.MyGuild.GuildName);
            }
            else
            {
                sMsg = CombineStr(sMsg, $"<{sVariable}>", "无");
            }
        }

        /// <summary>
        /// 取玩行会封号名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetGuilidRankName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.GuildRankName);
        }

        /// <summary>
        /// 查看申请攻城战役行会列表
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetListofWar(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText;
            if (playerActor.Castle != null)
            {
                sText = playerActor.Castle.GetAttackWarList();
            }
            else
            {
                sText = "????";
            }
            if (!string.IsNullOrEmpty(sText))
            {
                sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
            }
            else
            {
                sMsg = "现在没有行会申请攻城战\\ \\<返回/@main>";
            }
            return;
        }

        /// <summary>
        /// 取沙巴克行会攻城列表
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCastleWarDate(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText;
            if (playerActor.Castle == null)
            {
                // playerActor.Castle = SystemShare.CastleMgr.GetCastle(0);
            }
            if (playerActor.Castle != null)
            {
                if (!playerActor.Castle.UnderWar)
                {
                    sText = playerActor.Castle.GetWarDate();
                    if (!string.IsNullOrEmpty(sText))
                    {
                        sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
                    }
                    else
                    {
                        sMsg = "暂时没有行会攻城！！！\\ \\<返回/@main>";
                    }
                }
                else
                {
                    sMsg = "现正在攻城中！！！\\ \\<返回/@main>";
                }
            }
            else
            {
                sMsg = "????";
            }
        }

        /// <summary>
        /// 取交易对像
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetDealGoldPlay(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            if (ExecutionProcessingSys.TryResolveDealGoldTarget(playerActor, out IPlayerActor poseHuman))
            {
                sMsg = CombineStr(sMsg, $"<{sVariable}>", poseHuman.ChrName);
            }
            else
            {
                sMsg = CombineStr(sMsg, $"<{sVariable}>", "????");
            }
        }

        internal void GetShowItem(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", FoundryItemHelper.GetShowItemText(playerActor));
        }

        /// <summary>
        /// 取服务器运行时间
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetServerRunTime(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTimeOffset.FromUnixTimeMilliseconds(SystemShare.StartTime).ToString("yyyy-MM-dd HH:mm:ss"));
        }

        /// <summary>
        /// 取服务器运行天数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMacrunTime(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", Convert.ToString(HUtil32.GetTickCount() / (24 * 60 * 60 * 1000)));
        }

        /// <summary>
        /// 取最高等级人物信息
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHighLevelInfo(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            IPlayerActor highLevelPlay = (IPlayerActor)SystemShare.ActorMgr.Get(SystemShare.HighLevelHuman);
            if (highLevelPlay != null)
            {
                sText = highLevelPlay.GetMyInfo();
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 最高PK点数人物信息
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHighPkInfo(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            IPlayerActor highPvpPlay = (IPlayerActor)SystemShare.ActorMgr.Get(SystemShare.HighPKPointHuman);
            if (highPvpPlay != null)
            {
                sText = highPvpPlay.GetMyInfo();
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 最高攻击力人物信息
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHighDcInfo(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            IPlayerActor highDcPlay = (IPlayerActor)SystemShare.ActorMgr.Get(SystemShare.HighDCHuman);
            if (highDcPlay != null)
            {
                sText = highDcPlay.GetMyInfo();
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 最高魔法力人物信息
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHighMcInfo(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            IPlayerActor highMcPlay = (IPlayerActor)SystemShare.ActorMgr.Get(SystemShare.HighMCHuman);
            if (highMcPlay != null)
            {
                sText = highMcPlay.GetMyInfo();
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 最高道术人物信息
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHighScInfo(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            IPlayerActor highScPlay = (IPlayerActor)SystemShare.ActorMgr.Get(SystemShare.HighSCHuman);
            if (highScPlay != null)
            {
                sText = highScPlay.GetMyInfo();
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 最高最长在线时间人物信息
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHighOlineInfo(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            IPlayerActor highOnlinePlay = (IPlayerActor)SystemShare.ActorMgr.Get(SystemShare.HighOnlineHuman);
            if (highOnlinePlay != null)
            {
                sText = highOnlinePlay.GetMyInfo();
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取玩家登录时长
        /// </summary>
        internal void GetLoginLong(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = ((HUtil32.GetTickCount() - playerActor.LogonTick) / 60000) + "分钟";
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取玩家登录时间
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetLoginTime(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", DateTimeOffset.FromUnixTimeMilliseconds(playerActor.LogonTime).ToString("yyyy-MM-dd HH:mm:ss"));
        }

        /// <summary>
        /// 取行会建筑度
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GeTGuildBuildPoint(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.MyGuild == null)
            {
                sText = "无";
            }
            else
            {
                sText = (playerActor.MyGuild.BuildPoint).ToString();
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 行会人气度
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GeTGuildAuraePoint(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.MyGuild == null)
            {
                sText = "无";
            }
            else
            {
                sText = (playerActor.MyGuild.Aurae).ToString();
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取行会安定度
        /// </summary>
        internal void GeTGuildStabilityPoint(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.MyGuild == null)
            {
                sText = "无";
            }
            else
            {
                sText = (playerActor.MyGuild.Stability).ToString();
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取行会繁荣度
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GeTGuildFlourishPoint(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.MyGuild == null)
            {
                sText = "无";
            }
            else
            {
                sText = (playerActor.MyGuild.Flourishing).ToString();
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取攻城需要的物品
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetRequestCastlewarItem(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.ZumaPiece);
        }

        /// <summary>
        /// 取城保所属行会
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetOwnerGuild(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.Castle != null)
            {
                sText = playerActor.Castle.OwnGuild;
                if (sText == "")
                {
                    sText = "游戏管理";
                }
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取城堡名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCastleName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.Castle != null)
            {
                sText = playerActor.Castle.sName;
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);

        }

        /// <summary>
        /// 城堡所属行会的老大
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetLord(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.Castle != null)
            {
                if (playerActor.Castle.MasterGuild != null)
                {
                    sText = playerActor.Castle.MasterGuild.GetChiefName();
                }
                else
                {
                    sText = "管理员";
                }
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        internal void GetCastleGold(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", GetCastleValue(playerActor, castle => castle.TotalGold.ToString()));
        }

        internal void GetTodayIncome(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", GetCastleValue(playerActor, castle => castle.TodayIncome.ToString()));
        }

        internal void GetCastleDoorState(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", GetCastleDoorStateText(playerActor?.Castle));
        }

        internal void GetRepairDoorGold(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.RepairDoorPrice.ToString());
        }

        internal void GetRepairWallGold(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.RepairWallPrice.ToString());
        }

        internal void GetGuardFee(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.HireGuardPrice.ToString());
        }

        internal void GetArcherFee(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.HireArcherPrice.ToString());
        }

        internal void GetGuardRule(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", "无效");
        }

        private static string GetCastleValue(IPlayerActor playerActor, Func<IUserCastle, string> valueGetter)
        {
            return playerActor?.Castle == null ? "????" : valueGetter(playerActor.Castle);
        }

        private static string GetCastleDoorStateText(IUserCastle castle)
        {
            if (castle?.MainDoor?.BaseObject is not ICastleDoorActor castleDoor)
            {
                return "????";
            }

            if (castleDoor.Death)
            {
                return "destroyed";
            }

            return castleDoor.IsOpened ? "opened" : "closed";
        }

        /// <summary>
        /// 取沙巴克占领日期
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCastleChangeDate(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.Castle != null)
            {
                sText = playerActor.Castle.ChangeDate.ToString("yyyy-MM-dd HH:mm:ss");
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 最好一次攻城战役日期
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCastlewarLastDate(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.Castle != null)
            {
                sText = playerActor.Castle.WarDate.ToString("yyyy-MM-dd HH:mm:ss");
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 沙巴克占领天数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCastlegetDays(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = string.Empty;
            if (playerActor.Castle != null)
            {
                sText = (HUtil32.GetDayCount(DateTime.Now, playerActor.Castle.ChangeDate)).ToString();
            }
            else
            {
                sText = "????";
            }
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取地图名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMapName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.Envir.MapDesc);
        }

        /// <summary>
        /// 取地图文件名
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMapFileName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.Envir?.MapName ?? string.Empty);
        }

        /// <summary>
        /// 取当前对象等级
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetLevel(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.Abil.Level).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象血量
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHP(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = Convert.ToString(playerActor.WAbil.HP);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象最大血量
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxHP(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.WAbil.MaxHP).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象魔法值
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMP(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.WAbil.MP).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象最大魔法值
        /// </summary>
        internal void GetMaxMP(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.WAbil.MaxMP).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象攻击力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetDC(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (HUtil32.LoWord(playerActor.WAbil.DC)).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象最大攻击力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxDC(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (HUtil32.HiWord(playerActor.WAbil.DC)).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象魔法防御
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMac(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (HUtil32.LoWord(playerActor.WAbil.MAC)).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象魔法力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMc(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (HUtil32.LoWord(playerActor.WAbil.MC)).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象最大魔法力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxMc(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (HUtil32.HiWord(playerActor.WAbil.MC)).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象道术力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetSc(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (HUtil32.LoWord(playerActor.WAbil.SC)).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象最大道术力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxSc(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (HUtil32.HiWord(playerActor.WAbil.SC)).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象经验值
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetExp(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.Abil.Exp).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 最当前对象最大经验值
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxExp(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.Abil.MaxExp).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象本次获得经验值
        /// </summary>
        internal void GetLastGetExp(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.LastGetExp);
        }

        /// <summary>
        /// 取当前击杀/攻击对象名称
        /// </summary>
        internal void GetCurrentTargetName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string targetName = playerActor?.LastHiter?.ChrName ?? "未知";
            sMsg = CombineStr(sMsg, $"<{sVariable}>", targetName);
        }

        /// <summary>
        /// 取复活间隔
        /// </summary>
        internal void GetRevivalTime(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            int revivalTime = HUtil32._MAX(SystemShare.Config.RevivalTime, 0) / 1000;
            sMsg = CombineStr(sMsg, $"<{sVariable}>", revivalTime);
        }

        /// <summary>
        /// 取当前触发中的魔法ID
        /// </summary>
        internal void GetCurrentUseMagicId(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor?.CurrUseMagicId ?? 0);
        }

        /// <summary>
        /// 取当前最新最大魔法防御力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxMac(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (HUtil32.HiWord(playerActor.WAbil.MAC)).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象最大防御值
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxAc(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", HUtil32.HiWord(playerActor.WAbil.AC));
        }

        /// <summary>
        /// 取当前对象负重力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHw(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.WAbil.HandWeight);
        }

        /// <summary>
        /// 取当前对象防御
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetAc(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", HUtil32.LoWord(playerActor.WAbil.AC));
        }

        /// <summary>
        /// 取当前对象最大负重力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxHw(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.WAbil.MaxHandWeight);
        }

        /// <summary>
        /// 取当前对象腕力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetWW(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.WAbil.WearWeight);
        }

        /// <summary>
        /// 取当前对象最大腕力
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxWW(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.WAbil.MaxWearWeight);
        }

        /// <summary>
        /// 取当前对象包裹重量
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBw(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.WAbil.Weight);
        }

        /// <summary>
        /// 取当前对象包裹最大重量
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMaxBw(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.WAbil.MaxWeight);
        }

        /// <summary>
        /// 取当前对象怪物经验值
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetMonExp(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.FightExp);
        }

        /// <summary>
        /// 取当前对象PK点
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetPkPoint(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.PkPoint);
        }

        /// <summary>
        /// 取当前对象金币数量
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetGoldCount(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = $"{playerActor.Gold}/{playerActor.GoldMax}";
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        internal void GetUserGoldCount(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.Gold);
        }

        internal void GetMaxGoldCount(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.GoldMax);
        }

        /// <summary>
        /// 取当前对象金币数量
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetGameGold(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.GameGold).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象声望点
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetGamePoint(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.GamePoint).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 当前对象荣誉值
        /// </summary>
        internal void GetGameGlory(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = playerActor.PayMentPoint.ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        internal void GetUpgradeWeaponFee(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.UpgradeWeaponPrice);
        }

        internal void GetUserWeapon(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = GetUseItemName(playerActor, ItemLocation.Weapon, "无");
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 当前对象声望点数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCreditPoint(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.CreditPoint).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取金币名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetGameGoldName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.GameGoldName);
        }

        /// <summary>
        /// 取当前对象饥饿程度
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHunGer(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.GetMyStatus()).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象所在地图X坐标
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCurrX(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.CurrX).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象所在地图X坐标
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCurrY(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.CurrY).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取声望点名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetPointName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.GamePointName);
        }

        /// <summary>
        /// 取当前对象所在IP地址
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetIpAddr(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", playerActor.LoginIpAddr);
        }

        /// <summary>
        /// 取当前对象所在区域
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetIpLocal(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //string sText = playerActor.m_sIPLocal;
            // GetIPLocal(playerActor.m_sIPaddr);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", "无");
        }

        /// <summary>
        /// 行会战金币数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GeTGuildWarfee(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", (SystemShare.Config.GuildWarPrice).ToString());
        }

        /// <summary>
        /// 建立行会所需的金币数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBuildGuildfee(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", (SystemShare.Config.BuildGuildPrice).ToString());
        }

        /// <summary>
        /// 取行会成员上限
        /// </summary>
        internal void GetGuildMemberMaxLimit(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.GuildMemberMaxLimit.ToString());
        }

        /// <summary>
        /// 允许建立行会的物品名字
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetRequestBuildGuildItem(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.WomaHorn);
        }

        /// <summary>
        /// 多少天后攻城
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetRequestCastleWarday(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.StartCastleWarDays.ToString());
        }

        /// <summary>
        /// 取日期命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdDate(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_DATE>", CommandMgr.GameCommands.Data.CmdName);
        }

        /// <summary>
        /// 查看接收所有消息命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdAllowmsg(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_ALLOWMSG>", CommandMgr.GameCommands.AllowMsg.CmdName);
        }

        /// <summary>
        /// 查看允许群聊命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdletshout(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_LETSHOUT>", CommandMgr.GameCommands.Letshout.CmdName);
        }

        /// <summary>
        /// 查看允许交易命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdLettrade(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //  sMsg = CombineStr(sMsg, "<$CMD_LETTRADE>", CommandMgr.GameCommands.LetTrade.CmdName);
        }

        /// <summary>
        /// 查看允许加入门派命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdLeTGuild(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //  sMsg = CombineStr(sMsg, "<$CMD_LETGuild>", CommandMgr.GameCommands.LetGuild.CmdName);
        }

        /// <summary>
        /// 查看退出门派命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdEndGuild(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_ENDGUILD>", CommandMgr.GameCommands.EndGuild.CmdName);
        }

        /// <summary>
        /// 查看允许行会聊天命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdBanGuildChat(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_BANGUILDCHAT>", CommandMgr.GameCommands.BanGuildChat.CmdName);
        }

        /// <summary>
        /// 查看允许行会联盟命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdAuthally(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //  sMsg = CombineStr(sMsg, "<$CMD_AUTHALLY>", CommandMgr.GameCommands.Authally.CmdName);
        }

        /// <summary>
        /// 查看行会联盟命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdAuth(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_AUTH>", CommandMgr.GameCommands.Auth.CmdName);
        }

        /// <summary>
        /// 查看取消行会联盟命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdAythCcancel(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_AUTHCANCEL>", CommandMgr.GameCommands.AuthCancel.CmdName);
        }

        /// <summary>
        /// 查看传送戒指命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdUserMove(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //  sMsg = CombineStr(sMsg, "<$CMD_USERMOVE>", CommandMgr.GameCommands.UserMove.CmdName);
        }

        /// <summary>
        /// 查看探测项链命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdSearching(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_SEARCHING>", CommandMgr.GameCommands.Searching.CmdName);
        }

        /// <summary>
        /// 查看组队传送命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdGroupCall(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //sMsg = CombineStr(sMsg, "<$CMD_GROUPRECALLL>", CommandMgr.GameCommands.GroupRecalll.CmdName);
        }

        /// <summary>
        /// 查看允许组队传送命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdAllowGroupCall(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_ALLOWGROUPCALL>", CommandMgr.GameCommands.AllowGroupCall.CmdName);
        }

        /// <summary>
        /// 查看更改仓库密码命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdStorageChgPassword(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            // sMsg = CombineStr(sMsg, "<$CMD_STORAGECHGPASSWORD>", CommandMgr.GameCommands.ChgPassword.CmdName);
        }

        /// <summary>
        /// 为仓库设定一个4-7位数长的仓库密码命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdStorageSetPassword(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //  sMsg = CombineStr(sMsg, "<$CMD_STORAGESETPASSWORD>", CommandMgr.GameCommands.SetPassword.CmdName);
        }

        /// <summary>
        /// 可将仓库锁定命令
        /// </summary>
        internal void GetCmdStorageLock(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //  sMsg = CombineStr(sMsg, "<$CMD_STORAGELOCK>", CommandMgr.GameCommands.Lock.CmdName);
        }

        /// <summary>
        /// 开启仓库命令
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCmdStorageUnlock(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            //  sMsg = CombineStr(sMsg, "<$CMD_STORAGEUNLOCK>", CommandMgr.GameCommands.UnlockStorage.CmdName);
        }

        /// <summary>
        /// 取当前对象武器名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetWeapon(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Weapon].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        private static string GetUseItemName(IPlayerActor playerActor, byte itemLocation, string emptyText = "")
        {
            if (playerActor?.UseItems == null || itemLocation >= playerActor.UseItems.Length)
            {
                return emptyText;
            }

            UserItem userItem = playerActor.UseItems[itemLocation];
            if (userItem == null || userItem.Index <= 0)
            {
                return emptyText;
            }

            return SystemShare.ItemSystem.GetStdItemName(userItem.Index);
        }

        /// <summary>
        /// 取当前对象衣服名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetDress(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Dress].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象蜡烛名称(勋章)
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetRightHand(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.RighThand].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象头盔名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetHelmet(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Helmet].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象项链名称
        /// </summary>
        internal void GetNecklace(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Necklace].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象右戒指名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetRing_R(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Ringr].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象左戒指名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetRing_L(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Ringl].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象右手镯名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetArmring_R(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.ArmRingr].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象左手镯名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetArmring_L(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.ArmRingl].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象护身符名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBujuk(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Bujuk].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象腰带名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBelt(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Belt].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象鞋子名称 
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBoots(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Boots].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取当前对象宝石名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetChrm(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[ItemLocation.Charm].Index);
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取客服QQ
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetQQ(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sQQ);
        }

        /// <summary>
        /// 取客服手机号码
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetPhone(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sPhone);
        }

        /// <summary>
        /// 取服务器IP
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetServerIp(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.ServerIPaddr);
        }

        /// <summary>
        /// 取论坛地址
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBbsWeiSite(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBbsSite);
        }

        /// <summary>
        /// 取客户端下载地址
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetCilentDownLoad(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sClientDownload);
        }

        /// <summary>
        /// 取掉落物品名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetScatterItemName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = playerActor.ScatterItemName;
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取物品掉落拥有者名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetScatterItemownerName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = playerActor.ScatterItemOwnerName;
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取暴物品所在地图文件名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetScatterItemMapName(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = playerActor.ScatterItemMapName;
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取物品掉落地图名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetScatterItemMapDesc(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = playerActor.ScatterItemMapDesc;
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取物品掉落所在地图X坐标
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetScatterItemX(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.ScatterItemX).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取物品掉落所在地图Y坐标
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetScatterItemY(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            string sText = (playerActor.ScatterItemY).ToString();
            sMsg = CombineStr(sMsg, $"<{sVariable}>", sText);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount0(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount0);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount1(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount1);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount2(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount2);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount3(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount3);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount4(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount4);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount5(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount5);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount6(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount6);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount7(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount7);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount8(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount8);
        }

        /// <summary>
        /// 取银行帐号
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="sVariable"></param>
        /// <param name="sMsg"></param>
        internal void GetBankAccount9(IPlayerActor playerActor, string sVariable, ref string sMsg)
        {
            sMsg = CombineStr(sMsg, $"<{sVariable}>", SystemShare.Config.sBankAccount9);
        }

        /// <summary>
        /// 合并字符串
        /// </summary>
        /// <returns></returns>
        internal string CombineStr(string sMsg, string sStr, object sText)
        {
            string result;
            int n10 = sMsg.IndexOf(sStr);
            if (n10 > -1)
            {
                string s14 = sMsg[..n10];
                string s18 = sMsg[(sStr.Length + n10)..];
                result = string.Concat(s14, sText, s18);
            }
            else
            {
                result = sMsg;
            }
            return result;
        }
    }
}
