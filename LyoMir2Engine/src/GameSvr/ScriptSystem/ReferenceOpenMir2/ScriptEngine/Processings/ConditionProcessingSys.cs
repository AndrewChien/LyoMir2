using OpenMir2;
using OpenMir2.Common;
using OpenMir2.Data;
using OpenMir2.Enums;
using OpenMir2.Packets.ClientPackets;
using ScriptSystem;
using ScriptSystem.Consts;
using SystemModule;
using SystemModule.Actors;
using SystemModule.Castles;
using SystemModule.Const;
using SystemModule.Enums;
using SystemModule.MagicEvent.Events;
using SystemModule.Maps;
using SystemModule.SubSystem;

namespace ScriptSystem.Processings
{
    /// <summary>
    /// 脚本命令检查处理模块
    /// </summary>
    public class ConditionProcessingSys : ProcessingBase
    {
        private delegate void ScriptCondition(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success);
        /// <summary>
        /// 脚本条件检查列表
        /// </summary>
        private Dictionary<int, ScriptCondition> _conditionMap;

        public ConditionProcessingSys()
        {

        }

        public bool IsRegister(int cmdCode)
        {
            return _conditionMap.ContainsKey(cmdCode) || IsContextCondition(cmdCode);
        }

        public void Execute(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            GotoLabParams gotoLabParams = default;
            Execute(normNpc, playerActor, questConditionInfo, ref success, ref gotoLabParams);
        }

        public void Execute(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success, ref GotoLabParams gotoLabParams)
        {
            if (!string.IsNullOrEmpty(questConditionInfo.sOpName))
            {
                if (!TryResolvePrefixedTarget(playerActor, questConditionInfo.sOpName, questConditionInfo.sOpHName, out IPlayerActor targetActor))
                {
                    LogService.Debug($"GOM兼容前缀目标检测[{questConditionInfo.RawLine}]未找到可用服务端目标，按失败处理。");
                    success = false;
                    return;
                }
                playerActor = targetActor;
            }

            if (TryExecuteContextCondition(playerActor, questConditionInfo, ref success, ref gotoLabParams))
            {
                return;
            }

            if (_conditionMap.ContainsKey(questConditionInfo.CmdCode))
            {
                _conditionMap[questConditionInfo.CmdCode](normNpc, playerActor, questConditionInfo, ref success);
                CaptureConditionContext(playerActor, questConditionInfo, success, ref gotoLabParams);
            }
        }

        private static bool IsContextCondition(int cmdCode)
        {
            return (ConditionCode)cmdCode == ConditionCode.ISTAKEITEM;
        }

        private bool TryExecuteContextCondition(IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success, ref GotoLabParams gotoLabParams)
        {
            if ((ConditionCode)questConditionInfo.CmdCode != ConditionCode.ISTAKEITEM)
            {
                return false;
            }

            string itemName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            GetVarValue(playerActor, itemName, ref itemName);
            success = !string.IsNullOrEmpty(itemName)
                && string.Equals(gotoLabParams.ItemName, itemName, StringComparison.OrdinalIgnoreCase);
            return true;
        }

        private void CaptureConditionContext(IPlayerActor playerActor, QuestConditionInfo questConditionInfo, bool success, ref GotoLabParams gotoLabParams)
        {
            if (!success)
            {
                return;
            }

            switch ((ConditionCode)questConditionInfo.CmdCode)
            {
                case ConditionCode.CHECKITEMW:
                    gotoLabParams.UserItem = GetCheckItemWContextItem(playerActor, questConditionInfo);
                    break;
                case ConditionCode.CHECKDURAEVA:
                    string itemName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
                    GetVarValue(playerActor, itemName, ref itemName);
                    int nCount = 0;
                    int nTotalDura = 0;
                    int nMaxDura = 0;
                    gotoLabParams.UserItem = playerActor.QuestCheckItem(itemName, ref nCount, ref nTotalDura, ref nMaxDura);
                    break;
            }
        }

        private UserItem GetCheckItemWContextItem(IPlayerActor playerActor, QuestConditionInfo questConditionInfo)
        {
            int nNeedCount = string.IsNullOrEmpty(questConditionInfo.sParam2) ? 1 : HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nNeedCount < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nNeedCount);
            }
            if (nNeedCount <= 0)
            {
                return null;
            }

            string itemName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            GetVarValue(playerActor, itemName, ref itemName);
            if (string.IsNullOrEmpty(itemName))
            {
                return null;
            }

            int nCount = 0;
            UserItem userItem = playerActor.CheckItemCount(itemName, ref nCount);
            return nCount >= nNeedCount ? userItem : null;
        }

        public void Initialize()
        {
            _conditionMap = new Dictionary<int, ScriptCondition>();
            _conditionMap[(int)ConditionCode.CHECK] = ConditionOfCheck;
            _conditionMap[(int)ConditionCode.RANDOM] = ConditionOfRandom;
            _conditionMap[(int)ConditionCode.RANDOMEX] = ConditionOfRandomEx;
            _conditionMap[(int)ConditionCode.GENDER] = ConditionOfGender;
            _conditionMap[(int)ConditionCode.DAYTIME] = ConditionOfDayTime;
            _conditionMap[(int)ConditionCode.CHECKOPEN] = ConditionOfCheckOpen;
            _conditionMap[(int)ConditionCode.CHECKUNIT] = ConditionCheckUnit;
            _conditionMap[(int)ConditionCode.CHECKLEVEL] = ConditionOfCheckLevel;
            _conditionMap[(int)ConditionCode.CHECKJOB] = ConditionOfCheckJob;
            _conditionMap[(int)ConditionCode.CHECKITEM] = ConditionOfCheckItem;
            _conditionMap[(int)ConditionCode.CHECKITEMW] = ConditionOfCheckItemW;
            _conditionMap[(int)ConditionCode.CHECKGOLD] = ConditionOfCheckGold;
            _conditionMap[(int)ConditionCode.CHECKDURA] = ConditionOfCheckDura;
            _conditionMap[(int)ConditionCode.DAYOFWEEK] = ConditionOfDayOfWeek;
            _conditionMap[(int)ConditionCode.HOUR] = ConditionOfHour;
            _conditionMap[(int)ConditionCode.MIN] = ConditionOfMin;
            _conditionMap[(int)ConditionCode.CHECKPKPOINT] = ConditionOfCheckPkPoint;
            _conditionMap[(int)ConditionCode.CHECKMONMAP] = ConditionOfCheckMonMapCount;
            _conditionMap[(int)ConditionCode.CHECKHUM] = ConditionOfCheckHum;
            _conditionMap[(int)ConditionCode.CHECKBAGGAGE] = ConditionOfCheckBagGage;
            _conditionMap[(int)ConditionCode.CHECKNAMELIST] = ConditionOfCheckNameList;
            _conditionMap[(int)ConditionCode.CHECKACCOUNTLIST] = ConditionOfCheckAccountList;
            _conditionMap[(int)ConditionCode.CHECKIPLIST] = ConditionOfCheckIpList;
            _conditionMap[(int)ConditionCode.EQUAL] = ConditionOfEqual;
            _conditionMap[(int)ConditionCode.LARGE] = ConditionOfLapge;
            _conditionMap[(int)ConditionCode.SMALL] = ConditionOfSmall;
            _conditionMap[(int)ConditionCode.ELARGE] = ConditionOfLapge;
            _conditionMap[(int)ConditionCode.ESMALL] = ConditionOfSmall;
            _conditionMap[(int)ConditionCode.CHECKMAGIC] = ConditionOfCheckMagic;
            _conditionMap[(int)ConditionCode.CHKMAGICLEVEL] = ConditionOfCheckMagicLvl;
            _conditionMap[(int)ConditionCode.CHECKMONRECALL] = ConditionOfCheckMonRecall;
            _conditionMap[(int)ConditionCode.CHECKHORSE] = ConditionOfCheckHorse;
            _conditionMap[(int)ConditionCode.CHECKRIDING] = ConditionOfCheckRiding;
            _conditionMap[(int)ConditionCode.ISSYSOP] = ConditionOfIssysop;
            _conditionMap[(int)ConditionCode.ISADMIN] = ConditionOfIsAdmin;
            _conditionMap[(int)ConditionCode.TESTTEAM] = ConditionOfTestTeam;
            _conditionMap[(int)ConditionCode.CHECKGROUPCOUNT] = ConditionOfCheckGroupCount;
            _conditionMap[(int)ConditionCode.CHECKPOS] = ConditionOfCheckPos;
            _conditionMap[(int)ConditionCode.CHECKPOSEDIR] = ConditionOfCheckPoseDir;
            _conditionMap[(int)ConditionCode.CHECKPOSELEVEL] = ConditionOfCheckPoseLevel;
            _conditionMap[(int)ConditionCode.CHECKPOSEGENDER] = ConditionOfCheckPoseGender;
            _conditionMap[(int)ConditionCode.CHECKLEVELEX] = ConditionOfCheckLevelEx;
            _conditionMap[(int)ConditionCode.CHECKBONUSPOINT] = ConditionOfCheckBonusPoint;
            _conditionMap[(int)ConditionCode.CHECKBONUS] = ConditionOfCheckBonusPoint;
            _conditionMap[(int)ConditionCode.CHECKMARRY] = ConditionOfCheckMarry;
            _conditionMap[(int)ConditionCode.CHECKMARRIAGE] = ConditionOfCheckMarry;
            _conditionMap[(int)ConditionCode.CHECKMARRIAGERING] = ConditionOfCheckMarriageRing;
            _conditionMap[(int)ConditionCode.CHECKPOSEMARRY] = ConditionOfCheckPoseMarry;
            _conditionMap[(int)ConditionCode.CHECKMARRYCOUNT] = ConditionOfCheckMarryCount;
            _conditionMap[(int)ConditionCode.CHECKMASTER] = ConditionOfCheckMaster;
            _conditionMap[(int)ConditionCode.HAVEMASTER] = ConditionOfHaveMaster;
            _conditionMap[(int)ConditionCode.CHECKPOSEMASTER] = ConditionOfCheckPoseMaster;
            _conditionMap[(int)ConditionCode.POSEHAVEMASTER] = ConditionOfPoseHaveMaster;
            _conditionMap[(int)ConditionCode.CHECKISMASTER] = ConditionOfCheckIsMaster;
            _conditionMap[(int)ConditionCode.HASGUILD] = ConditionOfCheckHaveGuild;
            _conditionMap[(int)ConditionCode.ISGUILDMASTER] = ConditionOfCheckIsGuildMaster;
            _conditionMap[(int)ConditionCode.CHECKCASTLEMASTER] = ConditionOfCheckIsCastleMaster;
            _conditionMap[(int)ConditionCode.ISCASTLEGUILD] = ConditionOfCheckIsCastleaGuild;
            _conditionMap[(int)ConditionCode.ISATTACKGUILD] = ConditionOfCheckIsAttackGuild;
            _conditionMap[(int)ConditionCode.ISDEFENSEGUILD] = ConditionOfCheckIsDefenseGuild;
            _conditionMap[(int)ConditionCode.CANPROPOSECASTLEWAR] = ConditionOfCanProposeCastleWar;
            _conditionMap[(int)ConditionCode.ISONCASTLEWAR] = ConditionOfIsOnCastleWar;
            _conditionMap[(int)ConditionCode.ISONREADYCASTLEWAR] = ConditionOfIsOnReadyCastleWar;
            _conditionMap[(int)ConditionCode.CHECKCASTLEDOOR] = ConditionOfCheckCastleDoorStatus;
            _conditionMap[(int)ConditionCode.CHECKCASTLEDOOROPEN] = ConditionOfCheckCastleDoorStatus;
            _conditionMap[(int)ConditionCode.ISATTACKALLYGUILD] = ConditionOfCheckIsAttackAllyGuild;
            _conditionMap[(int)ConditionCode.ISDEFENSEALLYGUILD] = ConditionOfCheckIsDefenseAllyGuild;
            _conditionMap[(int)ConditionCode.ISUNDERWAR] = ConditionOfIsUnderWar;
            _conditionMap[(int)ConditionCode.CHECKPOSEISMASTER] = ConditionOfCheckPoseIsMaster;
            _conditionMap[(int)ConditionCode.CHECKNAMEIPLIST] = ConditionOfCheckNameIpList;
            _conditionMap[(int)ConditionCode.CHECKACCOUNTIPLIST] = ConditionOfCheckAccountIpList;
            _conditionMap[(int)ConditionCode.CHECKSLAVECOUNT] = ConditionOfCheckSlaveCount;
            _conditionMap[(int)ConditionCode.ISNEWHUMAN] = ConditionOfIsNewHuman;
            _conditionMap[(int)ConditionCode.CHECKMEMBERTYPE] = ConditionOfCheckMemberType;
            _conditionMap[(int)ConditionCode.CHECKMEMBERLEVEL] = ConditionOfCheckMemBerLevel;
            _conditionMap[(int)ConditionCode.CHECKPAYMENT] = ConditionOfCheckPayMent;
            _conditionMap[(int)ConditionCode.CHECKGAMEPOINT] = ConditionOfCheckGamePoint;
            _conditionMap[(int)ConditionCode.CHECKGAMEGLORY] = ConditionOfCheckGameGlory;
            _conditionMap[(int)ConditionCode.CHECKNAMELISTPOSITION] = ConditionOfCheckNameListPostion;
            _conditionMap[(int)ConditionCode.CHECKGUILDLIST] = ConditionOfCheckGuildList;
            _conditionMap[(int)ConditionCode.CHECKGUILDMEMBER] = ConditionOfCheckGuildMember;
            _conditionMap[(int)ConditionCode.CHECKGUILDMEMBERMAXLIMIT] = ConditionOfCheckGuildMemberMaxLimit;
            _conditionMap[(int)ConditionCode.CHECKGUILDNAMEDATELIST] = ConditionOfCheckGuildNameDateList;
            _conditionMap[(int)ConditionCode.CHECKRENEWLEVEL] = ConditionOfCheckReNewLevel;
            _conditionMap[(int)ConditionCode.CHECKSLAVELEVEL] = ConditionOfCheckSlaveLevel;
            _conditionMap[(int)ConditionCode.CHECKSLAVENAME] = ConditionOfCheckSlaveName;
            _conditionMap[(int)ConditionCode.CHECKSLAVERANGE] = ConditionOfCheckSlaveRange;
            _conditionMap[(int)ConditionCode.CHECKCREDITPOINT] = ConditionOfCheckCreditPoint;
            _conditionMap[(int)ConditionCode.CHECKFAME] = ConditionOfCheckFame;
            _conditionMap[(int)ConditionCode.CHECKOFGUILD] = ConditionOfCheckOfGuild;
            _conditionMap[(int)ConditionCode.CHECKUSEITEM] = ConditionOfCheckUseItem;
            _conditionMap[(int)ConditionCode.CHECKBAGSIZE] = ConditionOfCheckBagSize;
            _conditionMap[(int)ConditionCode.CHECKLISTCOUNT] = ConditionOfCheckListCount;
            _conditionMap[(int)ConditionCode.CHECKDC] = ConditionOfCheckDc;
            _conditionMap[(int)ConditionCode.CHECKMC] = ConditionOfCheckMC;
            _conditionMap[(int)ConditionCode.CHECKSC] = ConditionOfCheckSc;
            _conditionMap[(int)ConditionCode.CHECKHP] = ConditionOfCheckHp;
            _conditionMap[(int)ConditionCode.CHECKMP] = ConditionOfCheckMp;
            _conditionMap[(int)ConditionCode.CHECKITEMTYPE] = ConditionOfCheckItemType;
            _conditionMap[(int)ConditionCode.CHECKACCESSORY] = ConditionOfCheckAccessory;
            _conditionMap[(int)ConditionCode.CHECKARMOR] = ConditionOfCheckArmor;
            _conditionMap[(int)ConditionCode.CHECKEXP] = ConditionOfCheckExp;
            _conditionMap[(int)ConditionCode.CHECKCASTLEGOLD] = ConditionOfCheckCastleGold;
            _conditionMap[(int)ConditionCode.PASSWORDERRORCOUNT] = ConditionOfCheckPasswordErrorCount;
            _conditionMap[(int)ConditionCode.ISLOCKPASSWORD] = ConditionOfIsLockPassword;
            _conditionMap[(int)ConditionCode.ISLOCKSTORAGE] = ConditionOfIsLockStorage;
            _conditionMap[(int)ConditionCode.ISSPACELOCK] = ConditionOfIsLockStorage;
            _conditionMap[(int)ConditionCode.CHECKCANUSEITEM] = ConditionOfCheckCanUseItem;
            _conditionMap[(int)ConditionCode.CHECKBUILDPOINT] = ConditionOfCheckGuildBuildPoint;
            _conditionMap[(int)ConditionCode.CHECKAURAEPOINT] = ConditionOfCheckGuildAuraePoint;
            _conditionMap[(int)ConditionCode.CHECKSTABILITYPOINT] = ConditionOfCheckStabilityPoint;
            _conditionMap[(int)ConditionCode.CHECKFLOURISHPOINT] = ConditionOfCheckFlourishPoint;
            _conditionMap[(int)ConditionCode.CHECKCONTRIBUTION] = ConditionOfCheckContribution;
            _conditionMap[(int)ConditionCode.CHECKMONAREA] = ConditionOfCheckRangeMonCount;
            _conditionMap[(int)ConditionCode.CHECKRANGEMONCOUNT] = ConditionOfCheckRangeMonCount;
            _conditionMap[(int)ConditionCode.CHECKRANGEROUPCOUNT] = ConditionOfCheckRangeGroupCount;
            _conditionMap[(int)ConditionCode.CHECKRANGEMAPMAGICEVENTCOUNT] = ConditionOfCheckRangeMapMagicEventCount;
            _conditionMap[(int)ConditionCode.CHECKINMAPRANGE] = ConditionOfCheckInMapRange;
            _conditionMap[(int)ConditionCode.CHECKINCURRRECT] = ConditionOfCheckInCurrRect;
            _conditionMap[(int)ConditionCode.INCASTLEWARAREA] = ConditionOfInCastleWarArea;
            _conditionMap[(int)ConditionCode.CASTLECHANGEDAY] = ConditionOfCheckCastleChageDay;
            _conditionMap[(int)ConditionCode.CASTLEWARDAY] = ConditionOfCheckCastleWarDay;
            _conditionMap[(int)ConditionCode.ONLINELONGMIN] = ConditionOfCheckOnlineLongMin;
            _conditionMap[(int)ConditionCode.CHECKSTATIONTIME] = ConditionOfCheckStationTime;
            _conditionMap[(int)ConditionCode.CHECKGUILDCHIEFITEMCOUNT] = ConditionOfCheckChiefItemCount;
            _conditionMap[(int)ConditionCode.CHECKNAMEDATELIST] = ConditionOfCheckNameDateList;
            _conditionMap[(int)ConditionCode.CHECKNAMEDATETIMELIST] = ConditionOfCheckNameDateTimeList;
            _conditionMap[(int)ConditionCode.CHECKUSERDATE] = ConditionOfCheckNameDateList;
            _conditionMap[(int)ConditionCode.CHECKMAPHUMANCOUNT] = ConditionOfCheckMapHumanCount;
            _conditionMap[(int)ConditionCode.CHECKMAPMONCOUNT] = ConditionOfCheckMapMonCount;
            _conditionMap[(int)ConditionCode.CHECKVAR] = ConditionOfCheckVar;
            _conditionMap[(int)ConditionCode.CHECKONLINEPLAYCOUNT] = ConditionOfCheckOnLinePlayCount;
            _conditionMap[(int)ConditionCode.CHECKDUMMYCOUNT] = ConditionOfCheckDummyCount;
            _conditionMap[(int)ConditionCode.CHECKMAPDUMMYCOUNT] = ConditionOfCheckMapDummyCount;
            _conditionMap[(int)ConditionCode.CHECKSERVER] = ConditionOfCheckServerName;
            _conditionMap[(int)ConditionCode.CHECKSERVERNAME] = ConditionOfCheckServerName;
            _conditionMap[(int)ConditionCode.CHECKMAPNAME] = ConditionOfCheckMapName;
            _conditionMap[(int)ConditionCode.INSAFEZONE] = ConditionOfCheckSafeZone;
            _conditionMap[(int)ConditionCode.CHECKINSAFEZONE] = ConditionOfCheckSafeZone;
            _conditionMap[(int)ConditionCode.CHECKCONTAINSTEXT] = ConditionOfAnsiContainsText;
            _conditionMap[(int)ConditionCode.COMPARETEXT] = ConditionOfCompareText;
            _conditionMap[(int)ConditionCode.CHECKTEXTLIST] = ConditionOfCheckTextList;
            _conditionMap[(int)ConditionCode.ISGROUPMASTER] = ConditionOfIsGroupMaster;
            _conditionMap[(int)ConditionCode.CHECKCONTAINSTEXTLIST] = ConditionOfCheCkContAinsTextList;
            _conditionMap[(int)ConditionCode.CHECKCONTAINSTEXTLISTEX] = ConditionOfCheCkContAinsTextListEx;
            _conditionMap[(int)ConditionCode.CHECKONLINE] = ConditionOfCheckOnLine;
            _conditionMap[(int)ConditionCode.CHECKTEXTLENGTH] = ConditionOfCheckTextLength;
            _conditionMap[(int)ConditionCode.ISDUPMODE] = ConditionOfIsDupMode;
            _conditionMap[(int)ConditionCode.ISONMAP] = ConditionOfIosnMap;
            _conditionMap[(int)ConditionCode.CHECKMAP] = ConditionOfCheckMap;
            _conditionMap[(int)ConditionCode.CHECKGAMEGOLD] = ConditionOfCheckGameGold;
            _conditionMap[(int)ConditionCode.CHECKISONMAP] = ConditionOfCheckIsOnMap;
            _conditionMap[(int)ConditionCode.CHECKITEMADDVALUE] = ConditionOfCheckItemAddValue;
            _conditionMap[(int)ConditionCode.CHECKITEMADDVALUEEX] = ConditionOfCheckItemAddValueEx;
            _conditionMap[(int)ConditionCode.CHECKWEAPONLEVEL] = ConditionOfCheckWeaponLevel;
            _conditionMap[(int)ConditionCode.CHECKREFINEWEAPON] = ConditionOfCheckRefineWeapon;
            _conditionMap[(int)ConditionCode.CHECKIPUTTEM] = ConditionOfCheckIputtem;
            _conditionMap[(int)ConditionCode.CHECKMEMORYITEM] = ConditionOfCheckMemoryItem;
            _conditionMap[(int)ConditionCode.CHECKDLGITEMNAME] = ConditionOfCheckDlgItemName;
            _conditionMap[(int)ConditionCode.CHECKDLGITEMADDVALUE] = ConditionOfCheckDlgItemAddValue;
            _conditionMap[(int)ConditionCode.CHECKDLGITEMTYPE] = ConditionOfCheckDlgItemType;
            _conditionMap[(int)ConditionCode.CHECKPUTITEMTYPE] = ConditionOfCheckDlgItemType;
            _conditionMap[(int)ConditionCode.CHECKUSEITEMSTARSLEVEL] = ConditionOfCheckUseItemStarsLevel;
            _conditionMap[(int)ConditionCode.CHECKUPGRADEITEMS] = ConditionOfCheckUseItemStarsLevel;
            _conditionMap[(int)ConditionCode.CHECKBAGITEMSTARSLEVEL] = ConditionOfCheckBagItemStarsLevel;
            _conditionMap[(int)ConditionCode.CHECKITEMNAMECOLOR] = ConditionOfCheckItemNameColor;
            _conditionMap[(int)ConditionCode.CHECKRANDOMNO] = ConditionOfCheckRandomNo;
            _conditionMap[(int)ConditionCode.CHECKUSEITEMBIND] = ConditionOfCheckItemBindUse;
            _conditionMap[(int)ConditionCode.CHECKITEMBIND] = ConditionOfCheckItemBind;
            _conditionMap[(int)ConditionCode.CHECKITEMSTATE] = ConditionOfCheckItemState;
            _conditionMap[(int)ConditionCode.CHECKPKPOINTEX] = ConditionOfCheckPkPoint;
            _conditionMap[(int)ConditionCode.CHECKDEATH] = ConditionOfCheckDeath;
            _conditionMap[(int)ConditionCode.CHECKMASKED] = ConditionOfCheckMasked;
            _conditionMap[(int)ConditionCode.CHECKMINE] = ConditionOfCheckMine;
            _conditionMap[(int)ConditionCode.CHECKFOUNDRYITEM] = ConditionOfCheckFoundryItem;
            _conditionMap[(int)ConditionCode.CHECKTAKEONITEM] = ConditionOfCheckTakeOnItem;
            _conditionMap[(int)ConditionCode.CHECKTAKEOFFITEM] = ConditionOfCheckTakeOffItem;
            _conditionMap[(int)ConditionCode.CHECKCURRTARGETRACE] = ConditionOfCheckCurrTargetRace;
            _conditionMap[(int)ConditionCode.REVIVESLAVE] = ConditionOfReviveSlave;
            _conditionMap[(int)ConditionCode.CHECKMAGICLVL] = ConditionOfCheckMagicLvl;
            _conditionMap[(int)ConditionCode.CHECKGROUPCLASS] = ConditionOfCheckGroupClass;
            _conditionMap[(int)ConditionCode.ISHIGH] = ConditionOfIsHigh;
            _conditionMap[(int)ConditionCode.CHECKBBCOUNT] = ConditionOfCheckSlaveListCount;
            _conditionMap[(int)ConditionCode.CHECKLUCKYPOINT] = ConditionOfCheckLuckyPoint;
            _conditionMap[(int)ConditionCode.CHECKSKILL] = ConditionOfCheckSkill;
            _conditionMap[(int)ConditionCode.INDEXOF] = ConditionOfIndexOf;
            _conditionMap[(int)ConditionCode.CHECKBAGITEMINLIST] = ConditionOfCheckBagItemInList;
            _conditionMap[(int)ConditionCode.CHECKDURAEVA] = ConditionOfCheckDuraEva;
            _conditionMap[(int)ConditionCode.CHECKDIEMON] = ConditionOfCheckDieMon;
            _conditionMap[(int)ConditionCode.CHECKKILLPLAYMON] = ConditionOfCheckKillPlayMon;
            _conditionMap[(int)ConditionCode.CHECKKILLMONNAME] = ConditionOfCheckKillMonName;
            _conditionMap[(int)ConditionCode.CHECKKILLSLAVENAME] = ConditionOfCheckKillSlaveName;
            _conditionMap[(int)ConditionCode.SCHECKDEATHPLAYMON] = ConditionOfCheckKillMonName;
            _conditionMap[(int)ConditionCode.KILLBYHUM] = ConditionOfKillByHum;
            _conditionMap[(int)ConditionCode.KILLBYMON] = ConditionOfKillByMon;
            _conditionMap[(int)ConditionCode.IsSameGuildOnMap] = ConditionOfIsSameGuildOnMap;
            _conditionMap[(int)ConditionCode.IsDummy] = ConditionOfIsDummy;
            _conditionMap[(int)ConditionCode.ISAI] = ConditionOfIsDummy;
            _conditionMap[(int)ConditionCode.CHECKHEROGROUP] = ConditionOfCheckHaveHero;
            _conditionMap[(int)ConditionCode.ISOFFLINEMODE] = ConditionOfIsOfflineMode;
            _conditionMap[(int)ConditionCode.MONTHOFYEAR] = ConditionOfMonthOfYear;
            _conditionMap[(int)ConditionCode.DAYOFMONTH] = ConditionOfDayOfMonth;
            _conditionMap[(int)ConditionCode.CHECKHUMBAG] = ConditionOfCheckHumBag;
            _conditionMap[(int)ConditionCode.CHECKRECALL] = ConditionOfCheckRecall;
            _conditionMap[(int)ConditionCode.CHECKSIGNMAP] = ConditionOfCheckSignMap;
            _conditionMap[(int)ConditionCode.CHECKMAPMOVE] = ConditionOfCheckMapMove;
            _conditionMap[(int)ConditionCode.CHECKATTACKMODE] = ConditionOfCheckAttackMode;
            _conditionMap[(int)ConditionCode.CHECKITEMDURA] = ConditionOfCheckItemDura;
            RegisterUnsupportedCompatibilityConditions();
        }

        private void RegisterUnsupportedCompatibilityConditions()
        {
            ConditionCode[] unsupportedConditions =
            [
                ConditionCode.STARTDAILYQUEST,
                ConditionCode.CHECKDAILYQUEST,
                ConditionCode.CHECKWEAPONATOM,
                ConditionCode.CHECKWEAPONMCTYPE,
                ConditionCode.CHECKREFINEITEM,
                ConditionCode.HASWEAPONATOM,
                ConditionCode.CANHAVESHOOTER,
                ConditionCode.CHECKSHOOTER,
                ConditionCode.CHECKSAVEDSHOOTER,
                ConditionCode.CANCHARGESHOOTER,
                ConditionCode.CHECKGMETERM,
                ConditionCode.CHECKOPENGME,
                ConditionCode.CHECKENTERGMEMAP,
                ConditionCode.ONERROR,
                ConditionCode.CHECKITEMLIMIT,
                ConditionCode.CHECKITEMLIMITCOUNT,
                ConditionCode.CHECKITEMNEWADDVALUE,
                ConditionCode.CHECKITEMNEWADDVALUECOUNT,
                ConditionCode.GETDUELMAP,
                ConditionCode.CHECKMAPDUELING,
                ConditionCode.CHECKHUMDUELING
            ];

            for (int i = 0; i < unsupportedConditions.Length; i++)
            {
                _conditionMap[(int)unsupportedConditions[i]] = ConditionOfUnsupported;
            }
        }

        private void ConditionOfCheckDuraEva(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            int count = 0;
            int totalDura = 0;
            int maxDura = 0;
            playerActor.QuestCheckItem(questConditionInfo.sParam1, ref count, ref totalDura, ref maxDura);
            success = count > 0 && HUtil32.Round(totalDura / count / 1000.0) >= questConditionInfo.nParam2;
        }

        private void ConditionOfUnsupported(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string command = string.IsNullOrEmpty(questConditionInfo.CommandName)
                ? ((ConditionCode)questConditionInfo.CmdCode).ToString()
                : questConditionInfo.CommandName;
            LogService.Debug($"GOM兼容条件[{command}]当前无服务端实现，按失败处理。");
            success = false;
        }

        private void ConditionOfCheckDieMon(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = string.IsNullOrEmpty(questConditionInfo.sParam1)
                || playerActor.LastHiter != null
                && string.Equals(playerActor.LastHiter.ChrName, questConditionInfo.sParam1, StringComparison.OrdinalIgnoreCase);
        }

        private void ConditionOfCheckDeath(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor.Death || playerActor.Ghost;
        }

        private void ConditionOfCheckKillPlayMon(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = string.IsNullOrEmpty(questConditionInfo.sParam1)
                || playerActor.TargetCret != null
                && string.Equals(playerActor.TargetCret.ChrName, questConditionInfo.sParam1, StringComparison.OrdinalIgnoreCase);
        }

        private void ConditionOfCheckKillMonName(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string monName = GetLineVariableText(playerActor, GetConditionArg(questConditionInfo, 0));
            GetVarValue(playerActor, monName, ref monName);
            success = !string.IsNullOrEmpty(playerActor.LastKillMonName)
                && (string.IsNullOrEmpty(monName)
                    || string.Equals(playerActor.LastKillMonName, monName, StringComparison.OrdinalIgnoreCase));
            if (success && HUtil32.StrToInt(GetConditionArg(questConditionInfo, 1), 0) == 1)
            {
                playerActor.LastKillMonName = string.Empty;
            }
        }

        private void ConditionOfCheckKillSlaveName(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string slaveName = GetLineVariableText(playerActor, GetConditionArg(questConditionInfo, 0));
            GetVarValue(playerActor, slaveName, ref slaveName);
            success = !string.IsNullOrEmpty(playerActor.LastKillSlaveName)
                && (string.IsNullOrEmpty(slaveName)
                    || string.Equals(playerActor.LastKillSlaveName, slaveName, StringComparison.OrdinalIgnoreCase));
            if (success && HUtil32.StrToInt(GetConditionArg(questConditionInfo, 1), 0) == 1)
            {
                playerActor.LastKillSlaveName = string.Empty;
            }
        }

        private void ConditionOfCheckRecall(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string chrName = GetLineVariableText(playerActor, GetConditionArg(questConditionInfo, 0));
            GetVarValue(playerActor, chrName, ref chrName);
            IPlayerActor targetPlayer = string.IsNullOrWhiteSpace(chrName) || string.Equals(chrName, "SELF", StringComparison.OrdinalIgnoreCase)
                ? playerActor
                : SystemShare.WorldEngine.GetPlayObject(chrName);
            if (targetPlayer?.Envir == null)
            {
                return;
            }

            success = targetPlayer.Envir.Flag.NoReCall
                || targetPlayer.Envir.Flag.NoGuildReCall
                || targetPlayer.Envir.Flag.boNODEARRECALL
                || targetPlayer.Envir.Flag.MasterReCall;
        }

        private void ConditionOfKillByHum(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor.LastHiter == null || playerActor.LastHiter.Race == ActorRace.Play;
        }

        private void ConditionOfKillByMon(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor.LastHiter == null || playerActor.LastHiter.Race != ActorRace.Play;
        }

        private void ConditionOfCheckCurrTargetRace(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string method = GetConditionArg(questConditionInfo, 0);
            int race = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 1), int.MinValue);
            if (playerActor?.LastHiter == null || string.IsNullOrWhiteSpace(method) || race == int.MinValue)
            {
                return;
            }

            success = CompareScriptValue(playerActor.LastHiter.Race, method, race);
        }

        private void ConditionOfIsDummy(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor != null && playerActor.IsRobot;
        }

        private void ConditionOfCheckHaveHero(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor is not IRobotPlayer robotPlayer || robotPlayer.IsDummyHero)
            {
                return;
            }

            if (robotPlayer.DummyHero is not IPlayerActor dummyHero)
            {
                return;
            }

            success = dummyHero.Master == playerActor && !dummyHero.Death && !dummyHero.Ghost;
        }

        private static IRobotPlayerSystem GetDummySystem()
        {
            return (SystemShare.ServiceProvider?.GetService(typeof(IRobotPlayerSystem)) as IRobotPlayerSystem)
                ?? (SystemShare.AutoBot as IRobotPlayerSystem);
        }

        private void ConditionOfCheckDummyCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                return;
            }

            string method = GetConditionArg(questConditionInfo, 0);
            int compareCount = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 1), int.MinValue);
            if (string.IsNullOrWhiteSpace(method) || compareCount == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKDUMMYCOUNT);
                return;
            }

            success = CompareScriptValue(robotSystem.RobotPlayerCount, method, compareCount);
        }

        private void ConditionOfCheckMapDummyCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                return;
            }

            string mapName = ResolveConditionText(playerActor, GetConditionArg(questConditionInfo, 0));
            string method = GetConditionArg(questConditionInfo, 1);
            int compareCount = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 2), int.MinValue);
            if (string.IsNullOrWhiteSpace(mapName) || string.IsNullOrWhiteSpace(method) || compareCount == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMAPDUMMYCOUNT);
                return;
            }

            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMAPDUMMYCOUNT);
                return;
            }

            success = CompareScriptValue(robotSystem.GetMapDummyCount(envir.MapName), method, compareCount);
        }

        private void ConditionOfIsOfflineMode(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor != null && playerActor.OffLineFlag;
        }

        private void ConditionOfMonthOfYear(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = CheckDatePartInRange(normNpc, playerActor, questConditionInfo, DateTime.Now.Month, 1, 12, ConditionCode.MONTHOFYEAR);
        }

        private void ConditionOfDayOfMonth(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = CheckDatePartInRange(normNpc, playerActor, questConditionInfo, DateTime.Now.Day, 1, 31, ConditionCode.DAYOFMONTH);
        }

        private void ConditionOfIsSameGuildOnMap(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor.MyGuild == null)
            {
                return;
            }

            string mapName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            if (string.IsNullOrEmpty(mapName))
            {
                mapName = playerActor.MapName;
            }

            bool foundHuman = false;
            foreach (IPlayerActor mapPlayer in SystemShare.WorldEngine.GetPlayObjects())
            {
                if (mapPlayer == null || !string.Equals(mapPlayer.MapName, mapName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foundHuman = true;
                if (mapPlayer.MyGuild == null || !string.Equals(mapPlayer.MyGuild.GuildName, playerActor.MyGuild.GuildName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            success = foundHuman;
        }

        private void ConditionOfCheckLuckyPoint(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor.BodyLuckLevel < questConditionInfo.nParam1;
        }

        private void ConditionOfDayTime(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (string.Compare(questConditionInfo.sParam1, ScriptFlagConst.sSUNRAISE, StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (SystemShare.GameTime != 0)
                {
                    success = false;
                }
            }
            if (string.Compare(questConditionInfo.sParam1, ScriptFlagConst.sDAY, StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (SystemShare.GameTime != 1)
                {
                    success = false;
                }
            }
            if (string.Compare(questConditionInfo.sParam1, ScriptFlagConst.sSUNSET, StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (SystemShare.GameTime != 2)
                {
                    success = false;
                }
            }
            if (string.Compare(questConditionInfo.sParam1, ScriptFlagConst.sNIGHT, StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (SystemShare.GameTime != 3)
                {
                    success = false;
                }
            }
        }

        private void ConditionOfCheckOpen(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            int n14 = HUtil32.StrToInt(questConditionInfo.sParam1, 0);
            int n18 = HUtil32.StrToInt(questConditionInfo.sParam2, 0);
            int n10 = playerActor.GetQuestUnitOpenStatus(n14);
            success = n10 == 0 ? n18 == 0 : n18 != 0;
        }

        private void ConditionOfCheckSlaveListCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            if (!string.IsNullOrEmpty(questConditionInfo.sParam2))
            {
                ConditionOfCheckSlaveCount(normNpc, playerActor, questConditionInfo, ref success);
                return;
            }

            int count = HUtil32.StrToInt(questConditionInfo.sParam1, -1);
            if (count < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam1, ref count);
            }
            if (count < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKBBCOUNT);
                return;
            }

            success = playerActor.SlaveList.Count >= count;
        }

        private void ConditionOfCheckMonRecall(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor?.SlaveList == null)
            {
                return;
            }

            string arg0 = GetConditionArg(questConditionInfo, 0);
            string arg1 = GetConditionArg(questConditionInfo, 1);
            string arg2 = GetConditionArg(questConditionInfo, 2);
            int slaveCount = playerActor.SlaveList.Count;
            if (string.IsNullOrWhiteSpace(arg0))
            {
                success = slaveCount > 0;
                return;
            }

            if (IsCompareOperator(arg0))
            {
                int compareCount = ResolveConditionInt(playerActor, arg1, int.MinValue);
                if (compareCount == int.MinValue)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMONRECALL);
                    return;
                }

                success = CompareScriptValue(slaveCount, arg0, compareCount);
                return;
            }

            int expectedCount = ResolveConditionInt(playerActor, arg0, int.MinValue);
            if (expectedCount != int.MinValue)
            {
                success = slaveCount >= expectedCount;
                return;
            }

            string monName = ResolveConditionText(playerActor, arg0);
            if (string.IsNullOrWhiteSpace(monName))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMONRECALL);
                return;
            }

            int namedCount = CountRecalledMonster(playerActor, monName);
            if (string.IsNullOrWhiteSpace(arg1))
            {
                success = namedCount > 0;
                return;
            }

            string compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
            string compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
            int compareValue = ResolveConditionInt(playerActor, compareArg, int.MinValue);
            if (compareValue == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMONRECALL);
                return;
            }

            success = CompareScriptValue(namedCount, compareMethod, compareValue);
        }

        private static int CountRecalledMonster(IPlayerActor playerActor, string monName)
        {
            int result = 0;
            for (int i = 0; i < playerActor.SlaveList.Count; i++)
            {
                IActor slave = playerActor.SlaveList[i];
                if (slave != null && !slave.Death && !slave.Ghost && string.Equals(slave.ChrName, monName, StringComparison.OrdinalIgnoreCase))
                {
                    result++;
                }
            }
            return result;
        }

        private void ConditionOfIsHigh(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (string.IsNullOrEmpty(questConditionInfo.sParam1))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.ISHIGH);
                return;
            }
            char cMode = questConditionInfo.sParam1[0];
            switch (cMode)
            {
                case 'L':
                    success = SystemShare.HighLevelHuman == playerActor.ActorId;
                    break;
                case 'P':
                    success = SystemShare.HighPKPointHuman == playerActor.ActorId;
                    break;
                case 'D':
                    success = SystemShare.HighDCHuman == playerActor.ActorId;
                    break;
                case 'M':
                    success = SystemShare.HighMCHuman == playerActor.ActorId;
                    break;
                case 'S':
                    success = SystemShare.HighSCHuman == playerActor.ActorId;
                    break;
                default:
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.ISHIGH);
                    break;
            }
        }

        private void ConditionOfCheckGroupClass(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nCount = 0;
            PlayerJob nJob = PlayerJob.None;
            IPlayerActor IPlayerActorEx;
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, ScriptFlagConst.sWarrior))
            {
                nJob = PlayerJob.Warrior;
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, ScriptFlagConst.sWizard))
            {
                nJob = PlayerJob.Wizard;
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, ScriptFlagConst.sTaos))
            {
                nJob = PlayerJob.Taoist;
            }
            if (nJob < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ExecutionCode.ChangeJob.ToString());
                return;
            }
            if (playerActor.GroupOwner != 0)
            {
                for (int i = 0; i < playerActor.GroupMembers.Count; i++)
                {
                    IPlayerActorEx = playerActor.GroupMembers[i];
                    if (IPlayerActorEx.Job == nJob)
                    {
                        nCount++;
                    }
                }
            }
            char cMethod = questConditionInfo.sParam2[0];
            switch (cMethod)
            {
                case '=':
                    if (nCount == questConditionInfo.nParam3)
                    {
                        success = true;
                    }
                    break;
                case '>':
                    if (nCount > questConditionInfo.nParam3)
                    {
                        success = true;
                    }
                    break;
                case '<':
                    if (nCount < questConditionInfo.nParam3)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (nCount >= questConditionInfo.nParam3)
                    {
                        success = true;
                    }
                    break;
            }
        }


        private void ConditionOfCheckMagicLvl(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            UserMagic UserMagic;
            for (int i = 0; i < playerActor.MagicList.Count; i++)
            {
                UserMagic = playerActor.MagicList[i];
                if (string.Compare(UserMagic.Magic.MagicName, questConditionInfo.sParam1, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    if (UserMagic.Level == questConditionInfo.nParam2)
                    {
                        success = true;
                    }
                    break;
                }
            }
        }

        private void ConditionOfCheckMagic(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string magicName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            GetVarValue(playerActor, magicName, ref magicName);
            if (string.IsNullOrWhiteSpace(magicName))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMAGIC);
                return;
            }

            success = playerActor.GetMagicInfo(magicName.Trim()) != null;
        }

        private void ConditionOfCheckHorse(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string compareText = GetConditionArg(questConditionInfo, 0);
            if (string.IsNullOrWhiteSpace(compareText))
            {
                success = playerActor.HorseType > 0;
                return;
            }

            string method = "=";
            int compareValue = HUtil32.StrToInt(compareText, -1);
            string compareSource = compareText;
            if (!string.IsNullOrWhiteSpace(GetConditionArg(questConditionInfo, 1)))
            {
                method = compareText;
                compareSource = GetConditionArg(questConditionInfo, 1);
                compareValue = HUtil32.StrToInt(compareSource, -1);
            }
            if (compareValue < 0)
            {
                GetVarValue(playerActor, compareSource, ref compareValue);
            }
            if (compareValue < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKHORSE);
                success = false;
                return;
            }

            success = CompareScriptValue(playerActor.HorseType, method, compareValue);
        }

        private void ConditionOfCheckRiding(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor.OnHorse;
        }

        private void ConditionOfReviveSlave(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string s18;
            FileInfo myFile;
            StringList LoadList;
            string Petname = string.Empty;
            string lvl = string.Empty;
            string lvlexp = string.Empty;
            string sFileName = SystemShare.GetEnvirFilePath("PetData", playerActor.ChrName + ".txt");
            if (File.Exists(sFileName))
            {
                LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (int i = 0; i < LoadList.Count; i++)
                {
                    s18 = LoadList[i].Trim();
                    if ((!string.IsNullOrEmpty(s18)) && (s18[1] != ';'))
                    {
                        s18 = HUtil32.GetValidStr3(s18, ref Petname, HUtil32.Backslash);
                        s18 = HUtil32.GetValidStr3(s18, ref lvl, HUtil32.Backslash);
                        s18 = HUtil32.GetValidStr3(s18, ref lvlexp, HUtil32.Backslash);
                        // playerActor.ReviveSlave(PetName,StrToInt(lvl,0),StrToInt(lvlexp,0),nslavecount,10 * 24 * 60 * 60);
                    }
                }
                if (LoadList.Count > 0)
                {
                    success = true;
                    myFile = new FileInfo(sFileName);
                    StreamWriter _W_0 = myFile.CreateText();
                    _W_0.Close();
                }
            }
        }

        private void ConditionOfCheckPos(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nX = questConditionInfo.nParam2;
            int nY = questConditionInfo.nParam3;
            if ((questConditionInfo.sParam1 == playerActor.MapName) && (nX == playerActor.CurrX) && (nY == playerActor.CurrY))
            {
                success = true;
            }
            else
            {
                success = false;
            }
        }

        private void ConditionOfCheckItemAddValue(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string whereArg = GetConditionArg(questConditionInfo, 0);
            int nWhere = HUtil32.StrToInt(whereArg, int.MinValue);
            if (nWhere == int.MinValue)
            {
                GetVarValue(playerActor, whereArg, ref nWhere);
            }

            string attrArg = GetConditionArg(questConditionInfo, 1);
            int attrIndex = HUtil32.StrToInt(attrArg, -1);
            if (attrIndex < 0)
            {
                GetVarValue(playerActor, attrArg, ref attrIndex);
            }

            string compareArg = GetConditionArg(questConditionInfo, 3);
            int compareValue = HUtil32.StrToInt(compareArg, int.MinValue);
            if (compareValue == int.MinValue)
            {
                GetVarValue(playerActor, compareArg, ref compareValue);
            }

            if (nWhere < -1 || nWhere >= playerActor.UseItems.Length || attrIndex < 0 || attrIndex > 14 || compareValue == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMADDVALUE);
                return;
            }

            UserItem userItem = nWhere == -1 ? GetSelectedDlgItem(playerActor) : playerActor.UseItems[nWhere];
            if (userItem == null || userItem.Index == 0 || userItem.Desc == null)
            {
                return;
            }

            int currentValue;
            if (attrIndex == 14)
            {
                currentValue = HUtil32.Round(userItem.Dura / 1000.0);
            }
            else if (attrIndex < userItem.Desc.Length)
            {
                currentValue = userItem.Desc[attrIndex];
            }
            else
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMADDVALUE);
                return;
            }

            string saveArg = GetConditionArg(questConditionInfo, 4);
            if (!string.IsNullOrWhiteSpace(saveArg) && !SetConditionScriptVariable(playerActor, saveArg, currentValue))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMADDVALUE);
                return;
            }

            success = CompareScriptValue(currentValue, GetConditionArg(questConditionInfo, 2), compareValue);
        }

        private void ConditionOfCheckItemAddValueEx(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string whereArg = GetConditionArg(questConditionInfo, 0);
            int nWhere = HUtil32.StrToInt(whereArg, int.MinValue);
            if (nWhere == int.MinValue)
            {
                GetVarValue(playerActor, whereArg, ref nWhere);
            }

            string compareArg = GetConditionArg(questConditionInfo, 2);
            int compareValue = HUtil32.StrToInt(compareArg, int.MinValue);
            if (compareValue == int.MinValue)
            {
                GetVarValue(playerActor, compareArg, ref compareValue);
            }

            if (nWhere < 0 || nWhere >= playerActor.UseItems.Length || compareValue == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMADDVALUEEX);
                return;
            }

            UserItem userItem = playerActor.UseItems[nWhere];
            if (userItem == null || userItem.Index == 0 || userItem.Desc == null)
            {
                return;
            }

            int attrSum = 0;
            int lastAttrIndex = nWhere == ItemLocation.Weapon ? 2 : 4;
            for (int i = 0; i <= lastAttrIndex && i < userItem.Desc.Length; i++)
            {
                attrSum += userItem.Desc[i];
            }

            success = CompareScriptValue(attrSum, GetConditionArg(questConditionInfo, 1), compareValue);
        }

        private void ConditionOfCheckRefineWeapon(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            UserItem weapon = playerActor.UseItems[ItemLocation.Weapon];
            if (weapon == null || weapon.Index <= 0 || weapon.Desc == null || weapon.Desc.Length <= 5)
            {
                return;
            }

            int dc = weapon.Desc[0];
            int mc = weapon.Desc[1];
            int sc = weapon.Desc[2];
            int hit = weapon.Desc[5];
            int total = dc + mc + sc + hit;

            string arg0 = GetConditionArg(questConditionInfo, 0);
            string arg1 = GetConditionArg(questConditionInfo, 1);
            string arg2 = GetConditionArg(questConditionInfo, 2);
            string arg3 = GetConditionArg(questConditionInfo, 3);

            if (string.IsNullOrWhiteSpace(arg0))
            {
                success = total > 0;
                return;
            }

            if (IsCompareOperator(arg0))
            {
                int compareTotal = ResolveConditionInt(playerActor, arg1, int.MinValue);
                if (compareTotal == int.MinValue)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKREFINEWEAPON);
                    return;
                }

                success = CompareScriptValue(total, arg0, compareTotal);
                return;
            }

            bool allowNumericSelector = IsCompareOperator(arg1) || string.IsNullOrWhiteSpace(arg2);
            if (TryGetRefineWeaponAttrValue(weapon, ResolveConditionText(playerActor, arg0), allowNumericSelector, out int attrValue))
            {
                if (string.IsNullOrWhiteSpace(arg1))
                {
                    success = attrValue > 0;
                    return;
                }

                string compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
                string compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
                int compareValue = ResolveConditionInt(playerActor, compareArg, int.MinValue);
                if (compareValue == int.MinValue)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKREFINEWEAPON);
                    return;
                }

                success = CompareScriptValue(attrValue, compareMethod, compareValue);
                return;
            }

            int expectedDc = ResolveConditionInt(playerActor, arg0, int.MinValue);
            int expectedMc = ResolveConditionInt(playerActor, arg1, int.MinValue);
            int expectedSc = ResolveConditionInt(playerActor, arg2, int.MinValue);
            int expectedHit = string.IsNullOrWhiteSpace(arg3)
                ? 0
                : ResolveConditionInt(playerActor, arg3, int.MinValue);
            if (expectedDc == int.MinValue || expectedMc == int.MinValue || expectedSc == int.MinValue || expectedHit == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKREFINEWEAPON);
                return;
            }

            success = dc == expectedDc && mc == expectedMc && sc == expectedSc && hit == expectedHit;
        }

        private void ConditionOfCheckWeaponLevel(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            UserItem weapon = playerActor.UseItems[ItemLocation.Weapon];
            if (weapon == null || weapon.Index <= 0 || weapon.Desc == null || weapon.Desc.Length <= ItemAttr.WeaponUpgrade)
            {
                return;
            }

            int dc = weapon.Desc[0];
            int mc = weapon.Desc[1];
            int sc = weapon.Desc[2];
            int total = dc + mc + sc;
            int pendingStatus = weapon.Desc[ItemAttr.WeaponUpgrade];

            string arg0 = GetConditionArg(questConditionInfo, 0);
            string arg1 = GetConditionArg(questConditionInfo, 1);
            string arg2 = GetConditionArg(questConditionInfo, 2);
            string arg3 = GetConditionArg(questConditionInfo, 3);

            if (string.IsNullOrWhiteSpace(arg0))
            {
                success = total > 0 || pendingStatus > 0;
                return;
            }

            if (IsCompareOperator(arg0))
            {
                int compareTotal = ResolveConditionInt(playerActor, arg1, int.MinValue);
                if (compareTotal == int.MinValue)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKWEAPONLEVEL);
                    return;
                }

                success = CompareScriptValue(total, arg0, compareTotal);
                return;
            }

            bool allowNumericSelector = IsCompareOperator(arg1) || string.IsNullOrWhiteSpace(arg2);
            if (TryGetWeaponLevelAttrValue(weapon, ResolveConditionText(playerActor, arg0), allowNumericSelector, out int attrValue))
            {
                if (string.IsNullOrWhiteSpace(arg1))
                {
                    success = attrValue > 0;
                    return;
                }

                string compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
                string compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
                int compareValue = ResolveConditionInt(playerActor, compareArg, int.MinValue);
                if (compareValue == int.MinValue)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKWEAPONLEVEL);
                    return;
                }

                success = CompareScriptValue(attrValue, compareMethod, compareValue);
                return;
            }

            int expectedDc = ResolveConditionInt(playerActor, arg0, int.MinValue);
            int expectedMc = ResolveConditionInt(playerActor, arg1, int.MinValue);
            int expectedSc = ResolveConditionInt(playerActor, arg2, int.MinValue);
            int expectedPending = string.IsNullOrWhiteSpace(arg3)
                ? pendingStatus
                : ResolveConditionInt(playerActor, arg3, int.MinValue);
            if (expectedDc == int.MinValue || expectedMc == int.MinValue || expectedSc == int.MinValue || expectedPending == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKWEAPONLEVEL);
                return;
            }

            success = dc == expectedDc && mc == expectedMc && sc == expectedSc && pendingStatus == expectedPending;
        }

        private static bool TryGetWeaponLevelAttrValue(UserItem weapon, string selector, bool allowNumericSelector, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(selector))
            {
                return false;
            }

            int attrIndex = selector.Trim().ToUpperInvariant() switch
            {
                "DC" => 0,
                "MC" => 1,
                "SC" => 2,
                "UPGRADE" or "STATUS" or "PENDING" => ItemAttr.WeaponUpgrade,
                _ => -1
            };

            if (attrIndex < 0 && allowNumericSelector)
            {
                int numericSelector = HUtil32.StrToInt(selector, -1);
                attrIndex = numericSelector is 0 or 1 or 2 or ItemAttr.WeaponUpgrade ? numericSelector : -1;
            }

            if (attrIndex < 0 || weapon.Desc == null || attrIndex >= weapon.Desc.Length)
            {
                return false;
            }

            value = weapon.Desc[attrIndex];
            return true;
        }

        private static bool TryGetRefineWeaponAttrValue(UserItem weapon, string selector, bool allowNumericSelector, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(selector))
            {
                return false;
            }

            int attrIndex = selector.Trim().ToUpperInvariant() switch
            {
                "DC" => 0,
                "MC" => 1,
                "SC" => 2,
                "HIT" or "ACCURATE" or "ACCURACY" => 5,
                _ => -1
            };

            if (attrIndex < 0 && allowNumericSelector)
            {
                int numericSelector = HUtil32.StrToInt(selector, -1);
                attrIndex = numericSelector is 0 or 1 or 2 or 5 ? numericSelector : -1;
            }

            if (attrIndex < 0 || weapon.Desc == null || attrIndex >= weapon.Desc.Length)
            {
                return false;
            }

            value = weapon.Desc[attrIndex];
            return true;
        }

        private void ConditionOfCheckUseItemStarsLevel(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            bool legacySyntax = string.Equals(questConditionInfo.CommandName, "CHECKITEMUPGRADECOUNT", StringComparison.OrdinalIgnoreCase)
                || (questConditionInfo.Args != null && questConditionInfo.Args.Length >= 4 && IsLegacyItemUpgradeCountSyntax(questConditionInfo.Args[0]));

            if (legacySyntax)
            {
                int mode = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 0), int.MinValue);
                int nWhere = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 1), int.MinValue);
                string method = GetConditionArg(questConditionInfo, 2);
                int compareValue = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 3), int.MinValue);
                if (!TryGetUpgradeCountItemByMode(playerActor, mode, nWhere, out UserItem upgradeItem) || compareValue == int.MinValue)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKUSEITEMSTARSLEVEL);
                    return;
                }

                int currentValue = GetUserItemUpgradeCount(upgradeItem);
                success = CompareScriptValue(currentValue, method, compareValue);
                return;
            }

            int where = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 0), int.MinValue);
            string compareMethod = GetConditionArg(questConditionInfo, 1);
            int targetValue = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 2), int.MinValue);
            if (where < -1 || where >= playerActor.UseItems.Length || targetValue == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKUSEITEMSTARSLEVEL);
                return;
            }

            UserItem userItem = where == -1 ? GetSelectedDlgItem(playerActor) : playerActor.UseItems[where];
            if (userItem == null || userItem.Index <= 0)
            {
                return;
            }

            success = CompareScriptValue(GetUserItemUpgradeCount(userItem), compareMethod, targetValue);
        }

        private void ConditionOfCheckBagItemStarsLevel(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string selector = ResolveConditionText(playerActor, GetConditionArg(questConditionInfo, 0));
            string method = GetConditionArg(questConditionInfo, 1);
            int compareValue = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 2), int.MinValue);
            if (compareValue == int.MinValue || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKBAGITEMSTARSLEVEL);
                return;
            }

            if (!TryGetBagUpgradeCountItem(playerActor, selector, out UserItem userItem))
            {
                return;
            }

            success = CompareScriptValue(GetUserItemUpgradeCount(userItem), method, compareValue);
        }

        private void ConditionOfCheckItemNameColor(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int where = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 0), int.MinValue);
            int colorIndex = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 1), int.MinValue);
            if (where < -1 || where >= playerActor.UseItems.Length || colorIndex < 0 || colorIndex > byte.MaxValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMNAMECOLOR);
                return;
            }

            UserItem userItem = where == -1 ? GetSelectedDlgItem(playerActor) : playerActor.UseItems[where];
            if (userItem == null || userItem.Index <= 0)
            {
                return;
            }

            int actualRgb = (userItem.ColorR << 16) | (userItem.ColorG << 8) | userItem.ColorB;
            if (colorIndex == 0)
            {
                success = actualRgb == 0;
                return;
            }

            if (!ExecutionProcessingSys.TryGetItemNameColorRgb(colorIndex, out int expectedRgb))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMNAMECOLOR);
                return;
            }

            success = actualRgb == expectedRgb;
        }

        private void ConditionOfCheckMine(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string itemName = ResolveConditionText(playerActor, GetConditionArg(questConditionInfo, 0));
            int itemCount = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 1), -1);
            int mineDura = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 2), -1);
            if (string.IsNullOrWhiteSpace(itemName) || itemCount <= 0 || mineDura <= 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMINE);
                return;
            }

            success = ExecutionProcessingSys.CountMineItems(playerActor, itemName, mineDura) >= itemCount;
        }

        private void ConditionOfCheckFoundryItem(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string itemName = ResolveConditionText(playerActor, GetConditionArg(questConditionInfo, 0));
            FoundryItemHelper.SetFoundryContext(playerActor, itemName);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKFOUNDRYITEM);
                return;
            }

            if (!FoundryItemHelper.TryGetRecipe(itemName, out IList<MakeItem> recipe))
            {
                return;
            }

            success = FoundryItemHelper.HasEnoughMaterials(playerActor, recipe, out _);
        }

        private void ConditionOfCheckMasked(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string expectedArg = GetConditionArg(questConditionInfo, 0);
            if (string.IsNullOrWhiteSpace(expectedArg))
            {
                success = playerActor.ObMode;
                return;
            }

            if (!TryResolveScriptBool(playerActor, expectedArg, out bool expected))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMASKED);
                success = false;
                return;
            }

            success = playerActor.ObMode == expected;
        }

        private void ConditionOfCheckAttackMode(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int mode = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 0), int.MinValue);
            if (mode < (int)AttackMode.HAM_ALL || mode > (int)AttackMode.HAM_PKATTACK)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKATTACKMODE);
                return;
            }

            success = (int)playerActor.AttatckMode == mode;
        }

        private void ConditionOfCheckItemDura(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int where = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 0), int.MinValue);
            string method = GetConditionArg(questConditionInfo, 1);
            int compareDura = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 2), int.MinValue);
            int mode = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 3), 0);
            if (where < ItemLocation.Dress
                || where > ItemLocation.Charm
                || where >= playerActor.UseItems.Length
                || !IsCompareOperator(method)
                || compareDura < 0
                || compareDura > 65000
                || mode is < 0 or > 1)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMDURA);
                return;
            }

            UserItem userItem = playerActor.UseItems[where];
            if (userItem == null || userItem.Index <= 0)
            {
                return;
            }

            int currentDura = mode == 1 ? userItem.DuraMax : userItem.Dura;
            success = CompareScriptValue(currentDura, method, compareDura);
        }

        private static bool IsLegacyItemUpgradeCountSyntax(string value)
        {
            return string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "1", StringComparison.OrdinalIgnoreCase);
        }

        private static int GetUserItemUpgradeCount(UserItem userItem)
        {
            if (userItem?.Desc == null || userItem.Desc.Length <= 9)
            {
                return 0;
            }

            return userItem.Desc[9];
        }

        private static bool TryGetUpgradeCountItemByMode(IPlayerActor playerActor, int mode, int nWhere, out UserItem userItem)
        {
            userItem = null;
            if (mode == 0)
            {
                userItem = GetSelectedDlgItem(playerActor);
                return userItem != null && userItem.Index > 0;
            }

            if (mode == 1 && nWhere >= 0 && nWhere < playerActor.UseItems.Length)
            {
                userItem = playerActor.UseItems[nWhere];
                return userItem != null && userItem.Index > 0;
            }

            return false;
        }

        private bool TryGetBagUpgradeCountItem(IPlayerActor playerActor, string selector, out UserItem userItem)
        {
            userItem = null;
            if (string.IsNullOrWhiteSpace(selector))
            {
                return false;
            }

            if (string.Equals(selector, "OK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, "DLG", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, "SELECTED", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, "-1", StringComparison.OrdinalIgnoreCase))
            {
                userItem = GetSelectedDlgItem(playerActor);
                return userItem != null && userItem.Index > 0;
            }

            int selectorIndex = ResolveConditionInt(playerActor, selector, int.MinValue);
            if (selectorIndex == int.MinValue)
            {
                for (int i = 0; i < playerActor.ItemList.Count; i++)
                {
                    UserItem bagItem = playerActor.ItemList[i];
                    if (bagItem != null
                        && bagItem.Index > 0
                        && string.Equals(SystemShare.ItemSystem.GetStdItemName(bagItem.Index), selector, StringComparison.OrdinalIgnoreCase))
                    {
                        userItem = bagItem;
                        return true;
                    }
                }

                return false;
            }

            if (selectorIndex >= 0 && selectorIndex < playerActor.ItemList.Count)
            {
                userItem = playerActor.ItemList[selectorIndex];
                return userItem != null && userItem.Index > 0;
            }

            for (int i = 0; i < playerActor.ItemList.Count; i++)
            {
                UserItem bagItem = playerActor.ItemList[i];
                if (bagItem != null && bagItem.Index > 0 && bagItem.MakeIndex == selectorIndex)
                {
                    userItem = bagItem;
                    return true;
                }
            }

            return false;
        }

        private int ResolveConditionInt(IPlayerActor playerActor, string value, int defaultValue)
        {
            if (string.IsNullOrEmpty(value))
            {
                return defaultValue;
            }

            int result = HUtil32.StrToInt(value, int.MinValue);
            if (result != int.MinValue)
            {
                return result;
            }

            result = defaultValue;
            GetVarValue(playerActor, value, ref result);
            return result;
        }

        private string ResolveConditionText(IPlayerActor playerActor, string value)
        {
            string result = GetLineVariableText(playerActor, value ?? string.Empty);
            GetVarValue(playerActor, result, ref result);
            result = FoundryItemHelper.ResolveFoundryArgument(playerActor, result);
            return result?.Trim() ?? string.Empty;
        }

        private void ConditionOfCheckIputtem(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            UserItem userItem = GetSelectedDlgItem(playerActor);
            success = userItem != null && userItem.Index > 0;
        }

        private void ConditionOfCheckMemoryItem(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            UserItem userItem = GetSelectedDlgItem(playerActor);
            success = userItem != null && userItem.Index > 0 && ConditionOfCheckMemoryItemIsRememberItem(userItem);
        }

        private void ConditionOfCheckDlgItemName(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            UserItem userItem = GetSelectedDlgItem(playerActor);
            if (userItem == null || userItem.Index == 0)
            {
                return;
            }

            string itemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
            string checkName = questConditionInfo.sParam1;
            GetVarValue(playerActor, questConditionInfo.sParam1, ref checkName);
            success = string.Compare(itemName, checkName, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private void ConditionOfCheckTakeOnItem(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = CheckTakeTriggerItem(playerActor, questConditionInfo, playerActor?.TakeOnItemMakeIndex ?? 0);
        }

        private void ConditionOfCheckTakeOffItem(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = CheckTakeTriggerItem(playerActor, questConditionInfo, playerActor?.TakeOffItemMakeIndex ?? 0);
        }

        private bool CheckTakeTriggerItem(IPlayerActor playerActor, QuestConditionInfo questConditionInfo, int makeIndex)
        {
            if (playerActor == null || makeIndex <= 0)
            {
                return false;
            }

            string expectedName = ResolveConditionText(playerActor, GetConditionArg(questConditionInfo, 0));
            if (string.IsNullOrWhiteSpace(expectedName))
            {
                return false;
            }

            UserItem userItem = FindPlayerItemByMakeIndex(playerActor, makeIndex);
            if (userItem == null || userItem.Index <= 0)
            {
                return false;
            }

            string itemName = GetUserItemName(userItem);
            return string.Equals(itemName, expectedName, StringComparison.OrdinalIgnoreCase);
        }

        private static UserItem FindPlayerItemByMakeIndex(IPlayerActor playerActor, int makeIndex)
        {
            if (playerActor?.UseItems != null)
            {
                for (int i = 0; i < playerActor.UseItems.Length; i++)
                {
                    UserItem userItem = playerActor.UseItems[i];
                    if (userItem != null && userItem.MakeIndex == makeIndex)
                    {
                        return userItem;
                    }
                }
            }

            if (playerActor?.ItemList != null)
            {
                for (int i = 0; i < playerActor.ItemList.Count; i++)
                {
                    UserItem userItem = playerActor.ItemList[i];
                    if (userItem != null && userItem.MakeIndex == makeIndex)
                    {
                        return userItem;
                    }
                }
            }

            return null;
        }

        private static string GetUserItemName(UserItem userItem)
        {
            if (userItem == null || userItem.Index <= 0)
            {
                return string.Empty;
            }

            string itemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
            if (userItem.Desc != null && userItem.Desc.Length > 13 && userItem.Desc[13] == 1 && SystemShare.CustomItemMgr != null)
            {
                string customName = SystemShare.CustomItemMgr.GetCustomItemName(userItem.MakeIndex, userItem.Index);
                if (!string.IsNullOrEmpty(customName))
                {
                    itemName = customName;
                }
            }

            return itemName;
        }

        private void ConditionOfCheckDlgItemAddValue(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            UserItem userItem = GetSelectedDlgItem(playerActor);
            if (userItem == null || userItem.Desc == null)
            {
                return;
            }

            int attrIndex = HUtil32.StrToInt(GetConditionArg(questConditionInfo, 0), -1);
            if (attrIndex < 0)
            {
                GetVarValue(playerActor, GetConditionArg(questConditionInfo, 0), ref attrIndex);
            }

            int compareValue = HUtil32.StrToInt(GetConditionArg(questConditionInfo, 2), -1);
            if (compareValue < 0)
            {
                GetVarValue(playerActor, GetConditionArg(questConditionInfo, 2), ref compareValue);
            }

            if (attrIndex < 0 || attrIndex >= userItem.Desc.Length || compareValue < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKDLGITEMADDVALUE);
                return;
            }

            success = CompareScriptValue(userItem.Desc[attrIndex], GetConditionArg(questConditionInfo, 1), compareValue);
        }

        private void ConditionOfCheckDlgItemType(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            UserItem userItem = GetSelectedDlgItem(playerActor);
            if (userItem == null || userItem.Index <= 0)
            {
                return;
            }

            int itemType = HUtil32.StrToInt(GetConditionArg(questConditionInfo, 0), -1);
            if (itemType < 0)
            {
                GetVarValue(playerActor, GetConditionArg(questConditionInfo, 0), ref itemType);
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem == null || itemType < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, (ConditionCode)questConditionInfo.CmdCode);
                return;
            }

            success = stdItem.StdMode == itemType;
        }

        private void ConditionOfCheckItemBind(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string whereArg = GetConditionArg(questConditionInfo, 0);
            string resolvedWhereArg = GetLineVariableText(playerActor, whereArg);
            if (string.IsNullOrWhiteSpace(resolvedWhereArg))
            {
                resolvedWhereArg = whereArg;
            }
            resolvedWhereArg = resolvedWhereArg?.Trim() ?? string.Empty;
            int nWhere;
            if (string.Equals(resolvedWhereArg, "OK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolvedWhereArg, "DLG", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolvedWhereArg, "SELECTED", StringComparison.OrdinalIgnoreCase))
            {
                nWhere = -1;
            }
            else
            {
                nWhere = HUtil32.StrToInt(resolvedWhereArg, int.MinValue);
                if (nWhere == int.MinValue)
                {
                    GetVarValue(playerActor, resolvedWhereArg, ref nWhere);
                }
            }

            if (nWhere == int.MinValue || nWhere < -1 || nWhere >= playerActor.UseItems.Length)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMBIND);
                return;
            }

            UserItem userItem = nWhere == -1 ? GetSelectedDlgItem(playerActor) : playerActor.UseItems[nWhere];
            if (userItem == null || userItem.Index <= 0)
            {
                return;
            }

            success = IsItemBound(userItem);
        }

        private void ConditionOfCheckItemState(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string whereArg = GetConditionArg(questConditionInfo, 0);
            string resolvedWhereArg = GetLineVariableText(playerActor, whereArg);
            if (string.IsNullOrWhiteSpace(resolvedWhereArg))
            {
                resolvedWhereArg = whereArg;
            }
            resolvedWhereArg = resolvedWhereArg?.Trim() ?? string.Empty;
            int nWhere;
            if (string.Equals(resolvedWhereArg, "OK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolvedWhereArg, "DLG", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolvedWhereArg, "SELECTED", StringComparison.OrdinalIgnoreCase))
            {
                nWhere = -1;
            }
            else
            {
                nWhere = HUtil32.StrToInt(resolvedWhereArg, int.MinValue);
                if (nWhere == int.MinValue)
                {
                    GetVarValue(playerActor, resolvedWhereArg, ref nWhere);
                }
            }

            if (nWhere == int.MinValue || nWhere < -1 || nWhere >= playerActor.UseItems.Length)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMSTATE);
                return;
            }

            string stateArg = GetLineVariableText(playerActor, GetConditionArg(questConditionInfo, 1));
            if (string.IsNullOrWhiteSpace(stateArg))
            {
                stateArg = GetConditionArg(questConditionInfo, 1);
            }
            int stateType = HUtil32.StrToInt(stateArg, int.MinValue);
            if (stateType == int.MinValue)
            {
                GetVarValue(playerActor, stateArg, ref stateType);
            }

            if (!SystemShare.TryGetItemStateFlag(stateType, out int stateFlag))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMSTATE);
                return;
            }

            UserItem userItem = nWhere == -1 ? GetSelectedDlgItem(playerActor) : playerActor.UseItems[nWhere];
            success = userItem != null && userItem.Index > 0 && SystemShare.HasItemState(userItem, stateFlag);
        }

        private static UserItem GetSelectedDlgItem(IPlayerActor playerActor)
        {
            if (playerActor == null)
            {
                return null;
            }

            if (playerActor.DlgUserItem != null && (playerActor.DlgItemDetached || playerActor.ItemList.Contains(playerActor.DlgUserItem)))
            {
                return playerActor.DlgUserItem;
            }

            if (playerActor.DlgItemIndex <= 0)
            {
                return null;
            }

            for (int i = 0; i < playerActor.ItemList.Count; i++)
            {
                UserItem userItem = playerActor.ItemList[i];
                if (userItem != null && userItem.MakeIndex == playerActor.DlgItemIndex)
                {
                    playerActor.DlgUserItem = userItem;
                    return userItem;
                }
            }

            return null;
        }

        private static bool IsItemBound(UserItem userItem)
        {
            return ContainsItemBind(SystemShare.ItemBindAccount, userItem)
                   || ContainsItemBind(SystemShare.ItemBindIPaddr, userItem)
                   || ContainsItemBind(SystemShare.ItemBindChrName, userItem)
                   || ContainsItemBind(SystemShare.ItemBindDieNoDropName, userItem);
        }

        private static bool ContainsItemBind(IList<ItemBind> itemBindList, UserItem userItem)
        {
            if (itemBindList == null || userItem == null)
            {
                return false;
            }

            for (int i = 0; i < itemBindList.Count; i++)
            {
                ItemBind itemBind = itemBindList[i];
                if (itemBind != null && itemBind.nItemIdx == userItem.Index && itemBind.nMakeIdex == userItem.MakeIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private void ConditionOfCheckRandomNo(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string inputText = GetConditionArg(questConditionInfo, 0)?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(inputText) || string.IsNullOrEmpty(playerActor.RandomNo))
            {
                success = false;
                return;
            }

            if (inputText[0] == '$')
            {
                string variableText = inputText;
                GetVariableText(playerActor, ref variableText, '<' + inputText + '>');
                inputText = variableText.Trim();
            }
            else if (inputText.IndexOf('>', StringComparison.OrdinalIgnoreCase) > -1)
            {
                inputText = GetLineVariableText(playerActor, inputText).Trim();
            }

            success = string.Equals(playerActor.RandomNo, inputText, StringComparison.Ordinal);
        }

        private static string GetConditionArg(QuestConditionInfo questConditionInfo, int index)
        {
            if (questConditionInfo.Args != null && index >= 0 && index < questConditionInfo.Args.Length)
            {
                return questConditionInfo.Args[index];
            }

            return index switch
            {
                0 => questConditionInfo.sParam1,
                1 => questConditionInfo.sParam2,
                2 => questConditionInfo.sParam3,
                3 => questConditionInfo.sParam4,
                4 => questConditionInfo.sParam5,
                5 => questConditionInfo.sParam6,
                6 => questConditionInfo.sParam7,
                _ => string.Empty
            };
        }

        private bool TryResolveRangeConditionArgs(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ConditionCode conditionCode,
            out string minMethod, out int minValue, out string maxMethod, out int maxValue)
        {
            minMethod = GetConditionArg(questConditionInfo, 0);
            string minArg = GetConditionArg(questConditionInfo, 1);
            maxMethod = GetConditionArg(questConditionInfo, 2);
            string maxArg = GetConditionArg(questConditionInfo, 3);
            minValue = HUtil32.StrToInt(minArg, -1);
            maxValue = HUtil32.StrToInt(maxArg, -1);
            if (minValue < 0)
            {
                GetVarValue(playerActor, minArg, ref minValue);
            }
            if (maxValue < 0)
            {
                GetVarValue(playerActor, maxArg, ref maxValue);
            }

            if (string.IsNullOrWhiteSpace(minMethod) || string.IsNullOrWhiteSpace(maxMethod) || minValue < 0 || maxValue < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, conditionCode);
                return false;
            }

            return true;
        }

        private static bool CompareScriptValue(int currentValue, string method, int compareValue)
        {
            return method switch
            {
                "=" or "==" => currentValue == compareValue,
                ">" => currentValue > compareValue,
                "<" => currentValue < compareValue,
                ">=" or "=>" => currentValue >= compareValue,
                "<=" or "=<" => currentValue <= compareValue,
                "!" or "!=" or "<>" => currentValue != compareValue,
                _ => currentValue >= compareValue
            };
        }

        private static bool IsCompareOperator(string value)
        {
            return value is "=" or "==" or ">" or "<" or ">=" or "=>" or "<=" or "=<" or "!" or "!=" or "<>";
        }

        private static UserItem GetEquippedItem(IPlayerActor playerActor, byte location)
        {
            if (playerActor?.UseItems == null || location >= playerActor.UseItems.Length)
            {
                return null;
            }

            UserItem userItem = playerActor.UseItems[location];
            return userItem != null && userItem.Index > 0 ? userItem : null;
        }

        private static int CountEquippedAccessoryItems(IPlayerActor playerActor)
        {
            return CountEquippedAccessoryItems(playerActor, string.Empty);
        }

        private static int CountEquippedAccessoryItems(IPlayerActor playerActor, string itemName)
        {
            if (playerActor?.UseItems == null)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < playerActor.UseItems.Length; i++)
            {
                UserItem userItem = playerActor.UseItems[i];
                if (!IsEquippedAccessoryItem(userItem))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(itemName))
                {
                    string currentName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
                    if (!string.Equals(currentName, itemName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                count++;
            }

            return count;
        }

        private static bool IsEquippedAccessoryItem(UserItem userItem)
        {
            if (userItem == null || userItem.Index <= 0 || userItem.Desc == null)
            {
                return false;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            return stdItem != null && SystemShare.IsAccessoryMap.Contains(stdItem.StdMode);
        }

        private bool SetConditionScriptVariable(IPlayerActor playerActor, string varName, int value)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return false;
            }

            string textValue = value.ToString();
            string sVar = string.Empty;
            string sValue = string.Empty;
            int nValue = value;
            VarInfo varInfo = GetVarValue(playerActor, varName, ref sVar, ref sValue, ref nValue);
            return varInfo.VarAttr switch
            {
                VarAttr.aFixStr => SetValNameValue(playerActor, sVar, textValue, value),
                VarAttr.aDynamic => SetDynamicValue(playerActor, sVar, textValue, value),
                _ => SetMovDataValNameValue(playerActor, varName, textValue, value, 1)
            };
        }

        private bool SetConditionScriptVariable(IPlayerActor playerActor, string varName, string value)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return false;
            }

            string textValue = value ?? string.Empty;
            int nValue = HUtil32.StrToInt(textValue, 0);
            string sVar = string.Empty;
            string sValue = string.Empty;
            VarInfo varInfo = GetVarValue(playerActor, varName, ref sVar, ref sValue, ref nValue);
            return varInfo.VarAttr switch
            {
                VarAttr.aFixStr => SetValNameValue(playerActor, sVar, textValue, nValue),
                VarAttr.aDynamic => SetDynamicValue(playerActor, sVar, textValue, nValue),
                _ => SetMovDataValNameValue(playerActor, varName, textValue, nValue, HUtil32.IsStringNumber(textValue) ? 1 : 0)
            };
        }

        private bool CheckDatePartInRange(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, int currentValue, int minValue, int maxValue, ConditionCode conditionCode)
        {
            string startArg = GetConditionArg(questConditionInfo, 0);
            int startValue = HUtil32.StrToInt(startArg, int.MinValue);
            if (startValue == int.MinValue)
            {
                GetVarValue(playerActor, startArg, ref startValue);
            }

            string endArg = GetConditionArg(questConditionInfo, 1);
            int endValue = startValue;
            if (!string.IsNullOrWhiteSpace(endArg))
            {
                endValue = HUtil32.StrToInt(endArg, int.MinValue);
                if (endValue == int.MinValue)
                {
                    GetVarValue(playerActor, endArg, ref endValue);
                }
            }

            if (startValue < minValue || startValue > maxValue || endValue < minValue || endValue > maxValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, conditionCode);
                return false;
            }

            if (startValue <= endValue)
            {
                return currentValue >= startValue && currentValue <= endValue;
            }

            return currentValue >= startValue || currentValue <= endValue;
        }

        private static int GetDateListDayCount(string dateText)
        {
            if (string.IsNullOrWhiteSpace(dateText))
            {
                return int.MaxValue;
            }

            string normalized = dateText.Trim().Trim('"');
            return DateTime.TryParse(normalized, out DateTime oldDate)
                ? HUtil32.GetDayCount(DateTime.Now, oldDate)
                : int.MaxValue;
        }

        private static bool TryParseDateTimeListExpiry(string dateText, out DateTime expiryTime)
        {
            string normalized = (dateText ?? string.Empty).Trim().Trim('"');
            return DateTime.TryParse(normalized, out expiryTime);
        }

        private static string FormatDateTimeListExpiry(DateTime expiryTime)
        {
            return expiryTime.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private static string ResolveEnvirFilePath(INormNpc normNpc, string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return string.Empty;
            }

            string normalized = fileName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar).Trim();
            while (normalized.StartsWith("." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                normalized = normalized[2..];
            }

            if (Path.IsPathRooted(normalized))
            {
                return normalized;
            }

            string rootPath = SystemShare.GetEnvirFilePath(normalized);
            string npcPath = normNpc == null ? string.Empty : SystemShare.GetEnvirFilePath(normNpc.Path, normalized);
            if (!string.IsNullOrEmpty(npcPath) && File.Exists(npcPath))
            {
                return npcPath;
            }

            return rootPath;
        }

        private void ConditionOfCheckIsOnMap(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string mapName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            success = string.Equals(playerActor.MapFileName, mapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(playerActor.MapName, mapName, StringComparison.OrdinalIgnoreCase);
        }

        private void ConditionOfCheckBagGage(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            if (playerActor.IsEnoughBag())
            {
                if ((!string.IsNullOrEmpty(questConditionInfo.sParam1)))
                {
                    success = false;
                    //StdItem stdItem = SystemShare.ItemSystem.GetStdItem(questConditionInfo.sParam1);
                    //if (stdItem != null)
                    //{
                    //    if (playerActor.IsAddWeightAvailable(stdItem.Weight))
                    //    {
                    //        success = true;
                    //    }
                    //}
                }
            }
            else
            {
                success = false;
            }
        }


        private void ConditionOfCheckOfGuild(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string sGuildName;
            success = false;
            if (string.IsNullOrEmpty(questConditionInfo.sParam1))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKOFGUILD);
                return;
            }
            if (playerActor.MyGuild != null)
            {
                sGuildName = questConditionInfo.sParam1;
                GetVarValue(playerActor, questConditionInfo.sParam1, ref sGuildName);
                if (string.Compare(playerActor.MyGuild.GuildName, sGuildName, StringComparison.Ordinal) == 0)
                {
                    success = true;
                }
            }
        }

        private void ConditionOfCheckOnlineLongMin(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int nOnlineMin = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nOnlineMin < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nOnlineMin);
                if (nOnlineMin < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.ONLINELONGMIN);
                    return;
                }
            }
            long nOnlineTime = (HUtil32.GetTickCount() - playerActor.LogonTick) / 60000;
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (nOnlineTime == nOnlineMin)
                    {
                        success = true;
                    }
                    break;
                case '>':
                    if (nOnlineTime > nOnlineMin)
                    {
                        success = true;
                    }
                    break;
                case '<':
                    if (nOnlineTime < nOnlineMin)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (nOnlineTime >= nOnlineMin)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckStationTime(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string method = GetConditionArg(questConditionInfo, 0);
            string minuteArg = GetConditionArg(questConditionInfo, 1);
            int compareMinutes = HUtil32.StrToInt(minuteArg, -1);
            if (compareMinutes < 0)
            {
                GetVarValue(playerActor, minuteArg, ref compareMinutes);
            }

            if (string.IsNullOrWhiteSpace(method) || compareMinutes < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKSTATIONTIME);
                return;
            }

            int stationTick = playerActor.StationMoveTick > 0 ? playerActor.StationMoveTick : playerActor.LogonTick;
            int stationMinutes = (HUtil32.GetTickCount() - stationTick) / 60000;
            success = CompareScriptValue(stationMinutes, method, compareMinutes);
        }

        private void ConditionOfCheckPasswordErrorCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int nErrorCount = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nErrorCount < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nErrorCount);
                if (nErrorCount < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.PASSWORDERRORCOUNT);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (playerActor.PwdFailCount == nErrorCount)
                    {
                        success = true;
                    }
                    break;
                case '>':
                    if (playerActor.PwdFailCount > nErrorCount)
                    {
                        success = true;
                    }
                    break;
                case '<':
                    if (playerActor.PwdFailCount < nErrorCount)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (playerActor.PwdFailCount >= nErrorCount)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfIsLockPassword(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = playerActor.IsPasswordLocked;
        }

        private void ConditionOfIsLockStorage(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = !playerActor.IsCanGetBackItem;
        }

        private void ConditionOfCheckCanUseItem(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            if (string.IsNullOrWhiteSpace(questConditionInfo.sParam1))
            {
                success = playerActor.BoCanUseItem;
                return;
            }

            if (TryResolveScriptBool(playerActor, questConditionInfo.sParam1, out bool expected))
            {
                success = playerActor.BoCanUseItem == expected;
                return;
            }

            success = false;
            ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKCANUSEITEM);
        }

        private bool TryResolveScriptBool(IPlayerActor playerActor, string value, out bool result)
        {
            string resolvedValue = GetLineVariableText(playerActor, value);
            if (TryResolveScriptBool(resolvedValue, out result))
            {
                return true;
            }

            int number = int.MinValue;
            GetVarValue(playerActor, value, ref number);
            if (number != int.MinValue)
            {
                result = number != 0;
                return true;
            }

            result = false;
            return false;
        }

        private static bool TryResolveScriptBool(string value, out bool result)
        {
            result = false;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            value = value.Trim();
            if (string.Equals(value, "ON", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "TRUE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "YES", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "OPEN", StringComparison.OrdinalIgnoreCase))
            {
                result = true;
                return true;
            }

            if (string.Equals(value, "OFF", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "FALSE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "NO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "CLOSE", StringComparison.OrdinalIgnoreCase))
            {
                result = false;
                return true;
            }

            int number = HUtil32.StrToInt(value, int.MinValue);
            if (number != int.MinValue)
            {
                result = number != 0;
                return true;
            }

            return false;
        }

        private void ConditionOfCheckPayMent(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int payMent = HUtil32.StrToInt(questConditionInfo.sParam1, -1);
            if (payMent < 1)
            {
                GetVarValue(playerActor, questConditionInfo.sParam1, ref payMent);
                if (payMent < 1)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKPAYMENT);
                    return;
                }
            }
            if (playerActor.PayMent == payMent)
            {
                success = true;
            }
        }

        private void ConditionOfCheckNameDateList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            StringList loadList;
            string sLineText;
            string sHumName = string.Empty;
            string sDate = string.Empty;
            int nDay;
            string sVar = string.Empty;
            string sValue = string.Empty;
            int nValue = 0;
            VarInfo varInfo;
            success = false;
            int nDayCount = HUtil32.StrToInt(GetLineVariableText(playerActor, questConditionInfo.sParam3), -1);
            if (nDayCount < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam3, ref nDayCount);
            }
            bool boDeleteExprie = string.Compare(questConditionInfo.sParam6, "清理", StringComparison.Ordinal) == 0;
            bool boNoCompareHumanName = string.Compare(questConditionInfo.sParam6, "1", StringComparison.Ordinal) == 0;
            if (nDayCount < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKNAMEDATELIST);
                return;
            }
            string sListFileName = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questConditionInfo.sParam1));
            if (File.Exists(sListFileName))
            {
                loadList = new StringList();
                try
                {
                    loadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    LogService.Error("loading fail.... => " + sListFileName);
                }
                for (int i = 0; i < loadList.Count; i++)
                {
                    sLineText = loadList[i].Trim();
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sHumName, new[] { ' ', '\t' });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sDate, new[] { ' ', '\t' });
                    if (string.Compare(sHumName, playerActor.ChrName, StringComparison.Ordinal) == 0 ||
                        boNoCompareHumanName)
                    {
                        nDay = GetDateListDayCount(sDate);
                        success = CompareScriptValue(nDay, questConditionInfo.sParam2, nDayCount);
                        if (questConditionInfo.sParam4 != "")
                        {
                            varInfo = GetVarValue(playerActor, questConditionInfo.sParam4, ref sVar, ref sValue, ref nValue);
                            switch (varInfo.VarAttr)
                            {
                                case VarAttr.aNone:
                                case VarAttr.aConst:
                                    ScriptConditionError(normNpc, playerActor, questConditionInfo,
                                        ConditionCode.CHECKNAMEDATELIST);
                                    break;
                                case VarAttr.aFixStr:
                                    SetValNameValue(playerActor, sVar, sValue, nDay);
                                    break;
                                case VarAttr.aDynamic:
                                    SetDynamicValue(playerActor, sVar, sValue, nDay);
                                    break;
                            }
                        }
                        if (questConditionInfo.sParam5 != "")
                        {
                            varInfo = GetVarValue(playerActor, questConditionInfo.sParam5, ref sVar, ref sValue, ref nValue);
                            switch (varInfo.VarAttr)
                            {
                                case VarAttr.aNone:
                                case VarAttr.aConst:
                                    ScriptConditionError(normNpc, playerActor, questConditionInfo,
                                        ConditionCode.CHECKNAMEDATELIST);
                                    break;
                                case VarAttr.aFixStr:
                                    SetValNameValue(playerActor, sVar, sValue, nDayCount - nDay);
                                    break;
                                case VarAttr.aDynamic:
                                    SetDynamicValue(playerActor, sVar, sValue, nDayCount - nDay);
                                    break;
                            }
                        }
                        if (!success)
                        {
                            if (boDeleteExprie)
                            {
                                loadList.RemoveAt(i);
                                try
                                {
                                    loadList.SaveToFile(sListFileName);
                                }
                                catch
                                {
                                    LogService.Error("Save fail.... => " + sListFileName);
                                }
                            }
                        }
                        break;
                    }
                }
                Dispose(loadList);
            }
            else
            {
                LogService.Error("file not found => " + sListFileName);
            }
        }

        private void ConditionOfCheckNameDateTimeList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            string listFileName = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, GetConditionArg(questConditionInfo, 0)));
            if (string.IsNullOrWhiteSpace(listFileName) || !File.Exists(listFileName))
            {
                LogService.Error("file not found => " + listFileName);
                return;
            }

            string deleteArg = GetLineVariableText(playerActor, GetConditionArg(questConditionInfo, 1));
            int deleteExpiredValue = HUtil32.StrToInt(deleteArg, int.MinValue);
            if (deleteExpiredValue == int.MinValue)
            {
                GetVarValue(playerActor, deleteArg, ref deleteExpiredValue);
            }

            bool deleteExpired = deleteExpiredValue != 0 || string.Equals(deleteArg, "清理", StringComparison.Ordinal);
            using StringList loadList = new StringList();
            try
            {
                loadList.LoadFromFile(listFileName);
            }
            catch
            {
                LogService.Error("loading fail.... => " + listFileName);
                return;
            }

            DateTime now = DateTime.Now;
            bool removeCurrent = false;
            int removeIndex = -1;
            for (int i = 0; i < loadList.Count; i++)
            {
                string humName = string.Empty;
                string dateText = HUtil32.GetValidStr3(loadList[i].Trim(), ref humName, new[] { ' ', '\t' }).Trim();
                if (!string.Equals(humName, playerActor.ChrName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!TryParseDateTimeListExpiry(dateText, out DateTime expiryTime))
                {
                    removeCurrent = deleteExpired;
                    removeIndex = i;
                    break;
                }

                TimeSpan remainingTime = expiryTime - now;
                success = remainingTime > TimeSpan.Zero;
                TimeSpan displayTime = success ? remainingTime : TimeSpan.Zero;
                string expiryText = FormatDateTimeListExpiry(expiryTime);
                if (!SetConditionDateTimeVariable(normNpc, playerActor, questConditionInfo, GetConditionArg(questConditionInfo, 2), expiryText)
                    || !SetConditionDateTimeVariable(normNpc, playerActor, questConditionInfo, GetConditionArg(questConditionInfo, 3), displayTime.Days)
                    || !SetConditionDateTimeVariable(normNpc, playerActor, questConditionInfo, GetConditionArg(questConditionInfo, 4), displayTime.Hours)
                    || !SetConditionDateTimeVariable(normNpc, playerActor, questConditionInfo, GetConditionArg(questConditionInfo, 5), displayTime.Minutes))
                {
                    success = false;
                    return;
                }

                removeCurrent = deleteExpired && !success;
                removeIndex = i;
                break;
            }

            if (removeCurrent && removeIndex >= 0)
            {
                loadList.RemoveAt(removeIndex);
                try
                {
                    loadList.SaveToFile(listFileName);
                }
                catch
                {
                    LogService.Error("Save fail.... => " + listFileName);
                }
            }
        }

        private bool SetConditionDateTimeVariable(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, string varName, string value)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return true;
            }

            if (SetConditionScriptVariable(playerActor, varName, value))
            {
                return true;
            }

            ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKNAMEDATETIMELIST);
            return false;
        }

        private bool SetConditionDateTimeVariable(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, string varName, int value)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return true;
            }

            if (SetConditionScriptVariable(playerActor, varName, value))
            {
                return true;
            }

            ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKNAMEDATETIMELIST);
            return false;
        }

        private void ConditionOfCheckGuildNameDateList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            StringList loadList;
            string sListFileName;
            string sLineText;
            string sHumName = string.Empty;
            string sDate = string.Empty;
            bool boDeleteExprie;
            bool boNoCompareHumanName;
            int nDayCount;
            int nDay;
            string sVar = string.Empty;
            string sValue = string.Empty;
            int nValue = 0;
            VarInfo varInfo;
            success = false;
            if (playerActor.MyGuild != null)
            {
                nDayCount = HUtil32.StrToInt(GetLineVariableText(playerActor, questConditionInfo.sParam3), -1);
                if (nDayCount < 0)
                {
                    GetVarValue(playerActor, questConditionInfo.sParam3, ref nDayCount);
                }
                boDeleteExprie = string.Compare(questConditionInfo.sParam6, "清理", StringComparison.Ordinal) == 0;
                boNoCompareHumanName = string.Compare(questConditionInfo.sParam6, "1", StringComparison.Ordinal) == 0;
                if (nDayCount < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKGUILDNAMEDATELIST);
                    return;
                }
                sListFileName = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questConditionInfo.sParam1));
                if (File.Exists(sListFileName))
                {
                    loadList = new StringList();
                    try
                    {
                        loadList.LoadFromFile(sListFileName);
                    }
                    catch
                    {
                        LogService.Error("loading fail.... => " + sListFileName);
                    }
                    for (int i = 0; i < loadList.Count; i++)
                    {
                        sLineText = loadList[i].Trim();
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sHumName, new[] { ' ', '\t' });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sDate, new[] { ' ', '\t' });
                        if (string.Compare(sHumName, playerActor.MyGuild.GuildName, StringComparison.Ordinal) == 0 ||
                            boNoCompareHumanName)
                        {
                            nDay = GetDateListDayCount(sDate);
                            success = CompareScriptValue(nDay, questConditionInfo.sParam2, nDayCount);
                            if (questConditionInfo.sParam4 != "")
                            {
                                varInfo = GetVarValue(playerActor, questConditionInfo.sParam4, ref sVar, ref sValue, ref nValue);
                                switch (varInfo.VarAttr)
                                {
                                    case VarAttr.aNone:
                                    case VarAttr.aConst:
                                        ScriptConditionError(normNpc, playerActor, questConditionInfo,
                                            ConditionCode.CHECKGUILDNAMEDATELIST);
                                        break;

                                    case VarAttr.aFixStr:
                                        SetValNameValue(playerActor, sVar, sValue, nDay);
                                        break;

                                    case VarAttr.aDynamic:
                                        SetDynamicValue(playerActor, sVar, sValue, nDay);
                                        break;
                                }
                            }
                            if (questConditionInfo.sParam5 != "")
                            {
                                varInfo = GetVarValue(playerActor, questConditionInfo.sParam5, ref sVar, ref sValue, ref nValue);
                                switch (varInfo.VarAttr)
                                {
                                    case VarAttr.aNone:
                                    case VarAttr.aConst:
                                        ScriptConditionError(normNpc, playerActor, questConditionInfo,
                                            ConditionCode.CHECKGUILDNAMEDATELIST);
                                        break;

                                    case VarAttr.aFixStr:
                                        SetValNameValue(playerActor, sVar, sValue, nDayCount - nDay);
                                        break;

                                    case VarAttr.aDynamic:
                                        SetDynamicValue(playerActor, sVar, sValue, nDayCount - nDay);
                                        break;
                                }
                            }
                            if (!success)
                            {
                                if (boDeleteExprie)
                                {
                                    loadList.RemoveAt(i);
                                    try
                                    {
                                        loadList.SaveToFile(sListFileName);
                                    }
                                    catch
                                    {
                                        LogService.Error("Save fail.... => " + sListFileName);
                                    }
                                }
                            }
                            break;
                        }
                    }
                    Dispose(loadList);
                }
                else
                {
                    LogService.Error("file not found => " + sListFileName);
                }
            }
        }

        // CHECKMAPHUMANCOUNT MAP = COUNT
        private void ConditionOfCheckMapHumanCount(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int nCount = HUtil32.StrToInt(questConditionInfo.sParam3, -1);
            if (nCount < 0)
            {
                if (baseObject.Race == ActorRace.Play)
                {
                    GetVarValue(baseObject, questConditionInfo.sParam3, ref nCount);
                    if (nCount < 0)
                    {
                        ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMAPHUMANCOUNT);
                        return;
                    }
                }
                else
                {
                    ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMAPHUMANCOUNT);
                    return;
                }
            }
            string sMapName = questConditionInfo.sParam1;
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(sMapName);
            if (envir == null)
            {
                GetVarValue(baseObject, questConditionInfo.sParam1, ref sMapName);
                envir = SystemShare.MapMgr.FindMap(sMapName);
            }
            if (envir == null)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMAPHUMANCOUNT);
                return;
            }
            int nHumanCount = SystemShare.WorldEngine.GetMapHuman(envir.MapName);
            if (string.IsNullOrEmpty(questConditionInfo.sParam2))
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMAPHUMANCOUNT);
                return;
            }
            char cMethod = questConditionInfo.sParam2[0];
            switch (cMethod)
            {
                case '=':
                    if (nHumanCount == nCount)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (nHumanCount > nCount)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (nHumanCount < nCount)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (nHumanCount >= nCount)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckMapMonCount(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sMapName = GetLineVariableText(baseObject, GetConditionArg(questConditionInfo, 0));
            string method = GetConditionArg(questConditionInfo, 1);
            string countArg = GetConditionArg(questConditionInfo, 2);
            int nCount = HUtil32.StrToInt(countArg, -1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(sMapName);
            if (baseObject.Race == ActorRace.Play)
            {
                if (nCount < 0)
                {
                    GetVarValue(baseObject, countArg, ref nCount);
                }
                if (envir == null)
                {
                    GetVarValue(baseObject, sMapName, ref sMapName);
                    envir = SystemShare.MapMgr.FindMap(sMapName);
                }
            }
            if (nCount < 0 || envir == null || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMAPMONCOUNT);
                return;
            }
            int nMonCount = SystemShare.WorldEngine.GetMapMonster(envir, null);
            success = CompareScriptValue(nMonCount, method, nCount);
        }

        /// <summary>
        /// 检测地图命令
        /// 格式:ISONMAP 地图
        /// </summary>
        /// <returns></returns>
        private void ConditionOfIosnMap(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sMapName = string.Empty;
            if (questConditionInfo.sParam6 == "88")
            {
                //playerActor = SystemShare.WorldEngine.GetPlayObject(GetLineVariableText(playerActor, questConditionInfo.sParam7));
                //if (playerActor == null)
                //{

                //}
            }
            GetVarValue(playerActor, questConditionInfo.sParam1, ref sMapName);
            sMapName = GetLineVariableText(playerActor, questConditionInfo.sParam1); // 地图支持变量
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(sMapName);
            if (envir == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.ISONMAP);
            }
            if (playerActor.Envir == envir)
            {
                success = true;
            }
        }

        private void ConditionOfCheckMonMapCount(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            IActor aObject;
            string sMapName = questConditionInfo.sParam1;
            int nCount = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nCount < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam2, ref nCount);
            }
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(sMapName);
            if (envir == null)
            {
                GetVarValue(baseObject, questConditionInfo.sParam1, ref sMapName);
                envir = SystemShare.MapMgr.FindMap(sMapName);
            }
            if (envir == null || nCount < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMONMAP);
                return;
            }
            List<IActor> monList = new List<IActor>();
            int nMapRangeCount = SystemShare.WorldEngine.GetMapMonster(envir, monList);
            for (int i = monList.Count - 1; i >= 0; i--)
            {
                if (monList.Count <= 0)
                {
                    break;
                }
                aObject = monList[i];
                if (aObject.Race < ActorRace.Animal || aObject.Race == ActorRace.ArcherGuard ||
                    aObject.Master != null || aObject.Race == ActorRace.NPC ||
                    aObject.Race == ActorRace.PeaceNpc)
                {
                    monList.RemoveAt(i);
                }
            }
            nMapRangeCount = monList.Count;
            if (nMapRangeCount >= nCount)
            {
                success = true;
            }
            Dispose(monList);
        }

        private void ConditionOfCheckRangeMonCount(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int argOffset = questConditionInfo.Args != null && questConditionInfo.Args.Length >= 7 ? 1 : 0;
            string sMapName = GetLineVariableText(baseObject, GetConditionArg(questConditionInfo, 0));
            string monName = argOffset == 1 ? GetLineVariableText(baseObject, GetConditionArg(questConditionInfo, 1)) : string.Empty;
            int nX = HUtil32.StrToInt(GetConditionArg(questConditionInfo, 1 + argOffset), -1);
            int nY = HUtil32.StrToInt(GetConditionArg(questConditionInfo, 2 + argOffset), -1);
            int nRange = HUtil32.StrToInt(GetConditionArg(questConditionInfo, 3 + argOffset), -1);
            string method = GetConditionArg(questConditionInfo, 4 + argOffset);
            int nCount = HUtil32.StrToInt(GetConditionArg(questConditionInfo, 5 + argOffset), -1);
            if (nX < 0)
            {
                GetVarValue(baseObject, GetConditionArg(questConditionInfo, 1 + argOffset), ref nX);
            }
            if (nY < 0)
            {
                GetVarValue(baseObject, GetConditionArg(questConditionInfo, 2 + argOffset), ref nY);
            }
            if (nRange < 0)
            {
                GetVarValue(baseObject, GetConditionArg(questConditionInfo, 3 + argOffset), ref nRange);
            }
            if (nCount < 0)
            {
                GetVarValue(baseObject, GetConditionArg(questConditionInfo, 5 + argOffset), ref nCount);
            }
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(sMapName);
            if (envir == null)
            {
                GetVarValue(baseObject, sMapName, ref sMapName);
                envir = SystemShare.MapMgr.FindMap(sMapName);
            }
            if (envir == null || nX < 0 || nY < 0 || nRange < 0 || nCount < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, (ConditionCode)questConditionInfo.CmdCode);
                return;
            }
            if (!string.IsNullOrEmpty(monName))
            {
                GetVarValue(baseObject, monName, ref monName);
            }
            List<IActor> monList = new List<IActor>();
            int nMapRangeCount = envir.GetRangeBaseObject(nX, nY, nRange, true, monList);
            for (int i = monList.Count - 1; i >= 0; i--)
            {
                if (monList.Count <= 0)
                {
                    break;
                }
                IActor aObject = monList[i];
                if (aObject.Race < ActorRace.Animal || aObject.Race == ActorRace.ArcherGuard || aObject.Master != null || aObject.Race == ActorRace.NPC ||
                    aObject.Race == ActorRace.PeaceNpc ||
                    (!string.IsNullOrEmpty(monName) && !string.Equals(aObject.ChrName, monName, StringComparison.OrdinalIgnoreCase)))
                {
                    monList.RemoveAt(i);
                }
            }
            nMapRangeCount = monList.Count;
            Dispose(monList);
            success = CompareScriptValue(nMapRangeCount, method, nCount);
        }

        private void ConditionOfCheckRangeGroupCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            if (playerActor.GroupOwner == 0)
            {
                return;
            }

            IPlayerActor groupOwnerPlay = (IPlayerActor)SystemShare.ActorMgr.Get(playerActor.GroupOwner);
            if (groupOwnerPlay == null || groupOwnerPlay.GroupMembers == null)
            {
                return;
            }

            string rangeArg = GetConditionArg(questConditionInfo, 0);
            string method = GetConditionArg(questConditionInfo, 1);
            string countArg = GetConditionArg(questConditionInfo, 2);
            int nRange = HUtil32.StrToInt(rangeArg, -1);
            int nCount = HUtil32.StrToInt(countArg, -1);
            if (nRange < 0)
            {
                GetVarValue(playerActor, rangeArg, ref nRange);
            }
            if (nCount < 0)
            {
                GetVarValue(playerActor, countArg, ref nCount);
            }
            if (nRange < 0 || nCount < 0 || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKRANGEROUPCOUNT);
                return;
            }

            int nMapRangeCount = 0;
            for (int i = 0; i < groupOwnerPlay.GroupMembers.Count; i++)
            {
                IPlayerActor groupHuman = groupOwnerPlay.GroupMembers[i];
                if (groupHuman != null && groupHuman.Envir == playerActor.Envir &&
                    Math.Abs(playerActor.CurrX - groupHuman.CurrX) <= nRange &&
                    Math.Abs(playerActor.CurrY - groupHuman.CurrY) <= nRange)
                {
                    nMapRangeCount++;
                }
            }

            success = CompareScriptValue(nMapRangeCount, method, nCount);
        }

        private void ConditionOfCheckRangeMapMagicEventCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            string mapName = ResolveConditionText(playerActor, GetConditionArg(questConditionInfo, 0));
            int x = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 1), -1);
            int y = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 2), -1);
            int range = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 3), -1);
            string method = GetConditionArg(questConditionInfo, 4);
            int compareCount = ResolveConditionInt(playerActor, GetConditionArg(questConditionInfo, 5), -1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || x < 0 || y < 0 || range < 0 || compareCount < 0 || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKRANGEMAPMAGICEVENTCOUNT);
                return;
            }

            int eventCount = 0;
            IList<SystemModule.MagicEvent.MapEvent> eventList = SystemShare.EventMgr.Events;
            for (int i = eventList.Count - 1; i >= 0; i--)
            {
                if (eventList[i] is not ScriptMapMagicEvent mapMagicEvent || mapMagicEvent.Envirnoment != envir || mapMagicEvent.Closed)
                {
                    continue;
                }

                if (Math.Abs(mapMagicEvent.nX - x) <= range && Math.Abs(mapMagicEvent.nY - y) <= range)
                {
                    eventCount++;
                }
            }

            success = CompareScriptValue(eventCount, method, compareCount);
        }

        private void ConditionOfCheckOnLinePlayCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            if (questConditionInfo.sParam1 == "" || questConditionInfo.sParam2 == "")
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKONLINEPLAYCOUNT);
                return;
            }
            char cMethod = questConditionInfo.sParam1[0];
            int nCount = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nCount < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nCount);
            }
            if (nCount < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKONLINEPLAYCOUNT);
                return;
            }
            switch (cMethod)
            {
                case '=':
                    if (SystemShare.WorldEngine.PlayObjectCount == nCount)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (SystemShare.WorldEngine.PlayObjectCount > nCount)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (SystemShare.WorldEngine.PlayObjectCount < nCount)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (SystemShare.WorldEngine.PlayObjectCount >= nCount)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckItemBindUse(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            string whereArg = GetConditionArg(questConditionInfo, 0);
            int nWhere = HUtil32.StrToInt(whereArg, int.MinValue);
            if (nWhere == int.MinValue)
            {
                GetVarValue(playerActor, whereArg, ref nWhere);
            }

            if (nWhere < 0 || nWhere >= playerActor.UseItems.Length)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKUSEITEMBIND);
                return;
            }

            UserItem userItem = playerActor.UseItems[nWhere];
            if (userItem == null || userItem.Index <= 0)
            {
                if (SystemShare.Config.ShowScriptItemMsg)
                {
                    playerActor.SysMsg("你身上没有戴指定物品！！！", MsgColor.Red, MsgType.Hint);
                }
                return;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem == null)
            {
                if (SystemShare.Config.ShowScriptItemMsg)
                {
                    playerActor.SysMsg("你身上没有戴指定物品！！！", MsgColor.Red, MsgType.Hint);
                }
                return;
            }

            success = playerActor.CheckItemBindUse(userItem);
        }

        public bool ConditionOfCheckMemoryItemIsRememberItem(UserItem userItem)
        {
            if (userItem == null || userItem.Index <= 0)
            {
                return false;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem == null)
            {
                return false;
            }
            return stdItem.StdMode == 31 && stdItem.AniCount != 0 && stdItem.Shape == 1;
        }

        private void ConditionOfCheckReNewLevel(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int nLevel = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nLevel < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nLevel);
                if (nLevel < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKLEVELEX);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (playerActor.ReLevel == nLevel)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (playerActor.ReLevel > nLevel)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (playerActor.ReLevel < nLevel)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (playerActor.ReLevel >= nLevel)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckSlaveLevel(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int nLevel = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            IActor aObject;
            if (!(nLevel >= 0 && nLevel <= 7))
            {
                if (baseObject.Race == ActorRace.Play)
                {
                    GetVarValue(baseObject, questConditionInfo.sParam2, ref nLevel);
                    if (!(nLevel >= 0 && nLevel <= 7))
                    {
                        ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKSLAVELEVEL);
                        return;
                    }
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            for (int i = 0; i < baseObject.SlaveList.Count; i++)
            {
                aObject = baseObject.SlaveList[i];
                switch (cMethod)
                {
                    case '=':
                        if (aObject.Abil.Level == nLevel)
                        {
                            success = true;
                            break;
                        }
                        break;

                    case '>':
                        if (aObject.Abil.Level > nLevel)
                        {
                            success = true;
                            break;
                        }
                        break;

                    case '<':
                        if (aObject.Abil.Level < nLevel)
                        {
                            success = true;
                            break;
                        }
                        break;
                    default:
                        if (aObject.Abil.Level >= nLevel)
                        {
                            success = true;
                            break;
                        }
                        break;
                }
            }
        }

        private void ConditionOfCheckSlaveRange(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nSlavenRange;
            IActor aObject;
            string sChrName = questConditionInfo.sParam1;
            int nRange = HUtil32.StrToInt(questConditionInfo.sParam3, -1);
            if (nRange < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam3, ref nRange);
                if (nRange < 0)
                {
                    ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKSLAVERANGE);
                    return;
                }
            }
            bool boFind = false;
            for (int i = 0; i < baseObject.SlaveList.Count; i++)
            {
                aObject = baseObject.SlaveList[i];
                if (string.Compare(sChrName, aObject.ChrName, StringComparison.Ordinal) == 0)
                {
                    boFind = true;
                    break;
                }
            }
            if (!boFind)
            {
                GetVarValue(baseObject, questConditionInfo.sParam1, ref sChrName);
            }
            if (string.IsNullOrEmpty(questConditionInfo.sParam2))
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKSLAVERANGE);
                return;
            }
            char cMethod = questConditionInfo.sParam2[0];
            for (int i = 0; i < baseObject.SlaveList.Count; i++)
            {
                aObject = baseObject.SlaveList[i];
                if (string.Compare(sChrName, aObject.ChrName, StringComparison.Ordinal) == 0)
                {
                    nSlavenRange = Math.Abs(aObject.CurrX - baseObject.CurrX) + Math.Abs(aObject.CurrY - baseObject.CurrY);
                    switch (cMethod)
                    {
                        case '=':
                            if (nSlavenRange == nRange)
                            {
                                success = true;
                            }
                            break;

                        case '>':
                            if (nSlavenRange > nRange)
                            {
                                success = true;
                            }
                            break;

                        case '<':
                            if (nSlavenRange < nRange)
                            {
                                success = true;
                            }
                            break;
                        default:
                            if (nSlavenRange >= nRange)
                            {
                                success = true;
                            }
                            break;
                    }
                    break;
                }
            }
        }

        private void ConditionOfCheckVar(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            string sName = string.Empty;
            bool boFoundVar = false;
            string sType = GetLineVariableText(playerActor, questConditionInfo.sParam1 ?? string.Empty).Trim();
            string sVarName = GetLineVariableText(playerActor, questConditionInfo.sParam2 ?? string.Empty).Trim();
            string sMethod = GetLineVariableText(playerActor, questConditionInfo.sParam3 ?? string.Empty).Trim();
            string sVarValue = GetLineVariableText(playerActor, questConditionInfo.sParam4 ?? string.Empty);
            GetVarValue(playerActor, sVarValue, ref sVarValue);
            long nVarValue = HUtil32.StrToInt(sVarValue, 0);
            if (sType == "" || sVarName == "" || sMethod == "")
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKVAR);
                return;
            }
            Dictionary<string, DynamicVar> dynamicVarList = GeDynamicVarList(playerActor, sType, ref sName);
            if (dynamicVarList == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKVAR);
                return;
            }
            else
            {
                if (dynamicVarList.TryGetValue(sVarName, out DynamicVar dynamic))
                {
                    switch (dynamic.VarType)
                    {
                        case VarType.Integer:
                            switch (sMethod)
                            {
                                case "=":
                                case "==":
                                    if (dynamic.Internet == nVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                                case ">":
                                    if (dynamic.Internet > nVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                                case ">=":
                                    if (dynamic.Internet >= nVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                                case "<":
                                    if (dynamic.Internet < nVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                                case "<=":
                                    if (dynamic.Internet <= nVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                                case "<>":
                                case "!=":
                                    if (dynamic.Internet != nVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                                default:
                                    if (dynamic.Internet >= nVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                            }
                            break;
                        case VarType.String:
                            switch (sMethod)
                            {
                                case "=":
                                case "==":
                                    if (dynamic.String == sVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                                case "<>":
                                case "!=":
                                    if (dynamic.String != sVarValue)
                                    {
                                        success = true;
                                    }
                                    break;
                            }
                            break;
                    }
                    boFoundVar = true;
                }
                if (!boFoundVar)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKVAR);
                }
            }
        }

        private void ConditionOfHaveMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            if (!string.IsNullOrEmpty(playerActor.MasterName))
            {
                success = true;
            }
        }

        private void ConditionOfPoseHaveMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman != null && poseHuman.Race == ActorRace.Play)
            {
                if ((poseHuman).MasterName != "")
                {
                    success = true;
                }
            }
        }

        private void ConditionOfCheckCastleGold(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int nGold = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nGold < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nGold);
            }
            if (nGold < 0 || playerActor.Castle == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKCASTLEGOLD);
                return;
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (playerActor.Castle.TotalGold == nGold)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (playerActor.Castle.TotalGold > nGold)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (playerActor.Castle.TotalGold < nGold)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (playerActor.Castle.TotalGold >= nGold)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckContribution(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int nContribution = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nContribution < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nContribution);
                if (nContribution < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKCONTRIBUTION);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (playerActor.Contribution == nContribution)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (playerActor.Contribution > nContribution)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (playerActor.Contribution < nContribution)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (playerActor.Contribution >= nContribution)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckCreditPoint(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo,
            ref bool success)
        {
            success = false;
            int nCreditPoint = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nCreditPoint < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nCreditPoint);
                if (nCreditPoint < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKCREDITPOINT);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (playerActor.CreditPoint == nCreditPoint)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (playerActor.CreditPoint > nCreditPoint)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (playerActor.CreditPoint < nCreditPoint)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (playerActor.CreditPoint >= nCreditPoint)
                    {
                        success = true;
                    }
                    break;
            }
        }


        private void ConditionOfCheckAccountIpList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string sChrName;
            string sCharAccount;
            string sCharIPaddr;
            string sLine;
            string sName = string.Empty;
            string sIPaddr;
            success = false;
            StringList loadList = null;
            try
            {
                sChrName = playerActor.ChrName;
                sCharAccount = playerActor.UserAccount;
                sCharIPaddr = playerActor.LoginIpAddr;
                string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questConditionInfo.sParam1));
                if (File.Exists(filePath))
                {
                    loadList = new StringList();
                    loadList.LoadFromFile(filePath);
                    for (int i = 0; i < loadList.Count; i++)
                    {
                        sLine = loadList[i].Trim();
                        if (string.IsNullOrWhiteSpace(sLine) || sLine[0] == ';')
                        {
                            continue;
                        }
                        sIPaddr = HUtil32.GetValidStr3(sLine, ref sName, new[] { ' ', '/', '\t' });
                        sIPaddr = sIPaddr.Trim();
                        if (string.Equals(sName, sCharAccount, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(sIPaddr, sCharIPaddr, StringComparison.OrdinalIgnoreCase))
                        {
                            success = true;
                            break;
                        }
                    }
                }
                else
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKACCOUNTIPLIST);
                }
            }
            finally
            {
                Dispose(loadList);
            }
        }

        private void ConditionOfCheckFame(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int famePoint = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (famePoint < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref famePoint);
            }
            if (famePoint < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKFAME);
                return;
            }

            success = CompareScriptValue(playerActor.CreditPoint, questConditionInfo.sParam1, famePoint);
        }

        private void ConditionOfCheckBagSize(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nSize = HUtil32.StrToInt(questConditionInfo.sParam1, -1);
            if (nSize < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam1, ref nSize);
            }
            if (nSize <= 0 || nSize > Grobal2.MaxBagItem)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKBAGSIZE);
                return;
            }
            if (baseObject.ItemList.Count + nSize <= Grobal2.MaxBagItem)
            {
                success = true;
            }
        }

        private void ConditionOfCheckHumBag(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string chrName = GetLineVariableText(playerActor, GetConditionArg(questConditionInfo, 0));
            string method = GetConditionArg(questConditionInfo, 1);
            string countArg = GetConditionArg(questConditionInfo, 2);
            int compareCount = HUtil32.StrToInt(countArg, -1);
            if (compareCount < 0)
            {
                GetVarValue(playerActor, countArg, ref compareCount);
            }

            if (string.IsNullOrWhiteSpace(chrName) || string.IsNullOrWhiteSpace(method) || compareCount < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKHUMBAG);
                return;
            }

            IPlayerActor targetPlayer = SystemShare.WorldEngine.GetPlayObject(chrName);
            if (targetPlayer == null)
            {
                return;
            }

            int freeBagCount = Grobal2.MaxBagItem - targetPlayer.ItemList.Count;
            success = CompareScriptValue(freeBagCount, method, compareCount);
        }

        private void ConditionOfCheckBonusPoint(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nTotlePoint = playerActor.BonusAbil?.GetTotalUsePoint() ?? 0;
            nTotlePoint = nTotlePoint + playerActor.BonusPoint;
            char cMethod = questConditionInfo.sParam1[0];
            int nCount = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nCount < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nCount);
            }
            switch (cMethod)
            {
                case '=':
                    if (nTotlePoint == nCount)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (nTotlePoint > nCount)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (nTotlePoint < nCount)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (nTotlePoint >= nCount)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private bool ConditionOfCheckHP_CheckHigh(char cMethodMax, IActor baseObject, long nMax)
        {
            bool success = false;
            switch (cMethodMax)
            {
                case '=':
                    if (baseObject.WAbil.MaxHP == nMax)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (baseObject.WAbil.MaxHP > nMax)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (baseObject.WAbil.MaxHP < nMax)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (baseObject.WAbil.MaxHP >= nMax)
                    {
                        success = true;
                    }
                    break;
            }
            return success;
        }

        private void ConditionOfCheckHp(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (!TryResolveRangeConditionArgs(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKHP, out string minMethod, out int nMin, out string maxMethod, out int nMax))
            {
                return;
            }

            success = CompareScriptValue(baseObject.WAbil.HP, minMethod, nMin)
                && CompareScriptValue(baseObject.WAbil.MaxHP, maxMethod, nMax);
        }

        public bool ConditionOfCheckMP_CheckHigh(char cMethodMax, IActor baseObject, long nMax)
        {
            bool success = false;
            switch (cMethodMax)
            {
                case '=':
                    if (baseObject.WAbil.MaxMP == nMax)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (baseObject.WAbil.MaxMP > nMax)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (baseObject.WAbil.MaxMP < nMax)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (baseObject.WAbil.MaxMP >= nMax)
                    {
                        success = true;
                    }
                    break;
            }
            return success;
        }

        private void ConditionOfCheckMp(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (!TryResolveRangeConditionArgs(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMP, out string minMethod, out int nMin, out string maxMethod, out int nMax))
            {
                return;
            }

            success = CompareScriptValue(baseObject.WAbil.MP, minMethod, nMin)
                && CompareScriptValue(baseObject.WAbil.MaxMP, maxMethod, nMax);
        }

        private bool ConditionOfCheckDC_CheckHigh(char cMethodMax, IActor baseObject, long nMax)
        {
            bool success = false;
            switch (cMethodMax)
            {
                case '=':
                    if (HUtil32.HiWord(baseObject.WAbil.DC) == nMax)
                    {
                        success = true;
                    }
                    break;
                case '>':
                    if (HUtil32.HiWord(baseObject.WAbil.DC) > nMax)
                    {
                        success = true;
                    }
                    break;
                case '<':
                    if (HUtil32.HiWord(baseObject.WAbil.DC) < nMax)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (HUtil32.HiWord(baseObject.WAbil.DC) >= nMax)
                    {
                        success = true;
                    }
                    break;
            }
            return success;
        }

        private void ConditionOfCheckDc(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (!TryResolveRangeConditionArgs(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKDC, out string minMethod, out int nMin, out string maxMethod, out int nMax))
            {
                return;
            }

            success = CompareScriptValue(HUtil32.LoWord(baseObject.WAbil.DC), minMethod, nMin)
                && CompareScriptValue(HUtil32.HiWord(baseObject.WAbil.DC), maxMethod, nMax);
        }

        private void ConditionOfCheckMC(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (!TryResolveRangeConditionArgs(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMC, out string minMethod, out int nMin, out string maxMethod, out int nMax))
            {
                return;
            }

            success = CompareScriptValue(HUtil32.LoWord(playerActor.WAbil.MC), minMethod, nMin)
                && CompareScriptValue(HUtil32.HiWord(playerActor.WAbil.MC), maxMethod, nMax);
        }

        public bool ConditionOfCheckMC_CheckHigh(IActor baseObject, char cMethodMax, long nMax)
        {
            bool success = false;
            switch (cMethodMax)
            {
                case '=':
                    if (HUtil32.HiWord(baseObject.WAbil.MC) == nMax)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (HUtil32.HiWord(baseObject.WAbil.MC) > nMax)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (HUtil32.HiWord(baseObject.WAbil.MC) < nMax)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (HUtil32.HiWord(baseObject.WAbil.MC) >= nMax)
                    {
                        success = true;
                    }
                    break;
            }
            return success;
        }

        private bool ConditionOfCheckSC_CheckHigh(char cMethodMax, IActor baseObject, long nMax)
        {
            bool success = false;
            switch (cMethodMax)
            {
                case '=':
                    if (HUtil32.HiWord(baseObject.WAbil.SC) == nMax)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (HUtil32.HiWord(baseObject.WAbil.SC) > nMax)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (HUtil32.HiWord(baseObject.WAbil.SC) < nMax)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (HUtil32.HiWord(baseObject.WAbil.SC) >= nMax)
                    {
                        success = true;
                    }
                    break;
            }
            return success;
        }

        private void ConditionOfCheckSc(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (!TryResolveRangeConditionArgs(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKSC, out string minMethod, out int nMin, out string maxMethod, out int nMax))
            {
                return;
            }

            success = CompareScriptValue(HUtil32.LoWord(baseObject.WAbil.SC), minMethod, nMin)
                && CompareScriptValue(HUtil32.HiWord(baseObject.WAbil.SC), maxMethod, nMax);
        }

        private void ConditionOfCheckExp(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int dwExp = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (dwExp < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam2, ref dwExp);
            }
            if (dwExp < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKEXP);
                return;
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (baseObject.Abil.Exp == dwExp)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (baseObject.Abil.Exp > dwExp)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (baseObject.Abil.Exp < dwExp)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (baseObject.Abil.Exp >= dwExp)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckFlourishPoint(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nPoint = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nPoint < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nPoint);
                if (nPoint < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKFLOURISHPOINT);
                    return;
                }
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            IGuild guild = playerActor.MyGuild;
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (guild.Flourishing == nPoint)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (guild.Flourishing > nPoint)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (guild.Flourishing < nPoint)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (guild.Flourishing >= nPoint)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckChiefItemCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            long nCount = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nCount < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKFLOURISHPOINT);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            IGuild guild = playerActor.MyGuild;
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (guild.ChiefItemCount == nCount)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (guild.ChiefItemCount > nCount)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (guild.ChiefItemCount < nCount)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (guild.ChiefItemCount >= nCount)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckGuildAuraePoint(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nPoint = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nPoint < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nPoint);
                if (nPoint < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKAURAEPOINT);
                    return;
                }
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            IGuild guild = playerActor.MyGuild;
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (guild.Aurae == nPoint)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (guild.Aurae > nPoint)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (guild.Aurae < nPoint)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (guild.Aurae >= nPoint)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckGuildBuildPoint(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nPoint = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nPoint < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nPoint);
                if (nPoint < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKBUILDPOINT);
                    return;
                }
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            IGuild guild = playerActor.MyGuild;
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (guild.BuildPoint == nPoint)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (guild.BuildPoint > nPoint)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (guild.BuildPoint < nPoint)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (guild.BuildPoint >= nPoint)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckStabilityPoint(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nPoint = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nPoint < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nPoint);
                if (nPoint < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKSTABILITYPOINT);
                    return;
                }
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            IGuild guild = playerActor.MyGuild;
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (guild.Stability == nPoint)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (guild.Stability > nPoint)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (guild.Stability < nPoint)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (guild.Stability >= nPoint)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckGameGold(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nGameGold = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nGameGold < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nGameGold);
                if (nGameGold < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKGAMEGOLD);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (playerActor.GameGold == nGameGold)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (playerActor.GameGold > nGameGold)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (playerActor.GameGold < nGameGold)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (playerActor.GameGold >= nGameGold)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckGamePoint(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nGamePoint = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nGamePoint < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nGamePoint);
                if (nGamePoint < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKGAMEPOINT);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (playerActor.GamePoint == nGamePoint)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (playerActor.GamePoint > nGamePoint)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (playerActor.GamePoint < nGamePoint)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (playerActor.GamePoint >= nGamePoint)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckGameGlory(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int gameGlory = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (gameGlory < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref gameGlory);
                if (gameGlory < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKGAMEGLORY);
                    return;
                }
            }

            success = CompareScriptValue(playerActor.PayMentPoint, questConditionInfo.sParam1, gameGlory);
        }

        /// <summary>
        /// 检查组队成员数
        /// </summary>
        private void ConditionOfCheckGroupCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor.GroupOwner == 0)
            {
                return;
            }

            IPlayerActor groupOwner = (IPlayerActor)SystemShare.ActorMgr.Get(playerActor.GroupOwner);
            if (groupOwner == null || groupOwner.GroupMembers == null)
            {
                return;
            }

            string method = GetConditionArg(questConditionInfo, 0);
            string countArg = GetConditionArg(questConditionInfo, 1);
            int nCount = HUtil32.StrToInt(countArg, -1);
            if (nCount < 0)
            {
                GetVarValue(playerActor, countArg, ref nCount);
            }
            if (nCount < 0 || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKGROUPCOUNT);
                return;
            }

            success = CompareScriptValue(groupOwner.GroupMembers.Count, method, nCount);
        }

        /// <summary>
        /// 检查是否处于组队状态
        /// </summary>
        private void ConditionOfTestTeam(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (!TryGetGroupOwner(playerActor, out IPlayerActor groupOwner))
            {
                return;
            }

            string method = GetConditionArg(questConditionInfo, 0);
            if (string.IsNullOrWhiteSpace(method))
            {
                success = true;
                return;
            }

            string countArg = GetConditionArg(questConditionInfo, 1);
            int nCount = HUtil32.StrToInt(countArg, -1);
            if (nCount < 0)
            {
                GetVarValue(playerActor, countArg, ref nCount);
            }
            if (nCount < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.TESTTEAM);
                return;
            }

            success = CompareScriptValue(groupOwner.GroupMembers.Count, method, nCount);
        }

        private static bool TryGetGroupOwner(IPlayerActor playerActor, out IPlayerActor groupOwner)
        {
            groupOwner = null;
            if (playerActor == null || playerActor.GroupOwner == 0)
            {
                return false;
            }

            groupOwner = playerActor.GroupOwner == playerActor.ActorId
                ? playerActor
                : SystemShare.ActorMgr.Get(playerActor.GroupOwner) as IPlayerActor;
            return groupOwner?.GroupMembers != null && groupOwner.GroupMembers.Count > 0;
        }

        /// <summary>
        /// 是否加入行会
        /// </summary>
        private void ConditionOfCheckHaveGuild(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor.MyGuild != null;
        }

        /// <summary>
        /// 是否为攻城方
        /// </summary>
        private void ConditionOfCheckIsAttackGuild(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            if (playerActor.Castle == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.ISATTACKGUILD);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            success = playerActor.Castle.IsAttackGuild(playerActor.MyGuild);
        }

        /// <summary>
        /// 检查占领沙巴克天数
        /// 格式：CASTLECHANGEDAY 空字符（>） (天数)7 
        /// </summary>
        /// <returns></returns>
        private void ConditionOfCheckCastleChageDay(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nDay = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nDay < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nDay);
            }
            if (nDay < 0 || playerActor.Castle == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CASTLECHANGEDAY);
                return;
            }
            int nChangeDay = HUtil32.GetDayCount(DateTime.Now, playerActor.Castle.ChangeDate);
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (nChangeDay == nDay)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (nChangeDay > nDay)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (nChangeDay < nDay)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (nChangeDay >= nDay)
                    {
                        success = true;
                    }
                    break;
            }
        }

        /// <summary>
        /// 检查上次攻城到现在的天数
        /// </summary>
        /// <returns></returns>
        private void ConditionOfCheckCastleWarDay(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nDay = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nDay < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nDay);
            }
            if (nDay < 0 || playerActor.Castle == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CASTLEWARDAY);
                return;
            }
            int nWarDay = HUtil32.GetDayCount(DateTime.Now, playerActor.Castle.WarDate);
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (nWarDay == nDay)
                    {
                        success = true;
                    }
                    break;
                case '>':
                    if (nWarDay > nDay)
                    {
                        success = true;
                    }
                    break;
                case '<':
                    if (nWarDay < nDay)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (nWarDay >= nDay)
                    {
                        success = true;
                    }
                    break;
            }
        }

        /// <summary>
        /// 检查沙巴克城门状态
        /// </summary>
        /// <returns></returns>
        private void ConditionOfCheckCastleDoorStatus(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int doorStatus = (ConditionCode)questConditionInfo.CmdCode == ConditionCode.CHECKCASTLEDOOROPEN
                ? 1
                : GetCastleDoorStatusArg(playerActor, GetConditionArg(questConditionInfo, 0));
            IUserCastle castle = normNpc?.Castle ?? playerActor.Castle;
            ICastleDoorActor castleDoor = castle?.MainDoor?.BaseObject as ICastleDoorActor;
            if (castle == null || castleDoor == null || doorStatus < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKCASTLEDOOR);
                return;
            }

            success = doorStatus switch
            {
                0 => castleDoor.Death,
                1 => !castleDoor.Death && castleDoor.IsOpened,
                2 => !castleDoor.Death && !castleDoor.IsOpened,
                _ => false
            };
        }

        private int GetCastleDoorStatusArg(IPlayerActor playerActor, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return -1;
            }

            string status = GetLineVariableText(playerActor, value);
            if (string.IsNullOrWhiteSpace(status))
            {
                status = value;
            }
            GetVarValue(playerActor, value, ref status);
            status = status?.Trim();
            if (string.IsNullOrEmpty(status))
            {
                return -1;
            }

            if (string.Equals(status, "损坏", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "DESTROYED", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "BROKEN", StringComparison.OrdinalIgnoreCase)
                || status == "0")
            {
                return 0;
            }
            if (string.Equals(status, "开启", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "打开", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "OPEN", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "OPENED", StringComparison.OrdinalIgnoreCase)
                || status == "1")
            {
                return 1;
            }
            if (string.Equals(status, "关闭", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "CLOSE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "CLOSED", StringComparison.OrdinalIgnoreCase)
                || status == "2")
            {
                return 2;
            }

            return -1;
        }

        private void ConditionOfCheckIsAttackAllyGuild(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor.Castle == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.ISATTACKALLYGUILD);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            success = playerActor.Castle.IsAttackAllyGuild(playerActor.MyGuild);
        }

        /// <summary>
        /// 检查当前行会是否为守城方联盟行会
        /// </summary>
        /// <returns></returns>
        private void ConditionOfCheckIsDefenseAllyGuild(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor.Castle == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.ISDEFENSEALLYGUILD);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            success = playerActor.Castle.IsDefenseAllyGuild(playerActor.MyGuild);
        }

        /// <summary>
        /// 检查当前行会是否为守城方行会
        /// </summary>
        /// <returns></returns>
        private void ConditionOfCheckIsDefenseGuild(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor.Castle == null)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.ISDEFENSEGUILD);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                return;
            }
            success = playerActor.Castle.IsDefenseGuild(playerActor.MyGuild);
        }

        /// <summary>
        /// 检查当前行会是否属于沙巴克
        /// </summary>
        /// <returns></returns>
        private void ConditionOfCheckIsCastleaGuild(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            IUserCastle userCastle = ResolveConditionCastle(normNpc, playerActor, GetConditionArg(questConditionInfo, 0));
            success = userCastle != null && playerActor?.MyGuild != null && userCastle.IsMasterGuild(playerActor.MyGuild);
        }

        /// <summary>
        /// 检查玩家是否是沙巴克城主
        /// </summary>
        /// <returns></returns>
        private void ConditionOfCheckIsCastleMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            IUserCastle userCastle = ResolveConditionCastle(normNpc, playerActor, GetConditionArg(questConditionInfo, 0));
            success = userCastle != null && playerActor != null && playerActor.IsGuildMaster() && playerActor.MyGuild != null && userCastle.IsMasterGuild(playerActor.MyGuild);
        }

        /// <summary>
        /// 检查玩家是否是行会掌门人
        /// </summary>
        /// <returns></returns>
        private void ConditionOfCheckIsGuildMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor.IsGuildMaster();
        }

        /// <summary>
        /// 检查玩家是否是别人师傅
        /// </summary>
        private void ConditionOfCheckIsMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = !string.IsNullOrEmpty(playerActor.MasterName) && playerActor.IsMaster;
        }

        private void ConditionOfCheckListCount(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string fileName = GetLineVariableText(baseObject, questConditionInfo.sParam1);
            string filePath = ResolveEnvirFilePath(normNpc, fileName);
            int compareCount = HUtil32.StrToInt(questConditionInfo.sParam3, -1);
            if (compareCount < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam3, ref compareCount);
            }
            if (string.IsNullOrEmpty(filePath) || compareCount < 0 || !File.Exists(filePath))
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKLISTCOUNT);
                return;
            }

            int lineCount = 0;
            using StringList loadList = new StringList();
            loadList.LoadFromFile(filePath);
            for (int i = 0; i < loadList.Count; i++)
            {
                string line = loadList[i].Trim();
                if (line.Length > 0 && line[0] != ';')
                {
                    lineCount++;
                }
            }

            success = CompareScriptValue(lineCount, questConditionInfo.sParam2, compareCount);
        }

        private void ConditionOfCheckItemType(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string whereArg = GetConditionArg(questConditionInfo, 0);
            string typeArg = GetConditionArg(questConditionInfo, 1);
            int nWhere = HUtil32.StrToInt(whereArg, -1);
            int nType = HUtil32.StrToInt(typeArg, -1);
            if (nWhere < 0)
            {
                GetVarValue(baseObject, whereArg, ref nWhere);
            }
            if (nType < 0)
            {
                GetVarValue(baseObject, typeArg, ref nType);
            }
            if (nWhere < baseObject.UseItems.GetLowerBound(0) || nWhere > baseObject.UseItems.GetUpperBound(0) || nType < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKITEMTYPE);
                return;
            }

            UserItem userItem = baseObject.UseItems[nWhere];
            if (userItem == null || userItem.Index <= 0)
            {
                return;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem != null && stdItem.StdMode == nType)
            {
                success = true;
            }
        }

        private void ConditionOfCheckAccessory(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor?.UseItems == null)
            {
                return;
            }

            string arg0 = GetConditionArg(questConditionInfo, 0);
            string arg1 = GetConditionArg(questConditionInfo, 1);
            string arg2 = GetConditionArg(questConditionInfo, 2);
            int accessoryCount = CountEquippedAccessoryItems(playerActor);

            if (string.IsNullOrWhiteSpace(arg0))
            {
                success = accessoryCount > 0;
                return;
            }

            if (IsCompareOperator(arg0))
            {
                int requiredAccessoryCount = ResolveConditionInt(playerActor, arg1, int.MinValue);
                if (requiredAccessoryCount == int.MinValue)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKACCESSORY);
                    return;
                }

                success = CompareScriptValue(accessoryCount, arg0, requiredAccessoryCount);
                return;
            }

            string itemName = ResolveConditionText(playerActor, arg0);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return;
            }

            int matchCount = CountEquippedAccessoryItems(playerActor, itemName);
            if (string.IsNullOrWhiteSpace(arg1))
            {
                success = matchCount > 0;
                return;
            }

            string compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
            string compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
            int compareCount = ResolveConditionInt(playerActor, compareArg, int.MinValue);
            if (compareCount == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKACCESSORY);
                return;
            }

            success = CompareScriptValue(matchCount, compareMethod, compareCount);
        }

        private void ConditionOfCheckArmor(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor?.UseItems == null)
            {
                return;
            }

            UserItem dressItem = GetEquippedItem(playerActor, ItemLocation.Dress);
            if (dressItem == null)
            {
                return;
            }

            string arg0 = GetConditionArg(questConditionInfo, 0);
            string arg1 = GetConditionArg(questConditionInfo, 1);
            string arg2 = GetConditionArg(questConditionInfo, 2);

            if (string.IsNullOrWhiteSpace(arg0))
            {
                success = true;
                return;
            }

            if (IsCompareOperator(arg0))
            {
                int requiredArmorCount = ResolveConditionInt(playerActor, arg1, int.MinValue);
                if (requiredArmorCount == int.MinValue)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKARMOR);
                    return;
                }

                success = CompareScriptValue(1, arg0, requiredArmorCount);
                return;
            }

            string itemName = ResolveConditionText(playerActor, arg0);
            if (!string.IsNullOrWhiteSpace(itemName))
            {
                string dressName = SystemShare.ItemSystem.GetStdItemName(dressItem.Index);
                if (!string.Equals(dressName, itemName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            if (string.IsNullOrWhiteSpace(arg1))
            {
                success = true;
                return;
            }

            string compareMethod = IsCompareOperator(arg1) ? arg1 : "=";
            string compareArg = IsCompareOperator(arg1) ? arg2 : arg1;
            int compareCount = ResolveConditionInt(playerActor, compareArg, int.MinValue);
            if (compareCount == int.MinValue)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKARMOR);
                return;
            }

            success = CompareScriptValue(1, compareMethod, compareCount);
        }

        private void ConditionOfCheckLevelEx(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nLevel = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nLevel < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam2, ref nLevel);
                if (nLevel < 0)
                {
                    ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKLEVELEX);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (baseObject.Abil.Level == nLevel)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (baseObject.Abil.Level > nLevel)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (baseObject.Abil.Level < nLevel)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (baseObject.Abil.Level >= nLevel)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckBagItemInList(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sLineText;
            string sVar = string.Empty;
            string sValue = string.Empty;
            int nValue = 0;
            string sListFileName = SystemShare.GetEnvirFilePath(normNpc.Path, questConditionInfo.sParam1);
            int nItemCount = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            StringList loadList = new StringList();
            if (File.Exists(sListFileName))
            {
                try
                {
                    loadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    LogService.Error("loading fail.... => " + sListFileName);
                }
            }
            else
            {
                LogService.Info("file not found => " + sListFileName);
            }
            if (nItemCount < 0 && baseObject.Race == ActorRace.Play)
            {
                GetVarValue(baseObject, questConditionInfo.sParam2, ref nItemCount);
            }
            if (nItemCount < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKBAGITEMINLIST);
                return;
            }
            for (int i = 0; i < loadList.Count; i++)
            {
                sLineText = loadList[i].Trim();
                if (sLineText == "" || sLineText[1] == ';')
                {
                    continue;
                }
                string sItemName = loadList[i];
                if (nItemCount <= 0)
                {
                    break;
                }
                for (int j = 0; j < baseObject.ItemList.Count; j++)
                {
                    UserItem userItem = baseObject.ItemList[j];
                    if (string.Compare(SystemShare.ItemSystem.GetStdItemName(userItem.Index), sItemName, StringComparison.Ordinal) == 0)
                    {
                        nItemCount -= 1;
                        if (nItemCount <= 0)
                        {
                            break;
                        }
                    }
                }
            }
            if (nItemCount > 0)
            {
                if (questConditionInfo.sParam3 != "" && baseObject.Race == ActorRace.Play)
                {
                    VarInfo varInfo = GetVarValue(baseObject, questConditionInfo.sParam3, ref sVar, ref sValue, ref nValue);
                    switch (varInfo.VarAttr)
                    {
                        case VarAttr.aNone:
                        case VarAttr.aConst:
                            ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKBAGITEMINLIST);
                            break;
                        case VarAttr.aFixStr:
                            SetValNameValue(baseObject, sVar, sValue, nItemCount);
                            break;
                        case VarAttr.aDynamic:
                            SetDynamicValue(baseObject, sVar, sValue, nItemCount);
                            break;
                    }
                }
                success = false;
            }
            else
            {
                success = true;
            }
            Dispose(loadList);
        }

        private void ConditionOfCheckMarry(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (!string.IsNullOrEmpty(playerActor.DearName))
            {
                success = true;
            }
        }

        private void ConditionOfCheckMarriageRing(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor != null && playerActor.IsStartMarry;
        }

        private void ConditionOfCheckMarryCount(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nCount = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nCount < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nCount);
                if (nCount < 0)
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMARRYCOUNT);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (playerActor.MarryCount == nCount)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (playerActor.MarryCount > nCount)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (playerActor.MarryCount < nCount)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (playerActor.MarryCount >= nCount)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfCheckMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = !string.IsNullOrEmpty(playerActor.MasterName) && !playerActor.IsMaster;
        }

        private void ConditionOfCheckMemBerLevel(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string arg0 = GetConditionArg(questConditionInfo, 0);
            string arg1 = GetConditionArg(questConditionInfo, 1);
            string arg2 = GetConditionArg(questConditionInfo, 2);
            string method;
            string levelArg;
            if (IsCompareOperator(arg0))
            {
                method = arg0;
                levelArg = arg1;
            }
            else
            {
                int memberType = ResolveConditionInt(playerActor, ResolveConditionText(playerActor, arg0), int.MinValue);
                if (memberType == int.MinValue || memberType < 0 || !IsCompareOperator(arg1))
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMEMBERLEVEL);
                    return;
                }

                if (playerActor.MemberType != Math.Min(memberType, 65535))
                {
                    return;
                }

                method = arg1;
                levelArg = arg2;
            }

            int nLevel = ResolveConditionInt(playerActor, ResolveConditionText(playerActor, levelArg), int.MinValue);
            if (nLevel == int.MinValue || nLevel < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMEMBERLEVEL);
                return;
            }

            success = CompareScriptValue(playerActor.MemberLevel, method, Math.Min(nLevel, 65535));
        }

        private void ConditionOfCheckMemberType(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string method = GetConditionArg(questConditionInfo, 0);
            int nType = ResolveConditionInt(playerActor, ResolveConditionText(playerActor, GetConditionArg(questConditionInfo, 1)), int.MinValue);
            if (!IsCompareOperator(method) || nType == int.MinValue || nType < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKMEMBERTYPE);
                return;
            }

            success = CompareScriptValue(playerActor.MemberType, method, Math.Min(nType, 65535));
        }

        private void ConditionOfCheckNameIpList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sName = string.Empty;
            StringList loadList = new StringList();
            try
            {
                string sChrName = playerActor.ChrName;
                string sCharIPaddr = playerActor.LoginIpAddr;
                string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questConditionInfo.sParam1));
                if (File.Exists(filePath))
                {
                    loadList.LoadFromFile(filePath);
                    for (int i = 0; i < loadList.Count; i++)
                    {
                        string sLine = loadList[i].Trim();
                        if (string.IsNullOrWhiteSpace(sLine) || sLine[0] == ';')
                        {
                            continue;
                        }
                        string sIPaddr = HUtil32.GetValidStr3(sLine, ref sName, new[] { ' ', '/', '\t' });
                        sIPaddr = sIPaddr.Trim();
                        if (string.Equals(sName, sChrName, StringComparison.OrdinalIgnoreCase) &&
                            string.Equals(sIPaddr, sCharIPaddr, StringComparison.OrdinalIgnoreCase))
                        {
                            success = true;
                            break;
                        }
                    }
                }
                else
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKNAMEIPLIST);
                }
            }
            finally
            {
                Dispose(loadList);
            }
        }

        private void ConditionOfCheckPoseDir(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            IPlayerActor poseHuman = (IPlayerActor)baseObject.GetPoseCreate();
            if (poseHuman != null && poseHuman.GetPoseCreate() == baseObject)
            {
                switch (questConditionInfo.nParam1)
                {
                    case 1: // 要求相同性别
                        if (poseHuman.Gender == baseObject.Gender)
                        {
                            success = true;
                        }
                        break;
                    case 2: // 要求不同性别
                        if (poseHuman.Gender != baseObject.Gender)
                        {
                            success = true;
                        }
                        break;
                    default:// 无参数时不判别性别
                        success = true;
                        break;
                }
            }
        }

        private void ConditionOfCheckPoseGender(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            byte btSex = 0;
            if (string.Compare(questConditionInfo.sParam1, "MAN", StringComparison.Ordinal) == 0)
            {
                btSex = 0;
            }
            else if (string.Compare(questConditionInfo.sParam1, "男", StringComparison.Ordinal) == 0)
            {
                btSex = 0;
            }
            else if (string.Compare(questConditionInfo.sParam1, "WOMAN", StringComparison.Ordinal) == 0)
            {
                btSex = 1;
            }
            else if (string.Compare(questConditionInfo.sParam1, "女", StringComparison.Ordinal) == 0)
            {
                btSex = 1;
            }
            IPlayerActor poseHuman = (IPlayerActor)baseObject.GetPoseCreate();
            if (poseHuman != null)
            {
                if (poseHuman.Gender == (PlayerGender)btSex)
                {
                    success = true;
                }
            }
        }

        private void ConditionOfCheckPoseIsMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman != null && poseHuman.Race == ActorRace.Play)
            {
                if ((poseHuman).MasterName != "" && (poseHuman).IsMaster)
                {
                    success = true;
                }
            }
        }

        private void ConditionOfCheckPoseLevel(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nLevel = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nLevel < 0)
            {
                if (baseObject.Race == ActorRace.Play)
                {
                    GetVarValue(baseObject, questConditionInfo.sParam2, ref nLevel);
                    if (nLevel < 0)
                    {
                        ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKPOSELEVEL);
                        return;
                    }
                }
                else
                {
                    ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKPOSELEVEL);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            IActor poseHuman = baseObject.GetPoseCreate();
            if (poseHuman != null)
            {
                switch (cMethod)
                {
                    case '=':
                        if (poseHuman.Abil.Level == nLevel)
                        {
                            success = true;
                        }
                        break;

                    case '>':
                        if (poseHuman.Abil.Level > nLevel)
                        {
                            success = true;
                        }
                        break;

                    case '<':
                        if (poseHuman.Abil.Level < nLevel)
                        {
                            success = true;
                        }
                        break;
                    default:
                        if (poseHuman.Abil.Level >= nLevel)
                        {
                            success = true;
                        }
                        break;
                }
            }
        }

        private void ConditionOfCheckPoseMarry(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman != null && poseHuman.Race == ActorRace.Play)
            {
                if ((poseHuman).DearName != "")
                {
                    success = true;
                }
            }
        }

        private void ConditionOfCheckPoseMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman != null && poseHuman.Race == ActorRace.Play)
            {
                if ((poseHuman).MasterName != "" && !(poseHuman).IsMaster)
                {
                    success = true;
                }
            }
        }

        private void ConditionOfCheckServerName(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (string.Equals(questConditionInfo.sParam1, SystemShare.Config.ServerName, StringComparison.OrdinalIgnoreCase))
            {
                success = true;
            }
        }

        private void ConditionOfCheckSlaveCount(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nCount = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nCount < 0)
            {
                if (baseObject.Race == ActorRace.Play)
                {
                    GetVarValue(baseObject, questConditionInfo.sParam2, ref nCount);
                    if (nCount < 0)
                    {
                        ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKSLAVECOUNT);
                        return;
                    }
                }
                else
                {
                    ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKSLAVECOUNT);
                    return;
                }
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (baseObject.SlaveList.Count == nCount)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (baseObject.SlaveList.Count > nCount)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (baseObject.SlaveList.Count < nCount)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (baseObject.SlaveList.Count >= nCount)
                    {
                        success = true;
                    }
                    break;
            }
        }

        /// <summary>
        /// 检查人物是否在安全区域内
        /// </summary>
        /// <param name="baseObject"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckSafeZone(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = baseObject.InSafeZone();
        }

        private void ConditionOfCheckMapName(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sChrName = baseObject.ChrName;
            string sMapName = questConditionInfo.sParam1;
            if (SystemShare.MapMgr.FindMap(sMapName) == null)
            {
                GetVarValue(baseObject, questConditionInfo.sParam1, ref sMapName);
            }
            if (sMapName == baseObject.MapName)
            {
                success = true;
            }
        }

        private void ConditionOfCheckMap(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string mapName = GetLineVariableText(baseObject, questConditionInfo.sParam1);
            if (string.IsNullOrEmpty(mapName))
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMAP);
                return;
            }

            success = string.Equals(baseObject.MapName, mapName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(baseObject.MapFileName, mapName, StringComparison.OrdinalIgnoreCase);
        }

        private void ConditionOfCheckSignMap(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (baseObject == null || !baseObject.HasSignMap || string.IsNullOrWhiteSpace(baseObject.SignMapName))
            {
                return;
            }

            IEnvirnoment envir = SystemShare.MapMgr.FindMap(baseObject.SignMapName);
            success = envir != null
                && envir.CellMatch(baseObject.SignMapX, baseObject.SignMapY)
                && envir.CanWalk(baseObject.SignMapX, baseObject.SignMapY, true);
        }

        private void ConditionOfCheckMapMove(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string mapName = ResolveConditionText(baseObject, GetConditionArg(questConditionInfo, 0));
            int nX = ResolveConditionInt(baseObject, GetConditionArg(questConditionInfo, 1), int.MinValue);
            int nY = ResolveConditionInt(baseObject, GetConditionArg(questConditionInfo, 2), int.MinValue);
            if (string.IsNullOrWhiteSpace(mapName) || nX < 0 || nY < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMAPMOVE);
                return;
            }

            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKMAPMOVE);
                return;
            }

            success = envir.CellMatch(nX, nY) && envir.CanWalk(nX, nY, true);
        }

        private void ConditionOfCheckSkill(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string skillName = GetLineVariableText(baseObject, GetConditionArg(questConditionInfo, 0));
            GetVarValue(baseObject, skillName, ref skillName);
            string method = GetConditionArg(questConditionInfo, 1);
            string levelArg = GetConditionArg(questConditionInfo, 2);
            int nSkillLevel = HUtil32.StrToInt(levelArg, -1);
            if (nSkillLevel < 0)
            {
                if (baseObject.Race == ActorRace.Play)
                {
                    GetVarValue(baseObject, levelArg, ref nSkillLevel);
                    if (nSkillLevel < 0)
                    {
                        ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKSKILL);
                        return;
                    }
                }
            }
            int checkStrengthenLevel = HUtil32.StrToInt(GetConditionArg(questConditionInfo, 3), 0);
            if (checkStrengthenLevel != 0)
            {
                LogService.Debug($"GOM兼容检测[{questConditionInfo.RawLine}]请求强化技能等级，当前服务端未接入强化技能等级字段，按失败处理。");
                return;
            }

            if (baseObject.Race != ActorRace.Play || string.IsNullOrWhiteSpace(skillName) || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKSKILL);
                return;
            }

            UserMagic userMagic = baseObject.GetMagicInfo(skillName);
            if (userMagic == null)
            {
                return;
            }

            success = CompareScriptValue(userMagic.Level, method, nSkillLevel);
        }

        private void ConditionOfAnsiContainsText(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sValue1 = questConditionInfo.sParam1;
            string sValue2 = questConditionInfo.sParam2;
            sValue1 = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            sValue2 = GetLineVariableText(playerActor, questConditionInfo.sParam2);
            GetVarValue(playerActor, sValue1, ref sValue1);
            GetVarValue(playerActor, sValue2, ref sValue2);
            success = sValue1.IndexOf(sValue2, StringComparison.OrdinalIgnoreCase) != -1;
        }

        private void ConditionOfCompareText(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sValue1 = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            string sValue2 = GetLineVariableText(playerActor, questConditionInfo.sParam2);
            GetVarValue(playerActor, sValue1, ref sValue1);
            GetVarValue(playerActor, sValue2, ref sValue2);
            success = string.Compare(sValue1, sValue2, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private void ConditionOfCheckPkPoint(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int pvpPoint = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (pvpPoint < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam2, ref pvpPoint);
            }
            if (pvpPoint < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKPKPOINTEX);
                return;
            }
            char cMethod = questConditionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (baseObject.PvpLevel() == pvpPoint)
                    {
                        success = true;
                    }
                    break;

                case '>':
                    if (baseObject.PvpLevel() > pvpPoint)
                    {
                        success = true;
                    }
                    break;

                case '<':
                    if (baseObject.PvpLevel() < pvpPoint)
                    {
                        success = true;
                    }
                    break;
                default:
                    if (baseObject.PvpLevel() >= pvpPoint)
                    {
                        success = true;
                    }
                    break;
            }
        }

        private void ConditionOfIsUnderWar(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            IUserCastle userCastle = ResolveConditionCastle(normNpc, playerActor, GetConditionArg(questConditionInfo, 0));
            success = userCastle != null && userCastle.UnderWar;
        }

        private void ConditionOfCanProposeCastleWar(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            IUserCastle userCastle = ResolveConditionCastle(normNpc, playerActor, GetConditionArg(questConditionInfo, 0));
            if (userCastle == null || playerActor == null || playerActor.MyGuild == null || !playerActor.IsGuildMaster())
            {
                return;
            }

            success = !userCastle.UnderWar
                && !userCastle.IsMasterGuild(playerActor.MyGuild)
                && !IsPendingCastleWarGuild(userCastle, playerActor.MyGuild);
        }

        private void ConditionOfIsOnCastleWar(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            IUserCastle userCastle = ResolveConditionCastle(normNpc, playerActor, GetConditionArg(questConditionInfo, 0));
            success = userCastle != null && userCastle.UnderWar;
        }

        private void ConditionOfIsOnReadyCastleWar(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            IUserCastle userCastle = ResolveConditionCastle(normNpc, playerActor, GetConditionArg(questConditionInfo, 0));
            success = userCastle != null && !userCastle.UnderWar && userCastle.AttackWarList.Count > 0;
        }

        private IUserCastle ResolveConditionCastle(INormNpc normNpc, IPlayerActor playerActor, string castleArg)
        {
            if (!string.IsNullOrWhiteSpace(castleArg))
            {
                GetVarValue(playerActor, castleArg, ref castleArg);
                return int.TryParse(castleArg, out int castleIndex)
                    ? SystemShare.CastleMgr.GetCastle(castleIndex)
                    : SystemShare.CastleMgr.Find(castleArg);
            }

            return normNpc?.Castle
                ?? playerActor?.Castle
                ?? (playerActor != null ? SystemShare.CastleMgr.InCastleWarArea(playerActor) : null);
        }

        private static bool IsPendingCastleWarGuild(IUserCastle userCastle, IGuild guild)
        {
            if (userCastle == null || guild == null)
            {
                return false;
            }

            for (int i = 0; i < userCastle.AttackWarList.Count; i++)
            {
                if (userCastle.AttackWarList[i].Guild == guild)
                {
                    return true;
                }
            }
            return false;
        }

        private void ConditionOfInCastleWarArea(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string castleName = GetConditionArg(questConditionInfo, 0);
            if (!string.IsNullOrWhiteSpace(castleName))
            {
                GetVarValue(playerActor, castleName, ref castleName);
                IUserCastle userCastle = SystemShare.CastleMgr.Find(castleName);
                success = userCastle != null && userCastle.InCastleWarArea(playerActor.Envir, playerActor.CurrX, playerActor.CurrY);
                return;
            }

            success = SystemShare.CastleMgr.InCastleWarArea(playerActor.Envir, playerActor.CurrX, playerActor.CurrY) != null;
        }

        private void ConditionOfCheckInCurrRect(INormNpc normNpc, IPlayerActor baseObject, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nX = HUtil32.StrToInt(questConditionInfo.sParam1, -1);
            int nY = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            int nRange = HUtil32.StrToInt(questConditionInfo.sParam3, -1);
            if (nX < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam1, ref nX);
            }
            if (nX < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKINCURRRECT);
                return;
            }
            if (nY < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam2, ref nY);
            }
            if (nY < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKINCURRRECT);
                return;
            }
            if (nRange < 0)
            {
                GetVarValue(baseObject, questConditionInfo.sParam3, ref nRange);
            }
            if (nRange < 0)
            {
                ScriptConditionError(normNpc, baseObject, questConditionInfo, ConditionCode.CHECKINCURRRECT);
                return;
            }
            int nLeft = HUtil32._MAX(nX - nRange, 0);
            int nRight = HUtil32._MIN(nX + nRange, baseObject.Envir.Width);
            int nTop = HUtil32._MAX(nY - nRange, 0);
            int nBottom = HUtil32._MIN(nY + nRange, baseObject.Envir.Height);
            success = baseObject.CurrX >= nLeft && baseObject.CurrY >= nTop && baseObject.CurrX <= nRight && baseObject.CurrY <= nBottom;
        }

        private void ConditionOfCheckGuildMember(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (playerActor.MyGuild != null)
            {
                string sChrName = questConditionInfo.sParam1;
                sChrName = GetLineVariableText(playerActor, sChrName);
                GetVarValue(playerActor, sChrName, ref sChrName);
                success = playerActor.MyGuild.IsMember(sChrName);
            }
        }

        private void ConditionOfCheckGuildMemberMaxLimit(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int argOffset = 0;
            string guildArg = GetConditionArg(questConditionInfo, 0);
            if (!IsCompareOperator(guildArg))
            {
                argOffset = 1;
            }

            string method = GetConditionArg(questConditionInfo, argOffset);
            string countArg = GetConditionArg(questConditionInfo, argOffset + 1);
            int compareCount = HUtil32.StrToInt(countArg, -1);
            if (compareCount < 0)
            {
                GetVarValue(playerActor, countArg, ref compareCount);
            }

            if (string.IsNullOrWhiteSpace(method) || compareCount < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKGUILDMEMBERMAXLIMIT);
                return;
            }

            if (argOffset == 1)
            {
                guildArg = GetLineVariableText(playerActor, guildArg);
                GetVarValue(playerActor, guildArg, ref guildArg);
                if (string.Equals(guildArg, "SELF", StringComparison.OrdinalIgnoreCase))
                {
                    if (playerActor.MyGuild == null)
                    {
                        return;
                    }
                }
                else if (string.IsNullOrWhiteSpace(guildArg) || SystemShare.GuildMgr.FindGuild(guildArg) == null)
                {
                    return;
                }
            }

            success = CompareScriptValue(SystemShare.Config.GuildMemberMaxLimit, method, compareCount);
        }

        private void ConditionOfIndexOf(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sVar = string.Empty;
            string sValue = string.Empty;
            int nValue = 0;
            int nPostion = -1;
            GetVarValue(playerActor, questConditionInfo.sParam2, ref sValue);
            StringList loadList = new StringList();
            try
            {
                if (File.Exists(SystemShare.GetEnvirFilePath(normNpc.Path, questConditionInfo.sParam1)))
                {
                    loadList.LoadFromFile(SystemShare.GetEnvirFilePath(normNpc.Path, questConditionInfo.sParam1));
                    nPostion = loadList.IndexOf(sValue);
                    success = nPostion >= 0;
                }
                else
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.INDEXOF);
                }
            }
            finally
            {
                Dispose(loadList);
            }
            if (questConditionInfo.sParam3 != "")
            {
                VarInfo varInfo = GetVarValue(playerActor, questConditionInfo.sParam3, ref sVar, ref sValue, ref nValue);
                switch (varInfo.VarAttr)
                {
                    case VarAttr.aNone:
                    case VarAttr.aConst:
                        ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.INDEXOF);
                        break;
                    case VarAttr.aFixStr:
                        SetValNameValue(playerActor, sVar, sValue, nPostion);
                        break;
                    case VarAttr.aDynamic:
                        SetDynamicValue(playerActor, sVar, sValue, nPostion);
                        break;
                }
            }
            else
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.INDEXOF);
            }
        }

        /// <summary>
        /// 检查指定变量是否大于指定参数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfLapge(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int n14 = 0;
            int n18 = 0;
            if (CheckVarNameNo(normNpc, playerActor, questConditionInfo, ref n14, ref n18) && n14 > n18)
            {
                success = true;
            }
        }

        /// <summary>
        /// 检查指定变量是否小于指定参数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfSmall(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int n14 = 0;
            int n18 = 0;
            if (CheckVarNameNo(normNpc, playerActor, questConditionInfo, ref n14, ref n18) && n14 < n18)
            {
                success = true;
            }
        }

        /// <summary>
        /// 检查玩家权限是否大于4
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfIssysop(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (!(playerActor.Permission >= 4))
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查玩家权限是否大于6
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfIsAdmin(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (!(playerActor.Permission >= 6))
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查小时是否相等
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfHour(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (questConditionInfo.nParam1 != 0 && questConditionInfo.nParam2 == 0)
            {
                questConditionInfo.nParam2 = questConditionInfo.nParam1;
            }
            int hour = DateTime.Now.Hour;
            int min = DateTime.Now.Minute;
            int sec = DateTime.Now.Second;
            int mSec = DateTime.Now.Millisecond;
            if (hour < questConditionInfo.nParam1 || hour > questConditionInfo.nParam2)
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查分钟是否相等
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfMin(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (questConditionInfo.nParam1 != 0 && questConditionInfo.nParam2 == 0)
            {
                questConditionInfo.nParam2 = questConditionInfo.nParam1;
            }
            int hour = DateTime.Now.Hour;
            int min = DateTime.Now.Minute;
            int sec = DateTime.Now.Second;
            int mSec = DateTime.Now.Millisecond;
            if (min < questConditionInfo.nParam1 || min > questConditionInfo.nParam2)
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查日期是否相等
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfDayOfWeek(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, "SUN", 3))
            {
                if (DateTime.Now.DayOfWeek.ToString() != "1")
                {
                    success = false;
                }
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, "MON", 3))
            {
                if (DateTime.Now.DayOfWeek.ToString() != "2")
                {
                    success = false;
                }
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, "TUE", 3))
            {
                if (DateTime.Now.DayOfWeek.ToString() != "3")
                {
                    success = false;
                }
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, "WED", 3))
            {
                if (DateTime.Now.DayOfWeek.ToString() != "4")
                {
                    success = false;
                }
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, "THU", 3))
            {
                if (DateTime.Now.DayOfWeek.ToString() != "5")
                {
                    success = false;
                }
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, "FRI", 3))
            {
                if (DateTime.Now.DayOfWeek.ToString() != "6")
                {
                    success = false;
                }
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, "SAT", 3))
            {
                if (DateTime.Now.DayOfWeek.ToString() != "7")
                {
                    success = false;
                }
            }
        }

        /// <summary>
        /// 检查物品持久
        /// </summary>
        private void ConditionOfCheckDura(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            int n1C = 0;
            int nMaxDura = 0;
            int nDura = 0;
            playerActor.QuestCheckItem(questConditionInfo.sParam1, ref n1C, ref nMaxDura, ref nDura);
            if (HUtil32.Round(nDura / 1000.0) < questConditionInfo.nParam2)
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查游戏物品
        /// </summary>
        /// <param name="playerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckItem(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            int n1C = 0;
            int nMaxDura = 0;
            int nDura = 0;
            string s01 = questConditionInfo.sParam1;
            GetVarValue(playerActor, questConditionInfo.sParam1, ref s01);
            playerActor.QuestCheckItem(s01, ref n1C, ref nMaxDura, ref nDura);
            if (n1C < questConditionInfo.nParam2)
            {
                success = false;
            }
        }

        private void ConditionOfCheckItemW(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nCount = 0;
            int nNeedCount = string.IsNullOrEmpty(questConditionInfo.sParam2) ? 1 : HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            if (nNeedCount < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam2, ref nNeedCount);
            }
            string itemName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            GetVarValue(playerActor, itemName, ref itemName);
            if (string.IsNullOrEmpty(itemName) || nNeedCount <= 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKITEMW);
                return;
            }

            playerActor.CheckItemCount(itemName, ref nCount);
            success = nCount >= nNeedCount;
        }

        /// <summary>
        /// 检查玩家职业
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckJob(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, ScriptFlagConst.sWarrior))
            {
                if (playerActor.Job != PlayerJob.Warrior)
                {
                    success = false;
                }
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, ScriptFlagConst.sWizard))
            {
                if (playerActor.Job != PlayerJob.Wizard)
                {
                    success = false;
                }
            }
            if (HUtil32.CompareLStr(questConditionInfo.sParam1, ScriptFlagConst.sTaos))
            {
                if (playerActor.Job != PlayerJob.Taoist)
                {
                    success = false;
                }
            }
        }

        /// <summary>
        /// 检查玩家等级
        /// </summary>
        /// <param name="IPlayerActor">玩家对象</param>
        /// <param name="questConditionInfo">脚本参数</param>
        /// <param name="success">返回结果</param>
        private void ConditionOfCheckLevel(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            if (playerActor.Abil.Level < questConditionInfo.nParam1)
            {
                success = false;
            }
        }

        private void ConditionCheckUnit(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            int n14 = HUtil32.StrToInt(questConditionInfo.sParam1, 0);
            int n18 = HUtil32.StrToInt(questConditionInfo.sParam2, 0);
            int n10 = playerActor.GetQuestUnitStatus(n14);
            if (n10 == 0)
            {
                if (n18 != 0)
                {
                    success = false;
                }
            }
            else
            {
                if (n18 == 0)
                {
                    success = false;
                }
            }
        }

        /// <summary>
        /// 检查玩家性别
        /// </summary>
        /// <param name="IPlayerActor">玩家对象</param>
        /// <param name="questConditionInfo">脚本参数</param>
        /// <param name="success">返回结果</param>
        private void ConditionOfGender(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (string.Compare(questConditionInfo.sParam1, ScriptFlagConst.sMAN, StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (playerActor.Gender != PlayerGender.Man)
                {
                    success = false;
                }
            }
            else
            {
                if (playerActor.Gender != PlayerGender.WoMan)
                {
                    success = false;
                }
            }
        }

        private void ConditionOfRandom(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (SystemShare.RandomNumber.Random(questConditionInfo.nParam1) != 0)
            {
                success = false;
            }
        }

        private void ConditionOfRandomEx(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string childArg = GetConditionArg(questConditionInfo, 0);
            string motherArg = GetConditionArg(questConditionInfo, 1);
            int child = HUtil32.StrToInt(childArg, int.MinValue);
            int mother = HUtil32.StrToInt(motherArg, int.MinValue);
            if (child == int.MinValue)
            {
                GetVarValue(playerActor, childArg, ref child);
            }
            if (mother == int.MinValue)
            {
                GetVarValue(playerActor, motherArg, ref mother);
            }
            if (child < 0 || mother <= 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.RANDOMEX);
                return;
            }

            success = child >= mother || SystemShare.RandomNumber.Random(mother) < child;
        }

        private void ConditionOfCheckGold(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            int n14 = HUtil32.StrToInt(questConditionInfo.sParam1, -1);
            if (n14 < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam1, ref n14);
            }
            if (playerActor.Gold < n14)
            {
                success = false;
            }
        }

        private void ConditionOfCheck(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            int n14 = HUtil32.StrToInt(questConditionInfo.sParam1, 0);
            int n18 = HUtil32.StrToInt(questConditionInfo.sParam2, 0);
            int n10 = playerActor.GetQuestFalgStatus(n14);
            if (n10 == 0)
            {
                if (n18 != 0)
                {
                    success = false;
                }
            }
            else
            {
                if (n18 == 0)
                {
                    success = false;
                }
            }
        }

        /// <summary>
        /// 检查玩家是否是新玩家
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfIsNewHuman(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = playerActor.IsNewHuman;
        }

        /// <summary>
        /// 检查人物名字在文件中的位置
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckNameListPostion(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sChrName;
            int nNamePostion = -1;
            StringList loadList = null;
            string filePath = SystemShare.GetEnvirFilePath(normNpc.Path, GetConditionArg(questConditionInfo, 0));
            try
            {
                sChrName = playerActor.ChrName;
                if (File.Exists(filePath))
                {
                    loadList = new StringList();
                    loadList.LoadFromFile(filePath);
                    for (int i = 0; i < loadList.Count; i++)
                    {
                        string sLine = loadList[i].Trim();
                        if (sLine == "" || sLine[0] == ';')
                        {
                            continue;
                        }
                        if (string.Compare(sLine, sChrName, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            nNamePostion = i + 1;
                            break;
                        }
                    }
                }
                else
                {
                    ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKNAMELISTPOSITION);
                    return;
                }
            }
            finally
            {
                Dispose(loadList);
            }

            string method = GetConditionArg(questConditionInfo, 1);
            string positionArg = GetConditionArg(questConditionInfo, 2);
            int nPostion = HUtil32.StrToInt(positionArg, -1);
            if (nPostion < 0)
            {
                GetVarValue(playerActor, positionArg, ref nPostion);
            }
            string saveVar = GetConditionArg(questConditionInfo, 3);
            if (!string.IsNullOrEmpty(saveVar) && playerActor.Race == ActorRace.Play)
            {
                SetConditionScriptVariable(playerActor, saveVar, nNamePostion);
            }
            if (nPostion < 0 || string.IsNullOrWhiteSpace(method))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKNAMELISTPOSITION);
                return;
            }
            if (nNamePostion <= 0)
            {
                return;
            }

            success = CompareScriptValue(nNamePostion, method, nPostion);
        }

        /// <summary>
        /// 检查行会是否在列表中
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckGuildList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (playerActor.MyGuild != null)
            {
                if (!GotoLableCheckStringList(playerActor.MyGuild.GuildName, normNpc.Path + questConditionInfo.sParam1))
                {
                    success = false;
                }
            }
            else
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查宝宝的名字
        /// </summary>
        /// <param name="playerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckSlaveName(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            if (questConditionInfo.sParam1 == "")
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKSLAVENAME);
            }
            string sSlaveName = questConditionInfo.sParam1;
            if (playerActor.Race == ActorRace.Play)
            {
                GetVarValue(playerActor, questConditionInfo.sParam1, ref sSlaveName);
            }
            for (int i = 0; i < playerActor.SlaveList.Count; i++)
            {
                IActor aObject = playerActor.SlaveList[i];
                if (string.Compare(sSlaveName, aObject.ChrName, StringComparison.Ordinal) == 0)
                {
                    success = true;
                    break;
                }
            }
        }

        /// <summary>
        /// 检查人物身上指定物品位置是否佩带指定物品名称（为空则检查人物身上指定位置是否佩带物品）
        /// 格式:CHECKUSEITEM 物品位置(0-13) 物品名称
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckUseItem(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int nWhere = HUtil32.StrToInt(questConditionInfo.sParam1, -1);
            if (playerActor.Race == ActorRace.Play)
            {
                if (nWhere < 0)
                {
                    GetVarValue(playerActor, questConditionInfo.sParam1, ref nWhere);
                }
            }
            if (nWhere < 0 || nWhere > playerActor.UseItems.GetUpperBound(0))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKUSEITEM);
                return;
            }
            if (playerActor.UseItems[nWhere].Index > 0)
            {
                success = true;
            }
        }

        /// <summary>
        /// 检测是否在同一地图范围内
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <returns></returns>
        private void ConditionOfCheckInMapRange(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string sMapName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            if (string.Equals(sMapName, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                sMapName = playerActor.MapName;
            }
            int nX = HUtil32.StrToInt(questConditionInfo.sParam2, -1);
            int nY = HUtil32.StrToInt(questConditionInfo.sParam3, -1);
            int nRange = HUtil32.StrToInt(questConditionInfo.sParam4, -1);
            if (playerActor.Race == ActorRace.Play)
            {
                if (nX < 0)
                {
                    GetVarValue(playerActor, questConditionInfo.sParam2, ref nX);
                }
                if (nY < 0)
                {
                    GetVarValue(playerActor, questConditionInfo.sParam3, ref nY);
                }
                if (nRange < 0)
                {
                    GetVarValue(playerActor, questConditionInfo.sParam4, ref nRange);
                }
            }
            if (sMapName == "" || nX < 0 || nY < 0 || nRange < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKINMAPRANGE);
                return;
            }
            if (string.Compare(playerActor.MapName, sMapName, StringComparison.OrdinalIgnoreCase) != 0)
            {
                return;
            }
            if (Math.Abs(playerActor.CurrX - nX) <= nRange && Math.Abs(playerActor.CurrY - nY) <= nRange)
            {
                success = true;
            }
        }

        /// <summary>
        /// 检查字符串是否在指定文件中
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckTextList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            string s01 = questConditionInfo.sParam1;
            string s02 = GetLineVariableText(playerActor, questConditionInfo.sParam2);// 路径支持变量
            if (s02[0] == '\\')
            {
                s02 = s02[1..];
            }
            if (s02[1] == '\\')
            {
                s02 = s02[2..];
            }
            if (s02[2] == '\\')
            {
                s02 = s02[3..];
            }
            if (!GotoLableCheckStringList(s01, s02))
            {
                success = false;
            }
        }

        private void ConditionOfCheckTextLength(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string text = GetLineVariableText(playerActor, questConditionInfo.sParam1) ?? string.Empty;
            int compareLength = HUtil32.StrToInt(questConditionInfo.sParam3, -1);
            if (compareLength < 0)
            {
                GetVarValue(playerActor, questConditionInfo.sParam3, ref compareLength);
            }
            if (compareLength < 0)
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKTEXTLENGTH);
                return;
            }

            success = CompareScriptValue(GetScriptTextLength(text), questConditionInfo.sParam2, compareLength);
        }

        private static int GetScriptTextLength(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            int length = 0;
            for (int i = 0; i < text.Length; i++)
            {
                length += text[i] > 0x00FF ? 2 : 1;
            }
            return length;
        }

        /// <summary>
        /// 检查当前玩家是否队伍队长
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfIsGroupMaster(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            if (playerActor.GroupOwner != 0)
            {
                if (playerActor.GroupOwner != playerActor.ActorId)
                {
                    success = false;
                }
            }
            else
            {
                success = false;
            }
        }

        /// <summary>
        /// 判断字符串包含在文件里
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheCkContAinsTextList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string listFileName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            string testText = GetLineVariableText(playerActor, questConditionInfo.sParam2);
            GetValValue(playerActor, testText, ref testText);
            string filePath = ResolveEnvirFilePath(normNpc, listFileName);
            if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(testText))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKCONTAINSTEXTLIST);
                return;
            }

            success = GotoLable_CheckAnsiContainsTextList(testText, filePath, false);
        }

        private void ConditionOfCheCkContAinsTextListEx(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string listFileName = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            string testText = GetLineVariableText(playerActor, questConditionInfo.sParam2);
            GetValValue(playerActor, testText, ref testText);
            string filePath = ResolveEnvirFilePath(normNpc, listFileName);
            if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(testText))
            {
                ScriptConditionError(normNpc, playerActor, questConditionInfo, ConditionCode.CHECKCONTAINSTEXTLISTEX);
                return;
            }

            success = GotoLable_CheckAnsiContainsTextList(testText, filePath, true);
        }

        private bool GotoLable_CheckAnsiContainsTextList(string sTest, string sListFileName, bool testContainsListText)
        {
            bool success = false;
            StringList loadList;
            if (File.Exists(sListFileName))
            {
                loadList = new StringList();
                try
                {
                    loadList.LoadFromFile(sListFileName);
                }
                catch
                {
                    LogService.Error("loading fail.... => " + sListFileName);
                }
                for (int i = 0; i < loadList.Count; i++)
                {
                    string listText = loadList[i].Trim();
                    if (string.IsNullOrEmpty(listText))
                    {
                        continue;
                    }

                    bool contains = testContainsListText
                        ? sTest.Contains(listText, StringComparison.OrdinalIgnoreCase)
                        : listText.Contains(sTest, StringComparison.OrdinalIgnoreCase);
                    if (contains)
                    {
                        success = true;
                        break;
                    }
                }
                Dispose(loadList);
            }
            else
            {
                LogService.Error("file not found => " + sListFileName);
            }
            return success;
        }

        /// <summary>
        /// 检查玩家是否在线
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckOnLine(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            string s01 = questConditionInfo.sParam1;
            if ((s01 != "") && (s01[0] == '<') && (s01[1] == '$'))
            {
                s01 = GetLineVariableText(playerActor, questConditionInfo.sParam1);
            }
            else
            {
                GetValValue(playerActor, questConditionInfo.sParam1, ref s01);
            }
            if ((string.IsNullOrEmpty(s01)) || (SystemShare.WorldEngine.GetPlayObject(s01) == null))
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查人物是否重叠
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfIsDupMode(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            if (playerActor.Envir != null)
            {
                if (playerActor.Envir.GetXYObjCount(playerActor.CurrX, playerActor.CurrY) <= 1)
                {
                    success = false;
                }
            }
            else
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查指定地图玩家数量
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckHum(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            int n14 = 0;
            if (!GetValValue(playerActor, questConditionInfo.sParam2, ref n14))
            {
                n14 = questConditionInfo.nParam2;
            }
            if (SystemShare.WorldEngine.GetMapHuman(questConditionInfo.sParam1) < n14)
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查玩家姓名是否存在指定文本中
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckNameList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (!GotoLableCheckStringList(playerActor.ChrName, questConditionInfo.sParam1))
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查玩家帐号是否存在指定文本中
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckAccountList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            if (!GotoLableCheckStringList(playerActor.UserAccount, normNpc.Path + questConditionInfo.sParam1))
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查玩家IP是否存在指定文本中
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfCheckIpList(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = true;
            string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questConditionInfo.sParam1));
            if (!GotoLableCheckStringList(playerActor.LoginIpAddr, filePath))
            {
                success = false;
            }
        }

        /// <summary>
        /// 检查指定变量是否相等
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questConditionInfo"></param>
        /// <param name="success"></param>
        private void ConditionOfEqual(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref bool success)
        {
            success = false;
            int n14 = 0;
            int n18 = 0;
            if (CheckVarNameNo(normNpc, playerActor, questConditionInfo, ref n14, ref n18) && n14 == n18)
            {
                success = true;
            }
        }

        private bool CheckVarNameNo(INormNpc normNpc, IPlayerActor playerActor, QuestConditionInfo questConditionInfo, ref int n140, ref int n180)
        {
            bool success = false;
            n140 = -1;
            n180 = questConditionInfo.nParam2;
            int n100 = SystemShare.GetValNameNo(questConditionInfo.sParam1);
            if (n100 <= 0)
            {
                return success;
            }

            if (HUtil32.RangeInDefined(n100, 0, 99))
            {
                n140 = SystemShare.Config.GlobalVal[n100];// G
                success = true;
            }
            else if (HUtil32.RangeInDefined(n100, 1000, 1099))
            {
                n140 = SystemShare.Config.GlobaDyMval[n100 - 1000];// I
                success = true;
            }
            else if (HUtil32.RangeInDefined(n100, 1100, 1109))
            {
                n140 = playerActor.MNVal[n100 - 1100];// P
                success = true;
            }
            else if (HUtil32.RangeInDefined(n100, 1110, 1119))
            {
                n140 = playerActor.MDyVal[n100 - 1110];// D
                success = true;
            }
            else if (HUtil32.RangeInDefined(n100, 1200, 1299))
            {
                n140 = playerActor.MNMval[n100 - 1200];// M
                success = true;
            }
            else if (HUtil32.RangeInDefined(n100, 1300, 1399))
            {
                n140 = playerActor.MNInteger[n100 - 1300];// N
                success = true;
            }
            else if (HUtil32.RangeInDefined(n100, 2000, 2499))
            {
                if (string.Compare(SystemShare.Config.GlobalAVal[n100 - 2000], questConditionInfo.sParam2, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    n140 = 0;
                    n180 = 0;
                    success = true;
                }
            }
            else if (HUtil32.RangeInDefined(n100, 1400, 1499))
            {
                if (string.Compare(playerActor.MSString[n100 - 1400], questConditionInfo.sParam2, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    n140 = 0;
                    n180 = 0;
                    success = true;
                }
            }
            return success;
        }

        private void ScriptConditionError(INormNpc normNpc, IActor baseObject, QuestConditionInfo questConditionInfo, ConditionCode sCmd)
        {
            string sMsg = "Cmd:" + sCmd + " NPC名称:" + normNpc.ChrName + " 地图:" + normNpc.MapName + " 座标:" + normNpc.CurrX + ':' + normNpc.CurrY + " 参数1:"
                  + questConditionInfo.sParam1 + " 参数2:" + questConditionInfo.sParam2 + " 参数3:" + questConditionInfo.sParam3 + " 参数4:" + questConditionInfo.sParam4 + " 参数5:"
                  + questConditionInfo.sParam5;
            LogService.Error("[脚本参数不正确] " + sMsg);
        }

        private void ScriptConditionError(INormNpc normNpc, IActor baseObject, QuestConditionInfo questConditionInfo, string sCmd)
        {
            string sMsg = "Cmd:" + sCmd + " NPC名称:" + normNpc.ChrName + " 地图:" + normNpc.MapName + " 座标:" + normNpc.CurrX + ':' + normNpc.CurrY + " 参数1:"
                 + questConditionInfo.sParam1 + " 参数2:" + questConditionInfo.sParam2 + " 参数3:" + questConditionInfo.sParam3 + " 参数4:" + questConditionInfo.sParam4 + " 参数5:"
                  + questConditionInfo.sParam5;
            LogService.Error("[脚本参数不正确] " + sMsg);
        }

        private void Dispose(object obj)
        {
            obj = null;
        }
    }

    internal static class FoundryItemHelper
    {
        internal const string FoundryItemVarName = "FOUNDRYITEM";
        internal const string ItemVarName = "ITEM";
        internal const string ShowItemVarName = "SHOWITEM";

        private enum FoundryMaterialKind
        {
            Item,
            Gold,
            GameGold,
            CreditPoint,
            GamePoint
        }

        private sealed class FoundryMaterialRequirement
        {
            public string Name;
            public int Count;
            public FoundryMaterialKind Kind;
        }

        internal static bool TryGetRecipe(string itemName, out IList<MakeItem> recipe)
        {
            recipe = null;
            itemName = itemName?.Trim();
            if (string.IsNullOrEmpty(itemName))
            {
                return false;
            }

            recipe = SystemShare.GetMakeItemInfo(itemName);
            return recipe != null && recipe.Count > 0;
        }

        internal static bool HasEnoughMaterials(IPlayerActor playerActor, IList<MakeItem> recipe, out string missingText)
        {
            missingText = string.Empty;
            if (playerActor == null || recipe == null || recipe.Count == 0)
            {
                return false;
            }

            List<FoundryMaterialRequirement> requirements = BuildMaterialRequirements(recipe);
            if (requirements.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < requirements.Count; i++)
            {
                FoundryMaterialRequirement requirement = requirements[i];
                int availableCount = GetAvailableMaterialCount(playerActor, requirement);
                if (availableCount < requirement.Count)
                {
                    missingText = requirement.Name + " " + availableCount + "/" + requirement.Count;
                    return false;
                }
            }

            return true;
        }

        internal static bool ConsumeMaterials(IPlayerActor playerActor, IList<MakeItem> recipe)
        {
            return ConsumeMaterials(playerActor, recipe, false);
        }

        internal static bool ConsumeFailureMaterials(IPlayerActor playerActor, IList<MakeItem> recipe)
        {
            return ConsumeMaterials(playerActor, recipe, true);
        }

        internal static int GetResultCount(IList<MakeItem> recipe)
        {
            if (recipe == null || recipe.Count == 0 || recipe[0] == null)
            {
                return 1;
            }

            return Math.Max(1, recipe[0].ResultCount);
        }

        internal static int GetSuccessRate(IList<MakeItem> recipe)
        {
            if (recipe == null || recipe.Count == 0 || recipe[0] == null)
            {
                return 100;
            }

            return Math.Max(0, recipe[0].SuccessRate);
        }

        internal static bool RollSuccess(IList<MakeItem> recipe)
        {
            int successRate = GetSuccessRate(recipe);
            if (successRate == 100)
            {
                return true;
            }

            if (successRate <= 0)
            {
                return false;
            }

            if (successRate < 100)
            {
                return SystemShare.RandomNumber.Random(100) < successRate;
            }

            return SystemShare.RandomNumber.Random(successRate) == 0;
        }

        internal static bool HasEnoughBagSpaceForResult(IPlayerActor playerActor, IList<MakeItem> recipe, int resultCount)
        {
            if (playerActor == null)
            {
                return false;
            }

            int consumeItemCount = 0;
            List<FoundryMaterialRequirement> requirements = BuildMaterialRequirements(recipe);
            for (int i = 0; i < requirements.Count; i++)
            {
                if (requirements[i].Kind == FoundryMaterialKind.Item)
                {
                    consumeItemCount += requirements[i].Count;
                }
            }

            int occupiedAfterConsume = Math.Max(0, playerActor.ItemList.Count - consumeItemCount);
            return occupiedAfterConsume + Math.Max(1, resultCount) <= Grobal2.MaxBagItem;
        }

        private static bool ConsumeMaterials(IPlayerActor playerActor, IList<MakeItem> recipe, bool failDisappearOnly)
        {
            if (!failDisappearOnly && !HasEnoughMaterials(playerActor, recipe, out _))
            {
                return false;
            }

            List<FoundryMaterialRequirement> requirements = BuildMaterialRequirements(recipe, failDisappearOnly);
            for (int i = 0; i < requirements.Count; i++)
            {
                if (!ConsumeMaterial(playerActor, requirements[i]))
                {
                    return false;
                }
            }

            return true;
        }

        internal static bool HasBagItemMaterial(IList<MakeItem> recipe)
        {
            List<FoundryMaterialRequirement> requirements = BuildMaterialRequirements(recipe);
            for (int i = 0; i < requirements.Count; i++)
            {
                if (requirements[i].Kind == FoundryMaterialKind.Item)
                {
                    return true;
                }
            }

            return false;
        }

        internal static string BuildShowItemText(IList<MakeItem> recipe)
        {
            List<FoundryMaterialRequirement> requirements = BuildMaterialRequirements(recipe);
            if (requirements.Count == 0)
            {
                return string.Empty;
            }

            System.Text.StringBuilder builder = new System.Text.StringBuilder();
            for (int i = 0; i < requirements.Count; i++)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\\');
                }

                builder.Append(requirements[i].Name);
                builder.Append('*');
                builder.Append(requirements[i].Count);
            }

            return builder.ToString();
        }

        internal static void SetFoundryContext(IPlayerActor playerActor, string itemName)
        {
            itemName = itemName?.Trim() ?? string.Empty;
            SetDynamicString(playerActor, FoundryItemVarName, itemName);
            SetDynamicString(playerActor, ItemVarName, itemName);
        }

        internal static void PrepareShowItemContext(IPlayerActor playerActor, string itemName)
        {
            SetFoundryContext(playerActor, itemName);
            if (TryGetRecipe(itemName, out IList<MakeItem> recipe))
            {
                SetShowItemText(playerActor, BuildShowItemText(recipe));
                return;
            }

            SetShowItemText(playerActor, string.Empty);
        }

        internal static void SetShowItemText(IPlayerActor playerActor, string value)
        {
            SetDynamicString(playerActor, ShowItemVarName, value ?? string.Empty);
        }

        internal static string GetShowItemText(IPlayerActor playerActor)
        {
            return GetDynamicString(playerActor, ShowItemVarName);
        }

        internal static string GetFoundryItemName(IPlayerActor playerActor)
        {
            return GetDynamicString(playerActor, FoundryItemVarName);
        }

        internal static string ResolveFoundryArgument(IPlayerActor playerActor, string value)
        {
            if (TryGetFoundryTokenName(value, out string tokenName))
            {
                return GetDynamicString(playerActor, tokenName);
            }

            return value ?? string.Empty;
        }

        internal static bool TryResolveFoundryInlineToken(IPlayerActor playerActor, string value, out string resolvedValue)
        {
            resolvedValue = string.Empty;
            if (!TryGetFoundryTokenName(value, out string tokenName))
            {
                return false;
            }

            resolvedValue = GetDynamicString(playerActor, tokenName);
            return true;
        }

        private static List<FoundryMaterialRequirement> BuildMaterialRequirements(IList<MakeItem> recipe, bool failDisappearOnly = false)
        {
            List<FoundryMaterialRequirement> requirements = new List<FoundryMaterialRequirement>();
            Dictionary<string, int> indexMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (recipe == null)
            {
                return requirements;
            }

            for (int i = 0; i < recipe.Count; i++)
            {
                string materialName = recipe[i]?.ItemName?.Trim();
                int materialCount = recipe[i]?.ItemCount ?? 0;
                bool failDisappear = recipe[i]?.FailDisappear > 0;
                if (string.IsNullOrEmpty(materialName) || materialCount <= 0 || failDisappearOnly && !failDisappear)
                {
                    continue;
                }

                FoundryMaterialKind kind = GetMaterialKind(materialName);
                string displayName = GetDisplayMaterialName(materialName, kind);
                if (indexMap.TryGetValue(displayName, out int requirementIndex))
                {
                    long nextCount = (long)requirements[requirementIndex].Count + materialCount;
                    requirements[requirementIndex].Count = nextCount > int.MaxValue ? int.MaxValue : (int)nextCount;
                    continue;
                }

                indexMap[displayName] = requirements.Count;
                requirements.Add(new FoundryMaterialRequirement
                {
                    Name = displayName,
                    Count = materialCount,
                    Kind = kind
                });
            }

            return requirements;
        }

        private static int GetAvailableMaterialCount(IPlayerActor playerActor, FoundryMaterialRequirement requirement)
        {
            return requirement.Kind switch
            {
                FoundryMaterialKind.Gold => playerActor.Gold,
                FoundryMaterialKind.GameGold => playerActor.GameGold,
                FoundryMaterialKind.CreditPoint => playerActor.CreditPoint,
                FoundryMaterialKind.GamePoint => playerActor.GamePoint,
                _ => CountBagItems(playerActor, requirement.Name)
            };
        }

        private static bool ConsumeMaterial(IPlayerActor playerActor, FoundryMaterialRequirement requirement)
        {
            if (requirement.Count <= 0)
            {
                return true;
            }

            switch (requirement.Kind)
            {
                case FoundryMaterialKind.Gold:
                    if (!playerActor.DecGold(requirement.Count))
                    {
                        return false;
                    }
                    playerActor.GoldChanged();
                    return true;
                case FoundryMaterialKind.GameGold:
                    if (playerActor.GameGold < requirement.Count)
                    {
                        return false;
                    }
                    playerActor.GameGold -= requirement.Count;
                    playerActor.GameGoldChanged();
                    return true;
                case FoundryMaterialKind.CreditPoint:
                    if (playerActor.CreditPoint < requirement.Count)
                    {
                        return false;
                    }
                    playerActor.CreditPoint = (byte)(playerActor.CreditPoint - requirement.Count);
                    return true;
                case FoundryMaterialKind.GamePoint:
                    if (playerActor.GamePoint < requirement.Count)
                    {
                        return false;
                    }
                    playerActor.GamePoint -= requirement.Count;
                    playerActor.GameGoldChanged();
                    return true;
                default:
                    return ConsumeBagItems(playerActor, requirement.Name, requirement.Count);
            }
        }

        private static int CountBagItems(IPlayerActor playerActor, string itemName)
        {
            int itemCount = 0;
            for (int i = 0; i < playerActor.ItemList.Count; i++)
            {
                UserItem userItem = playerActor.ItemList[i];
                if (userItem == null || userItem.Index <= 0)
                {
                    continue;
                }

                string bagItemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
                if (string.Equals(bagItemName, itemName, StringComparison.OrdinalIgnoreCase))
                {
                    itemCount++;
                }
            }

            return itemCount;
        }

        private static bool ConsumeBagItems(IPlayerActor playerActor, string itemName, int count)
        {
            int remainCount = count;
            for (int i = playerActor.ItemList.Count - 1; i >= 0; i--)
            {
                if (remainCount <= 0)
                {
                    return true;
                }

                UserItem userItem = playerActor.ItemList[i];
                if (userItem == null || userItem.Index <= 0)
                {
                    continue;
                }

                string bagItemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
                if (!string.Equals(bagItemName, itemName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                playerActor.SendDelItems(userItem);
                playerActor.ItemList.RemoveAt(i);
                remainCount--;
            }

            return remainCount <= 0;
        }

        private static FoundryMaterialKind GetMaterialKind(string materialName)
        {
            if (MatchesMaterialName(materialName, Grobal2.StringGoldName, "金币", "Gold"))
            {
                return FoundryMaterialKind.Gold;
            }

            if (MatchesMaterialName(materialName, SystemShare.Config?.GameGoldName, "元宝", "GameGold"))
            {
                return FoundryMaterialKind.GameGold;
            }

            if (MatchesMaterialName(materialName, "声望", "声望点", "CreditPoint", "Fame"))
            {
                return FoundryMaterialKind.CreditPoint;
            }

            if (MatchesMaterialName(materialName, SystemShare.Config?.GamePointName, "游戏点", "能量点", "GamePoint"))
            {
                return FoundryMaterialKind.GamePoint;
            }

            return FoundryMaterialKind.Item;
        }

        private static string GetDisplayMaterialName(string materialName, FoundryMaterialKind kind)
        {
            return kind switch
            {
                FoundryMaterialKind.Gold => Grobal2.StringGoldName,
                FoundryMaterialKind.GameGold => string.IsNullOrWhiteSpace(SystemShare.Config?.GameGoldName) ? "元宝" : SystemShare.Config.GameGoldName,
                FoundryMaterialKind.CreditPoint => "声望",
                FoundryMaterialKind.GamePoint => string.IsNullOrWhiteSpace(SystemShare.Config?.GamePointName) ? "游戏点" : SystemShare.Config.GamePointName,
                _ => materialName
            };
        }

        private static bool MatchesMaterialName(string materialName, params string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(names[i]) && string.Equals(materialName, names[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryGetFoundryTokenName(string value, out string tokenName)
        {
            tokenName = string.Empty;
            string token = value?.Trim();
            if (string.IsNullOrEmpty(token))
            {
                return false;
            }

            if (token.Length > 2 && token[0] == '<' && token[^1] == '>')
            {
                token = token[1..^1].Trim();
            }

            if (string.Equals(token, "%FoundryItem", StringComparison.OrdinalIgnoreCase))
            {
                tokenName = FoundryItemVarName;
                return true;
            }

            if (string.Equals(token, "%Item", StringComparison.OrdinalIgnoreCase))
            {
                tokenName = ItemVarName;
                return true;
            }

            return false;
        }

        private static void SetDynamicString(IPlayerActor playerActor, string name, string value)
        {
            if (playerActor == null || string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            if (playerActor.DynamicVarMap == null)
            {
                playerActor.DynamicVarMap = new Dictionary<string, DynamicVar>(StringComparer.OrdinalIgnoreCase);
            }

            if (!playerActor.DynamicVarMap.TryGetValue(name, out DynamicVar dynamicVar) || dynamicVar == null)
            {
                dynamicVar = new DynamicVar { Name = name };
                playerActor.DynamicVarMap[name] = dynamicVar;
            }

            dynamicVar.Name = name;
            dynamicVar.VarType = VarType.String;
            dynamicVar.String = value ?? string.Empty;
            dynamicVar.Internet = 0;
        }

        private static string GetDynamicString(IPlayerActor playerActor, string name)
        {
            if (playerActor?.DynamicVarMap == null || string.IsNullOrWhiteSpace(name)
                || !playerActor.DynamicVarMap.TryGetValue(name, out DynamicVar dynamicVar) || dynamicVar == null)
            {
                return string.Empty;
            }

            return dynamicVar.VarType == VarType.Integer
                ? dynamicVar.Internet.ToString()
                : dynamicVar.String ?? string.Empty;
        }
    }
}
