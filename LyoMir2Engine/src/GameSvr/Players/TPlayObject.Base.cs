using System.Collections;
using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        public const int ScriptHumNewValueCount = TUserItem.ScriptNewItemValueCount;
        public const int ScriptHumGroupItemRateCount = 20;
        public const int ScriptTemporaryHumAbilityCount = PlayerScriptCommandState.PermanentHumAbilityCount;
        public const int ScriptTemporaryHumAbilityPercentageCount = PlayerScriptCommandState.PermanentHumAbilityCount;
        public const int ScriptDlgBoxItemCount = 32;
        public const int GlobalMessageFilterTypeCount = 8;
        public const int ScriptMouseMapXIndex = 998;
        public const int ScriptMouseMapYIndex = 999;
        public ClientPacket m_DefMsg;
        public string m_sOldSayMsg = string.Empty;
        public int m_nSayMsgCount = 0;
        public int m_dwSayMsgTick = 0;
        public bool m_boDisableSayMsg = false;
        public int m_dwDisableSayMsgTick = 0;
        public int m_dwCheckDupObjTick = 0;
        public int dwTick578 = 0;
        public int dwTick57C = 0;
        public bool m_boInSafeArea = false;
        /// <summary>
        /// 登录帐号名
        /// </summary>
        public string m_sUserID;
        /// <summary>
        /// 人物IP地址
        /// </summary>
        public string m_sIPaddr = string.Empty;
        public string m_sIPLocal = string.Empty;
        public int m_nSocket = 0;
        /// <summary>
        /// 人物连接到游戏网关SOCKETID
        /// </summary>
        public ushort m_nGSocketIdx = 0;
        /// <summary>
        /// 人物所在网关号
        /// </summary>
        public int m_nGateIdx = 0;
        public int m_nSoftVersionDate = 0;
        /// <summary>
        /// 登录时间
        /// </summary>
        public DateTime m_dLogonTime;
        /// <summary>
        /// 战领沙城时间
        /// </summary>
        public int m_dwLogonTick = 0;
        /// <summary>
        /// 是否进入游戏完成
        /// </summary>
        public bool m_boReadyRun = false;
        /// <summary>
        /// 当前会话ID
        /// </summary>
        public int m_nSessionID = 0;
        /// <summary>
        /// 人物当前模式(测试/付费模式)
        /// </summary>
        public int m_nPayMent = 0;
        public int m_nPayMode = 0;
        public TUserItem m_StdModeFunItem = null;
        /// <summary>
        /// 全局会话信息
        /// </summary>
        public TSessInfo m_SessInfo = null;
        public int m_dwLoadTick = 0;
        /// <summary>
        /// 人物当前所在服务器序号
        /// </summary>
        public int m_nServerIndex = 0;
        public bool m_boEmergencyClose = false;
        /// <summary>
        /// 掉线标志
        /// </summary>
        public bool m_boSoftClose = false;
        /// <summary>
        /// 断线标志(@kick 命令)
        /// </summary>
        public bool m_boKickFlag = false;
        /// <summary>
        /// 是否重连
        /// </summary>
        public bool m_boReconnection = false;
        public bool m_boRcdSaved = false;
        public bool m_boSwitchData = false;
        public bool m_boSwitchDataOK = false;
        public string m_sSwitchDataTempFile = string.Empty;
        public int m_nWriteChgDataErrCount = 0;
        public string m_sSwitchMapName = string.Empty;
        public short m_nSwitchMapX = 0;
        public short m_nSwitchMapY = 0;
        public bool m_boSwitchDataSended = false;
        public int m_dwChgDataWritedTick = 0;
        /// <summary>
        /// 攻击间隔
        /// </summary>
        public int m_dwHitIntervalTime = 0;
        /// <summary>
        /// 魔法间隔
        /// </summary>
        public int m_dwMagicHitIntervalTime = 0;
        /// <summary>
        /// 走路间隔
        /// </summary>
        public int m_dwRunIntervalTime = 0;
        /// <summary>
        /// 走路间隔
        /// </summary>
        public int m_dwWalkIntervalTime = 0;
        /// <summary>
        /// 换方向间隔
        /// </summary>
        public int m_dwTurnIntervalTime = 0;
        /// <summary>
        /// 组合操作间隔
        /// </summary>
        public int m_dwActionIntervalTime = 0;
        /// <summary>
        /// 移动刺杀间隔
        /// </summary>
        public int m_dwRunLongHitIntervalTime = 0;
        /// <summary>
        /// 跑位攻击间隔
        /// </summary>        
        public int m_dwRunHitIntervalTime = 0;
        /// <summary>
        /// 走位攻击间隔
        /// </summary>        
        public int m_dwWalkHitIntervalTime = 0;
        /// <summary>
        /// 跑位魔法间隔
        /// </summary>        
        public int m_dwRunMagicIntervalTime = 0;
        /// <summary>
        /// 魔法攻击时间
        /// </summary>        
        public int m_dwMagicAttackTick = 0;
        /// <summary>
        /// 魔法攻击间隔时间
        /// </summary>
        public int m_dwMagicAttackInterval = 0;
        /// <summary>
        /// 攻击时间
        /// </summary>
        public int m_dwAttackTick = 0;
        /// <summary>
        /// 人物跑动时间
        /// </summary>
        public int m_dwMoveTick = 0;
        /// <summary>
        /// 人物攻击计数
        /// </summary>
        public int m_dwAttackCount = 0;
        /// <summary>
        /// 人物攻击计数
        /// </summary>
        public int m_dwAttackCountA = 0;
        /// <summary>
        /// 魔法攻击计数
        /// </summary>
        public int m_dwMagicAttackCount = 0;
        public bool m_boScriptForcedAttackModeActive = false;
        public bool m_boScriptForcedAttackModeApplied = false;
        public byte m_btScriptForcedAttackMode = 0;
        public byte m_btScriptForcedAttackModeRestore = 0;
        public int m_dwScriptForcedAttackModeExpireTick = 0;
        public string m_sScriptForcedAttackModeMapName = string.Empty;
        public bool m_boScriptNoSwitchAttackMode = false;
        public int m_nScriptAttackModeChangeTriggerDepth = 0;
        public int m_nScriptMoveTriggerDepth = 0;
        public int m_nScriptRevivalTriggerDepth = 0;
        public int m_nScriptLevelUpTriggerDepth = 0;
        public int m_nScriptRenewLevelTriggerDepth = 0;
        public int m_nScriptHeroLoginTriggerDepth = 0;
        public bool m_boScriptExitTriggered = false;
        public int m_nScriptExitTriggerDepth = 0;
        public int m_nScriptPlayDieTriggerDepth = 0;
        public int m_nScriptAddBagItemTriggerDepth = 0;
        public int m_nScriptGoldChangeTriggerDepth = 0;
        public int m_nScriptDropItemTriggerDepth = 0;
        public int m_nScriptCombatModeTriggerDepth = 0;
        public int m_nScriptUsePluginTriggerDepth = 0;
        public int m_nScriptHelpTriggerDepth = 0;
        public int m_nScriptContinueMagicFinishedTriggerDepth = 0;
        public int m_nScriptMapEnterTriggerDepth = 0;
        public int m_nScriptGroupTriggerDepth = 0;
        public int m_nScriptTakeOnItemTriggerDepth = 0;
        public int m_nScriptTakeOffItemTriggerDepth = 0;
        public int m_nScriptUnMasterTriggerDepth = 0;
        public int m_nScriptKillPlayTriggerDepth = 0;
        public int m_nScriptSlaveDieTriggerDepth = 0;
        public int m_nScriptRecalcAbilityTriggerDepth = 0;
        public int m_nScriptBuyShopItemTriggerDepth = 0;
        public int m_nScriptGiveShopItemTriggerDepth = 0;
        public int m_nScriptMagicFuncTriggerDepth = 0;
        public bool m_boScriptCombatModeActive = false;
        public bool m_boScriptTempDbMode = false;
        public bool m_boScriptSpaceMotaebo = false;
        public int m_dwScriptSpaceMotaeboExpireTick = 0;
        public int m_nScriptRebornCount = 0;
        public int m_nScriptRebornTriggerCount = 0;
        public int m_dwScriptRebornExpireTick = 0;
        /// <summary>
        /// 人物跑计数
        /// </summary>
        public int m_dwMoveCount = 0;
        /// <summary>
        /// 人物跑计数
        /// </summary>
        public int m_dwMoveCountA = 0;
        /// <summary>
        /// 超速计数
        /// </summary>
        public int m_nOverSpeedCount = 0;
        public bool m_boDieInFight3Zone = false;
        public string m_sGotoNpcLabel = string.Empty;
        public byte m_btQueryValueNpcType = 0;
        public byte m_btQueryValueType = 0;
        public byte m_btQueryValueLabel = 0;
        public bool m_boQueryValueFilterWords = false;
        public bool m_boTakeDlgItem = false;
        public int m_nDlgItemMakeIndex = 0;
        public TUserItem m_DlgUserItem = null;
        public bool m_boDlgItemDetached = false;
        public TUserItem[] m_DlgBoxItems = new TUserItem[ScriptDlgBoxItemCount];
        public bool m_boOpenItemBoxExMode = false;
        public bool m_boOpenItemBoxExTakeItem = false;
        public bool m_boItemIntoBoxScriptContext = false;
        public bool m_boAddBagItemScriptContext = false;
        public string m_sScriptAddBagItemName = string.Empty;
        public int m_nScriptAddBagItemMakeIndex = 0;
        public int m_nScriptAddBagItemSlot = -1;
        public int m_nCurrItemMakeIndex = 0;
        public int m_nLastPickupItemMakeIndex = 0;
        public int m_nLastGiveItemMakeIndex = 0;
        public bool m_boPickupItemScriptContext = false;
        public bool m_boForcePickItemRequested = false;
        public MapItem m_ScriptPickupMapItem = null;
        public bool m_boHeroPickupItemScriptContext = false;
        public TPlayObject m_ScriptHeroPickupActor = null;
        public MapItem m_ScriptHeroPickupMapItem = null;
        public TUserItem m_ScriptHeroPickupUserItem = null;
        public int m_nScriptHeroPickupItemTriggerDepth = 0;
        public bool m_boTakeOnItemScriptContext = false;
        public bool m_boScriptStopTakeOn = false;
        public string m_sScriptTakeOnItemName = string.Empty;
        public int m_nScriptTakeOnItemMakeIndex = 0;
        public int m_nScriptTakeOnItemSlot = -1;
        public bool m_boQueryUserStateScriptContext = false;
        public bool m_boScriptStopQueryUserState = false;
        public string m_sScriptQueryUserStateName = string.Empty;
        public string m_sScriptQueryUserStateViewerName = string.Empty;
        public bool m_boTakeOffItemScriptContext = false;
        public bool m_boScriptStopTakeOff = false;
        public string m_sScriptTakeOffItemName = string.Empty;
        public int m_nScriptTakeOffItemMakeIndex = 0;
        public int m_nScriptTakeOffItemSlot = -1;
        public bool m_boDealTryScriptContext = false;
        public bool m_boScriptStopDealTry = false;
        public string m_sScriptDealTryTargetName = string.Empty;
        public bool m_boUseBeadScriptContext = false;
        public bool m_boScriptStopUseBead = false;
        public string m_sScriptUseBeadItemName = string.Empty;
        public int m_nScriptUseBeadItemMakeIndex = 0;
        public bool m_boDropItemScriptContext = false;
        public bool m_boScriptStopDropItem = false;
        public string m_sScriptDropItemName = string.Empty;
        public int m_nScriptDropItemMakeIndex = 0;
        public int m_nScriptDropItemSlot = -1;
        public bool m_boUserShopItemScriptContext = false;
        public bool m_boUserShopItemCanStopShop = false;
        public bool m_boUserShopItemCanStopBuy = false;
        public bool m_boUserShopItemCanSetSettled = false;
        public bool m_boScriptStopShopItem = false;
        public bool m_boScriptStopBuyUserItem = false;
        public bool m_boScriptUserItemSettled = false;
        public TUserItem m_ScriptUserShopItem = null;
        public string m_sScriptUserShopName = string.Empty;
        public string m_sScriptUserShopCurUserName = string.Empty;
        public string m_sScriptUserShopMoneyType = string.Empty;
        public int m_nScriptUserShopMoneyTypeValue = 0;
        public int m_nScriptUserShopPrices = 0;
        public int m_nScriptUserShopOverlapCount = 0;
        public bool m_boStorageItemScriptContext = false;
        public bool m_boScriptStopStorageItem = false;
        public TUserItem m_ScriptStorageItem = null;
        public string m_sScriptStorageItemName = string.Empty;
        public int m_nScriptStorageItemMakeIndex = 0;
        public int m_nScriptStorageItemSlot = -1;
        public int m_nScriptStorageItemTriggerDepth = 0;
        public bool m_boWeaponBrokenScriptContext = false;
        public bool m_boScriptStopWeaponBroken = false;
        public TUserItem m_ScriptWeaponBrokenItem = null;
        public string m_sScriptWeaponBrokenItemName = string.Empty;
        public int m_nScriptWeaponBrokenItemMakeIndex = 0;
        public int m_nScriptWeaponBrokenItemSlot = -1;
        public int m_nScriptWeaponBrokenTriggerDepth = 0;
        public bool m_boItemDamageScriptContext = false;
        public TUserItem m_ScriptItemDamageItem = null;
        public string m_sScriptItemDamageItemName = string.Empty;
        public int m_nScriptItemDamageItemMakeIndex = 0;
        public int m_nScriptItemDamageItemSlot = -1;
        public int m_nScriptItemDamageTriggerDepth = 0;
        public bool m_boUpgradeItemScriptContext = false;
        public TUserItem m_ScriptUpgradeItem = null;
        public string m_sScriptUpgradeItemName = string.Empty;
        public int m_nScriptUpgradeItemMakeIndex = 0;
        public int m_nScriptUpgradeItemSlot = -1;
        public int m_nScriptUpgradeItemTriggerDepth = 0;
        public bool m_boWeaponCurseScriptContext = false;
        public bool m_boScriptStopWeaponCurse = false;
        public TUserItem m_ScriptWeaponCurseItem = null;
        public string m_sScriptWeaponCurseItemName = string.Empty;
        public int m_nScriptWeaponCurseItemMakeIndex = 0;
        public int m_nScriptWeaponCurseItemSlot = -1;
        public int m_nScriptWeaponCurseTriggerDepth = 0;
        public bool m_boMyShopScriptContext = false;
        public bool m_boMyShopCanForbid = false;
        public bool m_boScriptForbidMyShop = false;
        public int m_nScriptMyShopTriggerDepth = 0;
        public string m_sMyShopName = string.Empty;
        public string m_sScriptMyShopName = string.Empty;
        public bool m_boTeleportScriptContext = false;
        public bool m_boScriptStopTeleport = false;
        public int m_nScriptTeleportTriggerDepth = 0;
        public bool m_boExitGuildScriptContext = false;
        public bool m_boScriptStopExitGuild = false;
        public string m_sScriptExitGuildMemberName = string.Empty;
        public bool m_boJoinGuildScriptContext = false;
        public bool m_boScriptStopJoinGuild = false;
        public string m_sScriptJoinGuildMemberName = string.Empty;
        public int m_nScriptJoinGuildTriggerDepth = 0;
        public int m_nScriptCreateGuildTriggerDepth = 0;
        public bool m_boGoldChangeScriptContext = false;
        public int m_nScriptOldMoney = 0;
        public int m_nScriptNewMoney = 0;
        public bool m_boExpiredItemScriptContext = false;
        public string m_sScriptExpiredItemName = string.Empty;
        public int m_nScriptExpiredItemMakeIndex = 0;
        public int m_nScriptExpiredItemSlot = -1;
        public int m_dwScriptExpiredItemCheckTick = 0;
        public bool m_boRegMonScriptContext = false;
        public string m_sRegMonMapName = string.Empty;
        public string m_sRegMonMapDesc = string.Empty;
        public string m_sRegMonName = string.Empty;
        public int m_nRegMonX = 0;
        public int m_nRegMonY = 0;
        public bool m_boScriptAutoPickItemEnabled = false;
        public int m_dwScriptAutoPickItemExpireTick = 0;
        public int m_dwScriptAutoPickItemNextTick = 0;
        public int m_nScriptAutoPickItemRange = 0;
        public bool m_boScriptAutoPickItemPickAll = false;
        public bool m_boScriptAutoPickItemPickHumanDrop = false;
        public bool m_boScriptAutoPickItemPickHumanDeathDrop = false;
        public int m_nScriptAutoPickItemFloorDelaySeconds = 0;
        public bool m_boScriptAutoPickItemToMasterBag = false;
        public bool m_boScriptAutoUsePickItemEnabled = false;
        public string m_sScriptCustomCommandName = string.Empty;
        public string m_sScriptCustomCommandParams = string.Empty;
        public string[] m_ScriptCustomCommandParamValues = Array.Empty<string>();
        public string m_sItemEventKey = string.Empty;
        public string m_sItemEventName = string.Empty;
        public string m_sItemEventType = string.Empty;
        public string m_sItemEventLabel = string.Empty;
        public string m_sItemEventMapName = string.Empty;
        public string m_sItemEventNpcName = string.Empty;
        public string m_sItemEventSource = string.Empty;
        public int m_nItemEventMakeIndex = 0;
        public string m_sFoundryItemName = string.Empty;
        public string m_sFoundryShowItemText = string.Empty;
        public int m_nDelayCall = 0;
        public int m_dwDelayCallTick = 0;
        public bool m_boDelayCall = false;
        public int m_DelayCallNPC = 0;
        public string m_sDelayCallLabel = string.Empty;
        public TScript m_Script = null;
        public TBaseObject m_NPC = null;
        /// <summary>
        /// 玩家的变量P
        /// </summary>
        public int[] m_nVal;
        /// <summary>
        /// 玩家的变量M
        /// </summary>
        public int[] m_nMval;
        /// <summary>
        /// 玩家的变量D
        /// </summary>
        public int[] m_DyVal;
        /// <summary>
        /// 玩家的变量
        /// </summary>
        public string[] m_nSval;
        /// <summary>
        /// 人物变量  N
        /// </summary>
        public int[] m_nInteger;
        /// <summary>
        /// 人物变量  S
        /// </summary>
        public string[] m_sString;
        /// <summary>
        /// 服务器变量 W 0-20 个人服务器数值变量，不可保存，不可操作
        /// </summary>
        public string[] m_ServerStrVal;
        /// <summary>
        /// E 0-20 个人服务器字符串变量，不可保存，不可操作
        /// </summary>
        public int[] m_ServerIntVal;
        public string m_sPlayDiceLabel = string.Empty;
        public bool m_boTimeRecall = false;
        public int m_dwTimeRecallTick = 0;
        public string m_sMoveMap = string.Empty;
        public short m_nMoveX = 0;
        public short m_nMoveY = 0;
        public bool m_boSignMap = false;
        public string m_sSignMap = string.Empty;
        public short m_nSignMapX = 0;
        public short m_nSignMapY = 0;
        public string m_sNpcMoveMap = string.Empty;
        public short m_nNpcMoveX = 0;
        public short m_nNpcMoveY = 0;
        /// <summary>
        /// 保存人物数据时间间隔
        /// </summary>
        public int m_dwSaveRcdTick = 0;
        public byte m_btBright = 0;
        public bool m_boNewHuman = false;
        public bool m_boSendNotice = false;
        public int m_dwWaitLoginNoticeOKTick = 0;
        public bool m_boLoginNoticeOK = false;
        public bool bo6AB = false;
        /// <summary>
        /// 帐号过期
        /// </summary>
        public bool m_boExpire = false;
        public int m_dwShowLineNoticeTick = 0;
        public int m_nShowLineNoticeIdx = 0;
        public int m_nSoftVersionDateEx = 0;
        public DateTime m_dLastDailyHookDate = DateTime.MinValue;
        /// <summary>
        /// 可点击脚本标签字典
        /// </summary>
        private readonly Hashtable m_CanJmpScriptLableList = null;
        public int m_nScriptGotoCount = 0;
        public int m_nScriptLoopGotoDepth = 0;
        public bool m_boScriptEndLoopRequested = false;
        public string m_sScriptCurrLable = string.Empty;
        // 用于处理 @back 脚本命令
        public string m_sScriptGoBackLable = string.Empty;
        // 用于处理 @back 脚本命令
        public int m_dwTurnTick = 0;
        public int m_wOldIdent = 0;
        public byte m_btOldDir = 0;
        /// <summary>
        /// 第一个操作
        /// </summary>
        public bool m_boFirstAction = false;
        /// <summary>
        /// 二次操作之间间隔时间
        /// </summary>        
        public int m_dwActionTick = 0;
        /// <summary>
        /// 配偶名称
        /// </summary>
        public string m_sDearName;
        public TPlayObject m_DearHuman = null;
        /// <summary>
        /// 是否允许夫妻传送
        /// </summary>
        public bool m_boCanDearRecall = false;
        public bool m_boCanMasterRecall = false;
        /// <summary>
        /// 夫妻传送时间
        /// </summary>
        public int m_dwDearRecallTick = 0;
        public int m_dwMasterRecallTick = 0;
        /// <summary>
        /// 师徒名称
        /// </summary>
        public string m_sMasterName;
        public TPlayObject m_MasterHuman = null;
        public IList<TPlayObject> m_MasterList = null;
        public bool m_boMaster = false;
        /// <summary>
        /// 声望点
        /// </summary>
        public byte m_btCreditPoint = 0;
        /// <summary>
        /// 离婚次数
        /// </summary>        
        public byte m_btMarryCount = 0;
        /// <summary>
        /// 转生等级
        /// </summary>
        public byte m_btReLevel = 0;
        public byte m_btReColorIdx = 0;
        public int m_dwReColorTick = 0;
        /// <summary>
        /// 杀怪经验倍数
        /// </summary>
        public int m_nKillMonExpMultiple = 0;
        public string LastKillMonName = string.Empty;
        public int LastKillMonX = 0;
        public int LastKillMonY = 0;
        public string LastKillSlaveName = string.Empty;
        /// <summary>
        /// 处理消息循环时间控制
        /// </summary>        
        public int m_dwGetMsgTick = 0;
        public bool m_boSetStoragePwd = false;
        public bool m_boReConfigPwd = false;
        public bool m_boCheckOldPwd = false;
        public bool m_boUnLockPwd = false;
        public bool m_boUnLockStoragePwd = false;
        public bool m_boPasswordLocked = false;
        // 锁密码
        public byte m_btPwdFailCount = 0;
        /// <summary>
        /// 是否启用锁登录功能
        /// </summary>
        public bool m_boLockLogon = false;
        /// <summary>
        /// 是否打开登录锁
        /// </summary>        
        public bool m_boLockLogoned = false;
        public string m_sTempPwd;
        public string m_sStoragePwd;
        public TBaseObject m_PoseBaseObject = null;
        public bool m_boStartMarry = false;
        public bool m_boStartMaster = false;
        public bool m_boStartUnMarry = false;
        public bool m_boStartUnMaster = false;
        /// <summary>
        /// 禁止发方字(发的文字只能自己看到)
        /// </summary>
        public bool m_boFilterSendMsg = false;
        public int m_nGlobalMessageFilterMask = 0;
        /// <summary>
        /// 杀怪经验倍数(此数除以 100 为真正倍数)
        /// </summary>
        public int m_nKillMonExpRate = 0;
        /// <summary>
        /// 杀怪爆率倍数(此数除以 100 为真正倍数)
        /// </summary>
        public int m_nKillMonBurstRate = 0;
        public int m_nShopItemPriceRate = 0;
        /// <summary>
        /// 人物攻击力倍数(此数除以 100 为真正倍数)
        /// </summary>
        public int m_nPowerRate = 0;
        public int m_nAttackMonPowerRate = 0;
        public int m_dwKillMonExpRateTime = 0;
        public int m_dwKillMonBurstRateTime = 0;
        public bool m_boScriptHighLevelKillMonFixExp = false;
        public int m_dwScriptHighLevelKillMonFixExpTime = 0;
        public int m_dwPowerRateTime = 0;
        public int m_dwAttackMonPowerRateTime = 0;
        public int m_dwRateTick = 0;
        public int m_nScriptCurrentSkillPowerMagicId = 0;
        /// <summary>
        /// 是否允许使用物品
        /// </summary>
        public bool m_boCanUseItem = false;
        public bool m_boCanDeal = false;
        public bool m_boCanDrop = false;
        public bool m_boCanGetBackItem = false;
        public bool m_boCanWalk = false;
        public bool m_boCanRun = false;
        public bool m_boCanHit = false;
        public bool m_boCanSpell = false;
        public int m_dwChangeModeExSuperManTick;
        public bool m_boChangeModeExSuperManRestore;
        public int m_dwChangeModeExHideTick;
        public bool m_boChangeModeExHideModeRestore;
        public bool m_boChangeModeExTransparentRestore;
        public bool m_boChangeModeExHideTransparent;
        public ushort m_wChangeModeExTransparentTimeRestore;
        public int m_dwChangeModeExNoAttackTick;
        public int m_dwChangeModeExLockTick;
        public bool m_boChangeModeExCanWalkRestore;
        public bool m_boChangeModeExCanRunRestore;
        public bool m_boChangeModeExCanHitRestore;
        public bool m_boChangeModeExCanSpellRestore;
        public bool m_boScriptChangeApprActive;
        public ushort m_wScriptChangeAppr;
        public int m_dwScriptChangeApprTick;
        public bool m_boScriptThroughHum;
        public int m_nScriptThroughHumMode;
        public int m_dwScriptThroughHumExpireTick;
        public bool m_boScriptHumanFeatureOverrideActive;
        public byte m_btScriptHumanDressShape;
        public byte m_btScriptHumanWeaponShape;
        public byte m_btScriptSlaveDamageContext;
        public TPlayObject m_ScriptSlaveDamageHero;
        public TBaseObject m_ScriptSlaveDamageSlave;
        public TBaseObject m_ScriptSlaveDamageTarget;
        public int m_nScriptSlaveDamageValue;
        public int m_nHeroLoyalPoint;
        public bool m_boCanSendMsg = false;
        public int m_nMemberType = 0;
        // 会员类型
        public int m_nMemberLevel = 0;
        // 会员等级
        public bool m_boSendMsgFlag = false;
        // 发祝福语标志
        public bool m_boChangeItemNameFlag = false;
        /// <summary>
        /// 游戏币
        /// </summary>
        public int m_nGameGold = 0;
        public int m_dwGameShopActionTick = 0;
        /// <summary>
        /// 是否自动减游戏币
        /// </summary>
        public bool m_boDecGameGold = false;
        public int m_dwDecGameGoldTime = 0;
        public int m_dwDecGameGoldTick = 0;
        public int m_nDecGameGold = 0;
        // 一次减点数
        public bool m_boIncGameGold = false;
        // 是否自动加游戏币
        public int m_dwIncGameGoldTime = 0;
        public int m_dwIncGameGoldTick = 0;
        public int m_nIncGameGold = 0;
        // 一次减点数
        public int m_nGamePoint = 0;
        // 游戏点数
        public int m_dwIncGamePointTick = 0;
        public int m_nPayMentPoint = 0;
        public int m_dwPayMentPointTick = 0;
        public int m_dwDecHPTick = 0;
        public int m_dwIncHPTick = 0;
        public TPlayObject m_GetWhisperHuman = null;
        public int m_dwClearObjTick = 0;
        public short m_wContribution = 0;
        // 贡献度
        public string m_sRankLevelName = string.Empty;
        // 显示名称格式串
        public bool m_boFilterAction = false;
        public bool m_boClientFlag = false;
        public byte m_nStep = 0;
        private int m_nReferenceRunWarmupStepCount = 0;
        private int m_dwReferenceRunWarmupTick = 0;
        public int m_nClientFlagMode = 0;
        public int m_nClientWidth = 0;
        public int m_nClientHeight = 0;
        public int m_dwAutoGetExpTick = 0;
        public int m_nAutoGetExpTime = 0;
        public int m_nAutoGetExpPoint = 0;
        public bool m_boAutoGetExpToBead = false;
        public int m_nAutoGetExpBeadRemainder = 0;
        public int m_nLastGetExp = 0;
        public int m_nScriptGetExpTriggerDepth = 0;
        public int m_nLastScriptLearnMagicId = 0;
        public int m_nScriptLearnMagicTriggerDepth = 0;
        public int m_nLastScriptGold = 0;
        public int m_nLastScriptGameGold = 0;
        public int m_nLastScriptGamePoint = 0;
        public bool m_boScriptGoldChangeSnapshotInitialized = false;
        public int m_nCurrUseMagicId = 0;
        public string m_sScatterItemName = string.Empty;
        public string m_sScatterItemOwnerName = string.Empty;
        public string m_sScatterItemMapName = string.Empty;
        public string m_sScatterItemMapDesc = string.Empty;
        public int m_nScatterItemX = 0;
        public int m_nScatterItemY = 0;
        public bool m_boScriptThrowItemFromPending = false;
        public int m_nScriptThrowItemSourceType = -1;
        public string m_sScriptThrowItemSourceMapNo = string.Empty;
        public string m_sScriptThrowItemSourceMonsterName = string.Empty;
        public string m_sScriptThrowItemSourceKillerName = string.Empty;
        public string m_sScriptThrowItemSourceDate = string.Empty;
        public string m_sScriptThrowItemSourceTime = string.Empty;
        public Envirnoment m_AutoGetExpEnvir = null;
        public bool m_boAutoGetExpInSafeZone = false;
        public Dictionary<string, TDynamicVar> m_DynamicVarList = null;
        public bool m_boGroupCreateFail;
        public string m_sLastScriptBookName = string.Empty;
        public string m_sLastScriptBoxName = string.Empty;
        public string m_sLastScriptClientDialogCommand = string.Empty;
        public string m_sLastScriptClientDialogPayload = string.Empty;
        public int m_nLastScriptHumDialogPage = -1;
        public int m_nLastScriptHeroDialogPage = -1;
        public bool m_boScriptBigDialogBoxOpen;
        public string m_sScriptBigDialogBoxName = string.Empty;
        public int m_nScriptBigDialogBoxFaceId = -1;
        public int[] m_ScriptTemporaryHumAbilityValues;
        public int[] m_ScriptTemporaryHumAbilityTimes;
        public int[] m_ScriptTemporaryHumAbilityPercentValues;
        public int[] m_ScriptTemporaryHumAbilityPercentTimes;
        public int[] m_ScriptTemporaryHumAbilityPercentageValues;
        public int[] m_ScriptTemporaryHumAbilityPercentageTimes;
        public int m_nScriptAbilityUpdateLockCount;
        public bool m_boScriptAbilityUpdatePending;
        public int[] m_ScriptHumNewValueValues;
        public int[] m_ScriptHumNewValueTimes;
        public int[] m_ScriptHumGroupItemRateValues;
        public int[] m_ScriptHumGroupItemRateTimes;
        public HashSet<int> m_ScriptGroupItemActiveIds;
        public int m_nScriptGroupItemTriggerDepth;
        public Dictionary<string, List<string>> m_ScriptListVars;
        public Dictionary<string, Dictionary<string, string>> m_ScriptDictVars;
        public Dictionary<string, int> m_ScriptFengHaoRemainingMinutes;
        public bool m_boScriptUpgradeFail;
        public int m_nAddMaxBagWeight;
        public short m_dwClientTick = 0;
        /// <summary>
        /// 进入速度测试模式
        /// </summary>
        public bool m_boTestSpeedMode = false;
        public int m_dwDelayTime = 0;
        public string m_sRandomNo = string.Empty;
        public bool m_boVerifyCodePending = false;
        public bool m_boVerifyCodePassed = false;
        public string m_sVerifyCodeLabel = string.Empty;
        public int m_nVerifyCodeNpcObjectId = 0;
        public int m_dwQueryBagItemsTick = 0;
        public int m_dwQueryMyMagicTick = 0;
        public bool m_boTimeGoto;
        public int m_dwTimeGotoTick;
        public string m_sTimeGotoLable;
        public TBaseObject m_TimeGotoNPC;
        public bool m_boTimeGotoClearOnMapChange;
        public string m_sTimeGotoMapName;
        /// <summary>
        /// 个人定时器
        /// </summary>
        public const int AutoTimerSlotCount = 256;
        /// <summary>
        /// 毫秒级个人定时器
        /// </summary>
        public const int AutoTimerExSlotCount = 10;
        /// <summary>
        /// 个人定时器执行剩余次数，0 表示无限次
        /// </summary>
        public int[] AutoTimerRunCount;
        /// <summary>
        /// 个人定时器
        /// </summary>
        public int[] AutoTimerTick;
        /// <summary>
        /// 个人定时器 时间间隔
        /// </summary>
        public int[] AutoTimerStatus;
        /// <summary>
        /// 毫秒级个人定时器执行剩余次数，0 表示无限次
        /// </summary>
        public int[] AutoTimerExRunCount;
        /// <summary>
        /// 毫秒级个人定时器
        /// </summary>
        public int[] AutoTimerExTick;
        /// <summary>
        /// 毫秒级个人定时器 时间间隔
        /// </summary>
        public int[] AutoTimerExStatus;
        /// <summary>
        /// 包裹刷新时间
        /// </summary>
        public int m_dwClickNpcTime = 0;
        /// <summary>
        /// 是否开通元宝交易服务
        /// </summary>
        public bool bo_YBDEAL;
        /// <summary>
        /// 确认元宝寄售标志
        /// </summary>
        public bool m_boSellOffOK = false;
        /// <summary>
        /// 元宝寄售物品列表
        /// </summary>
        private IList<TUserItem> m_SellOffItemList = null;
        private Dictionary<int, (int Price, byte MoneyType)> m_HeroM2ShopItemPrices = null;
        /// <summary>
        /// 受限英雄快照，仅承载当前 C# 迁移阶段的服务端召回/封印持久化数据。
        /// </summary>
        public IList<TLimitedHeroData> m_LimitedHeroSnapshots = null;
        public bool m_boLimitedHeroGuardPointActive = false;
        public short m_nLimitedHeroGuardX = 0;
        public short m_nLimitedHeroGuardY = 0;
        public int m_nLimitedHeroAiMoveCount = 0;
        public int m_nLimitedHeroAiAttackCount = 0;
        public int m_nLimitedHeroAiLastTargetId = 0;
        public int m_nLimitedHeroAiLastDamage = 0;
        public int m_nLimitedHeroAiSpellCount = 0;
        public int m_nLimitedHeroAiLastSpellId = 0;
        public int m_nLimitedHeroAiLastSpellTargetId = 0;
        public int m_nLimitedHeroAiLastSpellMpCost = 0;
        public int m_dwLimitedHeroAiSpellTick = 0;

        public void UpdateScriptMouseMapPosition(int mapX, int mapY)
        {
            if (m_nInteger == null || m_nInteger.Length <= ScriptMouseMapYIndex)
            {
                return;
            }

            m_nInteger[ScriptMouseMapXIndex] = mapX;
            m_nInteger[ScriptMouseMapYIndex] = mapY;
        }

        public int GetScriptMouseMapX()
        {
            return GetScriptMouseMapValue(ScriptMouseMapXIndex);
        }

        public int GetScriptMouseMapY()
        {
            return GetScriptMouseMapValue(ScriptMouseMapYIndex);
        }

        private int GetScriptMouseMapValue(int index)
        {
            return m_nInteger != null && m_nInteger.Length > index ? m_nInteger[index] : 0;
        }
        public int m_dwLimitedHeroAiFireWallTick = 0;
        public int m_dwLimitedHeroAiWizardKillUndeadTick = 0;
        public int m_dwLimitedHeroAiWarriorPowerHitTick = 0;
        public int m_dwLimitedHeroAiWarriorGroupDeDingTick = 0;
        public int m_nLimitedHeroAiSlaveTargetCount = 0;
        public int m_nLimitedHeroAiLastSlaveTargetId = 0;
        public int m_dwLimitedHeroAiSlaveTargetTick = 0;
        public int m_nLimitedHeroAiRecallCount = 0;
        public int m_nLimitedHeroAiLastRecallCount = 0;
        public int m_nLimitedHeroAiLastRecalledSlaveId = 0;
        public int m_nLimitedHeroAiRecallTargetCount = 0;
        public int m_nLimitedHeroAiRecallFollowCount = 0;
        public int m_nLimitedHeroAiRecallGuardCount = 0;
        public int m_dwLimitedHeroAiRecallTick = 0;
        public int m_nLimitedHeroAiSupplyCount = 0;
        public int m_nLimitedHeroAiLastSupplyMakeIndex = 0;
        public int m_nLimitedHeroAiLastSupplyStdMode = 0;
        public int m_nLimitedHeroAiLastSupplyType = 0;
        public int m_dwLimitedHeroAiSupplyTick = 0;
        public int m_dwLimitedHeroAiSpecialSupplyTick = 0;
        public bool m_boLimitedHeroProtectionHpEnabled = true;
        public bool m_boLimitedHeroProtectionMpEnabled = true;
        public bool m_boLimitedHeroProtectionSpecialEnabled = true;
        public bool m_boLimitedHeroProtectionSpecialOnMpLow = true;
        public int m_nLimitedHeroProtectionHpPercent = 88;
        public int m_nLimitedHeroProtectionMpPercent = 88;
        public int m_nLimitedHeroProtectionSpecialPercent = 88;
        public int m_nLimitedHeroProtectionHpInterval = 4000;
        public int m_nLimitedHeroProtectionMpInterval = 4000;
        public int m_nLimitedHeroProtectionSpecialInterval = 1000;
        public int m_nLimitedHeroAiPickupCount = 0;
        public int m_nLimitedHeroAiLastPickupMakeIndex = 0;
        public short m_nLimitedHeroAiLastPickupX = 0;
        public short m_nLimitedHeroAiLastPickupY = 0;
        public int m_nLimitedHeroAiPickupFilterSkipCount = 0;
        public int m_nLimitedHeroAiLastPickupFilterMakeIndex = 0;
        public int m_nLimitedHeroAiPathMoveCount = 0;
        public short m_nLimitedHeroAiLastPathTargetX = 0;
        public short m_nLimitedHeroAiLastPathTargetY = 0;
        public int m_dwLimitedHeroAiPickupTick = 0;
        public int m_dwLimitedHeroAiTick = 0;
        public bool m_boLimitedHeroJointAttackQueued = false;
        public bool m_boLimitedHeroJointAttackExecuted = false;
        public int m_nLimitedHeroJointAttackMagicId = 0;
        public int m_nLimitedHeroJointAttackTargetId = 0;
        public int m_nLimitedHeroJointAttackDamage = 0;
        public int m_dwLimitedHeroJointAttackTick = 0;
        public int m_dwLimitedHeroJointAttackExecutedTick = 0;
        public int m_dwLimitedHeroJointAttackLastSuccessTick = 0;
        public int m_dwLimitedHeroJointAttackCooldownUntilTick = 0;
        public int m_nLimitedHeroJointAttackLockedTargetId = 0;
        public short m_nLimitedHeroJointAttackLockedTargetX = 0;
        public short m_nLimitedHeroJointAttackLockedTargetY = 0;
        public int m_nLimitedHeroJointAttackDuraMessageCount = 0;
        public int m_nLimitedHeroJointAttackPowerMessageCount = 0;
        public int m_nLimitedHeroJointAttackSpellMessageCount = 0;
        public int m_nLimitedHeroJointAttackLastDuraMessageDura = 0;
        public int m_nLimitedHeroJointAttackLastDuraMessageMax = 0;
        public int m_nLimitedHeroJointAttackLastPowerMessageEnergy = 0;
        public int m_nLimitedHeroJointAttackLastPowerMessageMax = 0;
        public int m_nLimitedHeroJointAttackLastSpellMessageHeroId = 0;
        public int m_nLimitedHeroJointAttackLastSpellMessageMagicId = 0;
        public short m_nLimitedHeroJointAttackLastSpellMessageTargetX = 0;
        public short m_nLimitedHeroJointAttackLastSpellMessageTargetY = 0;
        public int m_nLimitedHeroJointAttackFailCount = 0;
        public int m_nLimitedHeroJointAttackCooldownRejectCount = 0;
        public int m_nLimitedHeroJointAttackLastFailMagicId = 0;
        public int m_nLimitedHeroJointAttackLastFailTargetId = 0;
        public int m_dwLimitedHeroJointAttackLastFailTick = 0;
        public string m_sLimitedHeroJointAttackLastFailReason = "";
        public int m_nLimitedHeroAngryRecoverIntervalReduction = 0;
        public int m_dwLimitedHeroAngryRecoverReductionExpireTick = 0;
        public int m_dwLimitedHeroAngryRecoverTick = 0;
        public int m_dwLimitedHeroForcePeaceCancelTick = 0;
        public bool m_boLimitedHeroForcePeaceRestoreNoAttack = false;


        public TPlayObject() : base()
        {
            m_btRaceServer = Grobal2.RC_PLAYOBJECT;
            m_boEmergencyClose = false;
            m_boSwitchData = false;
            m_boReconnection = false;
            m_boKickFlag = false;
            m_boSoftClose = false;
            m_boReadyRun = false;
            m_dwSaveRcdTick = HUtil32.GetTickCount();
            m_boWantRefMsg = true;
            m_boRcdSaved = false;
            m_boDieInFight3Zone = false;
            m_sGotoNpcLabel = "";
            m_btQueryValueNpcType = 0;
            m_btQueryValueType = 0;
            m_btQueryValueLabel = 0;
            m_boTakeDlgItem = false;
            m_nDlgItemMakeIndex = 0;
            m_DlgUserItem = null;
            m_boDlgItemDetached = false;
            m_DlgBoxItems = new TUserItem[ScriptDlgBoxItemCount];
            m_boOpenItemBoxExMode = false;
            m_boOpenItemBoxExTakeItem = false;
            m_boItemIntoBoxScriptContext = false;
            m_boAddBagItemScriptContext = false;
            m_sScriptAddBagItemName = "";
            m_nScriptAddBagItemMakeIndex = 0;
            m_nScriptAddBagItemSlot = -1;
            m_nCurrItemMakeIndex = 0;
            m_nLastPickupItemMakeIndex = 0;
            m_nLastGiveItemMakeIndex = 0;
            m_boPickupItemScriptContext = false;
            m_boForcePickItemRequested = false;
            m_ScriptPickupMapItem = null;
            m_boHeroPickupItemScriptContext = false;
            m_ScriptHeroPickupActor = null;
            m_ScriptHeroPickupMapItem = null;
            m_ScriptHeroPickupUserItem = null;
            m_nScriptHeroPickupItemTriggerDepth = 0;
            m_boTakeOnItemScriptContext = false;
            m_boScriptStopTakeOn = false;
            m_sScriptTakeOnItemName = "";
            m_nScriptTakeOnItemMakeIndex = 0;
            m_nScriptTakeOnItemSlot = -1;
            m_boQueryUserStateScriptContext = false;
            m_boScriptStopQueryUserState = false;
            m_sScriptQueryUserStateName = "";
            m_sScriptQueryUserStateViewerName = "";
            m_boTakeOffItemScriptContext = false;
            m_boScriptStopTakeOff = false;
            m_sScriptTakeOffItemName = "";
            m_nScriptTakeOffItemMakeIndex = 0;
            m_nScriptTakeOffItemSlot = -1;
            m_boDealTryScriptContext = false;
            m_boScriptStopDealTry = false;
            m_sScriptDealTryTargetName = "";
            m_boUseBeadScriptContext = false;
            m_boScriptStopUseBead = false;
            m_sScriptUseBeadItemName = "";
            m_nScriptUseBeadItemMakeIndex = 0;
            m_boDropItemScriptContext = false;
            m_boScriptStopDropItem = false;
            m_sScriptDropItemName = "";
            m_nScriptDropItemMakeIndex = 0;
            m_nScriptDropItemSlot = -1;
            m_boUserShopItemScriptContext = false;
            m_boUserShopItemCanStopShop = false;
            m_boUserShopItemCanStopBuy = false;
            m_boUserShopItemCanSetSettled = false;
            m_boScriptStopShopItem = false;
            m_boScriptStopBuyUserItem = false;
            m_boScriptUserItemSettled = false;
            m_ScriptUserShopItem = null;
            m_sScriptUserShopName = "";
            m_sScriptUserShopCurUserName = "";
            m_sScriptUserShopMoneyType = "";
            m_nScriptUserShopMoneyTypeValue = 0;
            m_nScriptUserShopPrices = 0;
            m_nScriptUserShopOverlapCount = 0;
            m_boStorageItemScriptContext = false;
            m_boScriptStopStorageItem = false;
            m_ScriptStorageItem = null;
            m_sScriptStorageItemName = "";
            m_nScriptStorageItemMakeIndex = 0;
            m_nScriptStorageItemSlot = -1;
            m_nScriptStorageItemTriggerDepth = 0;
            m_boWeaponBrokenScriptContext = false;
            m_boScriptStopWeaponBroken = false;
            m_ScriptWeaponBrokenItem = null;
            m_sScriptWeaponBrokenItemName = "";
            m_nScriptWeaponBrokenItemMakeIndex = 0;
            m_nScriptWeaponBrokenItemSlot = -1;
            m_nScriptWeaponBrokenTriggerDepth = 0;
            m_boItemDamageScriptContext = false;
            m_ScriptItemDamageItem = null;
            m_sScriptItemDamageItemName = "";
            m_nScriptItemDamageItemMakeIndex = 0;
            m_nScriptItemDamageItemSlot = -1;
            m_nScriptItemDamageTriggerDepth = 0;
            m_boUpgradeItemScriptContext = false;
            m_ScriptUpgradeItem = null;
            m_sScriptUpgradeItemName = "";
            m_nScriptUpgradeItemMakeIndex = 0;
            m_nScriptUpgradeItemSlot = -1;
            m_nScriptUpgradeItemTriggerDepth = 0;
            m_boWeaponCurseScriptContext = false;
            m_boScriptStopWeaponCurse = false;
            m_ScriptWeaponCurseItem = null;
            m_sScriptWeaponCurseItemName = "";
            m_nScriptWeaponCurseItemMakeIndex = 0;
            m_nScriptWeaponCurseItemSlot = -1;
            m_nScriptWeaponCurseTriggerDepth = 0;
            m_boMyShopScriptContext = false;
            m_boMyShopCanForbid = false;
            m_boScriptForbidMyShop = false;
            m_nScriptMyShopTriggerDepth = 0;
            m_sMyShopName = "";
            m_sScriptMyShopName = "";
            m_boTeleportScriptContext = false;
            m_boScriptStopTeleport = false;
            m_nScriptTeleportTriggerDepth = 0;
            m_boExitGuildScriptContext = false;
            m_boScriptStopExitGuild = false;
            m_sScriptExitGuildMemberName = "";
            m_boJoinGuildScriptContext = false;
            m_boScriptStopJoinGuild = false;
            m_sScriptJoinGuildMemberName = "";
            m_nScriptJoinGuildTriggerDepth = 0;
            m_nScriptCreateGuildTriggerDepth = 0;
            m_nScriptBuyShopItemTriggerDepth = 0;
            m_nScriptGiveShopItemTriggerDepth = 0;
            m_boGoldChangeScriptContext = false;
            m_nScriptOldMoney = 0;
            m_nScriptNewMoney = 0;
            m_boExpiredItemScriptContext = false;
            m_sScriptExpiredItemName = "";
            m_nScriptExpiredItemMakeIndex = 0;
            m_nScriptExpiredItemSlot = -1;
            m_dwScriptExpiredItemCheckTick = 0;
            m_boRegMonScriptContext = false;
            m_sRegMonMapName = "";
            m_sRegMonMapDesc = "";
            m_sRegMonName = "";
            m_nRegMonX = 0;
            m_nRegMonY = 0;
            m_boScriptAutoPickItemEnabled = false;
            m_dwScriptAutoPickItemExpireTick = 0;
            m_dwScriptAutoPickItemNextTick = 0;
            m_nScriptAutoPickItemRange = 0;
            m_boScriptAutoPickItemPickAll = false;
            m_boScriptAutoPickItemPickHumanDrop = false;
            m_boScriptAutoPickItemPickHumanDeathDrop = false;
            m_nScriptAutoPickItemFloorDelaySeconds = 0;
            m_boScriptAutoPickItemToMasterBag = false;
            m_boScriptAutoUsePickItemEnabled = false;
            m_sItemEventKey = "";
            m_sItemEventName = "";
            m_sItemEventType = "";
            m_sItemEventLabel = "";
            m_sItemEventMapName = "";
            m_sItemEventNpcName = "";
            m_sItemEventSource = "";
            m_nItemEventMakeIndex = 0;
            m_sFoundryItemName = "";
            m_sFoundryShowItemText = "";
            m_nDelayCall = 0;
            m_sDelayCallLabel = "";
            m_boDelayCall = false;
            m_DelayCallNPC = 0;
            m_Script = null;
            m_boTimeRecall = false;
            m_sMoveMap = "";
            m_nMoveX = 0;
            m_nMoveY = 0;
            m_boSignMap = false;
            m_sSignMap = "";
            m_nSignMapX = 0;
            m_nSignMapY = 0;
            m_sNpcMoveMap = "";
            m_nNpcMoveX = 0;
            m_nNpcMoveY = 0;
            m_dwRunTick = HUtil32.GetTickCount();
            m_nRunTime = 250;
            m_dwSearchTime = 1000;
            m_dwSearchTick = HUtil32.GetTickCount();
            m_nViewRange = 12;
            m_boNewHuman = false;
            m_boLoginNoticeOK = false;
            bo6AB = false;
            m_boExpire = false;
            m_boSendNotice = false;
            m_dwCheckDupObjTick = HUtil32.GetTickCount();
            dwTick578 = HUtil32.GetTickCount();
            dwTick57C = HUtil32.GetTickCount();
            m_boInSafeArea = false;
            m_dwMagicAttackTick = HUtil32.GetTickCount();
            m_dwMagicAttackInterval = 0;
            m_dwAttackTick = HUtil32.GetTickCount();
            m_dwMoveTick = HUtil32.GetTickCount();
            m_dwTurnTick = HUtil32.GetTickCount();
            m_dwActionTick = HUtil32.GetTickCount();
            m_dwAttackCount = 0;
            m_dwAttackCountA = 0;
            m_dwMagicAttackCount = 0;
            m_boScriptForcedAttackModeActive = false;
            m_boScriptForcedAttackModeApplied = false;
            m_btScriptForcedAttackMode = 0;
            m_btScriptForcedAttackModeRestore = 0;
            m_dwScriptForcedAttackModeExpireTick = 0;
            m_sScriptForcedAttackModeMapName = string.Empty;
            m_boScriptNoSwitchAttackMode = false;
            m_nScriptAttackModeChangeTriggerDepth = 0;
            m_nScriptMoveTriggerDepth = 0;
            m_nScriptRevivalTriggerDepth = 0;
            m_nScriptLevelUpTriggerDepth = 0;
            m_nScriptRenewLevelTriggerDepth = 0;
            m_nScriptHeroLoginTriggerDepth = 0;
            m_boScriptExitTriggered = false;
            m_nScriptExitTriggerDepth = 0;
            m_nScriptPlayDieTriggerDepth = 0;
            m_nScriptAddBagItemTriggerDepth = 0;
            m_nScriptGoldChangeTriggerDepth = 0;
            m_nScriptDropItemTriggerDepth = 0;
            m_nScriptCombatModeTriggerDepth = 0;
            m_nScriptHelpTriggerDepth = 0;
            m_nScriptContinueMagicFinishedTriggerDepth = 0;
            m_nScriptMapEnterTriggerDepth = 0;
            m_nScriptGroupTriggerDepth = 0;
            m_nScriptTakeOnItemTriggerDepth = 0;
            m_nScriptTakeOffItemTriggerDepth = 0;
            m_nScriptUnMasterTriggerDepth = 0;
            m_nScriptKillPlayTriggerDepth = 0;
            m_nScriptSlaveDieTriggerDepth = 0;
            m_nScriptRecalcAbilityTriggerDepth = 0;
            m_nScriptBuyShopItemTriggerDepth = 0;
            m_nScriptGiveShopItemTriggerDepth = 0;
            m_nScriptMagicFuncTriggerDepth = 0;
            m_nScriptCreateGuildTriggerDepth = 0;
            m_nScriptStorageItemTriggerDepth = 0;
            m_nScriptWeaponBrokenTriggerDepth = 0;
            m_nScriptItemDamageTriggerDepth = 0;
            m_nScriptUpgradeItemTriggerDepth = 0;
            m_boScriptCombatModeActive = false;
            m_boScriptSpaceMotaebo = false;
            m_dwScriptSpaceMotaeboExpireTick = 0;
            m_dwMoveCount = 0;
            m_dwMoveCountA = 0;
            m_nOverSpeedCount = 0;
            m_sOldSayMsg = "";
            m_dwSayMsgTick = HUtil32.GetTickCount();
            m_boDisableSayMsg = false;
            m_dwDisableSayMsgTick = HUtil32.GetTickCount();
            m_dLogonTime = DateTime.Now;
            m_dwLogonTick = HUtil32.GetTickCount();
            m_boSwitchData = false;
            m_boSwitchDataSended = false;
            m_nWriteChgDataErrCount = 0;
            m_dwShowLineNoticeTick = HUtil32.GetTickCount();
            m_nShowLineNoticeIdx = 0;
            m_nSoftVersionDateEx = 0;
            m_CanJmpScriptLableList = new Hashtable(StringComparer.OrdinalIgnoreCase);
            m_nScriptLoopGotoDepth = 0;
            m_boScriptEndLoopRequested = false;
            m_nKillMonExpMultiple = 1;
            m_nKillMonExpRate = 100;
            m_nKillMonBurstRate = 100;
            m_dwKillMonBurstRateTime = 0;
            m_boScriptHighLevelKillMonFixExp = false;
            m_dwScriptHighLevelKillMonFixExpTime = 0;
            m_nShopItemPriceRate = 100;
            m_dwRateTick = HUtil32.GetTickCount();
            m_nPowerRate = 100;
            m_nAttackMonPowerRate = 100;
            m_nScriptCurrentSkillPowerMagicId = 0;
            m_boSetStoragePwd = false;
            m_boReConfigPwd = false;
            m_boCheckOldPwd = false;
            m_boUnLockPwd = false;
            m_boUnLockStoragePwd = false;
            m_boPasswordLocked = false;
            // 锁仓库
            m_btPwdFailCount = 0;
            m_sTempPwd = "";
            m_sStoragePwd = "";
            m_boFilterSendMsg = false;
            m_nGlobalMessageFilterMask = 0;
            m_boCanDeal = true;
            m_boCanDrop = true;
            m_boCanGetBackItem = true;
            m_boCanWalk = true;
            m_boCanRun = true;
            m_boCanHit = true;
            m_boCanSpell = true;
            m_dwChangeModeExSuperManTick = 0;
            m_dwChangeModeExHideTick = 0;
            m_boChangeModeExHideTransparent = false;
            m_dwChangeModeExNoAttackTick = 0;
            m_dwChangeModeExLockTick = 0;
            m_boChangeModeExCanWalkRestore = true;
            m_boChangeModeExCanRunRestore = true;
            m_boChangeModeExCanHitRestore = true;
            m_boChangeModeExCanSpellRestore = true;
            m_boScriptChangeApprActive = false;
            m_wScriptChangeAppr = 0;
            m_dwScriptChangeApprTick = 0;
            m_boScriptThroughHum = false;
            m_nScriptThroughHumMode = -1;
            m_dwScriptThroughHumExpireTick = 0;
            m_boScriptHumanFeatureOverrideActive = false;
            m_btScriptHumanDressShape = 0;
            m_btScriptHumanWeaponShape = 0;
            m_btScriptSlaveDamageContext = 0;
            m_ScriptSlaveDamageHero = null;
            m_ScriptSlaveDamageSlave = null;
            m_ScriptSlaveDamageTarget = null;
            m_nScriptSlaveDamageValue = 0;
            m_nHeroLoyalPoint = 0;
            m_boCanUseItem = true;
            m_nMemberType = 0;
            m_nMemberLevel = 0;
            m_nGameGold = 0;
            m_dwGameShopActionTick = 0;
            m_boDecGameGold = false;
            m_nDecGameGold = 1;
            m_dwDecGameGoldTick = HUtil32.GetTickCount();
            m_dwDecGameGoldTime = 60 * 1000;
            m_boIncGameGold = false;
            m_nIncGameGold = 1;
            m_dwIncGameGoldTick = HUtil32.GetTickCount();
            m_dwIncGameGoldTime = 60 * 1000;
            m_nGamePoint = 0;
            SyncScriptGoldChangeSnapshot();
            m_dwIncGamePointTick = HUtil32.GetTickCount();
            m_nPayMentPoint = 0;
            m_DearHuman = null;
            m_MasterHuman = null;
            m_MasterList = new List<TPlayObject>();
            m_boSendMsgFlag = false;
            m_boChangeItemNameFlag = false;
            m_boCanMasterRecall = false;
            m_boCanDearRecall = false;
            m_dwDearRecallTick = HUtil32.GetTickCount();
            m_dwMasterRecallTick = HUtil32.GetTickCount();
            m_btReColorIdx = 0;
            m_GetWhisperHuman = null;
            m_boOnHorse = false;
            m_wContribution = 0;
            m_sRankLevelName = M2Share.g_sRankLevelName;
            m_boFixedHideMode = true;
            m_nStep = 0;
            m_nReferenceRunWarmupStepCount = 0;
            m_dwReferenceRunWarmupTick = 0;
            m_nVal = new int[1000];
            m_nMval = new int[1000];
            m_DyVal = new int[1000];
            m_nSval = new string[100];
            m_nInteger = new int[1000];
            m_sString = new string[1000];
            m_ServerStrVal = new string[100];
            m_ServerIntVal = new int[100];
            m_boGroupCreateFail = false;
            m_sLastScriptBookName = string.Empty;
            m_sLastScriptBoxName = string.Empty;
            m_sLastScriptClientDialogCommand = string.Empty;
            m_sLastScriptClientDialogPayload = string.Empty;
            m_nLastScriptHumDialogPage = -1;
            m_nLastScriptHeroDialogPage = -1;
            m_boScriptBigDialogBoxOpen = false;
            m_sScriptBigDialogBoxName = string.Empty;
            m_nScriptBigDialogBoxFaceId = -1;
            m_ScriptTemporaryHumAbilityValues = new int[ScriptTemporaryHumAbilityCount];
            m_ScriptTemporaryHumAbilityTimes = new int[ScriptTemporaryHumAbilityCount];
            m_ScriptTemporaryHumAbilityPercentValues = new int[ScriptTemporaryHumAbilityCount];
            m_ScriptTemporaryHumAbilityPercentTimes = new int[ScriptTemporaryHumAbilityCount];
            m_ScriptTemporaryHumAbilityPercentageValues = new int[ScriptTemporaryHumAbilityPercentageCount];
            m_ScriptTemporaryHumAbilityPercentageTimes = new int[ScriptTemporaryHumAbilityPercentageCount];
            m_nScriptAbilityUpdateLockCount = 0;
            m_boScriptAbilityUpdatePending = false;
            m_ScriptSpeedValues = new int[ScriptSpeedCount];
            m_ScriptSpeedTimes = new int[ScriptSpeedCount];
            m_ScriptHumNewValueValues = new int[ScriptHumNewValueCount];
            m_ScriptHumNewValueTimes = new int[ScriptHumNewValueCount];
            m_ScriptHumGroupItemRateValues = new int[ScriptHumGroupItemRateCount];
            m_ScriptHumGroupItemRateTimes = new int[ScriptHumGroupItemRateCount];
            m_ScriptListVars = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            m_ScriptDictVars = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            m_ScriptFengHaoRemainingMinutes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            m_nAddMaxBagWeight = 0;
            m_nClientFlagMode = -1;
            m_nClientWidth = 0;
            m_nClientHeight = 0;
            m_dwAutoGetExpTick = HUtil32.GetTickCount();
            m_nAutoGetExpPoint = 0;
            m_boAutoGetExpToBead = false;
            m_nAutoGetExpBeadRemainder = 0;
            m_nLastGetExp = 0;
            m_nScriptGetExpTriggerDepth = 0;
            m_nLastScriptLearnMagicId = 0;
            m_nScriptLearnMagicTriggerDepth = 0;
            m_nLastScriptGold = m_nGold;
            m_nLastScriptGameGold = m_nGameGold;
            m_nLastScriptGamePoint = m_nGamePoint;
            m_boScriptGoldChangeSnapshotInitialized = true;
            m_nCurrUseMagicId = 0;
            m_sScatterItemName = string.Empty;
            m_sScatterItemOwnerName = string.Empty;
            m_sScatterItemMapName = string.Empty;
            m_sScatterItemMapDesc = string.Empty;
            m_nScatterItemX = 0;
            m_nScatterItemY = 0;
            m_boScriptThrowItemFromPending = false;
            m_nScriptThrowItemSourceType = -1;
            m_sScriptThrowItemSourceMapNo = string.Empty;
            m_sScriptThrowItemSourceMonsterName = string.Empty;
            m_sScriptThrowItemSourceKillerName = string.Empty;
            m_sScriptThrowItemSourceDate = string.Empty;
            m_sScriptThrowItemSourceTime = string.Empty;
            m_AutoGetExpEnvir = null;
            m_dwHitIntervalTime = M2Share.g_Config.dwHitIntervalTime;// 攻击间隔
            m_dwMagicHitIntervalTime = M2Share.g_Config.dwMagicHitIntervalTime;// 魔法间隔
            m_dwRunIntervalTime = M2Share.g_Config.dwRunIntervalTime;// 走路间隔
            m_dwWalkIntervalTime = M2Share.g_Config.dwWalkIntervalTime;// 走路间隔
            m_dwTurnIntervalTime = M2Share.g_Config.dwTurnIntervalTime;// 换方向间隔
            m_dwActionIntervalTime = M2Share.g_Config.dwActionIntervalTime;// 组合操作间隔
            m_dwRunLongHitIntervalTime = M2Share.g_Config.dwRunLongHitIntervalTime;// 组合操作间隔
            m_dwRunHitIntervalTime = M2Share.g_Config.dwRunHitIntervalTime;// 组合操作间隔
            m_dwWalkHitIntervalTime = M2Share.g_Config.dwWalkHitIntervalTime;// 组合操作间隔
            m_dwRunMagicIntervalTime = M2Share.g_Config.dwRunMagicIntervalTime;// 跑位魔法间隔
            m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            m_LimitedHeroSnapshots = new List<TLimitedHeroData>();
            m_boLimitedHeroGuardPointActive = false;
            m_nLimitedHeroGuardX = 0;
            m_nLimitedHeroGuardY = 0;
            m_nLimitedHeroAiMoveCount = 0;
            m_nLimitedHeroAiAttackCount = 0;
            m_nLimitedHeroAiLastTargetId = 0;
            m_nLimitedHeroAiLastDamage = 0;
            m_nLimitedHeroAiSpellCount = 0;
            m_nLimitedHeroAiLastSpellId = 0;
            m_nLimitedHeroAiLastSpellTargetId = 0;
            m_nLimitedHeroAiLastSpellMpCost = 0;
            m_dwLimitedHeroAiSpellTick = 0;
            m_dwLimitedHeroAiFireWallTick = 0;
            m_dwLimitedHeroAiWizardKillUndeadTick = 0;
            m_dwLimitedHeroAiWarriorPowerHitTick = 0;
            m_dwLimitedHeroAiWarriorGroupDeDingTick = 0;
            m_nLimitedHeroAiSlaveTargetCount = 0;
            m_nLimitedHeroAiLastSlaveTargetId = 0;
            m_dwLimitedHeroAiSlaveTargetTick = 0;
            m_nLimitedHeroAiRecallCount = 0;
            m_nLimitedHeroAiLastRecallCount = 0;
            m_nLimitedHeroAiLastRecalledSlaveId = 0;
            m_nLimitedHeroAiRecallTargetCount = 0;
            m_nLimitedHeroAiRecallFollowCount = 0;
            m_nLimitedHeroAiRecallGuardCount = 0;
            m_dwLimitedHeroAiRecallTick = 0;
            m_nLimitedHeroAiSupplyCount = 0;
            m_nLimitedHeroAiLastSupplyMakeIndex = 0;
            m_nLimitedHeroAiLastSupplyStdMode = 0;
            m_nLimitedHeroAiLastSupplyType = 0;
            m_dwLimitedHeroAiSupplyTick = 0;
            m_dwLimitedHeroAiSpecialSupplyTick = 0;
            m_boLimitedHeroProtectionHpEnabled = true;
            m_boLimitedHeroProtectionMpEnabled = true;
            m_boLimitedHeroProtectionSpecialEnabled = true;
            m_boLimitedHeroProtectionSpecialOnMpLow = true;
            m_nLimitedHeroProtectionHpPercent = 88;
            m_nLimitedHeroProtectionMpPercent = 88;
            m_nLimitedHeroProtectionSpecialPercent = 88;
            m_nLimitedHeroProtectionHpInterval = 4000;
            m_nLimitedHeroProtectionMpInterval = 4000;
            m_nLimitedHeroProtectionSpecialInterval = 1000;
            m_nLimitedHeroAiPickupCount = 0;
            m_nLimitedHeroAiLastPickupMakeIndex = 0;
            m_nLimitedHeroAiLastPickupX = 0;
            m_nLimitedHeroAiLastPickupY = 0;
            m_nLimitedHeroAiPickupFilterSkipCount = 0;
            m_nLimitedHeroAiLastPickupFilterMakeIndex = 0;
            m_nLimitedHeroAiPathMoveCount = 0;
            m_nLimitedHeroAiLastPathTargetX = 0;
            m_nLimitedHeroAiLastPathTargetY = 0;
            m_dwLimitedHeroAiPickupTick = 0;
            m_dwLimitedHeroAiTick = 0;
            m_boLimitedHeroJointAttackQueued = false;
            m_boLimitedHeroJointAttackExecuted = false;
            m_nLimitedHeroJointAttackMagicId = 0;
            m_nLimitedHeroJointAttackTargetId = 0;
            m_nLimitedHeroJointAttackDamage = 0;
            m_dwLimitedHeroJointAttackTick = 0;
            m_dwLimitedHeroJointAttackExecutedTick = 0;
            m_dwLimitedHeroJointAttackLastSuccessTick = 0;
            m_dwLimitedHeroJointAttackCooldownUntilTick = 0;
            m_nLimitedHeroJointAttackLockedTargetId = 0;
            m_nLimitedHeroJointAttackLockedTargetX = 0;
            m_nLimitedHeroJointAttackLockedTargetY = 0;
            m_nLimitedHeroJointAttackDuraMessageCount = 0;
            m_nLimitedHeroJointAttackPowerMessageCount = 0;
            m_nLimitedHeroJointAttackSpellMessageCount = 0;
            m_nLimitedHeroJointAttackLastDuraMessageDura = 0;
            m_nLimitedHeroJointAttackLastDuraMessageMax = 0;
            m_nLimitedHeroJointAttackLastPowerMessageEnergy = 0;
            m_nLimitedHeroJointAttackLastPowerMessageMax = 0;
            m_nLimitedHeroJointAttackLastSpellMessageHeroId = 0;
            m_nLimitedHeroJointAttackLastSpellMessageMagicId = 0;
            m_nLimitedHeroJointAttackLastSpellMessageTargetX = 0;
            m_nLimitedHeroJointAttackLastSpellMessageTargetY = 0;
            m_nLimitedHeroJointAttackFailCount = 0;
            m_nLimitedHeroJointAttackCooldownRejectCount = 0;
            m_nLimitedHeroJointAttackLastFailMagicId = 0;
            m_nLimitedHeroJointAttackLastFailTargetId = 0;
            m_dwLimitedHeroJointAttackLastFailTick = 0;
            m_sLimitedHeroJointAttackLastFailReason = "";
            m_dwLimitedHeroForcePeaceCancelTick = 0;
            m_boLimitedHeroForcePeaceRestoreNoAttack = false;
            m_SessInfo = null;
            m_boTestSpeedMode = false;
            m_boLockLogon = true;
            m_boLockLogoned = false;
            m_boTimeGoto = false;
            m_dwTimeGotoTick = HUtil32.GetTickCount();
            m_sTimeGotoLable = "";
            m_TimeGotoNPC = null;
            m_boTimeGotoClearOnMapChange = false;
            m_sTimeGotoMapName = "";
            AutoTimerRunCount = new int[AutoTimerSlotCount];
            AutoTimerTick = new int[AutoTimerSlotCount];
            AutoTimerStatus = new int[AutoTimerSlotCount];
            AutoTimerExRunCount = new int[AutoTimerExSlotCount];
            AutoTimerExTick = new int[AutoTimerExSlotCount];
            AutoTimerExStatus = new int[AutoTimerExSlotCount];
            m_sRandomNo = M2Share.RandomNumber.Random(999999).ToString();
            m_boVerifyCodePending = false;
            m_boVerifyCodePassed = false;
            m_sVerifyCodeLabel = "";
            m_nVerifyCodeNpcObjectId = 0;
        }

        public bool SetGlobalMessageFilter(int filterType, bool enabled)
        {
            if (!IsValidGlobalMessageFilterType(filterType))
            {
                return false;
            }

            var mask = 1 << filterType;
            if (enabled)
            {
                m_nGlobalMessageFilterMask |= mask;
            }
            else
            {
                m_nGlobalMessageFilterMask &= ~mask;
            }

            return true;
        }

        public bool IsGlobalMessageFiltered(MsgType msgType)
        {
            var filterType = (int)msgType;
            return IsValidGlobalMessageFilterType(filterType)
                && (m_nGlobalMessageFilterMask & (1 << filterType)) != 0;
        }

        public static bool IsValidGlobalMessageFilterType(int filterType)
        {
            return filterType >= 0 && filterType < GlobalMessageFilterTypeCount;
        }

        private void AddLegacyConfiguredStartItems()
        {
            AddLegacyConfiguredStartItem(M2Share.g_Config.sCandle);
            AddLegacyConfiguredStartItem(M2Share.g_Config.sBasicDrug);
            AddLegacyConfiguredStartItem(M2Share.g_Config.sWoodenSword);
            AddLegacyConfiguredStartItem(m_btGender == PlayGender.Man
                ? M2Share.g_Config.sClothsMan
                : M2Share.g_Config.sClothsWoman);
        }

        private void AddLegacyConfiguredStartItem(string itemName)
        {
            var userItem = new TUserItem();
            if (M2Share.UserEngine.CopyToUserItemFromName(itemName, ref userItem))
            {
                m_ItemList.Add(userItem);
            }
            else
            {
                Dispose(userItem);
            }
        }

        private void SendNotice()
        {
            var LoadList = new List<string>();
            M2Share.NoticeManager.GetNoticeMsg("Notice", LoadList);
            var sNoticeMsg = string.Empty;
            if (LoadList.Count > 0)
            {
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sNoticeMsg = sNoticeMsg + LoadList[i] + "\x20\x1B";
                }
            }
            LoadList = null;
            SendDefMessage(Grobal2.SM_SENDNOTICE, 2000, 0, 0, 0, sNoticeMsg.Replace("/r/n/r/n ", ""));
        }

        public void RunNotice()
        {
            TProcessMessage Msg = null;
            const string sExceptionMsg = "[Exception] TPlayObject::RunNotice";
            if (m_boEmergencyClose || m_boKickFlag || m_boSoftClose)
            {
                if (m_boKickFlag)
                {
                    SendDefMessage(Grobal2.SM_OUTOFCONNECTION, 0, 0, 0, 0, "");
                }
                MakeGhost();
            }
            else
            {
                try
                {
                    if (!m_boSendNotice)
                    {
                        SendNotice();
                        m_boSendNotice = true;
                        m_dwWaitLoginNoticeOKTick = HUtil32.GetTickCount();
                    }
                    else
                    {
                        if ((HUtil32.GetTickCount() - m_dwWaitLoginNoticeOKTick) > 10 * 1000)
                        {
                            m_boEmergencyClose = true;
                        }
                        while (GetMessage(ref Msg))
                        {
                            if (Msg.wIdent == Grobal2.CM_LOGINNOTICEOK)
                            {
                                m_boLoginNoticeOK = true;
                                m_dwClientTick = (short)Msg.nParam1;
                                SysMsg(m_dwClientTick.ToString(), MsgColor.Red, MsgType.Notice);
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    M2Share.ErrorMessage(sExceptionMsg);
                }
            }
        }

        private void SendLogon()
        {
            var MessageBodyWL = new TMessageBodyWL();
            m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_LOGON, ObjectId, m_nCurrX, m_nCurrY, HUtil32.MakeWord(m_btDirection, m_nLight));
            MessageBodyWL.lParam1 = GetFeatureToLong();
            MessageBodyWL.lParam2 = m_nCharStatus;
            if (m_boAllowGroup)
            {
                MessageBodyWL.lTag1 = HUtil32.MakeLong(HUtil32.MakeWord(1, 0), GetFeatureEx());
            }
            else
            {
                MessageBodyWL.lTag1 = 0;
            }
            MessageBodyWL.lTag2 = 0;
            SendSocket(m_DefMsg, EDcode.EncodeBuffer(MessageBodyWL));
            var nRecog = GetFeatureToLong();
            SendDefMessage(Grobal2.SM_FEATURECHANGED, ObjectId, HUtil32.LoWord(nRecog), HUtil32.HiWord(nRecog), GetFeatureEx(), "");
            SendDefMessage(Grobal2.SM_ATTACKMODE, m_btAttatckMode, 0, 0, 0, "");
        }

        /// <summary>
        /// 玩家登录
        /// </summary>
        public void UserLogon()
        {
            TUserItem UserItem;
            var sIPaddr = "127.0.0.1";
            const string sExceptionMsg = "[Exception] TPlayObject::UserLogon";
            const string sCheckIPaddrFail = "登录IP地址不匹配!!!";
            try
            {
                if (M2Share.g_Config.boTestServer)
                {
                    if (m_Abil.Level < M2Share.g_Config.nTestLevel)
                    {
                        m_Abil.Level = (ushort)M2Share.g_Config.nTestLevel;
                    }
                    if (m_nGold < M2Share.g_Config.nTestGold)
                    {
                        m_nGold = M2Share.g_Config.nTestGold;
                    }
                }
                if (M2Share.g_Config.boTestServer || M2Share.g_Config.boServiceMode)
                {
                    m_nPayMent = 3;
                }
                m_dwMapMoveTick = HUtil32.GetTickCount();
                m_dLogonTime = DateTime.Now;
                m_dwLogonTick = HUtil32.GetTickCount();
                Initialize();
                SendMsg(this, Grobal2.RM_LOGON, 0, 0, 0, 0, "");
                if (m_Abil.Level <= 7)
                {
                    if (GetRangeHumanCount() >= 80)
                    {
                        MapRandomMove(m_PEnvir.sMapName, 0);
                    }
                }
                if (m_boDieInFight3Zone)
                {
                    MapRandomMove(m_PEnvir.sMapName, 0);
                }
                if (M2Share.UserEngine.GetHumPermission(m_sCharName, ref sIPaddr, ref m_btPermission))
                {
                    if (M2Share.g_Config.PermissionSystem)
                    {
                        if (!M2Share.CompareIPaddr(m_sIPaddr, sIPaddr))
                        {
                            SysMsg(sCheckIPaddrFail, MsgColor.Red, MsgType.Hint);
                            m_boEmergencyClose = true;
                        }
                    }
                }
                GetStartPoint();
                for (var i = m_MagicList.Count - 1; i >= 0; i--)
                {
                    CheckSeeHealGauge(m_MagicList[i]);
                }
                if (m_boNewHuman)
                {
                    if (M2Share.UserEngine.HasReferenceStartItems())
                    {
                        M2Share.UserEngine.GiveReferenceStartItems(this);
                    }
                    else
                    {
                        AddLegacyConfiguredStartItems();
                    }
                }
                // 检查背包中的物品是否合法
                for (var i = m_ItemList.Count - 1; i >= 0; i--)
                {
                    UserItem = m_ItemList[i];
                    if (!string.IsNullOrEmpty(M2Share.UserEngine.GetStdItemName(UserItem.wIndex))) continue;
                    Dispose(m_ItemList[i]);
                    m_ItemList.RemoveAt(i);
                }
                // 检查人物身上的物品是否符合使用规则
                if (M2Share.g_Config.boCheckUserItemPlace)
                {
                    for (var i = m_UseItems.GetLowerBound(0); i <= m_UseItems.GetUpperBound(0); i++)
                    {
                        if (m_UseItems[i] == null || m_UseItems[i].wIndex <= 0) continue;
                        var StdItem = M2Share.UserEngine.GetStdItem(m_UseItems[i].wIndex);
                        if (StdItem != null)
                        {
                            if (!M2Share.CheckUserItems(i, StdItem))
                            {
                                UserItem = m_UseItems[i];
                                if (!AddItemToBag(UserItem))
                                {
                                    m_ItemList.Insert(0, UserItem);
                                }
                                m_UseItems[i].wIndex = 0;
                            }
                        }
                        else
                        {
                            m_UseItems[i].wIndex = 0;
                        }
                    }
                }
                // 检查背包中是否有复制品
                for (var i = m_ItemList.Count - 1; i >= 0; i--)
                {
                    UserItem = m_ItemList[i];
                    var sItemName = M2Share.UserEngine.GetStdItemName(UserItem.wIndex);
                    for (var j = i - 1; j >= 0; j--)
                    {
                        var UserItem1 = m_ItemList[j];
                        if (M2Share.UserEngine.GetStdItemName(UserItem1.wIndex) == sItemName && UserItem.MakeIndex == UserItem1.MakeIndex)
                        {
                            m_ItemList.RemoveAt(j);
                            break;
                        }
                    }
                }
                for (var i = m_dwStatusArrTick.GetLowerBound(0); i <= m_dwStatusArrTick.GetUpperBound(0); i++)
                {
                    if (m_wStatusTimeArr[i] > 0)
                    {
                        m_dwStatusArrTick[i] = HUtil32.GetTickCount();
                    }
                }
                m_nCharStatus = GetCharStatus();
                RecalcLevelAbilitys();
                RecalcAbilitys();
                if (btB2 == 0)
                {
                    m_nPkPoint = 0;
                    btB2++;
                }
                if (m_nGold > M2Share.g_Config.nHumanMaxGold * 2 && M2Share.g_Config.nHumanMaxGold > 0)
                {
                    m_nGold = M2Share.g_Config.nHumanMaxGold * 2;
                }
                if (!bo6AB)
                {
                    if (m_nSoftVersionDate < M2Share.g_Config.nSoftVersionDate)
                    {
                        SysMsg(M2Share.sClientSoftVersionError, MsgColor.Red, MsgType.Hint);
                        SysMsg(M2Share.sDownLoadNewClientSoft, MsgColor.Red, MsgType.Hint);
                        SysMsg(M2Share.sForceDisConnect, MsgColor.Red, MsgType.Hint);
                        m_boEmergencyClose = true;
                        return;
                    }
                    if (m_nSoftVersionDateEx == 0 && M2Share.g_Config.boOldClientShowHiLevel)
                    {
                        SysMsg(M2Share.sClientSoftVersionTooOld, MsgColor.Blue, MsgType.Hint);
                        SysMsg(M2Share.sDownLoadAndUseNewClient, MsgColor.Red, MsgType.Hint);
                        if (!M2Share.g_Config.boCanOldClientLogon)
                        {
                            SysMsg(M2Share.sClientSoftVersionError, MsgColor.Red, MsgType.Hint);
                            SysMsg(M2Share.sDownLoadNewClientSoft, MsgColor.Red, MsgType.Hint);
                            SysMsg(M2Share.sForceDisConnect, MsgColor.Red, MsgType.Hint);
                            m_boEmergencyClose = true;
                            return;
                        }
                    }
                    switch (m_btAttatckMode)
                    {
                        case M2Share.HAM_ALL:// [攻击模式: 全体攻击]
                            SysMsg(M2Share.sAttackModeOfAll, MsgColor.Green, MsgType.Hint);
                            break;
                        case M2Share.HAM_PEACE:// [攻击模式: 和平攻击]
                            SysMsg(M2Share.sAttackModeOfPeaceful, MsgColor.Green, MsgType.Hint);
                            break;
                        case M2Share.HAM_DEAR:// [攻击模式: 和平攻击]
                            SysMsg(M2Share.sAttackModeOfDear, MsgColor.Green, MsgType.Hint);
                            break;
                        case M2Share.HAM_MASTER:// [攻击模式: 和平攻击]
                            SysMsg(M2Share.sAttackModeOfMaster, MsgColor.Green, MsgType.Hint);
                            break;
                        case M2Share.HAM_GROUP:// [攻击模式: 编组攻击]
                            SysMsg(M2Share.sAttackModeOfGroup, MsgColor.Green, MsgType.Hint);
                            break;
                        case M2Share.HAM_GUILD:// [攻击模式: 行会攻击]
                            SysMsg(M2Share.sAttackModeOfGuild, MsgColor.Green, MsgType.Hint);
                            break;
                        case M2Share.HAM_PKATTACK:// [攻击模式: 红名攻击]
                            SysMsg(M2Share.sAttackModeOfRedWhite, MsgColor.Green, MsgType.Hint);
                            break;
                    }
                    SysMsg(M2Share.sStartChangeAttackModeHelp, MsgColor.Green, MsgType.Hint);// 使用组合快捷键 CTRL-H 更改攻击...
                    if (M2Share.g_Config.boTestServer)
                    {
                        SysMsg(M2Share.sStartNoticeMsg, MsgColor.Green, MsgType.Hint);// 欢迎进入本服务器进行游戏...
                    }
                    if (M2Share.UserEngine.PlayObjectCount > M2Share.g_Config.nTestUserLimit)
                    {
                        if (m_btPermission < 2)
                        {
                            SysMsg(M2Share.sOnlineUserFull, MsgColor.Red, MsgType.Hint);
                            SysMsg(M2Share.sForceDisConnect, MsgColor.Red, MsgType.Hint);
                            m_boEmergencyClose = true;
                        }
                    }
                }
                m_btBright = (byte)M2Share.g_nGameTime;
                m_Abil.MaxExp = GetLevelExp(m_Abil.Level);// 登录重新取得升级所需经验值
                SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
                SendMsg(this, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, "");
                SendMsg(this, Grobal2.RM_ADJUST_BONUS, 0, 0, 0, 0, "");
                SendMsg(this, Grobal2.RM_DAYCHANGING, 0, 0, 0, 0, "");
                SendMsg(this, Grobal2.RM_SENDUSEITEMS, 0, 0, 0, 0, "");
                SendMsg(this, Grobal2.RM_SENDMYMAGIC, 0, 0, 0, 0, "");
                // FeatureChanged(); //增加，广播人物骑马信息
                m_MyGuild = M2Share.GuildManager.MemberOfGuild(m_sCharName);
                if (m_MyGuild != null)
                {
                    m_sGuildRankName = m_MyGuild.GetRankName(this, ref m_nGuildRankNo);
                    IReadOnlyList<GuildWarSnapshot> wars = m_MyGuild.GetRelationsSnapshot().Wars;
                    for (var i = wars.Count - 1; i >= 0; i--)
                    {
                        SysMsg(wars[i].Guild.sGuildName + " 正在与本行会进行行会战.", MsgColor.Green, MsgType.Hint);
                    }
                }
                RefShowName();
                if (m_nPayMent == 1)
                {
                    if (!bo6AB)
                    {
                        SysMsg(M2Share.sYouNowIsTryPlayMode, MsgColor.Red, MsgType.Hint);
                    }
                    m_nGoldMax = M2Share.g_Config.nHumanTryModeMaxGold;
                    if (m_Abil.Level > M2Share.g_Config.nTryModeLevel)
                    {
                        SysMsg("测试状态可以使用到第 " + M2Share.g_Config.nTryModeLevel, MsgColor.Red, MsgType.Hint);
                        SysMsg("链接中断，请到以下地址获得收费相关信息。(http://www.mir2.com)", MsgColor.Red, MsgType.Hint);
                        m_boEmergencyClose = true;
                    }
                }
                if (m_nPayMent == 3 && !bo6AB)
                {
                    SysMsg(M2Share.g_sNowIsFreePlayMode, MsgColor.Green, MsgType.Hint);
                }
                if (M2Share.g_Config.boVentureServer)
                {
                    SysMsg("当前服务器运行于冒险模式.", MsgColor.Green, MsgType.Hint);
                }
                if (m_MagicArr[SpellsDef.SKILL_ERGUM] != null && !m_boUseThrusting)
                {
                    m_boUseThrusting = true;
                    SendSocket("+LNG");
                }
                if (m_PEnvir.Flag.boNORECONNECT)
                {
                    MapRandomMove(m_PEnvir.Flag.sNoReConnectMap, 0);
                }
                if (CheckDenyLogon())// 如果人物在禁止登录列表里则直接掉线而不执行下面内容
                {
                    return;
                }

                var loginHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerLogin(this) ?? GameSvr.Scripting.ScriptHookResult.Continue;
                var hasLoginHook = M2Share.CSharpScriptManager?.HasRegisteredKey(GameSvr.Scripting.ScriptHookKeys.OnPlayerLogin) == true;
                if (loginHookResult == GameSvr.Scripting.ScriptHookResult.Continue && M2Share.g_ManageNPC != null)
                {
                    if (!hasLoginHook || GameSvr.Scripting.ScriptModePolicy.CanRunTxtScript(GameSvr.Scripting.ScriptHookKeys.OnPlayerLogin))
                    {
                        M2Share.g_ManageNPC.GotoLable(this, "@Login", false);
                    }
                    else
                    {
                        M2Share.MainOutMessage("[CSharpScripts] 玩家登录 Hook 未处理且禁止 txt 回落 player=" + m_sCharName);
                    }
                }
                m_boFixedHideMode = false;
                if (!string.IsNullOrEmpty(m_sDearName))
                {
                    CheckMarry();
                }
                CheckMaster();
                m_boFilterSendMsg = M2Share.GetDisableSendMsgList(m_sCharName);
                // 密码保护系统
                if (M2Share.g_Config.boPasswordLockSystem)
                {
                    if (m_boPasswordLocked)
                    {
                        m_boCanGetBackItem = !M2Share.g_Config.boLockGetBackItemAction;
                    }
                    if (M2Share.g_Config.boLockHumanLogin && m_boLockLogon && m_boPasswordLocked)
                    {
                        m_boCanDeal = !M2Share.g_Config.boLockDealAction;
                        m_boCanDrop = !M2Share.g_Config.boLockDropAction;
                        m_boCanUseItem = !M2Share.g_Config.boLockUserItemAction;
                        m_boCanWalk = !M2Share.g_Config.boLockWalkAction;
                        m_boCanRun = !M2Share.g_Config.boLockRunAction;
                        m_boCanHit = !M2Share.g_Config.boLockHitAction;
                        m_boCanSpell = !M2Share.g_Config.boLockSpellAction;
                        m_boCanSendMsg = !M2Share.g_Config.boLockSendMsgAction;
                        m_boObMode = M2Share.g_Config.boLockInObModeAction;
                        m_boAdminMode = M2Share.g_Config.boLockInObModeAction;
                        SysMsg(M2Share.g_sActionIsLockedMsg + " 开锁命令: @" + M2Share.g_GameCommand.LOCKLOGON.sCmd, MsgColor.Red, MsgType.Hint);
                        SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sActionIsLockedMsg + "\\ \\" + "密码命令: @" + M2Share.g_GameCommand.PASSWORDLOCK.sCmd);
                    }
                    if (!m_boPasswordLocked)
                    {
                        SysMsg(format(M2Share.g_sPasswordNotSetMsg, M2Share.g_GameCommand.PASSWORDLOCK.sCmd), MsgColor.Red, MsgType.Hint);
                    }
                    if (!m_boLockLogon && m_boPasswordLocked)
                    {
                        SysMsg(format(M2Share.g_sNotPasswordProtectMode, M2Share.g_GameCommand.LOCKLOGON.sCmd), MsgColor.Red, MsgType.Hint);
                    }
                    SysMsg(M2Share.g_sActionIsLockedMsg + " 开锁命令: @" + M2Share.g_GameCommand.UNLOCK.sCmd, MsgColor.Red, MsgType.Hint);
                    SendMsg(M2Share.g_ManageNPC, Grobal2.RM_MENU_OK, 0, ObjectId, 0, 0, M2Share.g_sActionIsLockedMsg + "\\ \\" + "开锁命令: @" + M2Share.g_GameCommand.UNLOCK.sCmd + '\\' + "加锁命令: @" + M2Share.g_GameCommand.__LOCK.sCmd + '\\' + "设置密码命令: @" + M2Share.g_GameCommand.SETPASSWORD.sCmd + '\\' + "修改密码命令: @" + M2Share.g_GameCommand.CHGPASSWORD.sCmd);
                }
                // 重置泡点方面计时
                m_dwIncGamePointTick = HUtil32.GetTickCount();
                m_dwIncGameGoldTick = HUtil32.GetTickCount();
                m_dwAutoGetExpTick = HUtil32.GetTickCount();
                GetSellOffGlod();// 检查是否有元宝寄售交易结束还没得到元宝
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(e.StackTrace);
            }
            // ReadAllBook();
        }

        /// <summary>
        /// 使用祝福油
        /// </summary>
        /// <returns></returns>
        private bool WeaptonMakeLuck()
        {
            if (m_UseItems[Grobal2.U_WEAPON] == null && m_UseItems[Grobal2.U_WEAPON].wIndex <= 0)
            {
                return false;
            }
            var nRand = 0;
            var StdItem = M2Share.UserEngine.GetStdItem(m_UseItems[Grobal2.U_WEAPON].wIndex);
            if (StdItem != null)
            {
                nRand = Math.Abs(StdItem.Dc2 - StdItem.Dc) / 5;
            }
            if (M2Share.RandomNumber.Random(M2Share.g_Config.nWeaponMakeUnLuckRate) == 1)
            {
                MakeWeaponUnlock();
            }
            else
            {
                var boMakeLuck = false;
                if (m_UseItems[Grobal2.U_WEAPON].btValue[4] > 0)
                {
                    m_UseItems[Grobal2.U_WEAPON].btValue[4] -= 1;
                    SysMsg(M2Share.g_sWeaptonMakeLuck, MsgColor.Green, MsgType.Hint);
                    boMakeLuck = true;
                }
                else if (m_UseItems[Grobal2.U_WEAPON].btValue[3] < M2Share.g_Config.nWeaponMakeLuckPoint1)
                {
                    m_UseItems[Grobal2.U_WEAPON].btValue[3]++;
                    SysMsg(M2Share.g_sWeaptonMakeLuck, MsgColor.Green, MsgType.Hint);
                    boMakeLuck = true;
                }
                else if (m_UseItems[Grobal2.U_WEAPON].btValue[3] < M2Share.g_Config.nWeaponMakeLuckPoint2 && M2Share.RandomNumber.Random(nRand + M2Share.g_Config.nWeaponMakeLuckPoint2Rate) == 1)
                {
                    m_UseItems[Grobal2.U_WEAPON].btValue[3]++;
                    SysMsg(M2Share.g_sWeaptonMakeLuck, MsgColor.Green, MsgType.Hint);
                    boMakeLuck = true;
                }
                else if (m_UseItems[Grobal2.U_WEAPON].btValue[3] < M2Share.g_Config.nWeaponMakeLuckPoint3 && M2Share.RandomNumber.Random(nRand * M2Share.g_Config.nWeaponMakeLuckPoint3Rate) == 1)
                {
                    m_UseItems[Grobal2.U_WEAPON].btValue[3]++;
                    SysMsg(M2Share.g_sWeaptonMakeLuck, MsgColor.Green, MsgType.Hint);
                    boMakeLuck = true;
                }
                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                {
                    RecalcAbilitys();
                    SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
                    SendMsg(this, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, "");
                }
                if (!boMakeLuck)
                {
                    SysMsg(M2Share.g_sWeaptonNotMakeLuck, MsgColor.Green, MsgType.Hint);
                }
            }
            return true;
        }

        /// <summary>
        /// 修复武器
        /// </summary>
        /// <returns></returns>
        private bool RepairWeapon()
        {
            if (m_UseItems[Grobal2.U_WEAPON] == null)
            {
                return false;
            }
            var UserItem = m_UseItems[Grobal2.U_WEAPON];
            if (UserItem.wIndex <= 0 || UserItem.DuraMax <= UserItem.Dura)
            {
                return false;
            }
            UserItem.DuraMax -= (ushort)((UserItem.DuraMax - UserItem.Dura) / M2Share.g_Config.nRepairItemDecDura);
            var nDura = HUtil32._MIN(5000, UserItem.DuraMax - UserItem.Dura);
            if (nDura <= 0) return false;
            UserItem.Dura += (ushort)nDura;
            SendMsg(this, Grobal2.RM_DURACHANGE, 1, UserItem.Dura, UserItem.DuraMax, 0, "");
            SysMsg(M2Share.g_sWeaponRepairSuccess, MsgColor.Green, MsgType.Hint);
            return true;
        }

        /// <summary>
        /// 特修武器
        /// </summary>
        /// <returns></returns>
        private bool SuperRepairWeapon()
        {
            if (m_UseItems[Grobal2.U_WEAPON] == null && m_UseItems[Grobal2.U_WEAPON].wIndex <= 0)
            {
                return false;
            }
            m_UseItems[Grobal2.U_WEAPON].Dura = m_UseItems[Grobal2.U_WEAPON].DuraMax;
            SendMsg(this, Grobal2.RM_DURACHANGE, 1, m_UseItems[Grobal2.U_WEAPON].Dura, m_UseItems[Grobal2.U_WEAPON].DuraMax, 0, "");
            SysMsg(M2Share.g_sWeaponRepairSuccess, MsgColor.Green, MsgType.Hint);
            return true;
        }

        private void WinLottery()
        {
            var nGold = 0;
            var nWinLevel = 0;
            var nRate = M2Share.RandomNumber.Random(M2Share.g_Config.nWinLotteryRate);
            if (nRate >= M2Share.g_Config.nWinLottery6Min && nRate <= M2Share.g_Config.nWinLottery6Max)
            {
                if (M2Share.g_Config.nWinLotteryCount < M2Share.g_Config.nNoWinLotteryCount)
                {
                    nGold = M2Share.g_Config.nWinLottery6Gold;
                    nWinLevel = 6;
                    M2Share.g_Config.nWinLotteryLevel6++;
                }
            }
            else if (nRate >= M2Share.g_Config.nWinLottery5Min && nRate <= M2Share.g_Config.nWinLottery5Max)
            {
                if (M2Share.g_Config.nWinLotteryCount < M2Share.g_Config.nNoWinLotteryCount)
                {
                    nGold = M2Share.g_Config.nWinLottery5Gold;
                    nWinLevel = 5;
                    M2Share.g_Config.nWinLotteryLevel5++;
                }
            }
            else if (nRate >= M2Share.g_Config.nWinLottery4Min && nRate <= M2Share.g_Config.nWinLottery4Max)
            {
                if (M2Share.g_Config.nWinLotteryCount < M2Share.g_Config.nNoWinLotteryCount)
                {
                    nGold = M2Share.g_Config.nWinLottery4Gold;
                    nWinLevel = 4;
                    M2Share.g_Config.nWinLotteryLevel4++;
                }
            }
            else if (nRate >= M2Share.g_Config.nWinLottery3Min && nRate <= M2Share.g_Config.nWinLottery3Max)
            {
                if (M2Share.g_Config.nWinLotteryCount < M2Share.g_Config.nNoWinLotteryCount)
                {
                    nGold = M2Share.g_Config.nWinLottery3Gold;
                    nWinLevel = 3;
                    M2Share.g_Config.nWinLotteryLevel3++;
                }
            }
            else if (nRate >= M2Share.g_Config.nWinLottery2Min && nRate <= M2Share.g_Config.nWinLottery2Max)
            {
                if (M2Share.g_Config.nWinLotteryCount < M2Share.g_Config.nNoWinLotteryCount)
                {
                    nGold = M2Share.g_Config.nWinLottery2Gold;
                    nWinLevel = 2;
                    M2Share.g_Config.nWinLotteryLevel2++;
                }
            }
            else if (nRate == M2Share.g_Config.nWinLottery1Min + M2Share.g_Config.nWinLottery1Max)
            {
                if (M2Share.g_Config.nWinLotteryCount < M2Share.g_Config.nNoWinLotteryCount)
                {
                    nGold = M2Share.g_Config.nWinLottery1Gold;
                    nWinLevel = 1;
                    M2Share.g_Config.nWinLotteryLevel1++;
                }
            }
            if (nGold > 0)
            {
                switch (nWinLevel)
                {
                    case 1:
                        SysMsg(M2Share.g_sWinLottery1Msg, MsgColor.Green, MsgType.Hint);
                        break;
                    case 2:
                        SysMsg(M2Share.g_sWinLottery2Msg, MsgColor.Green, MsgType.Hint);
                        break;
                    case 3:
                        SysMsg(M2Share.g_sWinLottery3Msg, MsgColor.Green, MsgType.Hint);
                        break;
                    case 4:
                        SysMsg(M2Share.g_sWinLottery4Msg, MsgColor.Green, MsgType.Hint);
                        break;
                    case 5:
                        SysMsg(M2Share.g_sWinLottery5Msg, MsgColor.Green, MsgType.Hint);
                        break;
                    case 6:
                        SysMsg(M2Share.g_sWinLottery6Msg, MsgColor.Green, MsgType.Hint);
                        break;
                }
                if (IncGold(nGold))
                {
                    GoldChanged();
                }
                else
                {
                    DropGoldDown(nGold, true, null, null);
                }
            }
            else
            {
                M2Share.g_Config.nNoWinLotteryCount += 500;
                SysMsg(M2Share.g_sNotWinLotteryMsg, MsgColor.Red, MsgType.Hint);
            }
        }

        public override void RecalcAbilitys()
        {
            if (m_nScriptAbilityUpdateLockCount > 0)
            {
                m_boScriptAbilityUpdatePending = true;
                return;
            }

            RecalcAbilitysImmediately();
        }

        public void LockScriptAbilityUpdate()
        {
            if (m_nScriptAbilityUpdateLockCount < int.MaxValue)
            {
                m_nScriptAbilityUpdateLockCount++;
            }
        }

        public bool UpdateScriptAbilitys()
        {
            if (m_nScriptAbilityUpdateLockCount > 0)
            {
                m_nScriptAbilityUpdateLockCount--;
                if (m_nScriptAbilityUpdateLockCount > 0)
                {
                    m_boScriptAbilityUpdatePending = true;
                    return false;
                }
            }

            m_boScriptAbilityUpdatePending = false;
            RecalcAbilitysImmediately();
            return true;
        }

        private void RecalcAbilitysImmediately()
        {
            base.RecalcAbilitys();
            RecalcAdjusBonus();
            ApplyScriptPermanentHumAbilitys();
            ApplyHumGroupItemRates();
            ApplyScriptTemporaryHumAbilityPercentages();
            ApplyScriptTemporaryHumAbilitys();
            TriggerRecalcAbilityFunctionNpc();
            ScriptGroupItemRuntimeService.RecomputeAndTrigger(this);
        }

        private void ApplyScriptPermanentHumAbilitys()
        {
            NormalizePermanentHumAbilityState();
            var values = m_ScriptCommandState?.PermanentHumAbilityValues;
            if (values == null || values.Length < PlayerScriptCommandState.PermanentHumAbilityCount)
            {
                return;
            }

            m_WAbil.AC = ApplyPackedAbilityDelta(m_WAbil.AC, values[0], values[1]);
            m_WAbil.MAC = ApplyPackedAbilityDelta(m_WAbil.MAC, values[2], values[3]);
            m_WAbil.DC = ApplyPackedAbilityDelta(m_WAbil.DC, values[4], values[5]);
            m_WAbil.MC = ApplyPackedAbilityDelta(m_WAbil.MC, values[6], values[7]);
            m_WAbil.SC = ApplyPackedAbilityDelta(m_WAbil.SC, values[8], values[9]);
            m_WAbil.MaxHP = ClampShortUShortAbility(m_WAbil.MaxHP + values[10]);
            m_WAbil.MaxMP = ClampShortUShortAbility(m_WAbil.MaxMP + values[11]);
            m_nInnerDamageReduce = Math.Clamp(m_nInnerDamageReduce + values[12], 0, ushort.MaxValue);
            m_nHealthRecover = ClampUShortAbility(m_nHealthRecover + values[13]);
            m_nSpellRecover = ClampUShortAbility(m_nSpellRecover + values[14]);
            m_nPoisonRecover = ClampUShortAbility(m_nPoisonRecover + values[15]);
            m_btAntiPoison = ClampByteAbility(m_btAntiPoison + values[16]);
            m_nAntiMagic = ClampUShortAbility(m_nAntiMagic + values[17]);
            m_btHitPoint = ClampByteAbility(m_btHitPoint + values[18]);
            m_btSpeedPoint = ClampByteAbility(m_btSpeedPoint + values[19]);
            m_nLuck = Math.Clamp(m_nLuck + values[20], -byte.MaxValue, byte.MaxValue);
            m_nInnerDamageIncrease = Math.Clamp(m_nInnerDamageIncrease + values[21], 0, ushort.MaxValue);
            m_nInnerPowerValue = Math.Clamp(m_nInnerPowerValue + values[22], 0, ushort.MaxValue);
        }

        public enum ScriptSpecialHumAbilityKind
        {
            Thrusting = 0,
            Archery = 1,
            Martial = 2
        }

        public int ApplyScriptSpecialHumAbilityPower(int basePower, ScriptSpecialHumAbilityKind kind)
        {
            var firstIndex = 23 + (int)kind * 2;
            if (firstIndex < 23 || firstIndex + 1 >= PlayerScriptCommandState.PermanentHumAbilityCount)
            {
                return Math.Clamp(basePower, 0, ushort.MaxValue);
            }

            NormalizePermanentHumAbilityState();
            var result = Math.Clamp(basePower, 0, ushort.MaxValue);
            result = ApplyScriptSpecialHumAbilityDelta(result, m_ScriptCommandState?.PermanentHumAbilityValues, firstIndex);
            result = ApplyScriptSpecialHumAbilityPercent(result, m_ScriptTemporaryHumAbilityPercentageValues, firstIndex);
            result = ApplyScriptSpecialHumAbilityDelta(result, m_ScriptTemporaryHumAbilityValues, firstIndex);
            result = ApplyScriptSpecialHumAbilityPercent(result, m_ScriptTemporaryHumAbilityPercentValues, firstIndex);
            return Math.Clamp(result, 0, ushort.MaxValue);
        }

        private static int ApplyScriptSpecialHumAbilityDelta(int basePower, int[] values, int firstIndex)
        {
            if (values == null || values.Length <= firstIndex + 1)
            {
                return basePower;
            }

            return Math.Clamp(basePower + SelectScriptSpecialHumAbilityRangeValue(values[firstIndex], values[firstIndex + 1]), 0, ushort.MaxValue);
        }

        private static int ApplyScriptSpecialHumAbilityPercent(int basePower, int[] values, int firstIndex)
        {
            if (values == null || values.Length <= firstIndex + 1 || basePower <= 0)
            {
                return basePower;
            }

            var percent = SelectScriptSpecialHumAbilityRangeValue(values[firstIndex], values[firstIndex + 1]);
            if (percent == 0)
            {
                return basePower;
            }

            long adjusted = basePower + basePower * (long)percent / 100;
            return (int)Math.Clamp(adjusted, 0, ushort.MaxValue);
        }

        private static int SelectScriptSpecialHumAbilityRangeValue(int lowValue, int highValue)
        {
            if (lowValue == 0 && highValue == 0)
            {
                return 0;
            }

            var low = Math.Min(lowValue, highValue);
            var high = Math.Max(lowValue, highValue);
            if (low == high)
            {
                return low;
            }

            var span = (long)high - low + 1;
            if (span <= 1)
            {
                return low;
            }

            return low + M2Share.RandomNumber.Random((int)Math.Min(span, int.MaxValue));
        }

        private void ApplyHumGroupItemRates()
        {
            m_WAbil.MaxHP = ApplyUShortAbilityPercent(m_WAbil.MaxHP, GetTotalHumGroupItemRate(1));
            m_WAbil.MaxMP = ApplyUShortAbilityPercent(m_WAbil.MaxMP, GetTotalHumGroupItemRate(2));
            m_WAbil.AC = ApplyPackedAbilityPercent(m_WAbil.AC, GetTotalHumGroupItemRate(3), GetTotalHumGroupItemRate(4));
            m_WAbil.MAC = ApplyPackedAbilityPercent(m_WAbil.MAC, GetTotalHumGroupItemRate(5), GetTotalHumGroupItemRate(6));
            m_WAbil.DC = ApplyPackedAbilityPercent(m_WAbil.DC, GetTotalHumGroupItemRate(7), GetTotalHumGroupItemRate(8));
            m_WAbil.MC = ApplyPackedAbilityPercent(m_WAbil.MC, GetTotalHumGroupItemRate(9), GetTotalHumGroupItemRate(10));
            m_WAbil.SC = ApplyPackedAbilityPercent(m_WAbil.SC, GetTotalHumGroupItemRate(11), GetTotalHumGroupItemRate(12));
            m_btHitPoint = ApplyByteAbilityPercent(m_btHitPoint, GetTotalHumGroupItemRate(13));
            m_btSpeedPoint = ApplyByteAbilityPercent(m_btSpeedPoint, GetTotalHumGroupItemRate(14));
            m_nAntiMagic = ApplyUShortAbilityPercent(m_nAntiMagic, GetTotalHumGroupItemRate(15));
            m_btAntiPoison = ApplyByteAbilityPercent(m_btAntiPoison, GetTotalHumGroupItemRate(16));
            m_nPoisonRecover = ApplyUShortAbilityPercent(m_nPoisonRecover, GetTotalHumGroupItemRate(17));
            m_nHealthRecover = ApplyUShortAbilityPercent(m_nHealthRecover, GetTotalHumGroupItemRate(18));
            m_nSpellRecover = ApplyUShortAbilityPercent(m_nSpellRecover, GetTotalHumGroupItemRate(19));
        }

        private void ApplyScriptTemporaryHumAbilityPercentages()
        {
            if (m_ScriptTemporaryHumAbilityPercentageValues == null
                || m_ScriptTemporaryHumAbilityPercentageValues.Length < ScriptTemporaryHumAbilityPercentageCount)
            {
                return;
            }

            var percentValues = m_ScriptTemporaryHumAbilityPercentageValues;
            m_WAbil.AC = ApplyPackedAbilityPercent(m_WAbil.AC, percentValues[0], percentValues[1]);
            m_WAbil.MAC = ApplyPackedAbilityPercent(m_WAbil.MAC, percentValues[2], percentValues[3]);
            m_WAbil.DC = ApplyPackedAbilityPercent(m_WAbil.DC, percentValues[4], percentValues[5]);
            m_WAbil.MC = ApplyPackedAbilityPercent(m_WAbil.MC, percentValues[6], percentValues[7]);
            m_WAbil.SC = ApplyPackedAbilityPercent(m_WAbil.SC, percentValues[8], percentValues[9]);
            m_WAbil.MaxHP = ApplyUShortAbilityPercent(m_WAbil.MaxHP, percentValues[10]);
            m_WAbil.MaxMP = ApplyUShortAbilityPercent(m_WAbil.MaxMP, percentValues[11]);
            m_nInnerDamageReduce = ApplyUnsignedAbilityPercent(m_nInnerDamageReduce, percentValues[12], ushort.MaxValue);
            m_nHealthRecover = ApplyUShortAbilityPercent(m_nHealthRecover, percentValues[13]);
            m_nSpellRecover = ApplyUShortAbilityPercent(m_nSpellRecover, percentValues[14]);
            m_nPoisonRecover = ApplyUShortAbilityPercent(m_nPoisonRecover, percentValues[15]);
            m_btAntiPoison = ApplyByteAbilityPercent(m_btAntiPoison, percentValues[16]);
            m_nAntiMagic = ApplyUShortAbilityPercent(m_nAntiMagic, percentValues[17]);
            m_btHitPoint = ApplyByteAbilityPercent(m_btHitPoint, percentValues[18]);
            m_btSpeedPoint = ApplyByteAbilityPercent(m_btSpeedPoint, percentValues[19]);
            m_nLuck = ApplySignedAbilityPercent(m_nLuck, percentValues[20], -byte.MaxValue, byte.MaxValue);
            m_nInnerDamageIncrease = ApplyUnsignedAbilityPercent(m_nInnerDamageIncrease, percentValues[21], ushort.MaxValue);
            m_nInnerPowerValue = ApplyUnsignedAbilityPercent(m_nInnerPowerValue, percentValues[22], ushort.MaxValue);
        }

        private void ApplyScriptTemporaryHumAbilitys()
        {
            if (m_ScriptTemporaryHumAbilityValues != null && m_ScriptTemporaryHumAbilityValues.Length >= ScriptTemporaryHumAbilityCount)
            {
                var values = m_ScriptTemporaryHumAbilityValues;
                m_WAbil.AC = ApplyPackedAbilityDelta(m_WAbil.AC, values[0], values[1]);
                m_WAbil.MAC = ApplyPackedAbilityDelta(m_WAbil.MAC, values[2], values[3]);
                m_WAbil.DC = ApplyPackedAbilityDelta(m_WAbil.DC, values[4], values[5]);
                m_WAbil.MC = ApplyPackedAbilityDelta(m_WAbil.MC, values[6], values[7]);
                m_WAbil.SC = ApplyPackedAbilityDelta(m_WAbil.SC, values[8], values[9]);
                m_WAbil.MaxHP = ClampShortUShortAbility(m_WAbil.MaxHP + values[10]);
                m_WAbil.MaxMP = ClampShortUShortAbility(m_WAbil.MaxMP + values[11]);
                m_nInnerDamageReduce = Math.Clamp(m_nInnerDamageReduce + values[12], 0, ushort.MaxValue);
                m_nHealthRecover = ClampUShortAbility(m_nHealthRecover + values[13]);
                m_nSpellRecover = ClampUShortAbility(m_nSpellRecover + values[14]);
                m_nPoisonRecover = ClampUShortAbility(m_nPoisonRecover + values[15]);
                m_btAntiPoison = ClampByteAbility(m_btAntiPoison + values[16]);
                m_nAntiMagic = ClampUShortAbility(m_nAntiMagic + values[17]);
                m_btHitPoint = ClampByteAbility(m_btHitPoint + values[18]);
                m_btSpeedPoint = ClampByteAbility(m_btSpeedPoint + values[19]);
                m_nLuck = Math.Clamp(m_nLuck + values[20], -byte.MaxValue, byte.MaxValue);
                m_nInnerDamageIncrease = Math.Clamp(m_nInnerDamageIncrease + values[21], 0, ushort.MaxValue);
                m_nInnerPowerValue = Math.Clamp(m_nInnerPowerValue + values[22], 0, ushort.MaxValue);
            }

            if (m_ScriptTemporaryHumAbilityPercentValues != null && m_ScriptTemporaryHumAbilityPercentValues.Length >= ScriptTemporaryHumAbilityCount)
            {
                var percentValues = m_ScriptTemporaryHumAbilityPercentValues;
                m_WAbil.AC = ApplyPackedAbilityPercent(m_WAbil.AC, percentValues[0], percentValues[1]);
                m_WAbil.MAC = ApplyPackedAbilityPercent(m_WAbil.MAC, percentValues[2], percentValues[3]);
                m_WAbil.DC = ApplyPackedAbilityPercent(m_WAbil.DC, percentValues[4], percentValues[5]);
                m_WAbil.MC = ApplyPackedAbilityPercent(m_WAbil.MC, percentValues[6], percentValues[7]);
                m_WAbil.SC = ApplyPackedAbilityPercent(m_WAbil.SC, percentValues[8], percentValues[9]);
                m_WAbil.MaxHP = ApplyUShortAbilityPercent(m_WAbil.MaxHP, percentValues[10]);
                m_WAbil.MaxMP = ApplyUShortAbilityPercent(m_WAbil.MaxMP, percentValues[11]);
                m_nInnerDamageReduce = ApplyUnsignedAbilityPercent(m_nInnerDamageReduce, percentValues[12], ushort.MaxValue);
                m_nHealthRecover = ApplyUShortAbilityPercent(m_nHealthRecover, percentValues[13]);
                m_nSpellRecover = ApplyUShortAbilityPercent(m_nSpellRecover, percentValues[14]);
                m_nPoisonRecover = ApplyUShortAbilityPercent(m_nPoisonRecover, percentValues[15]);
                m_btAntiPoison = ApplyByteAbilityPercent(m_btAntiPoison, percentValues[16]);
                m_nAntiMagic = ApplyUShortAbilityPercent(m_nAntiMagic, percentValues[17]);
                m_btHitPoint = ApplyByteAbilityPercent(m_btHitPoint, percentValues[18]);
                m_btSpeedPoint = ApplyByteAbilityPercent(m_btSpeedPoint, percentValues[19]);
                m_nLuck = ApplySignedAbilityPercent(m_nLuck, percentValues[20], -byte.MaxValue, byte.MaxValue);
                m_nInnerDamageIncrease = ApplyUnsignedAbilityPercent(m_nInnerDamageIncrease, percentValues[21], ushort.MaxValue);
                m_nInnerPowerValue = ApplyUnsignedAbilityPercent(m_nInnerPowerValue, percentValues[22], ushort.MaxValue);
            }

            m_WAbil.MaxWeight = ClampUShortAbility(m_WAbil.MaxWeight + m_nAddMaxBagWeight);

            if (m_WAbil.HP > m_WAbil.MaxHP)
            {
                m_WAbil.HP = m_WAbil.MaxHP;
            }
            if (m_WAbil.MP > m_WAbil.MaxMP)
            {
                m_WAbil.MP = m_WAbil.MaxMP;
            }
        }

        private static int ApplyPackedAbilityDelta(int ability, int lowDelta, int highDelta)
        {
            return HUtil32.MakeLong(
                Math.Clamp(HUtil32.LoWord(ability) + lowDelta, 0, M2Share.MAXHUMPOWER),
                Math.Clamp(HUtil32.HiWord(ability) + highDelta, 0, M2Share.MAXHUMPOWER));
        }

        private static int ApplyPackedAbilityPercent(int ability, int lowPercent, int highPercent)
        {
            return HUtil32.MakeLong(
                ApplyUnsignedAbilityPercent(HUtil32.LoWord(ability), lowPercent, M2Share.MAXHUMPOWER),
                ApplyUnsignedAbilityPercent(HUtil32.HiWord(ability), highPercent, M2Share.MAXHUMPOWER));
        }

        private static ushort ApplyUShortAbilityPercent(ushort value, int percent)
        {
            return (ushort)ApplyUnsignedAbilityPercent(value, percent, ushort.MaxValue);
        }

        private static byte ApplyByteAbilityPercent(byte value, int percent)
        {
            return (byte)ApplyUnsignedAbilityPercent(value, percent, byte.MaxValue);
        }

        private static int ApplyUnsignedAbilityPercent(int value, int percent, int maxValue)
        {
            if (percent == 0 || value == 0)
            {
                return Math.Clamp(value, 0, maxValue);
            }

            long adjusted = value + value * (long)percent / 100;
            return (int)Math.Clamp(adjusted, 0, maxValue);
        }

        private static int ApplySignedAbilityPercent(int value, int percent, int minValue, int maxValue)
        {
            if (percent == 0 || value == 0)
            {
                return Math.Clamp(value, minValue, maxValue);
            }

            long adjusted = value + value * (long)percent / 100;
            return (int)Math.Clamp(adjusted, minValue, maxValue);
        }

        private static ushort ClampShortUShortAbility(int value)
        {
            return (ushort)Math.Clamp(value, 0, short.MaxValue);
        }

        private static ushort ClampUShortAbility(int value)
        {
            return (ushort)Math.Clamp(value, 0, ushort.MaxValue);
        }

        private static byte ClampByteAbility(int value)
        {
            return (byte)Math.Clamp(value, 0, byte.MaxValue);
        }

        private bool ClearExpiredScriptTemporaryHumAbilitys()
        {
            var needRecalc = ClearExpiredScriptHumNewValues();
            needRecalc = ClearExpiredScriptSpeeds() || needRecalc;
            var nowTick = HUtil32.GetTickCount();
            needRecalc = ClearExpiredScriptTemporaryHumAbilityArray(
                m_ScriptTemporaryHumAbilityValues,
                m_ScriptTemporaryHumAbilityTimes,
                nowTick,
                needRecalc);
            needRecalc = ClearExpiredScriptTemporaryHumAbilityArray(
                m_ScriptTemporaryHumAbilityPercentValues,
                m_ScriptTemporaryHumAbilityPercentTimes,
                nowTick,
                needRecalc);
            return ClearExpiredScriptTemporaryHumAbilityArray(
                m_ScriptTemporaryHumAbilityPercentageValues,
                m_ScriptTemporaryHumAbilityPercentageTimes,
                nowTick,
                needRecalc);
        }

        private static bool ClearExpiredScriptTemporaryHumAbilityArray(int[] values, int[] times, int nowTick, bool needRecalc)
        {
            if (values == null || times == null || times.Length < values.Length)
            {
                return needRecalc;
            }

            for (var i = 0; i < values.Length; i++)
            {
                if (values[i] != 0
                    && times[i] > 0
                    && nowTick > times[i])
                {
                    values[i] = 0;
                    times[i] = 0;
                    needRecalc = true;
                }
            }

            return needRecalc;
        }

        private bool ClearExpiredScriptHumNewValues()
        {
            var nowTick = HUtil32.GetTickCount();
            var needRecalc = ClearExpiredScriptItemNewValues(nowTick);
            needRecalc = ClearExpiredScriptHumGroupItemRates() || needRecalc;
            if (m_ScriptHumNewValueValues == null
                || m_ScriptHumNewValueTimes == null
                || m_ScriptHumNewValueTimes.Length < m_ScriptHumNewValueValues.Length)
            {
                return needRecalc;
            }

            for (var i = 0; i < m_ScriptHumNewValueValues.Length; i++)
            {
                if (m_ScriptHumNewValueValues[i] != 0
                    && m_ScriptHumNewValueTimes[i] > 0
                    && nowTick > m_ScriptHumNewValueTimes[i])
                {
                    m_ScriptHumNewValueValues[i] = 0;
                    m_ScriptHumNewValueTimes[i] = 0;
                    needRecalc = true;
                }
            }

            return needRecalc;
        }

        private bool ClearExpiredScriptItemNewValues(int nowTick)
        {
            var needRecalc = false;
            needRecalc = ClearExpiredScriptItemNewValues(m_UseItems, nowTick, needRecalc);
            needRecalc = ClearExpiredScriptItemNewValues(m_ItemList, nowTick, needRecalc);
            needRecalc = ClearExpiredScriptItemNewValues(m_StorageItemList, nowTick, needRecalc);
            return ClearExpiredScriptItemNewValues(m_UnlimitedStorageItemList, nowTick, needRecalc);
        }

        private static bool ClearExpiredScriptItemNewValues(IEnumerable<TUserItem> items, int nowTick, bool needRecalc)
        {
            if (items == null)
            {
                return needRecalc;
            }

            foreach (var item in items)
            {
                if (item?.ScriptNewItemValues == null
                    || item.ScriptNewItemValueTimes == null
                    || item.ScriptNewItemValueTimes.Length < item.ScriptNewItemValues.Length)
                {
                    continue;
                }

                for (var i = 0; i < item.ScriptNewItemValues.Length; i++)
                {
                    if (item.ScriptNewItemValues[i] != 0
                        && item.ScriptNewItemValueTimes[i] > 0
                        && nowTick > item.ScriptNewItemValueTimes[i])
                    {
                        item.ScriptNewItemValues[i] = 0;
                        item.ScriptNewItemValueTimes[i] = 0;
                        needRecalc = true;
                    }
                }
            }

            return needRecalc;
        }

        private bool ClearExpiredScriptHumGroupItemRates()
        {
            if (m_ScriptHumGroupItemRateValues == null
                || m_ScriptHumGroupItemRateTimes == null
                || m_ScriptHumGroupItemRateTimes.Length < m_ScriptHumGroupItemRateValues.Length)
            {
                return false;
            }

            var nowTick = HUtil32.GetTickCount();
            var needRecalc = false;
            for (var i = 0; i < m_ScriptHumGroupItemRateValues.Length; i++)
            {
                if (m_ScriptHumGroupItemRateValues[i] != 0
                    && m_ScriptHumGroupItemRateTimes[i] > 0
                    && nowTick > m_ScriptHumGroupItemRateTimes[i])
                {
                    m_ScriptHumGroupItemRateValues[i] = 0;
                    m_ScriptHumGroupItemRateTimes[i] = 0;
                    needRecalc = true;
                }
            }

            return needRecalc;
        }

        public int GetScriptHumNewValue(int valueType)
        {
            return valueType >= 0
                && valueType < ScriptHumNewValueCount
                && m_ScriptHumNewValueValues != null
                && valueType < m_ScriptHumNewValueValues.Length
                ? m_ScriptHumNewValueValues[valueType]
                : 0;
        }

        public int GetTotalHumNewValue(int valueType)
        {
            if (valueType < 0 || valueType >= ScriptHumNewValueCount)
            {
                return 0;
            }

            var total = GetScriptHumNewValue(valueType);
            if (m_UseItems == null)
            {
                return total;
            }

            for (var i = 0; i < m_UseItems.Length; i++)
            {
                total += GetUserItemHumNewValue(m_UseItems[i], valueType);
            }

            return total;
        }

        public void ClearScriptHumGroupItemRates()
        {
            if (m_ScriptHumGroupItemRateValues != null)
            {
                Array.Clear(m_ScriptHumGroupItemRateValues, 0, m_ScriptHumGroupItemRateValues.Length);
            }
            if (m_ScriptHumGroupItemRateTimes != null)
            {
                Array.Clear(m_ScriptHumGroupItemRateTimes, 0, m_ScriptHumGroupItemRateTimes.Length);
            }
        }

        public int GetScriptHumGroupItemRate(int valueType)
        {
            return valueType >= 0
                && valueType < ScriptHumGroupItemRateCount
                && m_ScriptHumGroupItemRateValues != null
                && valueType < m_ScriptHumGroupItemRateValues.Length
                ? m_ScriptHumGroupItemRateValues[valueType]
                : 0;
        }

        public int GetTotalHumGroupItemRate(int valueType)
        {
            if (valueType < 0 || valueType >= ScriptHumGroupItemRateCount)
            {
                return 0;
            }

            var total = GetScriptHumGroupItemRate(valueType);
            if (m_UseItems == null)
            {
                return total;
            }

            for (var i = 0; i < m_UseItems.Length; i++)
            {
                total += GetUserItemHumGroupItemRate(m_UseItems[i], valueType);
            }

            return total;
        }

        private static int GetUserItemHumGroupItemRate(TUserItem userItem, int valueType)
        {
            return GetUserItemNewValue(userItem, valueType);
        }

        private static int GetUserItemHumNewValue(TUserItem userItem, int valueType)
        {
            if (userItem == null || userItem.wIndex <= 0 || valueType < 0)
            {
                return 0;
            }

            if (valueType == 14)
            {
                return userItem.DuraMax / 1000;
            }

            return GetUserItemNewValue(userItem, valueType);
        }

        public static int GetUserItemNewValue(TUserItem userItem, int valueType)
        {
            if (userItem == null || userItem.wIndex <= 0 || valueType < 0)
            {
                return 0;
            }

            var total = userItem.btValue != null && valueType < userItem.btValue.Length
                ? userItem.btValue[valueType]
                : 0;
            if (userItem.ScriptNewItemValues != null && valueType < userItem.ScriptNewItemValues.Length)
            {
                total += userItem.ScriptNewItemValues[valueType];
            }

            return total;
        }

        protected override void UpdateVisibleGay(TBaseObject BaseObject)
        {
            var boIsVisible = false;
            TVisibleBaseObject VisibleBaseObject;
            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT || BaseObject.m_Master != null)
            {
                m_boIsVisibleActive = true;// 如果是人物或宝宝则置TRUE
            }
            for (var i = 0; i < m_VisibleActors.Count; i++)
            {
                VisibleBaseObject = m_VisibleActors[i];
                if (VisibleBaseObject.BaseObject == BaseObject)
                {
                    VisibleBaseObject.nVisibleFlag = 1;
                    boIsVisible = true;
                    break;
                }
            }
            if (boIsVisible)
            {
                return;
            }
            VisibleBaseObject = new TVisibleBaseObject
            {
                nVisibleFlag = 2,
                BaseObject = BaseObject
            };
            m_VisibleActors.Add(VisibleBaseObject);
            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                SendWhisperMsg(BaseObject as TPlayObject);
            }
        }

        public override void SearchViewRange()
        {
            if (VisibilityGridBridge.TryApplyAuthority(this, includeItems: true, includeEvents: true, excludeDeath: false))
            {
                return;
            }

            MapCellinfo MapCellInfo;
            TBaseObject BaseObject = null;
            Event MapEvent = null;
            for (var i = m_VisibleItems.Count - 1; i >= 0; i--)
            {
                m_VisibleItems[i].nVisibleFlag = 0;
            }
            for (var i = m_VisibleEvents.Count - 1; i >= 0; i--)
            {
                m_VisibleEvents[i].nVisibleFlag = 0;
            }
            for (var i = m_VisibleActors.Count - 1; i >= 0; i--)
            {
                m_VisibleActors[i].nVisibleFlag = 0;
            }
            var nStartX = m_nCurrX - m_nViewRange;
            var nEndX = m_nCurrX + m_nViewRange;
            var nStartY = m_nCurrY - m_nViewRange;
            var nEndY = m_nCurrY + m_nViewRange;
            try
            {
                for (var n20 = nStartX; n20 <= nEndX; n20++)
                {
                    for (var n1C = nStartY; n1C <= nEndY; n1C++)
                    {
                        var mapCell = false;
                        MapCellInfo = m_PEnvir.GetMapCellInfo(n20, n1C, ref mapCell);
                        if (mapCell && MapCellInfo.ObjList != null)
                        {
                            var nIdx = 0;
                            while (true)
                            {
                                if (MapCellInfo.Count <= nIdx)
                                {
                                    break;
                                }
                                var OSObject = MapCellInfo.ObjList[nIdx];
                                if (OSObject != null)
                                {
                                    if (OSObject.CellType == CellType.OS_MOVINGOBJECT)
                                    {
                                        if ((HUtil32.GetTickCount() - OSObject.dwAddTime) >= 60 * 1000)
                                        {
                                            Dispose(OSObject);
                                            MapCellInfo.Remove(nIdx);
                                            if (MapCellInfo.Count > 0)
                                            {
                                                continue;
                                            }
                                            MapCellInfo.Dispose();
                                            break;
                                        }
                                        BaseObject = (TBaseObject)OSObject.CellObj;
                                        if (BaseObject != null && !BaseObject.m_boInvisible)
                                        {
                                            if (!BaseObject.m_boGhost && !BaseObject.m_boFixedHideMode && !BaseObject.m_boObMode)
                                            {
                                                if (m_btRaceServer < Grobal2.RC_ANIMAL || m_Master != null || m_boCrazyMode || m_boNastyMode || m_boWantRefMsg || BaseObject.m_Master != null && Math.Abs(BaseObject.m_nCurrX - m_nCurrX) <= 3 && Math.Abs(BaseObject.m_nCurrY - m_nCurrY) <= 3 || BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                                {
                                                    UpdateVisibleGay(BaseObject);
                                                }
                                            }
                                        }
                                    }
                                    if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                    {
                                        if (OSObject.CellType == CellType.OS_ITEMOBJECT)
                                        {
                                            if ((HUtil32.GetTickCount() - OSObject.dwAddTime) > M2Share.g_Config.dwClearDropOnFloorItemTime)// 60 * 60 * 1000
                                            {
                                                Dispose(OSObject.CellObj);
                                                Dispose(OSObject);
                                                MapCellInfo.Remove(nIdx);
                                                if (MapCellInfo.Count > 0)
                                                {
                                                    continue;
                                                }
                                                MapCellInfo.Dispose();
                                                break;
                                            }
                                            var MapItem = (MapItem)OSObject.CellObj;
                                            UpdateVisibleItem(n20, n1C, MapItem);
                                            if (MapItem.OfBaseObject != null || MapItem.DropBaseObject != null)
                                            {
                                                if ((HUtil32.GetTickCount() - MapItem.CanPickUpTick) > M2Share.g_Config.dwFloorItemCanPickUpTime) // 2 * 60 * 1000
                                                {
                                                    MapItem.OfBaseObject = null;
                                                    MapItem.DropBaseObject = null;
                                                }
                                                else
                                                {
                                                    if (MapItem.OfBaseObject as TBaseObject != null)
                                                    {
                                                        if ((MapItem.OfBaseObject as TBaseObject).m_boGhost)
                                                        {
                                                            MapItem.OfBaseObject = null;
                                                        }
                                                    }
                                                    if (MapItem.DropBaseObject as TBaseObject != null)
                                                    {
                                                        if ((MapItem.DropBaseObject as TBaseObject).m_boGhost)
                                                        {
                                                            MapItem.DropBaseObject = null;
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                        if (OSObject.CellType == CellType.OS_EVENTOBJECT)
                                        {
                                            MapEvent = (Event)OSObject.CellObj;
                                            if (MapEvent.m_boVisible)
                                            {
                                                UpdateVisibleEvent(n20, n1C, MapEvent);
                                            }
                                        }
                                    }
                                }
                                nIdx++;
                            }
                        }
                    }
                }
                var n18 = 0;
                while (true)
                {
                    if (m_VisibleActors.Count <= n18)
                    {
                        break;
                    }
                    var VisibleBaseObject = m_VisibleActors[n18];
                    if (VisibleBaseObject.nVisibleFlag == 0)
                    {
                        if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                        {
                            BaseObject = VisibleBaseObject.BaseObject;
                            if (!BaseObject.m_boFixedHideMode && !BaseObject.m_boGhost)//防止人物退出时发送重复的消息占用带宽，人物进入隐身模式时人物不消失问题
                            {
                                SendMsg(BaseObject, Grobal2.RM_DISAPPEAR, 0, 0, 0, 0, "");
                            }
                        }
                        m_VisibleActors.RemoveAt(n18);
                        Dispose(VisibleBaseObject);
                        continue;
                    }
                    if (m_btRaceServer == Grobal2.RC_PLAYOBJECT && VisibleBaseObject.nVisibleFlag == 2)
                    {
                        BaseObject = VisibleBaseObject.BaseObject;
                        if (BaseObject != this)
                        {
                            if (BaseObject.m_boDeath)
                            {
                                if (BaseObject.m_boSkeleton)
                                {
                                    SendMsg(BaseObject, Grobal2.RM_SKELETON, BaseObject.m_btDirection, BaseObject.m_nCurrX, BaseObject.m_nCurrY, 0, "");
                                }
                                else
                                {
                                    SendMsg(BaseObject, Grobal2.RM_DEATH, BaseObject.m_btDirection, BaseObject.m_nCurrX, BaseObject.m_nCurrY, 0, "");
                                }
                            }
                            else
                            {
                                SendMsg(BaseObject, Grobal2.RM_TURN, BaseObject.m_btDirection, BaseObject.m_nCurrX, BaseObject.m_nCurrY, 0, BaseObject.GetShowName());
                            }
                        }
                    }
                    n18++;
                }

                var I = 0;
                while (true)
                {
                    if (m_VisibleItems.Count <= I)
                    {
                        break;
                    }
                    var VisibleMapItem = m_VisibleItems[I];
                    if (VisibleMapItem.nVisibleFlag == 0)
                    {
                        SendMsg(this, Grobal2.RM_ITEMHIDE, 0, VisibleMapItem.MapItem.Id, VisibleMapItem.nX, VisibleMapItem.nY, "");
                        m_VisibleItems.RemoveAt(I);
                        Dispose(VisibleMapItem);
                        continue;
                    }
                    if (VisibleMapItem.nVisibleFlag == 2)
                    {
                        SendMsg(this, Grobal2.RM_ITEMSHOW, VisibleMapItem.wLooks, VisibleMapItem.MapItem.Id, VisibleMapItem.nX, VisibleMapItem.nY, VisibleMapItem.sName);
                    }
                    I++;
                }
                I = 0;
                while (true)
                {
                    if (m_VisibleEvents.Count <= I)
                    {
                        break;
                    }
                    MapEvent = m_VisibleEvents[I];
                    if (MapEvent.nVisibleFlag == 0)
                    {
                        SendMsg(this, Grobal2.RM_HIDEEVENT, 0, MapEvent.Id, MapEvent.m_nX, MapEvent.m_nY, "");
                        m_VisibleEvents.RemoveAt(I);
                        continue;
                    }
                    if (MapEvent.nVisibleFlag == 2)
                    {
                        SendMsg(this, Grobal2.RM_SHOWEVENT, (short)MapEvent.m_nEventType, MapEvent.Id, HUtil32.MakeLong(MapEvent.m_nX, MapEvent.m_nEventParam), MapEvent.m_nY, "");
                    }
                    I++;
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(e.StackTrace);
                KickException();
            }
            VisibilityGridBridge.CompareLegacy(this, includeItems: true, includeEvents: true, excludeDeath: false);
        }

        /// <summary>
        /// 显示玩家名字
        /// </summary>
        /// <returns></returns>
        public override string GetShowName()
        {
            var result = string.Empty;
            string sShowName;
            var sCharName = string.Empty;
            var sGuildName = string.Empty;
            var sDearName = string.Empty;
            var sMasterName = string.Empty;
            const string sExceptionMsg = "[Exception] TPlayObject::GetShowName";
            try
            {
                if (m_MyGuild != null)
                {
                    var Castle = M2Share.CastleManager.IsCastleMember(this);
                    if (Castle != null)
                    {
                        sGuildName = M2Share.g_sCastleGuildName.Replace("%castlename", Castle.m_sName);
                        sGuildName = sGuildName.Replace("%guildname", m_MyGuild.sGuildName);
                        sGuildName = sGuildName.Replace("%rankname", m_sGuildRankName);
                    }
                    else
                    {
                        Castle = M2Share.CastleManager.InCastleWarArea(this);// 01/25 多城堡
                        if (M2Share.g_Config.boShowGuildName || Castle != null && Castle.IsUnderWar || m_boInFreePKArea)
                        {
                            sGuildName = M2Share.g_sNoCastleGuildName.Replace("%guildname", m_MyGuild.sGuildName);
                            sGuildName = sGuildName.Replace("%rankname", m_sGuildRankName);
                        }
                    }
                }
                if (!M2Share.g_Config.boShowRankLevelName)
                {
                    if (m_btReLevel > 0)
                    {
                        switch (m_btJob)
                        {
                            case M2Share.jWarr:
                                sCharName = M2Share.g_sWarrReNewName.Replace("%chrname", m_sCharName);
                                break;
                            case M2Share.jWizard:
                                sCharName = M2Share.g_sWizardReNewName.Replace("%chrname", m_sCharName);
                                break;
                            case M2Share.jTaos:
                                sCharName = M2Share.g_sTaosReNewName.Replace("%chrname", m_sCharName);
                                break;
                        }
                    }
                    else
                    {
                        sCharName = m_sCharName;
                    }
                }
                else
                {
                    sCharName = format(m_sRankLevelName, m_sCharName);
                }
                if (!string.IsNullOrEmpty(m_sMasterName))
                {
                    if (m_boMaster)
                    {
                        sMasterName = format(M2Share.g_sMasterName, m_sMasterName);
                    }
                    else
                    {
                        sMasterName = format(M2Share.g_sNoMasterName, m_sMasterName);
                    }
                }
                if (!string.IsNullOrEmpty(m_sDearName))
                {
                    if (m_btGender == PlayGender.Man)
                    {
                        sDearName = format(M2Share.g_sManDearName, m_sDearName);
                    }
                    else
                    {
                        sDearName = format(M2Share.g_sWoManDearName, m_sDearName);
                    }
                }
                sShowName = M2Share.g_sHumanShowName.Replace("%chrname", sCharName);
                sShowName = sShowName.Replace("%guildname", sGuildName);
                sShowName = sShowName.Replace("%dearname", sDearName);
                sShowName = sShowName.Replace("%mastername", sMasterName);
                result = sShowName;
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(e.Message);
            }
            return result;
        }

        public override void MakeGhost()
        {
            string sSayMsg;
            TPlayObject Human;
            const string sExceptionMsg = "[Exception] TPlayObject::MakeGhost";
            try
            {
                if (M2Share.g_HighLevelHuman == this)
                {
                    M2Share.g_HighLevelHuman = null;
                }
                if (M2Share.g_HighPKPointHuman == this)
                {
                    M2Share.g_HighPKPointHuman = null;
                }
                if (M2Share.g_HighDCHuman == this)
                {
                    M2Share.g_HighDCHuman = null;
                }
                if (M2Share.g_HighMCHuman == this)
                {
                    M2Share.g_HighMCHuman = null;
                }
                if (M2Share.g_HighSCHuman == this)
                {
                    M2Share.g_HighSCHuman = null;
                }
                if (M2Share.g_HighOnlineHuman == this)
                {
                    M2Share.g_HighOnlineHuman = null;
                }
                // 人物下线后通知配偶，并把对方的相关记录清空
                if (m_DearHuman != null)
                {
                    if (m_btGender == PlayGender.Man)
                    {
                        sSayMsg = M2Share.g_sManLongOutDearOnlineMsg.Replace("%d", m_sDearName);
                        sSayMsg = sSayMsg.Replace("%s", m_sCharName);
                        sSayMsg = sSayMsg.Replace("%m", m_PEnvir.sMapDesc);
                        sSayMsg = sSayMsg.Replace("%x", m_nCurrX.ToString());
                        sSayMsg = sSayMsg.Replace("%y", m_nCurrY.ToString());
                        m_DearHuman.SysMsg(sSayMsg, MsgColor.Red, MsgType.Hint);
                    }
                    else
                    {
                        sSayMsg = M2Share.g_sWoManLongOutDearOnlineMsg.Replace("%d", m_sDearName);
                        sSayMsg = sSayMsg.Replace("%s", m_sCharName);
                        sSayMsg = sSayMsg.Replace("%m", m_PEnvir.sMapDesc);
                        sSayMsg = sSayMsg.Replace("%x", m_nCurrX.ToString());
                        sSayMsg = sSayMsg.Replace("%y", m_nCurrY.ToString());
                        m_DearHuman.SysMsg(sSayMsg, MsgColor.Red, MsgType.Hint);
                    }
                    m_DearHuman.m_DearHuman = null;
                    m_DearHuman = null;
                }
                if (m_MasterHuman != null || m_MasterList.Count > 0)
                {
                    if (m_boMaster)
                    {
                        for (var i = m_MasterList.Count - 1; i >= 0; i--)
                        {
                            Human = m_MasterList[i];
                            sSayMsg = M2Share.g_sMasterLongOutMasterListOnlineMsg.Replace("%s", m_sCharName);
                            sSayMsg = sSayMsg.Replace("%m", m_PEnvir.sMapDesc);
                            sSayMsg = sSayMsg.Replace("%x", m_nCurrX.ToString());
                            sSayMsg = sSayMsg.Replace("%y", m_nCurrY.ToString());
                            Human.SysMsg(sSayMsg, MsgColor.Red, MsgType.Hint);
                            Human.m_MasterHuman = null;
                        }
                    }
                    else
                    {
                        if (m_MasterHuman == null)
                        {
                            return;
                        }
                        sSayMsg = M2Share.g_sMasterListLongOutMasterOnlineMsg.Replace("%d", m_sMasterName);
                        sSayMsg = sSayMsg.Replace("%s", m_sCharName);
                        sSayMsg = sSayMsg.Replace("%m", m_PEnvir.sMapDesc);
                        sSayMsg = sSayMsg.Replace("%x", m_nCurrX.ToString());
                        sSayMsg = sSayMsg.Replace("%y", m_nCurrY.ToString());
                        m_MasterHuman.SysMsg(sSayMsg, MsgColor.Red, MsgType.Hint);
                        // 如果为大徒弟则将对方的记录清空
                        if (m_MasterHuman.m_sMasterName == m_sCharName)
                        {
                            m_MasterHuman.m_MasterHuman = null;
                        }
                        for (var i = 0; i < m_MasterHuman.m_MasterList.Count; i++)
                        {
                            if (m_MasterHuman.m_MasterList[i] == this)
                            {
                                m_MasterHuman.m_MasterList.RemoveAt(i);
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(e.Message);
            }
            M2Share.RuntimeServices.DuelChallenges?.HandlePlayerLogout(this);
            M2Share.RuntimeServices.Shooter?.RemoveAllForOwner(this, save: false);
            base.MakeGhost();
        }

        protected override void ScatterBagItems(TBaseObject ItemOfCreat)
        {
            const int DropWide = 2;
            TUserItem pu;
            const string sExceptionMsg = "[Exception] TPlayObject::ScatterBagItems";
            IList<TDeleteItem> DelList = null;
            if (m_boAngryRing || m_boNoDropItem || m_PEnvir.Flag.boNODROPITEM)
            {
                return;// 不死戒指
            }
            var deathPenaltyDropMode = m_DeathPenaltyDropModeOverride;
            var boDropall = M2Share.g_Config.boDieRedScatterBagAll
                && (deathPenaltyDropMode.HasValue
                    ? deathPenaltyDropMode.Value == GameSvr.Scripting.DeathPenaltyDropMode.Red
                    : PKLevel() >= 2);
            try
            {
                for (var i = m_ItemList.Count - 1; i >= 0; i--)
                {
                    if (boDropall || M2Share.RandomNumber.Random(M2Share.g_Config.nDieScatterBagRate) == 0)
                    {
                        if (HasStandardItemBindFlag(m_ItemList[i], GoodItem.BindDontDeathDrop))
                        {
                            continue;
                        }
                        if (DropItemDown(m_ItemList[i], DropWide, true, ItemOfCreat, this))
                        {
                            pu = m_ItemList[i];
                            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                            {
                                if (DelList == null)
                                {
                                    DelList = new List<TDeleteItem>();
                                }
                                DelList.Add(new TDeleteItem()
                                {
                                    sItemName = M2Share.UserEngine.GetStdItemName(pu.wIndex),
                                    MakeIndex = pu.MakeIndex
                                });
                            }
                            Dispose(m_ItemList[i]);
                            m_ItemList.RemoveAt(i);
                        }
                    }
                }
                if (DelList != null)
                {
                    var ObjectId = HUtil32.Sequence();
                    M2Share.ObjectManager.AddOhter(ObjectId, DelList);
                    this.SendMsg(this, Grobal2.RM_SENDDELITEMLIST, 0, ObjectId, 0, 0, "");
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
        }
    }
}
