using GameSvr.CommandSystem;
using GameSvr.Configs;
using GameSvr.Runtime;
using GameSvr.Scripting;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public struct TItemBind
    {
        public int nMakeIdex;
        public int nItemIdx;
        public string sBindName;
    }

    public readonly struct TMissionTargetPoint
    {
        public TMissionTargetPoint(short x, short y)
        {
            X = x;
            Y = y;
        }

        public short X { get; }

        public short Y { get; }
    }

    public static class M2Share
    {
        private static readonly GameRuntimeServices s_runtimeServices = new();
        private static readonly AsyncLocal<RuntimeServicesOverrideFrame> s_runtimeServicesOverride = new();

        public static GameRuntimeServices RuntimeServices
            => s_runtimeServicesOverride.Value?.Services ?? s_runtimeServices;

        internal static IDisposable PushRuntimeServicesForTesting(GameRuntimeServices services)
        {
            ArgumentNullException.ThrowIfNull(services);
            var scopeToken = new object();
            var frame = new RuntimeServicesOverrideFrame(services, s_runtimeServicesOverride.Value, scopeToken);
            s_runtimeServicesOverride.Value = frame;
            return new RuntimeServicesOverrideScope(scopeToken);
        }

        internal static void SetShooterRuntimeForTesting(ShooterRuntimeService value)
            => SetRuntimeServicesForTesting(RuntimeServices.WithShooter(value));

        internal static void SetAreaFlagRuntimeForTesting(AreaFlagRuntimeService value)
            => SetRuntimeServicesForTesting(RuntimeServices.WithAreaFlags(value));

        internal static void SetGmeRuntimeForTesting(GmeRuntimeService value)
            => SetRuntimeServicesForTesting(RuntimeServices.WithGme(value));

        internal static void SetEventMapRuntimeForTesting(EventMapRuntimeService value)
            => SetRuntimeServicesForTesting(RuntimeServices.WithEventMaps(value));

        internal static void SetItemEventRuntimeForTesting(ItemEventRuntimeService value)
            => SetRuntimeServicesForTesting(RuntimeServices.WithItemEvents(value));

        internal static void SetDuelChallengeRuntimeForTesting(DuelChallengeRuntimeService value)
            => SetRuntimeServicesForTesting(RuntimeServices.WithDuelChallenges(value));

        internal static void SetNationRuntimeForTesting(NationRuntimeService value)
            => SetRuntimeServicesForTesting(RuntimeServices.WithNations(value));

        internal static void SetEctypeRuntimeForTesting(ScriptEctypeRuntimeService value)
            => SetRuntimeServicesForTesting(RuntimeServices.WithEctypes(value));

        private static void SetRuntimeServicesForTesting(GameRuntimeServices services)
        {
            var frame = s_runtimeServicesOverride.Value;
            if (frame?.IsScoped == true)
            {
                s_runtimeServicesOverride.Value = new RuntimeServicesOverrideFrame(
                    services,
                    frame.Previous,
                    frame.ScopeToken);
                return;
            }

            s_runtimeServicesOverride.Value = services.HasSameServices(s_runtimeServices)
                ? null
                : new RuntimeServicesOverrideFrame(services, previous: null, scopeToken: null);
        }

        private sealed class RuntimeServicesOverrideFrame
        {
            public RuntimeServicesOverrideFrame(
                GameRuntimeServices services,
                RuntimeServicesOverrideFrame previous,
                object scopeToken)
            {
                Services = services;
                Previous = previous;
                ScopeToken = scopeToken;
            }

            public GameRuntimeServices Services { get; }

            public RuntimeServicesOverrideFrame Previous { get; }

            public object ScopeToken { get; }

            public bool IsScoped => ScopeToken != null;
        }

        private sealed class RuntimeServicesOverrideScope : IDisposable
        {
            private readonly object _scopeToken;
            private bool _disposed;

            public RuntimeServicesOverrideScope(object scopeToken)
            {
                _scopeToken = scopeToken;
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                var frame = s_runtimeServicesOverride.Value;
                if (!ReferenceEquals(frame?.ScopeToken, _scopeToken))
                {
                    throw new InvalidOperationException("Runtime service test scopes must be disposed in LIFO order.");
                }

                s_runtimeServicesOverride.Value = frame.Previous;
                _disposed = true;
            }
        }
        #region 全局变量

        /// <summary>
        /// 服务器编号
        /// </summary>
        public static int nServerIndex = 0;
        /// <summary>
        /// 服务器启动时间
        /// </summary>
        public static int g_dwStartTick = HUtil32.GetTickCount();
        public static DateTime g_ServerStartTime = DateTime.Now;
        public static int ShareFileNameNum = 0;
        public static int g_nServerTickDifference = 0;
        public static ObjectManager ObjectManager = null;
        public static ServerConfig ServerConf = null;
        public static GameCmdConfig CommandConf = null;
        public static StringConfig StringConf = null;
        public static ExpsConfig ExpConf = null;
        public static GlobalConfig GlobalConf = null;
        /// <summary>
        /// 寻路
        /// </summary>
        public static TFindPath g_FindPath;
        /// <summary>
        /// 游戏命令系统
        /// </summary>
        public static CommandManager CommandSystem = null;
        public static LocalDB LocalDB = null;
        public static CommonDB CommonDB = null;
        public static MirLog LogSystem = null;
        public static RandomNumber RandomNumber = null;
        public static DBService DataServer = null;
        public static ScriptSystem ScriptSystem = null;
        public static ScriptManager CSharpScriptManager = null;
        public static GateManager GateManager = null;
        private const int LegacyAuditRetentionCapacity = 8192;
        private const int AuditRejectLogSampleMask = 1023;
        private static long _auditWriteRejected;
        public static List<string> LogStringList = null;
        public static List<string> LogonCostLogList = null;
        public static MapManager MapManager = null;
        public static ItemUnit ItemUnit = null;
        public static MagicManager MagicManager = null;
        public static NoticeManager NoticeManager = null;
        public static AssociationManager GuildManager = null;
        public static EventManager EventManager = null;
        public static CastleManager CastleManager = null;
        internal static readonly GameOverloadAuditLedger OverloadAuditLedger = new();
        internal static readonly GameOverloadProtection OverloadProtection = new(OverloadAuditLedger);
        public static TFrontEngine FrontEngine = null;
        public static UserEngine UserEngine = null;
        public static RobotManage RobotManage = null;
        public static Dictionary<string, IList<TMakeItem>> g_MakeItemList = null;
        public static IList<TStartPoint> StartPointList = null;
        public static TStartPoint g_RedStartPoint = null;
        public static TRouteInfo[] ServerTableList = null;
        public static ConcurrentDictionary<string, long> g_DenySayMsgList = null;
        public static Dictionary<string, int> MiniMapList = null;
        public static Dictionary<int, string> g_UnbindList = null;
        public static SellOffMarketRuntimeService SellOffMarket
            => RuntimeServices.GlobalDomains.Market;

        public static IList<TDealOffInfo> sSellOffItemList
        {
            get => SellOffMarket.CreateCompatibilityView();
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                if (!SellOffMarket.TryRestoreCompatibilityView(value))
                {
                    SellOffMarket.ReplaceAll(value);
                }
            }
        }
        public static IList<GameShopItemDefinition> g_GameShopItemList = null;
        public static IList<GameShopSaleItemDefinition> g_GameShopSaleItemList = null;
        public static IList<AutoLoginEntry> g_AutoLoginList = null;
        public static ISet<string> g_BotNoAttackList = null;
        public static IList<BotAutoWearEquipmentRule> g_BotAutoWearEquipmentRules = null;
        public static IDictionary<string, CheckItemRule> g_CheckItemList = null;
        public static IDictionary<string, PickItemRuntimeRule> g_PickItemRuleList = null;
        public static ISet<string> g_PetPickItemList = null;
        public static ISet<string> g_DummyPickItemList = null;
        public static bool g_DummyPickItemAllowListOnly = false;
        public static IList<string> g_GuildRankNameFilterList = null;
        public static IList<string> g_ShopNameFilterList = null;
        public static ISet<string> g_HintItemList = null;
        public static ISet<int> g_OprateOnDiskCmdList = null;
        public static IList<string> g_DummyNameList = null;
        public static IList<string> g_DummyHeroNameList = null;
        public static int g_DummyNameIndex = 0;
        public static int g_DummyHeroNameIndex = 0;
        public static string g_DummyConfigFileName = string.Empty;
        public static string g_DummyHeroName = string.Empty;
        /// <summary>
        /// 游戏公告列表
        /// </summary>
        public static IList<string> LineNoticeList = null;
        public static IList<IList<TQDDinfo>> QuestDiaryList = null;
        public static StringList AbuseTextList = null;
        /// <summary>
        /// 怪物说话信息列表
        /// </summary>
        public static Dictionary<string, IList<TMonSayMsg>> g_MonSayMsgList = null;
        /// <summary>
        /// /禁止制造物品列表
        /// </summary>
        public static IList<string> g_DisableMakeItemList = null;
        /// <summary>
        /// 禁止制造物品列表
        /// </summary>
        public static IList<string> g_EnableMakeItemList = null;
        /// <summary>
        /// 禁止出售物品列表
        /// </summary>
        public static IList<string> g_DisableSellOffList = null;
        /// <summary>
        /// 禁止移动地图列表
        /// </summary>
        public static IList<string> g_DisableMoveMapList = null;
        /// <summary>
        /// 禁止发信息名称列表
        /// </summary>
        public static IList<string> g_DisableSendMsgList = null;
        /// <summary>
        /// 怪物爆物品限制
        /// </summary>
        public static Dictionary<string, TMonDrop> g_MonDropLimitLIst = null;
        public static IList<string> g_MonDropLimitLoadWarnings = null;
        /// <summary>
        /// 禁止取下物品列表
        /// </summary>
        public static IList<string> g_DisableTakeOffList = null;
        public static IList<string> g_ChatLoggingList = null;
        public static IList<TItemBind> g_ItemBindIPaddr = null;
        public static IList<TItemBind> g_ItemBindAccount = null;
        public static IList<TItemBind> g_ItemBindCharName = null;
        public static IList<TItemState> g_ItemStateList = null;
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        public static IList<string> g_UnMasterList = null;
        // 出师记录表
        public static IList<string> g_UnForceMasterList = null;
        // 强行出师记录表
        public static IList<string> g_GameLogItemNameList = null;
        // 游戏日志物品名
        public static bool g_boGameLogGold = false;
        public static bool g_boGameLogGameGold = false;
        public static bool g_boGameLogGamePoint = false;
        public static bool g_boGameLogHumanDie = false;
        public static IList<string> g_DenyIPAddrList = null;
        // IP过滤列表
        public static IList<string> g_DenyChrNameList = null;
        // 角色过滤列表
        public static IList<string> g_DisabledCharNameList = null;
        // C# RootConfig DisabledChars 禁登角色列表
        public static IList<string> g_DenyAccountList = null;
        // 登录帐号过滤列表
        public static IList<string> g_NoClearMonLIst = null;
        // 不清除怪物列表
        public static IList<string> g_NoHptoexpMonLIst = null;
        // 怪物攻击经验排除列表
        public static object LogMsgCriticalSection = null;
        public static object ProcessMsgCriticalSection = null;
        public static object UserDBSection = null;
        public static object ProcessHumanCriticalSection = null;
        public static int g_nTotalHumCount = 0;
        public static bool g_boMission = false;
        public static bool g_boStopM2MakeMon = false;
        public static string g_sMissionMap = string.Empty;
        public static short g_nMissionX = 0;
        public static short g_nMissionY = 0;
        public static IList<TMissionTargetPoint> g_MissionTargetPoints = new List<TMissionTargetPoint>();
        public static bool boStartReady = false;
        public static bool boFilterWord = false;
        public static int g_nBaseObjTimeMin = 0;
        public static int g_nBaseObjTimeMax = 0;
        public static int g_nSockCountMin = 0;
        public static int g_nSockCountMax = 0;
        public static int g_nHumCountMin = 0;
        public static int g_nHumCountMax = 0;
        public static int dwUsrRotCountMin = 0;
        public static int dwUsrRotCountMax = 0;
        public static int g_dwUsrRotCountTick = 0;
        public static int g_nProcessHumanLoopTime = 0;
        public static int g_dwHumLimit = 30;
        public static int g_dwMonLimit = 30;
        public static int g_dwZenLimit = 5;
        public static int g_dwNpcLimit = 5;
        public static int g_dwSocLimit = 10;
        public static int g_dwSocCheckTimeOut = 50;
        public static int nDecLimit = 20;
        public static string sConfigPath = "";
        public const string sConfigFileName = "Server.conf";
        public const string sExpConfigFileName = "Exps.conf";
        public const string sCommandFileName = "Command.conf";
        public const string sStringFileName = "String.conf";
        public const string sGlobalConfigFileName = "Global.conf";
        public static int dwRunDBTimeMax = 0;
        public static int g_nGameTime = 0;
        public static NormNpc g_ManageNPC = null;
        public static NormNpc g_RobotNPC = null;
        public static Merchant g_FunctionNPC = null;
        public static Dictionary<string, TDynamicVar> g_DynamicVarList = null;
        public static char g_GMRedMsgCmd = '!';
        public static int g_nGMREDMSGCMD = 6;
        public static int g_dwSendOnlineTick = 0;
        public static object g_HighLevelHuman = null;
        public static object g_HighPKPointHuman = null;
        public static object g_HighDCHuman = null;
        public static object g_HighMCHuman = null;
        public static object g_HighSCHuman = null;
        public static object g_HighOnlineHuman = null;
        public static int g_dwSpiritMutinyTick = 0;
        public static GameSvrConfig g_Config = null;
        public static int[] g_dwOldNeedExps = new int[Grobal2.MAXCHANGELEVEL];
        public static TGameCommand g_GameCommand = new TGameCommand();
        public static string sClientSoftVersionError = "游戏版本错误!!!";
        public static string sDownLoadNewClientSoft = "请到网站上下载最新版本游戏客户端软件。";
        public static string sForceDisConnect = "连接被强行中断!!!";
        public static string sClientSoftVersionTooOld = "您现在使用的客户端软件版本太老了，大量的游戏效果新将无法使用。";
        public static string sDownLoadAndUseNewClient = "为了更好的进行游戏，请下载最新的客户端软件!!!";
        public static string sOnlineUserFull = "可允许的玩家数量已满";
        public static string sYouNowIsTryPlayMode = "你现在处于测试中，你可以在七级以前使用，但是会限制你的一些功能.";
        public static string g_sNowIsFreePlayMode = "当前服务器运行于测试模式.";
        public static string sAttackModeOfAll = "[攻击模式: 全体攻击]";
        public static string sAttackModeOfPeaceful = "[攻击模式: 和平攻击]";
        public static string sAttackModeOfDear = "[攻击模式: 夫妻攻击]";
        public static string sAttackModeOfMaster = "[攻击模式: 师徒攻击]";
        public static string sAttackModeOfGroup = "[攻击模式: 编组攻击]";
        public static string sAttackModeOfGuild = "[攻击模式: 行会攻击]";
        public static string sAttackModeOfRedWhite = "[攻击模式: 红名攻击]";
        public static string sStartChangeAttackModeHelp = "使用组合快捷键 CTRL-H 更改攻击模式...";
        public static string sStartNoticeMsg = "欢迎进入本服务器进行游戏...";
        public static string sThrustingOn = "启用刺杀剑法";
        public static string sThrustingOff = "关闭刺杀剑法";
        public static string sHalfMoonOn = "开启半月弯刀";
        public static string sHalfMoonOff = "关闭半月弯刀";
        public static string sCrsHitOn = "开启光风斩";
        public static string sCrsHitOff = "关闭光风斩";
        public static string sRedHalfMoonOn = "开启破空剑";
        public static string sRedHalfMoonOff = "关闭破空剑";
        public static string sTwinHitOn = "开启龙影剑法";
        public static string sTwinHitOff = "关闭龙影剑法";
        public static string sFireSpiritsSummoned = "召唤烈火精灵成功...";
        public static string sFireSpiritsFail = "召唤烈火精灵失败";
        public static string sSpiritsGone = "召唤烈火结束!!!";
        public static string sMateDoTooweak = "冲撞力不够!!!";
        public static string g_sTheWeaponBroke = "武器破碎!!!";
        public static string sTheWeaponRefineSuccessfull = "升级成功!!!";
        public static string sYouPoisoned = "中毒了!!!";
        public static string sPetRest = "下属：休息";
        public static string sPetAttack = "下属：攻击";
        public static string sWearNotOfWoMan = "非女性用品!!!";
        public static string sWearNotOfMan = "非男性用品!!!";
        public static string sHandWeightNot = "腕力不够!!!";
        public static string sWearWeightNot = "负重力不够!!!";
        public static string g_sItemIsNotThisAccount = "此物品不为此帐号所有!!!";
        public static string g_sItemIsNotThisIPaddr = "此物品不为此IP所有!!!";
        public static string g_sItemIsNotThisCharName = "此物品不为你所有!!!";
        public static string g_sLevelNot = "等级不够!!!";
        public static string g_sJobOrLevelNot = "职业不对或等级不够!!!";
        public static string g_sJobOrDCNot = "职业不对或攻击力不够!!!";
        public static string g_sJobOrMCNot = "职业不对或魔法力不够!!!";
        public static string g_sJobOrSCNot = "职业不对或道术不够!!!";
        public static string g_sDCNot = "攻击力不够!!!";
        public static string g_sMCNot = "魔法力不够!!!";
        public static string g_sSCNot = "道术不够!!!";
        public static string g_sCreditPointNot = "声望点不够!!!";
        public static string g_sReNewLevelNot = "转生等级不够!!!";
        public static string g_sGuildNot = "加入了行会才可以使用此物品!!!";
        public static string g_sGuildMasterNot = "行会掌门才可以使用此物品!!!";
        public static string g_sSabukHumanNot = "沙城成员才可以使用此物品!!!";
        public static string g_sSabukMasterManNot = "沙城城主才可以使用此物品!!!";
        public static string g_sMemberNot = "会员才可以使用此物品!!!";
        public static string g_sMemberTypeNot = "指定类型的会员可以使用此物品!!!";
        public static string g_sCanottWearIt = "此物品不适使用!!!";
        public static string sCanotUseDrugOnThisMap = "此地图不允许使用任何药品!!!";
        public static string sGameMasterMode = "已进入管理员模式";
        public static string sReleaseGameMasterMode = "已退出管理员模式";
        public static string sObserverMode = "已进入隐身模式";
        public static string g_sReleaseObserverMode = "已退出隐身模式";
        public static string sSupermanMode = "已进入无敌模式";
        public static string sReleaseSupermanMode = "已退出无敌模式";
        public static string sYouFoundNothing = "未获取任何物品!!!";
        public static string g_sNoPasswordLockSystemMsg = "游戏密码保护系统还没有启用!!!";
        public static string g_sAlreadySetPasswordMsg = "仓库早已设置了一个密码，如需要修改密码请使用修改密码命令!!!";
        public static string g_sReSetPasswordMsg = "请重复输入一次仓库密码：";
        public static string g_sPasswordOverLongMsg = "输入的密码长度不正确!!!，密码长度必须在 4 - 7 的范围内，请重新设置密码。";
        public static string g_sReSetPasswordOKMsg = "密码设置成功!!，仓库已经自动上锁，请记好您的仓库密码，在取仓库时需要使用此密码开锁。";
        public static string g_sReSetPasswordNotMatchMsg = "二次输入的密码不一致，请重新设置密码!!!";
        public static string g_sPleaseInputUnLockPasswordMsg = "请输入仓库密码：";
        public static string g_sStorageUnLockOKMsg = "密码输入成功!!!，仓库已经开锁。";
        public static string g_sPasswordUnLockOKMsg = "密码输入成功!!!，密码系统已经开锁。";
        public static string g_sStorageAlreadyUnLockMsg = "仓库早已解锁!!!";
        public static string g_sStorageNoPasswordMsg = "仓库还没设置密码!!!";
        public static string g_sUnLockPasswordFailMsg = "密码输入错误!!!，请检查好再输入。";
        public static string g_sLockStorageSuccessMsg = "仓库加锁成功。";
        public static string g_sStoragePasswordClearMsg = "仓库密码已清除!!!";
        public static string g_sPleaseUnloadStoragePasswordMsg = "请先解锁密码再使用此命令清除密码!!!";
        public static string g_sStorageAlreadyLockMsg = "仓库早已加锁了!!!";
        public static string g_sStoragePasswordLockedMsg = "由于密码输入错误超过三次，仓库密码已被锁定!!!";
        public static string g_sSetPasswordMsg = "请输入一个长度为 4 - 7 位的仓库密码: ";
        public static string g_sPleaseInputOldPasswordMsg = "请输入原仓库密码: ";
        public static string g_sOldPasswordIsClearMsg = "密码已清除。";
        public static string g_sPleaseUnLockPasswordMsg = "请先解锁仓库密码后再用此命令清除密码!!!";
        public static string g_sNoPasswordSetMsg = "仓库还没设置密码，请用设置密码命令设置仓库密码!!!";
        public static string g_sOldPasswordIncorrectMsg = "输入的原仓库密码不正确!!!";
        public static string g_sStorageIsLockedMsg = "仓库已被加锁，请先输入仓库正确的开锁密码，再取物品!!!";
        public static string g_sActionIsLockedMsg = "你当前已启用密码保护系统，请先输入正确的密码，才可以正常游戏!!!";
        public static string g_sPasswordNotSetMsg = "对不起，没有设置仓库密码此功能无法使用，设置仓库密码请输入指令 @{0}";
        public static string g_sNotPasswordProtectMode = "你正处于非保护模式，如想你的装备更加安全，请输入指令 @{0}";
        public static string g_sCanotDropGoldMsg = "太少的金币不允许扔在地上!!!";
        public static string g_sCanotDropInSafeZoneMsg = "安全区不允许扔东西在地上!!!";
        public static string g_sCanotDropItemMsg = "当前无法进行此操作!!!";
        public static string g_sCanotUseItemMsg = "当前无法进行此操作!!!";
        public static string g_sCanotTryDealMsg = "当前无法进行此操作!!!";
        public static string g_sPleaseTryDealLaterMsg = "请稍候再交易!!!";
        public static string g_sDealItemsDenyGetBackMsg = "交易的金币或物品不可以取回，要取回请取消再重新交易!!!";
        public static string g_sDisableDealItemsMsg = "交易功能暂时关闭!!!";
        public static string g_sDealActionCancelMsg = "交易取消!!!";
        public static string g_sPoseDisableDealMsg = "对方禁止进入交易";
        public static string g_sDealSuccessMsg = "交易成功...";
        public static string g_sDealOKTooFast = "过早按了成交按钮。";
        public static string g_sYourBagSizeTooSmall = "你的背包空间不够，无法装下对方交易给你的物品!!!";
        public static string g_sDealHumanBagSizeTooSmall = "交易对方的背包空间不够，无法装下对方交易给你的物品!!!";
        public static string g_sYourGoldLargeThenLimit = "你的所带的金币太多，无法装下对方交易给你的金币!!!";
        public static string g_sDealHumanGoldLargeThenLimit = "交易对方的所带的金币太多，无法装下对方交易给你的金币!!!";
        public static string g_sYouDealOKMsg = "你已经确认交易了。";
        public static string g_sPoseDealOKMsg = "对方已经确认交易了。";
        public static string g_sKickClientUserMsg = "请不要使用非法外挂软件!!!";
        public static string g_sStartMarryManMsg = "[{0}]: {1} 与 {2} 的婚礼现在开始...";
        public static string g_sStartMarryWoManMsg = "[{0}]: {1} 与 {2} 的婚礼现在开始...";
        public static string g_sStartMarryManAskQuestionMsg = "[{0}]: {1} 你愿意娶 {2} 小姐为妻，并照顾她一生一世吗？";
        public static string g_sStartMarryWoManAskQuestionMsg = "[{0}]: {1} 你愿意娶 {2} 小姐为妻，并照顾她一生一世吗？";
        public static string g_sMarryManAnswerQuestionMsg = "[{0}]: 我愿意!!!，{1} 小姐我会尽我一生的时间来照顾您，让您过上快乐美满的日子的。";
        public static string g_sMarryManAskQuestionMsg = "[{0}]: {1} 你愿意嫁给 {2} 先生为妻，并照顾他一生一世吗？";
        public static string g_sMarryWoManAnswerQuestionMsg = "[{0}]: 我愿意!!!，{2} 先生我愿意让你来照顾我，保护我。";
        public static string g_sMarryWoManGetMarryMsg = "[{0}]: 我宣布 {1} 先生与 {2} 小姐正式成为合法夫妻。";
        public static string g_sMarryWoManDenyMsg = "[{0}]: {1} 你这个好色之徒，谁会愿意嫁给你呀!!!，癞蛤蟆想吃天鹅肉。";
        public static string g_sMarryWoManCancelMsg = "[{0}]: 真是可惜，二个人这个时候才翻脸，你们培养好感情后再来找我吧!!!";
        public static string g_sfUnMarryManLoginMsg = "你的老婆{0}已经强行与你脱离了夫妻关系了!!!";
        public static string g_sfUnMarryWoManLoginMsg = "你的老公{0}已经强行与你脱离了夫妻关系了!!!";
        public static string g_sManLoginDearOnlineSelfMsg = "你的老婆{0}当前位于{1}({2}:{3})。";
        public static string g_sManLoginDearOnlineDearMsg = "你的老公{0}在:{1}({2}:{3})上线了!!!。";
        public static string g_sWoManLoginDearOnlineSelfMsg = "你的老公当前位于{0}({1}:{2})。";
        public static string g_sWoManLoginDearOnlineDearMsg = "你的老婆{0}在:{1}({2}:{3}) 上线了!!!。";
        public static string g_sManLoginDearNotOnlineMsg = "你的老婆现在不在线!!!";
        public static string g_sWoManLoginDearNotOnlineMsg = "你的老公现在不在线!!!";
        public static string g_sManLongOutDearOnlineMsg = "你的老公在:{0}({1}:{2})下线了!!!。";
        public static string g_sWoManLongOutDearOnlineMsg = "你的老婆在:{0}({1}:{2})下线了!!!。";
        public static string g_sYouAreNotMarryedMsg = "你都没结婚查什么？";
        public static string g_sYourWifeNotOnlineMsg = "你的老婆还没有上线!!!";
        public static string g_sYourHusbandNotOnlineMsg = "你的老公还没有上线!!!";
        public static string g_sYourWifeNowLocateMsg = "你的老婆现在位于:";
        public static string g_sYourHusbandSearchLocateMsg = "你的老公正在找你，他现在位于:";
        public static string g_sYourHusbandNowLocateMsg = "你的老公现在位于:";
        public static string g_sYourWifeSearchLocateMsg = "你的老婆正在找你，他现在位于:";
        public static string g_sfUnMasterLoginMsg = "你的徒弟{0}已经背判师门了!!!";
        public static string g_sfUnMasterListLoginMsg = "你的师父{0}已经将你逐出师门了!!!";
        public static string g_sMasterListOnlineSelfMsg = "你的师父{0}当前位于{1}({2}:{3})。";
        public static string g_sMasterListOnlineMasterMsg = "你的徒弟{0}在:{1}({2}:{3})上线了!!!。";
        public static string g_sMasterOnlineSelfMsg = "你的徒弟当前位于{0}({1}:{2})。";
        public static string g_sMasterOnlineMasterListMsg = "你的师父{0}在:{1}({2}:{3}) 上线了!!!。";
        public static string g_sMasterLongOutMasterListOnlineMsg = "你的师父在:{0}({1}:{2})下线了!!!。";
        public static string g_sMasterListLongOutMasterOnlineMsg = "你的徒弟{0}在:{1}({2}:{3})下线了!!!。";
        public static string g_sMasterListNotOnlineMsg = "你的师父现不在线!!!";
        public static string g_sMasterNotOnlineMsg = "你的徒弟现不在线!!!";
        public static string g_sYouAreNotMasterMsg = "你都没师徒关系查什么？";
        public static string g_sYourMasterNotOnlineMsg = "你的师父还没有上线!!!";
        public static string g_sYourMasterListNotOnlineMsg = "你的徒弟还没有上线!!!";
        public static string g_sYourMasterNowLocateMsg = "你的师父现在位于:";
        public static string g_sYourMasterListSearchLocateMsg = "你的徒弟正在找你，他现在位于:";
        public static string g_sYourMasterListNowLocateMsg = "你的徒弟现在位于:";
        public static string g_sYourMasterSearchLocateMsg = "你的师父正在找你，他现在位于:";
        public static string g_sYourMasterListUnMasterOKMsg = "你的徒弟{0}已经圆满出师了!!!";
        public static string g_sYouAreUnMasterOKMsg = "你已经出师了!!!";
        public static string g_sUnMasterLoginMsg = "你的一个徒弟已经圆满出师了!!!";
        public static string g_sNPCSayUnMasterOKMsg = "[{0}]: 我宣布{1}与{2}正式脱离师徒关系。";
        public static string g_sNPCSayForceUnMasterMsg = "[{0}]: 我宣布{1}与{2}已经正式脱离师徒关系!!!";
        public static string g_sMyInfo = string.Empty;
        public static string g_sSendOnlineCountMsg = "当前在线人数: {0}";
        public static string g_sOpenedDealMsg = "开始交易。";
        public static string g_sSendCustMsgCanNotUseNowMsg = "祝福语功能还没有开放!!!";
        public static string g_sSubkMasterMsgCanNotUseNowMsg = "城主发信息功能还没有开放!!!";
        public static string g_sWeaponRepairSuccess = "武器修复成功...";
        public static string g_sDefenceUpTime = "防御力增加{0}秒";
        public static string g_sMagDefenceUpTime = "魔法防御力增加{0}秒";
        public static string g_sAttPowerUpTime = "物理攻击力增加{0}分钟{1}秒 ";
        public static string g_sAttPowerDownTime = "物理攻击力减少了{0}分钟{1}秒";
        public static string g_sWinLottery1Msg = "祝贺您，中了一等奖。";
        public static string g_sWinLottery2Msg = "祝贺您，中了二等奖。";
        public static string g_sWinLottery3Msg = "祝贺您，中了三等奖。";
        public static string g_sWinLottery4Msg = "祝贺您，中了四等奖。";
        public static string g_sWinLottery5Msg = "祝贺您，中了五等奖。";
        public static string g_sWinLottery6Msg = "祝贺您，中了六等奖。";
        public static string g_sNotWinLotteryMsg = "等下次机会吧!!!";
        public static string g_sWeaptonMakeLuck = "武器被加幸运了...";
        public static string g_sWeaptonNotMakeLuck = "无效!!!";
        public static string g_sTheWeaponIsCursed = "你的武器被诅咒了!!!";
        public static string g_sCanotTakeOffItem = "无法取下物品!!!";
        public static string g_sJoinGroup = "{0} 已加入小组.";
        public static string g_sTryModeCanotUseStorage = "试玩模式不可以使用仓库功能!!!";
        public static string g_sCanotGetItems = "无法携带更多的东西!!!";
        public static string g_sEnableDearRecall = "允许夫妻传送!!!";
        public static string g_sDisableDearRecall = "禁止夫妻传送!!!";
        public static string g_sEnableMasterRecall = "允许师徒传送!!!";
        public static string g_sDisableMasterRecall = "禁止师徒传送!!!";
        public static string g_sNowCurrDateTime = "当前日期时间: ";
        public static string g_sEnableHearWhisper = "[允许私聊]";
        public static string g_sDisableHearWhisper = "[禁止私聊]";
        public static string g_sEnableShoutMsg = "[允许群聊]";
        public static string g_sDisableShoutMsg = "[禁止群聊]";
        public static string g_sEnableDealMsg = "[允许交易]";
        public static string g_sDisableDealMsg = "[禁止交易]";
        public static string g_sEnableGuildChat = "[允许行会聊天]";
        public static string g_sDisableGuildChat = "[禁止行会聊天]";
        public static string g_sEnableJoinGuild = "[允许加入行会]";
        public static string g_sDisableJoinGuild = "[禁止加入行会]";
        public static string g_sEnableAuthAllyGuild = "[允许行会联盟]";
        public static string g_sDisableAuthAllyGuild = "[禁止行会联盟]";
        public static string g_sEnableGroupRecall = "[允许天地合一]";
        public static string g_sDisableGroupRecall = "[禁止天地合一]";
        public static string g_sEnableGuildRecall = "[允许行会合一]";
        public static string g_sDisableGuildRecall = "[禁止行会合一]";
        public static string g_sPleaseInputPassword = "请输入密码:";
        public static string g_sTheMapDisableMove = "地图{0}({1})不允许传送!!!";
        public static string g_sTheMapNotFound = "{0} 此地图号不存在!!!";
        public static string g_sYourIPaddrDenyLogon = "你当前登录的IP地址已被禁止登录了!!!";
        public static string g_sYourAccountDenyLogon = "你当前登录的帐号已被禁止登录了!!!";
        public static string g_sYourCharNameDenyLogon = "你当前登录的人物已被禁止登录了!!!";
        public static string g_sCanotPickUpItem = "在一定时间以内无法捡起此物品!!!";
        public static string g_sQUERYBAGITEMS = "一定时间内不能连续刷新背包物品...";
        public static string g_sCanotSendmsg = "无法发送信息.";
        public static string g_sUserDenyWhisperMsg = " 拒绝私聊!!!";
        public static string g_sUserNotOnLine = "  没有在线!!!";
        public static string g_sRevivalRecoverMsg = "复活戒指生效，体力恢复.";
        public static string g_sClientVersionTooOld = "由于您使用的客户端版本太老了，无法正确显示人物信息!!!";
        public static string g_sCastleGuildName = "(%castlename)%guildname[%rankname]";
        public static string g_sNoCastleGuildName = "%guildname[%rankname]";
        public static string g_sWarrReNewName = "%chrname\\*<圣>*";
        public static string g_sWizardReNewName = "%chrname\\*<神>*";
        public static string g_sTaosReNewName = "%chrname\\*<尊>*";
        public static string g_sRankLevelName = "{0}\\平民";
        public static string g_sManDearName = "{0}的老公";
        public static string g_sWoManDearName = "{0}的妻子";
        public static string g_sMasterName = "{0}的师傅";
        public static string g_sNoMasterName = "{0}的徒弟";
        public static string g_sHumanShowName = "%chrname\\%guildname\\%dearname\\%mastername";
        public static string g_sChangePermissionMsg = "当前权限等级为:{0}";
        public static string g_sChangeKillMonExpRateMsg = "经验倍数:{0} 时长{1}秒";
        public static string g_sChangePowerRateMsg = "攻击力倍数:{0} 时长{1}秒";
        public static string g_sChangeMemberLevelMsg = "当前会员等级为:{0}";
        public static string g_sChangeMemberTypeMsg = "当前会员类型为:{0}";
        public static string g_sScriptChangeHumanHPMsg = "当前HP值为:{0}";
        public static string g_sScriptChangeHumanMPMsg = "当前MP值为:{0}";
        public static string g_sScriptGuildAuraePointNoGuild = "你还没加入行会!!!";
        public static string g_sScriptGuildAuraePointMsg = "你的行会人气度为:{0}";
        public static string g_sScriptGuildBuildPointNoGuild = "你还没加入行会!!!";
        public static string g_sScriptGuildBuildPointMsg = "你的行会的建筑度为:{0}";
        public static string g_sScriptGuildFlourishPointNoGuild = "你还没加入行会!!!";
        public static string g_sScriptGuildFlourishPointMsg = "你的行会的繁荣度为:{0}";
        public static string g_sScriptGuildStabilityPointNoGuild = "你的行会的建筑度为:{0}";
        public static string g_sScriptGuildStabilityPointMsg = "你的行会的安定度为:{0}";
        public static string g_sScriptChiefItemCountMsg = "你的行会的超级装备数为:{0}";
        public static string g_sDisableSayMsg = "[由于你重复发相同的内容，{0}分钟内你将被禁止发言...]";
        public static string g_sOnlineCountMsg = "在线数: {0}";
        public static string g_sTotalOnlineCountMsg = "总在线数: {0}";
        public static string g_sYouNeedLevelMsg = "你的等级要在{0}级以上才能用此功能!!!";
        public static string g_sThisMapDisableSendCyCyMsg = "本地图不允许喊话!!!";
        public static string g_sYouCanSendCyCyLaterMsg = "{0}秒后才可以再发文字!!!";
        public static string g_sYouIsDisableSendMsg = "禁止聊天!!!";
        public static string g_sYouMurderedMsg = "你犯了谋杀罪!!!";
        public static string g_sYouKilledByMsg = "你被{0}杀害了!!!";
        public static string g_sYouProtectedByLawOfDefense = "[你受到正当规则保护。]";
        public static string g_sYourUseItemIsNul = "你的{0}处没有放上装备!!!";

        public const string g_sVersion = "引擎版本: 0.30 Build 20260702 ，LyoMir2是开源免费引擎（https://github.com/AndrewChien/LyoMir2），如果你是从购买渠道获得本产品，可能已经上当受骗。";
        public const string g_sUpDateTime = "更新日期: 2026/07/02";

        private const string sSTATUS_FAIL = "+FL/{0}";
        private const string sSTATUS_GOOD = "+GD/{0}";

        public const int MAXUPLEVEL = 500;
        public const int MAXHUMPOWER = 1000;
        public const int MAXHEROLOYALPOINT = 10000;
        public const int BODYLUCKUNIT = 5000;
        public const int HAM_ALL = 0;
        public const int HAM_PEACE = 1;
        public const int HAM_DEAR = 2;
        public const int HAM_MASTER = 3;
        public const int HAM_GROUP = 4;
        public const int HAM_GUILD = 5;
        /// <summary>
        /// 红名攻击模式
        /// </summary>
        public const int HAM_PKATTACK = 6;
        public const int DEFHIT = 5;
        public const int DEFSPEED = 15;
        public const int jWarr = 0;
        public const int jWizard = 1;
        public const int jTaos = 2;
        public const int SIZEOFTHUMAN = 3588;
        public const int MONSTER_SANDMOB = 3;
        public const int MONSTER_ROCKMAN = 4;
        public const int MONSTER_RON = 9;
        public const int MONSTER_MINORNUMA = 18;
        public const int ARCHER_POLICE = 20;
        public const int SUPREGUARD = 11;
        public const int PETSUPREGUARD = 12;
        public const int ANIMAL_CHICKEN = 51;
        public const int ANIMAL_DEER = 52;
        public const int ANIMAL_WOLF = 53;
        public const int TRAINER = 55;
        public const int MONSTER_OMA = 80;
        public const int MONSTER_OMAKNIGHT = 81;
        public const int MONSTER_SPITSPIDER = 82;
        public const int MONSTER_STICK = 85;
        public const int MONSTER_DUALAXE = 87;
        public const int MONSTER_THONEDARK = 93;
        public const int MONSTER_LIGHTZOMBI = 94;
        public const int MONSTER_DIGOUTZOMBI = 95;
        public const int MONSTER_ZILKINZOMBI = 96;
        public const int MONSTER_WHITESKELETON = 100;
        public const int MONSTER_BEEQUEEN = 103;
        public const int MONSTER_BEE = 125;
        public const int MONSTER_MAGUNGSA = 143;
        public const int MONSTER_SCULTURE = 101;
        public const int MONSTER_SCULTUREKING = 102;
        public const int MONSTER_ARCHERGUARD = 112;
        public const int MONSTER_ELFMONSTER = 113;
        public const int MONSTER_ELFWARRIOR = 114;
        public const string sMAN = "MAN";
        public const string sSUNRAISE = "SUNRAISE";
        public const string sDAY = "DAY";
        public const string sSUNSET = "SUNSET";
        public const string sNIGHT = "NIGHT";
        public const string sWarrior = "Warrior";
        public const string sWizard = "Wizard";
        public const string sTaos = "Taoist";
        public const string sSUN = "SUN";
        public const string sMON = "MON";
        public const string sTUE = "TUE";
        public const string sWED = "WED";
        public const string sTHU = "THU";
        public const string sFRI = "FRI";
        public const string sSAT = "SAT";
        // 脚本常量
        public const string sCHECK = "CHECK";
        public const int nCHECK = 1;
        public const string sRANDOM = "RANDOM";
        public const int nRANDOM = 2;
        public const string sGENDER = "GENDER";
        public const int nGENDER = 3;
        public const string sDAYTIME = "DAYTIME";
        public const int nDAYTIME = 4;
        public const string sCHECKOPEN = "CHECKOPEN";
        public const int nCHECKOPEN = 5;
        public const string sCHECKUNIT = "CHECKUNIT";
        public const int nCHECKUNIT = 6;
        public const string sCHECKLEVEL = "CHECKLEVEL";
        public const int nCHECKLEVEL = 7;
        public const string sCHECKJOB = "CHECKJOB";
        public const int nCHECKJOB = 8;
        public const string sCHECKBBCOUNT = "CHECKBBCOUNT";
        public const int nCHECKBBCOUNT = 9;
        public const string sCHECKITEM = "CHECKITEM";
        public const int nCHECKITEM = 20;
        public const string sSC_CHECKITEMS = "CHECKITEMS";
        public const int nSC_CHECKITEMS = 834;
        public const string sSC_CHECKBAGITEMS = "CHECKBAGITEMS";
        public const int nSC_CHECKBAGITEMS = 835;
        public const string sSC_CACHECHECKBAGITEMS = "CACHECHECKBAGITEMS";
        public const int nSC_CACHECHECKBAGITEMS = 836;
        public const string sCHECKITEMW = "CHECKITEMW";
        public const int nCHECKITEMW = 21;
        public const string sSC_CHECKITEMWLOOKS = "CHECKITEMWLOOKS";
        public const int nSC_CHECKITEMWLOOKS = 740;
        public const string sCHECKGOLD = "CHECKGOLD";
        public const int nCHECKGOLD = 22;
        public const string sISTAKEITEM = "ISTAKEITEM";
        public const int nISTAKEITEM = 23;
        public const string sCHECKDURA = "CHECKDURA";
        public const int nCHECKDURA = 24;
        public const string sCHECKDURAEVA = "CHECKDURAEVA";
        public const int nCHECKDURAEVA = 25;
        public const string sDAYOFWEEK = "DAYOFWEEK";
        public const int nDAYOFWEEK = 26;
        public const string sHOUR = "HOUR";
        public const int nHOUR = 27;
        public const string sMIN = "MIN";
        public const int nMIN = 28;
        public const string sCHECKPKPOINT = "CHECKPKPOINT";
        public const int nCHECKPKPOINT = 29;
        public const string sCHECKLUCKYPOINT = "CHECKLUCKYPOINT";
        public const int nCHECKLUCKYPOINT = 30;
        public const string sSC_CHECKLUCKPOINT = "CHECKLUCKPOINT";
        public const string sSC_CHECKLUCKPOINTY = "CHECKLUCKPOINTY";
        public const int nSC_CHECKLUCKPOINT = 668;
        public const string sCHECKMONMAP = "CHECKMONMAP";
        public const int nCHECKMONMAP = 31;
        public const string sCHECKMONAREA = "CHECKMONAREA";
        public const int nCHECKMONAREA = 32;
        public const string sCHECKHUM = "CHECKHUM";
        public const int nCHECKHUM = 33;
        public const string sCHECKBAGGAGE = "CHECKBAGGAGE";
        public const int nCHECKBAGGAGE = 34;
        public const string sEQUAL = "EQUAL";
        public const int nEQUAL = 35;
        public const string sLARGE = "LARGE";
        public const int nLARGE = 36;
        public const string sSMALL = "SMALL";
        public const int nSMALL = 37;
        public const string sSC_CHECKMAGIC = "CHECKMAGIC";
        public const int nSC_CHECKMAGIC = 38;
        public const string sSC_CHECKMAGICNAME = "CHECKMAGICNAME";
        public const string sSC_CHKMAGICLEVEL = "CHKMAGICLEVEL";
        public const int nSC_CHKMAGICLEVEL = 39;
        public const string sSC_CHECKMONRECALL = "CHECKMONRECALL";
        public const int nSC_CHECKMONRECALL = 40;
        public const string sSC_CHECKHORSE = "CHECKHORSE";
        public const int nSC_CHECKHORSE = 41;
        public const string sSC_CHECKRIDING = "CHECKRIDING";
        public const string sSC_CHECKONHORSE = "CHECKONHORSE";
        public const int nSC_CHECKRIDING = 42;
        public const string sSC_STARTDAILYQUEST = "STARTDAILYQUEST";
        public const int nSC_STARTDAILYQUEST = 45;
        public const string sSC_CHECKDAILYQUEST = "CHECKDAILYQUEST";
        public const int nSC_CHECKDAILYQUEST = 46;
        public const string sSC_RANDOMEX = "RANDOMEX";
        public const int nSC_RANDOMEX = 47;
        public const string sCHECKNAMELIST = "CHECKNAMELIST";
        public const int nCHECKNAMELIST = 48;
        public const string sSC_CHECKWEAPONLEVEL = "CHECKWEAPONLEVEL";
        public const int nSC_CHECKWEAPONLEVEL = 49;
        public const string sSC_CHECKWEAPONATOM = "CHECKWEAPONATOM";
        public const int nSC_CHECKWEAPONATOM = 50;
        public const string sSC_CHECKREFINEWEAPON = "CHECKREFINEWEAPON";
        public const int nSC_CHECKREFINEWEAPON = 51;
        public const string sSC_CHECKWEAPONMCTYPE = "CHECKWEAPONMCTYPE";
        public const int nSC_CHECKWEAPONMCTYPE = 52;
        public const string sSC_CHECKREFINEITEM = "CHECKREFINEITEM";
        public const int nSC_CHECKREFINEITEM = 53;
        public const string sSC_HASWEAPONATOM = "HASWEAPONATOM";
        public const int nSC_HASWEAPONATOM = 54;
        public const string sSC_ISGUILDMASTER = "ISGUILDMASTER";
        public const int nSC_ISGUILDMASTER = 55;
        public const string sSC_CANPROPOSECASTLEWAR = "CANPROPOSECASTLEWAR";
        public const int nSC_CANPROPOSECASTLEWAR = 56;
        public const string sSC_CANHAVESHOOTER = "CANHAVESHOOTER";
        public const int nSC_CANHAVESHOOTER = 57;
        public const string sSC_CHECKFAME = "CHECKFAME";
        public const int nSC_CHECKFAME = 58;
        public const string sSC_ISONCASTLEWAR = "ISONCASTLEWAR";
        public const int nSC_ISONCASTLEWAR = 59;
        public const string sSC_ISONREADYCASTLEWAR = "ISONREADYCASTLEWAR";
        public const int nSC_ISONREADYCASTLEWAR = 60;
        public const string sSC_ISCASTLEGUILD = "ISCASTLEGUILD";
        public const int nSC_ISCASTLEGUILD = 61;
        public const string sSC_ISATTACKGUILD = "ISATTACKGUILD";
        // 是否为攻城方
        public const int nSC_ISATTACKGUILD = 63;
        public const string sSC_ISDEFENSEGUILD = "ISDEFENSEGUILD";
        // 是否为守城方
        public const int nSC_ISDEFENSEGUILD = 65;
        public const string sSC_CHECKSHOOTER = "CHECKSHOOTER";
        public const int nSC_CHECKSHOOTER = 66;
        public const string sSC_CHECKSAVEDSHOOTER = "CHECKSAVEDSHOOTER";
        public const int nSC_CHECKSAVEDSHOOTER = 67;
        public const string sSC_HASGUILD = "HAVEGUILD";
        // 是否加入行会
        public const int nSC_HASGUILD = 68;
        public const string sSC_CHECKCASTLEDOOR = "CHECKCASTLEDOOR";
        // 检查城门
        public const int nSC_CHECKCASTLEDOOR = 69;
        public const string sSC_CHECKCASTLEDOOROPEN = "CHECKCASTLEDOOROPEN";
        // 城门是否打开
        public const int nSC_CHECKCASTLEDOOROPEN = 70;
        public const string sSC_CHECKPOS = "CHECKPOS";
        public const int nSC_CHECKPOS = 71;
        public const string sSC_CANCHARGESHOOTER = "CANCHARGESHOOTER";
        public const int nSC_CANCHARGESHOOTER = 72;
        public const string sSC_ISATTACKALLYGUILD = "ISATTACKALLYGUILD";
        // 是否为攻城方联盟行会
        public const int nSC_ISATTACKALLYGUILD = 73;
        public const string sSC_ISDEFENSEALLYGUILD = "ISDEFENSEALLYGUILD";
        // 是否为守城方联盟行会
        public const int nSC_ISDEFENSEALLYGUILD = 74;
        public const string sSC_TESTTEAM = "TESTTEAM";
        public const int nSC_TESTTEAM = 75;
        public const string sSC_ISSYSOP = "ISSYSOP";
        public const int nSC_ISSYSOP = 76;
        public const string sSC_ISADMIN = "ISADMIN";
        public const int nSC_ISADMIN = 77;
        public const string sSC_CHECKBONUS = "CHECKBONUS";
        public const int nSC_CHECKBONUS = 78;
        public const string sSC_CHECKMARRIAGE = "CHECKMARRIAGE";
        public const int nSC_CHECKMARRIAGE = 79;
        public const string sSC_CHECKMARRIAGERING = "CHECKMARRIAGERING";
        public const int nSC_CHECKMARRIAGERING = 80;
        public const string sSC_CHECKGMETERM = "CHECKGMETERM";
        public const int nSC_CHECKGMETERM = 100;
        public const string sSC_CHECKOPENGME = "CHECKOPENGME";
        public const int nSC_CHECKOPENGME = 101;
        public const string sSC_CHECKENTERGMEMAP = "CHECKENTERGMEMAP";
        public const int nSC_CHECKENTERGMEMAP = 102;
        public const string sSC_CHECKSERVER = "CHECKSERVER";
        public const int nSC_CHECKSERVER = 103;
        public const string sSC_ELARGE = "ELARGE";
        public const int nSC_ELARGE = 104;
        public const string sSC_ESMALL = "ESMALL";
        public const int nSC_ESMALL = 105;
        public const string sSC_CHECKGROUPCOUNT = "CHECKGROUPCOUNT";
        public const int nSC_CHECKGROUPCOUNT = 106;
        public const string sSC_CHECKGROUPMEMBERCOUNT = "CHECKGROUPMEMBERCOUNT";
        public const string sSC_CHECKACCESSORY = "CHECKACCESSORY";
        public const int nSC_CHECKACCESSORY = 107;
        public const string sSC_ONERROR = "ONERROR";
        public const int nSC_ONERROR = 108;
        public const string sSC_CHECKARMOR = "CHECKARMOR";
        public const int nSC_CHECKARMOR = 109;
        public const string sCHECKACCOUNTLIST = "CHECKACCOUNTLIST";
        public const int nCHECKACCOUNTLIST = 135;
        public const string sCHECKIPLIST = "CHECKIPLIST";
        public const int nCHECKIPLIST = 136;
        public const string sCHECKCREDITPOINT = "CHECKCREDITPOINT";
        public const int nCHECKCREDITPOINT = 137;
        public const string sSC_CHECKPOSEDIR = "CHECKPOSEDIR";
        public const int nSC_CHECKPOSEDIR = 138;
        public const string sSC_CHECKPOSELEVEL = "CHECKPOSELEVEL";
        public const int nSC_CHECKPOSELEVEL = 139;
        public const string sSC_CHECKPOSEGENDER = "CHECKPOSEGENDER";
        public const int nSC_CHECKPOSEGENDER = 140;
        public const string sSC_CHECKPOSEACTOR = "CHECKPOSEACTOR";
        public const int nSC_CHECKPOSEACTOR = 838;
        public const string sSC_CHECKLEVELEX = "CHECKLEVELEX";
        public const int nSC_CHECKLEVELEX = 141;
        public const string sSC_CHECKBONUSPOINT = "CHECKBONUSPOINT";
        public const int nSC_CHECKBONUSPOINT = 142;
        public const string sSC_CHECKMARRY = "CHECKMARRY";
        public const int nSC_CHECKMARRY = 143;
        public const string sSC_CHECKDEARONLINE = "CHECKDEARONLINE";
        public const int nSC_CHECKDEARONLINE = 734;
        public const string sSC_CHECKDEARONMAP = "CHECKDEARONMAP";
        public const int nSC_CHECKDEARONMAP = 735;
        public const string sSC_CHECKPOSEMARRY = "CHECKPOSEMARRY";
        public const int nSC_CHECKPOSEMARRY = 144;
        public const string sSC_CHECKMARRYCOUNT = "CHECKMARRYCOUNT";
        public const int nSC_CHECKMARRYCOUNT = 145;
        public const string sSC_CHECKMASTER = "CHECKMASTER";
        public const int nSC_CHECKMASTER = 146;
        public const string sSC_HAVEMASTER = "HAVEMASTER";
        public const int nSC_HAVEMASTER = 147;
        public const string sSC_CHECKPOSEMASTER = "CHECKPOSEMASTER";
        public const int nSC_CHECKPOSEMASTER = 148;
        public const string sSC_CHECKPOSEISPRENTICE = "CHECKPOSEISPRENTICE";
        public const int nSC_CHECKPOSEISPRENTICE = nSC_CHECKPOSEMASTER;
        public const string sSC_POSEHAVEMASTER = "POSEHAVEMASTER";
        public const int nSC_POSEHAVEMASTER = 149;
        public const string sSC_POSEHAVEPRENTICE = "POSEHAVEPRENTICE";
        public const string sSC_CHECKISMASTER = "CHECKISMASTER";
        public const int nSC_CHECKISMASTER = 150;
        public const string sSC_CHECKISPRENTICE = "CHECKISPRENTICE";
        public const int nSC_CHECKISPRENTICE = 704;
        public const string sSC_CHECKMASTERONLINE = "CHECKMASTERONLINE";
        public const int nSC_CHECKMASTERONLINE = 707;
        public const string sSC_CHECKMASTERONMAP = "CHECKMASTERONMAP";
        public const int nSC_CHECKMASTERONMAP = 708;
        public const string sSC_CHECKOPENLASTSKILL = "CHECKOPENLASTSKILL";
        public const int nSC_CHECKOPENLASTSKILL = 710;
        public const string sSC_CHECKREADSKILLNG = "CHECKREADSKILLNG";
        public const int nSC_CHECKREADSKILLNG = 1007;
        public const string sSC_CHECKNUMOFKICK = "CHECKNUMOFKICK";
        public const int nSC_CHECKNUMOFKICK = 972;
        public const string sSC_CHECKPOSEISMASTER = "CHECKPOSEISMASTER";
        public const int nSC_CHECKPOSEISMASTER = 151;
        public const string sSC_CHECKNAMEIPLIST = "CHECKNAMEIPLIST";
        public const int nSC_CHECKNAMEIPLIST = 152;
        public const string sSC_CHECKACCOUNTIPLIST = "CHECKACCOUNTIPLIST";
        public const int nSC_CHECKACCOUNTIPLIST = 153;
        public const string sSC_CHECKSLAVECOUNT = "CHECKSLAVECOUNT";
        public const int nSC_CHECKSLAVECOUNT = 154;
        public const string sSC_CHECKCASTLEMASTER = "ISCASTLEMASTER";
        public const int nSC_CHECKCASTLEMASTER = 155;
        public const string sSC_ISNEWHUMAN = "ISNEWHUMAN";
        public const int nSC_ISNEWHUMAN = 156;
        public const string sSC_CHECKMEMBERTYPE = "CHECKMEMBERTYPE";
        public const int nSC_CHECKMEMBERTYPE = 157;
        public const string sSC_CHECKMEMBERLEVEL = "CHECKMEMBERLEVEL";
        public const int nSC_CHECKMEMBERLEVEL = 158;
        public const string sSC_CHECKGAMEGOLD = "CHECKGAMEGOLD";
        public const int nSC_CHECKGAMEGOLD = 159;
        public const string sSC_CHECKGAMEPOINT = "CHECKGAMEPOINT";
        public const int nSC_CHECKGAMEPOINT = 160;
        public const string sSC_CHECKGAMEGLORY = "CHECKGAMEGLORY";
        public const int nSC_CHECKGAMEGLORY = 427;
        public const string sSC_CHECKNATIONCREDIT = "CHECKNATIONCREDIT";
        public const int nSC_CHECKNATIONCREDIT = nSC_CHECKGAMEGLORY;
        public const string sSC_CHECKHUMCREDITEX = "CHECKHUMCREDITEX";
        public const string sSC_CHECKNATION = "CHECKNATION";
        public const int nSC_CHECKNATION = 852;
        public const string sSC_CHECKNATIONHUMCOUNT = "CHECKNATIONHUMCOUNT";
        public const int nSC_CHECKNATIONHUMCOUNT = 853;
        public const string sSC_CHECKNATIONNAMEEXISTS = "CHECKNATIONNAMEEXISTS";
        public const int nSC_CHECKNATIONNAMEEXISTS = 854;
        public const string sSC_ISNATIONKING = "ISNATIONKING";
        public const int nSC_ISNATIONKING = 855;
        public const string sSC_CHECKNAMELISTPOSITION = "CHECKNAMELISTPOSITION";
        public const int nSC_CHECKNAMELISTPOSITION = 161;
        public const string sSC_CHECKGUILDLIST = "CHECKGUILDLIST";
        public const int nSC_CHECKGUILDLIST = 162;
        public const string sSC_CHECKRENEWLEVEL = "CHECKRENEWLEVEL";
        public const int nSC_CHECKRENEWLEVEL = 163;
        public const string sSC_CHECKSLAVELEVEL = "CHECKSLAVELEVEL";
        public const int nSC_CHECKSLAVELEVEL = 164;
        public const string sSC_CHECKSLAVENAME = "CHECKSLAVENAME";
        public const int nSC_CHECKSLAVENAME = 165;
        public const string sSC_CHECKCREDITPOINT = "CHECKCREDITPOINT";
        public const int nSC_CHECKCREDITPOINT = 166;
        public const string sSC_CHECKOFGUILD = "CHECKOFGUILD";
        public const int nSC_CHECKOFGUILD = 167;
        public const string sSC_CHECKPAYMENT = "CHECKPAYMENT";
        public const int nSC_CHECKPAYMENT = 168;
        public const string sSC_CHECKUSEITEM = "CHECKUSEITEM";
        public const int nSC_CHECKUSEITEM = 169;
        public const string sSC_CHECKBAGSIZE = "CHECKBAGSIZE";
        public const int nSC_CHECKBAGSIZE = 170;
        public const string sSC_CHECKLISTCOUNT = "CHECKLISTCOUNT";
        public const int nSC_CHECKLISTCOUNT = 171;
        public const string sSC_CHECKHEROGROUP = "CHECKHEROGROUP";
        public const int nSC_CHECKHEROGROUP = 444;
        public const string sSC_CHECKHAVEHERO = "CHECKHAVEHERO";
        public const string sSC_HAVEHERO = "HAVEHERO";
        public const string sSC_HAVHERO = "HAVHERO";
        public const string sSC_CHECKHEROLOYAL = "CHECKHEROLOYAL";
        public const int nSC_CHECKHEROLOYAL = 663;
        public const string sSC_CHECKANGRYVALUE = "CHECKANGRYVALUE";
        public const int nSC_CHECKANGRYVALUE = 728;
        public const string sSC_CHECKBAGITEMCOUNTEX = "CHECKBAGITEMCOUNTEX";
        public const int nSC_CHECKBAGITEMCOUNTEX = 730;
        public const string sSC_CHECKBOXITEMCOUNT = "CHECKBOXITEMCOUNT";
        public const int nSC_CHECKBOXITEMCOUNT = 731;
        public const string sSC_CHECKCLIENTHEIGHT = "CHECKCLIENTHEIGHT";
        public const int nSC_CHECKCLIENTHEIGHT = 732;
        public const string sSC_CHECKCLIENTWIDTH = "CHECKCLIENTWIDTH";
        public const int nSC_CHECKCLIENTWIDTH = 733;
        public const string sSC_CHECKHEROONLINE = "CHECKHEROONLINE";
        public const int nSC_CHECKHEROONLINE = 664;
        public const string sSC_CHECKHEROPKPOINT = "CHECKHEROPKPOINT";
        public const int nSC_CHECKHEROPKPOINT = 665;
        public const string sSC_CHECKHEROJOB = "CHECKHEROJOB";
        public const int nSC_CHECKHEROJOB = 666;
        public const string sSC_CHECKHEROLEVEL = "CHECKHEROLEVEL";
        public const int nSC_CHECKHEROLEVEL = 667;
        public const string sSC_CHECKASSESSHERO = "CHECKASSESSHERO";
        public const int nSC_CHECKASSESSHERO = 981;
        public const string sSC_CHECKDEPUTYHERO = "CHECKDEPUTYHERO";
        public const int nSC_CHECKDEPUTYHERO = 983;
        public const string sSC_CHECKHEROAUTOPRACTICE = "CHECKHEROAUTOPRACTICE";
        public const int nSC_CHECKHEROAUTOPRACTICE = 1012;
        public const string sSC_CHECKCURRTARGETSLAVE = "CHECKCURRTARGETSLAVE";
        public const int nSC_CHECKCURRTARGETSLAVE = 785;
        public const string sSC_CHECKHUMBAG = "CHECKHUMBAG";
        public const int nSC_CHECKHUMBAG = 448;
        public const string sSC_CHECKDUMMYCOUNT = "CHECKDUMMYCOUNT";
        public const int nSC_CHECKDUMMYCOUNT = 449;
        public const string sSC_CHECKMAPDUMMYCOUNT = "CHECKMAPDUMMYCOUNT";
        public const int nSC_CHECKMAPDUMMYCOUNT = 450;
        public const string sSC_CHECKIPUTTEM = "CHECKIPUTTEM";
        public const int nSC_CHECKIPUTTEM = 451;
        public const string sSC_CHECKMEMORYITEM = "CHECKMEMORYITEM";
        public const int nSC_CHECKMEMORYITEM = 452;
        public const string sSC_CHECKITEMADDVALUEEX = "CHECKITEMADDVALUEEX";
        public const int nSC_CHECKITEMADDVALUEEX = 453;
        public const string sSC_CHECKMINE = "CHECKMINE";
        public const int nSC_CHECKMINE = 454;
        public const string sSC_CHECKFOUNDRYITEM = "CHECKFOUNDRYITEM";
        public const int nSC_CHECKFOUNDRYITEM = 455;
        public const string sSC_CHECKDC = "CHECKDC";
        public const int nSC_CHECKDC = 172;
        public const string sSC_CHECKMC = "CHECKMC";
        public const int nSC_CHECKMC = 173;
        public const string sSC_CHECKSC = "CHECKSC";
        public const int nSC_CHECKSC = 174;
        public const string sSC_CHECKHP = "CHECKHP";
        public const int nSC_CHECKHP = 175;
        public const string sSC_CHECKHPPER = "CHECKHPPER";
        public const int nSC_CHECKHPPER = 911;
        public const string sSC_CHECKMP = "CHECKMP";
        public const int nSC_CHECKMP = 176;
        public const string sSC_CHECKMPPER = "CHECKMPPER";
        public const int nSC_CHECKMPPER = 912;
        public const string sSC_CHECKITEMTYPE = "CHECKITEMTYPE";
        public const int nSC_CHECKITEMTYPE = 180;
        public const string sSC_CHECKEXP = "CHECKEXP";
        public const int nSC_CHECKEXP = 181;
        public const string sSC_CHECKCASTLEGOLD = "CHECKCASTLEGOLD";
        public const int nSC_CHECKCASTLEGOLD = 182;
        public const string sSC_PASSWORDERRORCOUNT = "PASSWORDERRORCOUNT";
        public const int nSC_PASSWORDERRORCOUNT = 183;
        public const string sSC_ISLOCKPASSWORD = "ISLOCKPASSWORD";
        public const int nSC_ISLOCKPASSWORD = 184;
        public const string sSC_ISLOCKSTORAGE = "ISLOCKSTORAGE";
        public const int nSC_ISLOCKSTORAGE = 185;
        public const string sSC_CHECKBUILDPOINT = "CHECKGUILDBUILDPOINT";
        public const int nSC_CHECKBUILDPOINT = 186;
        public const string sSC_CHECKAURAEPOINT = "CHECKGUILDAURAEPOINT";
        public const int nSC_CHECKAURAEPOINT = 187;
        public const string sSC_CHECKSTABILITYPOINT = "CHECKGUILDSTABILITYPOINT";
        public const int nSC_CHECKSTABILITYPOINT = 188;
        public const string sSC_CHECKFLOURISHPOINT = "CHECKGUILDFLOURISHPOINT";
        public const int nSC_CHECKFLOURISHPOINT = 189;
        public const string sSC_CHECKCONTRIBUTION = "CHECKCONTRIBUTION";
        // 贡献度
        public const int nSC_CHECKCONTRIBUTION = 190;
        public const string sSC_CHECKRANGEMONCOUNT = "CHECKRANGEMONCOUNT";
        // 检查一个区域中有多少怪
        public const int nSC_CHECKRANGEMONCOUNT = 191;
        public const string sSC_CHECKITEMADDVALUE = "CHECKITEMADDVALUE";
        public const int nSC_CHECKITEMADDVALUE = 192;
        public const string sSC_CHECKITEMFLUTEINDEXHASSTONE = "CHECKITEMFLUTEINDEXHASSTONE";
        public const int nSC_CHECKITEMFLUTEINDEXHASSTONE = 827;
        public const string sSC_CHECKNEWITEMVALUE = "CHECKNEWITEMVALUE";
        public const int nSC_CHECKNEWITEMVALUE = 709;
        public const string sSC_CHECKCUSTOMITEMVALUE = "CHECKCUSTOMITEMVALUE";
        public const int nSC_CHECKCUSTOMITEMVALUE = 1036;
        public const string sSC_GETCUSTOMITEMVALUE = "GETCUSTOMITEMVALUE";
        public const int nSC_GETCUSTOMITEMVALUE = 1038;
        public const string sSC_CHECKCUSTOMITEMPROGRESSBARVALUE = "CHECKCUSTOMITEMPROGRESSBARVALUE";
        public const int nSC_CHECKCUSTOMITEMPROGRESSBARVALUE = 1040;
        public const string sSC_GETCUSTOMITEMPROGRESSBARVALUE = "GETCUSTOMITEMPROGRESSBARVALUE";
        public const int nSC_GETCUSTOMITEMPROGRESSBARVALUE = 1041;
        public const string sSC_GETNEWITEMVALUE = "GETNEWITEMVALUE";
        public const int nSC_GETNEWITEMVALUE = 849;
        public const string sSC_MAPHUMISSAMEGUILD = "MAPHUMISSAMEGUILD";
        public const int nSC_MAPHUMISSAMEGUILD = 850;
        public const string sSC_CHECKINMAPRANGE = "CHECKINMAPRANGE";
        public const int nSC_CHECKINMAPRANGE = 193;
        public const string sSC_CHECKHUMINRANGE = "CHECKHUMINRANGE";
        public const string sSC_CHECKINMINIMAP = "CHECKINMINIMAP";
        public const int nSC_CHECKINMINIMAP = 986;
        public const string sSC_CASTLECHANGEDAY = "CASTLECHANGEDAY";
        public const int nSC_CASTLECHANGEDAY = 194;
        public const string sSC_CASTLEWARDAY = "CASTLEWARAY";
        public const int nSC_CASTLEWARDAY = 195;
        public const string sSC_ONLINELONGMIN = "ONLINELONGMIN";
        public const int nSC_ONLINELONGMIN = 196;
        public const string sSC_CHECKGUILDCHIEFITEMCOUNT = "CHECKGUILDCHIEFITEMCOUNT";
        public const int nSC_CHECKGUILDCHIEFITEMCOUNT = 197;
        public const string sSC_CHECKNAMEDATELIST = "CHECKNAMEDATELIST";
        public const int nSC_CHECKNAMEDATELIST = 198;
        public const string sSC_CHECKNAMEDATETIMELIST = "CHECKNAMEDATETIMELIST";
        public const int nSC_CHECKNAMEDATETIMELIST = 425;
        public const string sSC_CHECKMAPHUMANCOUNT = "CHECKMAPHUMANCOUNT";
        public const int nSC_CHECKMAPHUMANCOUNT = 199;
        public const string sSC_CHECKRANGEHUMCOUNT = "CHECKRANGEHUMCOUNT";
        public const int nSC_CHECKRANGEHUMCOUNT = 839;
        public const string sSC_CHECKBATTLESTATUS = "CHECKBATTLESTATUS";
        public const int nSC_CHECKBATTLESTATUS = 903;
        public const string sSC_CHECKSELFSTATUS = "CHECKSELFSTATUS";
        public const int nSC_CHECKSELFSTATUS = 840;
        public const string sSC_CHECKSHIELDSTATEOPEN = "CHECKSHIELDSTATEOPEN";
        public const int nSC_CHECKSHIELDSTATEOPEN = 841;
        public const string sSC_CHECKSLAVEINRANGE = "CHECKSLAVEINRANGE";
        public const int nSC_CHECKSLAVEINRANGE = 842;
        public const string sSC_CHECKSTATEVALUE = "CHECKSTATEVALUE";
        public const int nSC_CHECKSTATEVALUE = 843;
        public const string sSC_CHECKSUCKDAMAGE = "CHECKSUCKDAMAGE";
        public const int nSC_CHECKSUCKDAMAGE = 844;
        public const string sSC_CHECKHEROSUCKDAMAGE = "CHECKHEROSUCKDAMAGE";
        public const int nSC_CHECKHEROSUCKDAMAGE = 887;
        public const string sSC_CHECKUPGRADEITEMNAME = "CHECKUPGRADEITEMNAME";
        public const int nSC_CHECKUPGRADEITEMNAME = 845;
        public const string sSC_FINDMONPOINT = "FINDMONPOINT";
        public const int nSC_FINDMONPOINT = 847;
        public const string sSC_GETGUILDMEMBERCOUNT = "GETGUILDMEMBERCOUNT";
        public const int nSC_GETGUILDMEMBERCOUNT = 848;
        public const string sSC_CHECKMAPMONCOUNT = "CHECKMAPMONCOUNT";
        public const int nSC_CHECKMAPMONCOUNT = 200;
        public const string sSC_CHECKMAPSAMEMONCOUNT = "CHECKMAPSAMEMONCOUNT";
        public const int nSC_CHECKMAPSAMEMONCOUNT = 837;
        public const string sSC_CHECKVAR = "CHECKVAR";
        public const int nSC_CHECKVAR = 201;
        public const string sSC_CHECKSERVERNAME = "CHECKSERVERNAME";
        public const int nSC_CHECKSERVERNAME = 202;
        public const string sSC_CHECKMAP = "CHECKMAP";
        public const int nSC_CHECKMAP = 203;
        public const string sSC_CHECKMAPNAME = "CHECKMAPNAME";
        public const int nSC_CHECKMAPNAME = 426;
        public const string sSC_CHECKSIGNMAP = "CHECKSIGNMAP";
        public const int nSC_CHECKSIGNMAP = 428;
        public const string sSC_CHECKMASKED = "CHECKMASKED";
        public const int nSC_CHECKMASKED = 443;
        public const string sSC_CHECKINCURRRECT = "CHECKINCURRRECT";
        public const int nSC_CHECKINCURRRECT = 431;
        public const string sSC_INCASTLEWARAREA = "INCASTLEWARAREA";
        public const string sSC_CHECKCASTLEWARAREA = "CHECKCASTLEWARAREA";
        public const string sSC_CHECKINWARAREA = "CHECKINWARAREA";
        public const int nSC_INCASTLEWARAREA = 430;
        public const string sSC_CHECKRECALL = "CHECKRECALL";
        public const int nSC_CHECKRECALL = 432;
        public const string sSC_ISUNDERWAR = "ISUNDERWAR";
        public const string sSC_CHECKUNDERWAR = "CHECKUNDERWAR";
        public const int nSC_ISUNDERWAR = 433;
        public const string sSC_CHECKGUILDMEMBERMAXLIMIT = "CHECKGUILDMEMBERMAXLIMIT";
        public const string sSC_CHECKGUILDMEMBERMAXLIMITCOUNT = "CHECKGUILDMEMBERMAXLIMITCOUNT";
        public const int nSC_CHECKGUILDMEMBERMAXLIMIT = 434;
        public const string sSC_CHECKGUILDMEMBERCOUNT = "CHECKGUILDMEMBERCOUNT";
        public const int nSC_CHECKGUILDMEMBERCOUNT = 784;
        public const string sSC_CHECKGUILDMEMBER = "CHECKGUILDMEMBER";
        public const int nSC_CHECKGUILDMEMBER = 440;
        public const string sSC_CHECKGUILDNAMEDATELIST = "CHECKGUILDNAMEDATELIST";
        public const int nSC_CHECKGUILDNAMEDATELIST = 441;
        public const string sSC_CHECKBAGITEMINLIST = "CHECKBAGITEMINLIST";
        public const int nSC_CHECKBAGITEMINLIST = 442;
        public const string sSC_CHECKMAPMOVE = "CHECKMAPMOVE";
        public const int nSC_CHECKMAPMOVE = 435;
        public const string sSC_CHECKCURRTARGETRACE = "CHECKCURRTARGETRACE";
        public const int nSC_CHECKCURRTARGETRACE = 436;
        public const string sSC_CHECKHITMONNAME = "CHECKHITMONNAME";
        public const int nSC_CHECKHITMONNAME = 832;
        public const string sSC_CHECKPKPOINTEX = "CHECKPKPOINTEX";
        public const int nSC_CHECKPKPOINTEX = 437;
        public const string sSC_CHECKSKILL = "CHECKSKILL";
        public const int nSC_CHECKSKILL = 438;
        public const string sSC_CHECKTRANPOINT = "CHECKTRANPOINT";
        public const int nSC_CHECKTRANPOINT = 693;
        public const string sSC_INDEXOF = "INDEXOF";
        public const int nSC_INDEXOF = 439;
        public const string sSC_REVIVESLAVE = "REVIVESLAVES";
        public const int nSC_REVIVESLAVE = 206;
        public const string sSC_CHECKMAGICLVL = "CHECKMAGICLVL";
        public const int nSC_CHECKMAGICLVL = 207;
        public const string sSC_CHECKGROUPCLASS = "CHECKGROUPCLASS";
        public const int nSC_CHECKGROUPCLASS = 208;
        // ==================================================================
        public const string sCheckDiemon = "CHECKDIEMON";
        // 检查人物死亡被指定怪物杀死
        public const int nCheckDiemon = 209;
        public const string scheckkillplaymon = "CHECKKILLPLAYMON";
        // 检查杀死怪物
        public const int ncheckkillplaymon = 210;
        public const string sSC_CHECKRANDOMNO = "CHECKRANDOMNO";
        // 检测输入的验证码是否正确
        public const int nSC_CHECKRANDOMNO = 212;
        public const string sSC_CHECKISONMAP = "CHECKISONMAP";
        public const string sSC_ISONMAP = "ISONMAP";
        // 检测当前人是否在MAP地图上
        public const int nSC_CHECKISONMAP = 213;
        public const string sSC_KILLBYHUM = "KILLBYHUM";
        // 是否被人杀
        public const int nSC_KILLBYHUM = 214;
        public const string sSC_CHECKKILLBYHUM = "CHECKKILLBYHUM";
        public const int nSC_CHECKKILLBYHUM = 833;
        public const string sSC_KILLBYMON = "KILLBYMON";
        // 是否被怪杀
        public const int nSC_KILLBYMON = 215;
        public const string sSC_CHECKINSAFEZONE = "CHECKINSAFEZONE";
        public const string sSC_INSAFEZONE = "INSAFEZONE";
        // 检测人物是否在安全区
        public const int nSC_CHECKINSAFEZONE = 216;
        public const string sSC_ISGROUPMASTER = "ISGROUPMASTER";
        public const string sSC_CHECKGROUPLEADER = "CHECKGROUPLEADER";
        // 检测是否组长
        public const int nSC_ISGROUPMASTER = 217;
        public const string sSC_CHECKONLINE = "CHECKONLINE";
        public const int nSC_CHECKONLINE = 218;
        public const string sSC_CHECKONLINEPLAYCOUNT = "CHECKONLINEPLAYCOUNT";
        public const int nSC_CHECKONLINEPLAYCOUNT = 219;
        public const string sSC_CHECKDLGITEMADDVALUE = "CHECKDLGITEMADDVALUE";
        public const int nSC_CHECKDLGITEMADDVALUE = 220;
        public const string sSC_CHECKDLGITEMNAME = "CHECKDLGITEMNAME";
        public const int nSC_CHECKDLGITEMNAME = 221;
        public const string sSC_ISDUPMODE = "ISDUPMODE";
        public const int nSC_ISDUPMODE = 222;
        public const string sSC_ISSAMEGUILDONMAP = "ISSAMEGUILDONMAP";
        public const int nSC_ISSAMEGUILDONMAP = 223;
        public const string sSC_MONTHOFYEAR = "MONTHOFYEAR";
        public const int nSC_MONTHOFYEAR = 224;
        public const string sSC_DAYOFMONTH = "DAYOFMONTH";
        public const int nSC_DAYOFMONTH = 225;
        public const string sSC_ISDUMMY = "ISDUMMY";
        public const int nSC_ISDUMMY = 226;
        public const string sSC_ISAI = "ISAI";
        public const int nSC_ISAI = 227;
        public const string sSC_ISOFFLINEMODE = "ISOFFLINEMODE";
        public const int nSC_ISOFFLINEMODE = 228;
        public const string sSC_CHECKOFFLINE = "CHECKOFFLINE";
        public const string sSC_CHECKATTACKMODE = "CHECKATTACKMODE";
        public const int nSC_CHECKATTACKMODE = 229;
        public const string sSC_COMPARETEXT = "COMPARETEXT";
        public const int nSC_COMPARETEXT = 230;
        public const string sSC_CHECKCONTAINSTEXT = "CHECKCONTAINSTEXT";
        public const int nSC_CHECKCONTAINSTEXT = 231;
        public const string sSC_CHECKCONTAINSTEXTLIST = "CHECKCONTAINSTEXTLIST";
        public const int nSC_CHECKCONTAINSTEXTLIST = 232;
        public const string sSC_CHECKCONTAINSTEXTLISTEX = "CHECKCONTAINSTEXTLISTEX";
        public const int nSC_CHECKCONTAINSTEXTLISTEX = 233;
        public const string sSC_CHECKTEXTLIST = "CHECKTEXTLIST";
        public const int nSC_CHECKTEXTLIST = 234;
        public const string sSC_CHECKTEXTLENGTH = "CHECKTEXTLENGTH";
        public const string sSC_CHECKSTRINGLENGTH = "CHECKSTRINGLENGTH";
        public const int nSC_CHECKTEXTLENGTH = 235;
        public const string sSC_CHECKDLGITEMTYPE = "CHECKDLGITEMTYPE";
        public const int nSC_CHECKDLGITEMTYPE = 236;
        public const string sSC_CHECKPUTITEMTYPE = "CHECKPUTITEMTYPE";
        public const string sSC_CHECKITEMSTATE = "CHECKITEMSTATE";
        public const int nSC_CHECKITEMSTATE = 237;
        public const string sSC_CHECKCANUSEITEM = "CHECKCANUSEITEM";
        public const int nSC_CHECKCANUSEITEM = 244;
        public const string sSC_CHECKITEMBIND = "CHECKITEMBIND";
        public const int nSC_CHECKITEMBIND = 245;
        public const string sSC_CHECKUSEITEMBIND = "CHECKUSEITEMBIND";
        public const int nSC_CHECKUSEITEMBIND = 246;
        public const string sSC_CHECKUSEITEMSTARSLEVEL = "CHECKUSEITEMSTARSLEVEL";
        public const int nSC_CHECKUSEITEMSTARSLEVEL = 247;
        public const string sSC_CHECKITEMUPGRADECOUNT = "CHECKITEMUPGRADECOUNT";
        public const string sSC_CHECKITEMTRAININGCOUNT = "CHECKITEMTRAININGCOUNT";
        public const string sSC_CHECKUPGRADECOUNT = "CHECKUPGRADECOUNT";
        public const string sSC_CHECKUPGRADEITEMS = "CHECKUPGRADEITEMS";
        public const string sSC_CHECKBAGITEMSTARSLEVEL = "CHECKBAGITEMSTARSLEVEL";
        public const int nSC_CHECKBAGITEMSTARSLEVEL = 415;
        public const string sSC_CHECKITEMNEWADDVALUE = "CHECKITEMNEWADDVALUE";
        public const int nSC_CHECKITEMNEWADDVALUE = 555;
        public const string sSC_CHECKITEMNEWADDVALUECOUNT = "CHECKITEMNEWADDVALUECOUNT";
        public const int nSC_CHECKITEMNEWADDVALUECOUNT = 556;
        public const string sSC_CHECKITEMNAMECOLOR = "CHECKITEMNAMECOLOR";
        public const int nSC_CHECKITEMNAMECOLOR = 248;
        public const string sSC_CHECKITEMDURA = "CHECKITEMDURA";
        public const int nSC_CHECKITEMDURA = 249;
        public const string sSC_CHECKITEMLIMIT = "CHECKITEMLIMIT";
        public const int nSC_CHECKITEMLIMIT = 250;
        public const string sSC_CHECKITEMLIMITCOUNT = "CHECKITEMLIMITCOUNT";
        public const int nSC_CHECKITEMLIMITCOUNT = 251;
        public const string sSC_CHECKTAKEONITEM = "CHECKTAKEONITEM";
        public const int nSC_CHECKTAKEONITEM = 238;
        public const string sSC_CHECKTAKEOFFITEM = "CHECKTAKEOFFITEM";
        public const int nSC_CHECKTAKEOFFITEM = 239;
        // Action
        public const string sSET = "SET";
        public const int nSET = 1;
        public const string sTAKE = "TAKE";
        public const int nTAKE = 2;
        public const string sSC_GIVE = "GIVE";
        public const int nSC_GIVE = 3;
        public const string sSC_GIVEEX = "GIVEEX";
        public const string sSC_GIVEONGROUND = "GIVEONGROUND";
        public const int nSC_GIVEONGROUND = 960;
        public const string sTAKEW = "TAKEW";
        public const int nTAKEW = 4;
        public const string sCLOSE = "CLOSE";
        public const int nCLOSE = 5;
        public const string sRESET = "RESET";
        public const int nRESET = 6;
        public const string sSETOPEN = "SETOPEN";
        public const int nSETOPEN = 7;
        public const string sSETUNIT = "SETUNIT";
        public const int nSETUNIT = 8;
        public const string sRESETUNIT = "RESETUNIT";
        public const int nRESETUNIT = 9;
        public const string sBREAK = "BREAK";
        public const int nBREAK = 10;
        public const string sTIMERECALL = "TIMERECALL";
        public const int nTIMERECALL = 11;
        public const string sSC_PARAM1 = "PARAM1";
        public const int nSC_PARAM1 = 12;
        public const string sSC_PARAM2 = "PARAM2";
        public const int nSC_PARAM2 = 13;
        public const string sSC_PARAM3 = "PARAM3";
        public const int nSC_PARAM3 = 14;
        public const string sSC_PARAM4 = "PARAM4";
        public const int nSC_PARAM4 = 15;
        public const string sSC_PARAM5 = "PARAM5";
        public const int nSC_PARAM5 = 874;
        public const string sSC_PARAM6 = "PARAM6";
        public const int nSC_PARAM6 = 875;
        public const string sSC_PARAM7 = "PARAM7";
        public const int nSC_PARAM7 = 876;
        public const string sSC_PARAM8 = "PARAM8";
        public const int nSC_PARAM8 = 877;
        public const string sSC_PARAM9 = "PARAM9";
        public const int nSC_PARAM9 = 878;
        public const string sSC_EXEACTION = "EXEACTION";
        public const int nSC_EXEACTION = 16;
        public const string sMAPMOVE = "MAPMOVE";
        public const int nMAPMOVE = 19;
        public const string sMAP = "MAP";
        public const int nMAP = 20;
        public const string sTAKECHECKITEM = "TAKECHECKITEM";
        public const int nTAKECHECKITEM = 21;
        public const string sMONGEN = "MONGEN";
        public const int nMONGEN = 22;
        public const string sSC_MONGENP = "MONGENP";
        public const int nSC_MONGENP = 23;
        public const string sMONCLEAR = "MONCLEAR";
        public const int nMONCLEAR = 24;
        public const string sMOV = "MOV";
        public const int nMOV = 25;
        public const string sINC = "INC";
        public const int nINC = 26;
        public const string sDEC = "DEC";
        public const int nDEC = 27;
        public const string sSUM = "SUM";
        public const int nSUM = 28;
        /// <summary>
        /// 变量运算 除法
        /// </summary>
        public const string sSC_DIV = "DIV";
        public const int nSC_DIV = 241;
        /// <summary>
        /// 变量运算 乘法
        /// </summary>
        public const string sSC_MUL = "MUL";
        public const int nSC_MUL = 242;
        /// <summary>
        /// 量运算 百分比
        /// </summary>
        public const string sSC_PERCENT = "PERCENT";
        public const int nSC_PERCENT = 243;
        public const string sSC_CALCPERCENT = "CALCPERCENT";
        public const int nSC_CALCPERCENT = 616;
        public const string sSC_ADDCACHENAMELIST = "ADDCACHENAMELIST";
        public const int nSC_ADDCACHENAMELIST = 617;
        public const string sSC_DELCACHENAMELIST = "DELCACHENAMELIST";
        public const int nSC_DELCACHENAMELIST = 618;
        public const string sSC_CLEARCACHENAMELIST = "CLEARCACHENAMELIST";
        public const int nSC_CLEARCACHENAMELIST = 619;
        public const string sSC_ADDMAXWEIGHT = "ADDMAXWEIGHT";
        public const int nSC_ADDMAXWEIGHT = 620;
        public const string sSC_ADDHUMNEWVALUE = "ADDHUMNEWVALUE";
        public const int nSC_ADDHUMNEWVALUE = 650;
        public const string sSC_CLEARHUMGROUPITEMRATES = "CLEARHUMGROUPITEMRATES";
        public const int nSC_CLEARHUMGROUPITEMRATES = 714;
        public const string sSC_CLICKNPC = "CLICKNPC";
        public const int nSC_CLICKNPC = 715;
        public const string sSC_CLICKNPCLOCAL = "CLICKNPCLOCAL";
        public const int nSC_CLICKNPCLOCAL = 906;
        public const string sSC_ADDTOLIST = "ADDTOLIST";
        public const int nSC_ADDTOLIST = 651;
        public const string sSC_GETLISTVARCOUNT = "GETLISTVARCOUNT";
        public const int nSC_GETLISTVARCOUNT = 678;
        public const string sSC_GETLISTVARINDEX = "GETLISTVARINDEX";
        public const int nSC_GETLISTVARINDEX = 679;
        public const string sSC_CHECKVARINLIST = "CHECKVARINLIST";
        public const int nSC_CHECKVARINLIST = 692;
        public const string sSC_CHECKLISTALLDIGIT = "CHECKLISTALLDIGIT";
        public const int nSC_CHECKLISTALLDIGIT = 705;
        public const string sSC_CHECKSHOPSTALLSTATUS = "CHECKSHOPSTALLSTATUS";
        public const int nSC_CHECKSHOPSTALLSTATUS = 804;
        public const string sSC_CHECKSELFRANKNO = "CHECKSELFRANKNO";
        public const int nSC_CHECKSELFRANKNO = 805;
        public const string sSC_GETRANKLEVELBYNAME = "GETRANKLEVELBYNAME";
        public const int nSC_GETRANKLEVELBYNAME = 806;
        public const string sSC_GETRANKLEVELBYNO = "GETRANKLEVELBYNO";
        public const int nSC_GETRANKLEVELBYNO = 807;
        public const string sSC_GETRANKNAMEBYNO = "GETRANKNAMEBYNO";
        public const int nSC_GETRANKNAMEBYNO = 808;
        public const string sSC_GETRANKNOBYNAME = "GETRANKNOBYNAME";
        public const int nSC_GETRANKNOBYNAME = 809;
        public const string sSC_CHECKDICTALLDIGIT = "CHECKDICTALLDIGIT";
        public const int nSC_CHECKDICTALLDIGIT = 736;
        public const string sSC_CHECKFENGHAO = "CHECKFENGHAO";
        public const int nSC_CHECKFENGHAO = 737;
        public const string sSC_GIVEFENGHAO = "GIVEFENGHAO";
        public const int nSC_GIVEFENGHAO = 978;
        public const string sSC_RECYCFENGHAO = "RECYCFENGHAO";
        public const int nSC_RECYCFENGHAO = 979;
        public const string sSC_CHECKSCRIPTPARAM = "CHECKSCRIPTPARAM";
        public const int nSC_CHECKSCRIPTPARAM = 980;
        public const string sSC_CHECKFULLBEAD = "CHECKFULLBEAD";
        public const int nSC_CHECKFULLBEAD = 738;
        public const string sSC_CHECKINDICT = "CHECKINDICT";
        public const int nSC_CHECKINDICT = 739;
        public const string sSC_GETDICTKEYCOUNT = "GETDICTKEYCOUNT";
        public const int nSC_GETDICTKEYCOUNT = 742;
        public const string sSC_GETDICTMAXVALUE = "GETDICTMAXVALUE";
        public const int nSC_GETDICTMAXVALUE = 743;
        public const string sSC_GETDICTMINVALUE = "GETDICTMINVALUE";
        public const int nSC_GETDICTMINVALUE = 744;
        public const string sSC_GETDICTITEMS = "GETDICTITEMS";
        public const int nSC_GETDICTITEMS = 772;
        public const string sSC_FINDNPCPOINT = "FINDNPCPOINT";
        public const int nSC_FINDNPCPOINT = 773;
        public const string sSC_GETFENGHAOREMAININGTIME = "GETFENGHAOREMAININGTIME";
        public const int nSC_GETFENGHAOREMAININGTIME = 745;
        public const string sSC_GETHUMGROUPITEMRATE = "GETHUMGROUPITEMRATE";
        public const int nSC_GETHUMGROUPITEMRATE = 746;
        public const string sSC_GETHUMVAR = "GETHUMVAR";
        public const int nSC_GETHUMVAR = 747;
        public const string sSC_SETHUMVAR = "SETHUMVAR";
        public const int nSC_SETHUMVAR = 778;
        public const string sSC_GETINSURANCECOUNTXX = "GETINSURANCECOUNTXX";
        public const int nSC_GETINSURANCECOUNTXX = 748;
        public const string sSC_SETINSURANCECOUNTXX = "SETINSURANCECOUNTXX";
        public const int nSC_SETINSURANCECOUNTXX = 777;
        public const string sSC_GETITEMADDBYTE = "GETITEMADDBYTE";
        public const int nSC_GETITEMADDBYTE = 749;
        public const string sSC_GETITEMADDINT = "GETITEMADDINT";
        public const int nSC_GETITEMADDINT = 750;
        public const string sSC_GETITEMADDTEXT = "GETITEMADDTEXT";
        public const int nSC_GETITEMADDTEXT = 751;
        public const string sSC_SETITEMADDBYTE = "SETITEMADDBYTE";
        public const int nSC_SETITEMADDBYTE = 815;
        public const string sSC_SETITEMADDINT = "SETITEMADDINT";
        public const int nSC_SETITEMADDINT = 816;
        public const string sSC_SETITEMADDTEXT = "SETITEMADDTEXT";
        public const int nSC_SETITEMADDTEXT = 817;
        public const string sSC_ITEMADDSTONE = "ITEMADDSTONE";
        public const int nSC_ITEMADDSTONE = 925;
        public const string sSC_ITEMDELSTONE = "ITEMDELSTONE";
        public const int nSC_ITEMDELSTONE = 926;
        public const string sSC_ITEMOFFSTONE = "ITEMOFFSTONE";
        public const int nSC_ITEMOFFSTONE = 927;
        public const string sSC_SETITEMEFFECT = "SETITEMEFFECT";
        public const int nSC_SETITEMEFFECT = 823;
        public const string sSC_SETITEMWINDOWEFFECTINDEX = "SETITEMWINDOWEFFECTINDEX";
        public const int nSC_SETITEMWINDOWEFFECTINDEX = 1000;
        public const string sSC_TAKEBAGITEM = "TAKEBAGITEM";
        public const int nSC_TAKEBAGITEM = 1001;
        public const string sSC_TAKEBAGITEMCOLOR = "TAKEBAGITEMCOLOR";
        public const int nSC_TAKEBAGITEMCOLOR = 1002;
        public const string sSC_TAKEBAGITEMEX = "TAKEBAGITEMEX";
        public const int nSC_TAKEBAGITEMEX = 1003;
        public const string sSC_SETITEMLOOKS = "SETITEMLOOKS";
        public const int nSC_SETITEMLOOKS = 821;
        public const string sSC_SETITEMSHAPE = "SETITEMSHAPE";
        public const int nSC_SETITEMSHAPE = 822;
        public const string sSC_SETMINIMAPRANGE = "SETMINIMAPRANGE";
        public const int nSC_SETMINIMAPRANGE = 987;
        public const string sSC_SETNEXTDAMAGE = "SETNEXTDAMAGE";
        public const int nSC_SETNEXTDAMAGE = 824;
        public const string sSC_SETIGNORETARGETDEFENSE = "SETIGNORETARGETDEFENSE";
        public const int nSC_SETIGNORETARGETDEFENSE = 825;
        public const string sSC_SETSUCKDAMAGE = "SETSUCKDAMAGE";
        public const int nSC_SETSUCKDAMAGE = 885;
        public const string sSC_STRUCKDAMAGEABSORB = "STRUCKDAMAGEABSORB";
        public const int nSC_STRUCKDAMAGEABSORB = 895;
        public const string sSC_SETSPACEMOTAEBO = "SETSPACEMOTAEBO";
        public const int nSC_SETSPACEMOTAEBO = 896;
        public const string sSC_SETHEROSUCKDAMAGE = "SETHEROSUCKDAMAGE";
        public const int nSC_SETHEROSUCKDAMAGE = 886;
        public const string sSC_SETREBORN = "SETREBORN";
        public const int nSC_SETREBORN = 826;
        public const string sSC_GETITEMADDVALUE = "GETITEMADDVALUE";
        public const int nSC_GETITEMADDVALUE = 752;
        public const string sSC_GETITEMFIELDVALUE = "GETITEMFIELDVALUE";
        public const int nSC_GETITEMFIELDVALUE = 753;
        public const string sSC_GETDBITEMFIELDVALUE = "GETDBITEMFIELDVALUE";
        public const int nSC_GETDBITEMFIELDVALUE = 780;
        public const string sSC_GETDBIDXITEMFIELDVALUE = "GETDBIDXITEMFIELDVALUE";
        public const int nSC_GETDBIDXITEMFIELDVALUE = 819;
        public const string sSC_GETALLDBITEMFIELDVALUE = "GETALLDBITEMFIELDVALUE";
        public const int nSC_GETALLDBITEMFIELDVALUE = 781;
        public const string sSC_GETITEMREMAININGTIME = "GETITEMREMAININGTIME";
        public const int nSC_GETITEMREMAININGTIME = 754;
        public const string sSC_GETITEMTRAININGCOUNT = "GETITEMTRAININGCOUNT";
        public const int nSC_GETITEMTRAININGCOUNT = 755;
        public const string sSC_GETMAGICINFO = "GETMAGICINFO";
        public const int nSC_GETMAGICINFO = 756;
        public const string sSC_GETDBMAGICIDFIELDVALUE = "GETDBMAGICIDFIELDVALUE";
        public const int nSC_GETDBMAGICIDFIELDVALUE = 782;
        public const string sSC_GETDBMAGICFIELDVALUE = "GETDBMAGICFIELDVALUE";
        public const int nSC_GETDBMAGICFIELDVALUE = 820;
        public const string sSC_GETDBMONSTERFIELDVALUE = "GETDBMONSTERFIELDVALUE";
        public const int nSC_GETDBMONSTERFIELDVALUE = 783;
        public const string sSC_GETNODROPITEMCOUNT = "GETNODROPITEMCOUNT";
        public const int nSC_GETNODROPITEMCOUNT = 757;
        public const string sSC_SETNODROPITEMCOUNT = "SETNODROPITEMCOUNT";
        public const int nSC_SETNODROPITEMCOUNT = 818;
        public const string sSC_GETPLAYINFO = "GETPLAYINFO";
        public const int nSC_GETPLAYINFO = 758;
        public const string sSC_GETSKILLCD = "GETSKILLCD";
        public const int nSC_GETSKILLCD = 759;
        public const string sSC_GETSKILLPOWER = "GETSKILLPOWER";
        public const int nSC_GETSKILLPOWER = 897;
        public const string sSC_GETSKILLDECCD = "GETSKILLDECCD";
        public const int nSC_GETSKILLDECCD = 760;
        public const string sSC_SETSKILLDECCD = "SETSKILLDECCD";
        public const int nSC_SETSKILLDECCD = 761;
        public const string sSC_SETSKILLPOWER = "SETSKILLPOWER";
        public const int nSC_SETSKILLPOWER = 898;
        public const string sSC_SETSKILL58ATTACKCOUNT = "SETSKILL58ATTACKCOUNT";
        public const int nSC_SETSKILL58ATTACKCOUNT = 892;
        public const string sSC_SETMAGICEFFECT = "SETMAGICEFFECT";
        public const int nSC_SETMAGICEFFECT = 893;
        public const string sSC_GETUSERNAME = "GETUSERNAME";
        public const int nSC_GETUSERNAME = 762;
        public const string sSC_GETBAGITEMCOUNT = "GETBAGITEMCOUNT";
        public const int nSC_GETBAGITEMCOUNT = 763;
        public const string sSC_DELBOXITEM = "DELBOXITEM";
        public const int nSC_DELBOXITEM = 764;
        public const string sSC_GIVEBOXITEM = "GIVEBOXITEM";
        public const int nSC_GIVEBOXITEM = 765;
        public const string sSC_RETURNBOXITEM = "RETURNBOXITEM";
        public const int nSC_RETURNBOXITEM = 766;
        public const string sSC_SETUPGRADEITEM = "SETUPGRADEITEM";
        public const int nSC_SETUPGRADEITEM = 767;
        public const string sSC_SETUPGRADEFAIL = "SETUPGRADEFAIL";
        public const int nSC_SETUPGRADEFAIL = 899;
        public const string sSC_STOPWEAPONBROKEN = "STOPWEAPONBROKEN";
        public const int nSC_STOPWEAPONBROKEN = 1004;
        public const string sSC_STOPWEAPONCURSE = "STOPWEAPONCURSE";
        public const int nSC_STOPWEAPONCURSE = 1005;
        public const string sSC_GIVEBOXITEMEX = "GIVEBOXITEMEX";
        public const int nSC_GIVEBOXITEMEX = 768;
        public const string sSC_UNALLOWITEMINTOBOX = "UNALLOWITEMINTOBOX";
        public const int nSC_UNALLOWITEMINTOBOX = 924;
        public const string sSC_GIVEFULLBEAD = "GIVEFULLBEAD";
        public const int nSC_GIVEFULLBEAD = 769;
        public const string sSC_TAKEFULLBEAD = "TAKEFULLBEAD";
        public const int nSC_TAKEFULLBEAD = 870;
        public const string sSC_GIVEONITEM = "GIVEONITEM";
        public const int nSC_GIVEONITEM = 770;
        public const string sSC_EXTRACTLIST = "EXTRACTLIST";
        public const int nSC_EXTRACTLIST = 771;
        public const string sSC_INSERTTOLIST = "INSERTTOLIST";
        public const int nSC_INSERTTOLIST = 680;
        public const string sSC_REMOVELISTBYINDEX = "REMOVELISTBYINDEX";
        public const int nSC_REMOVELISTBYINDEX = 681;
        public const string sSC_REMOVELISTBYCONTENT = "REMOVELISTBYCONTENT";
        public const int nSC_REMOVELISTBYCONTENT = 682;
        public const string sSC_REPLACELISTBYCONTENT = "REPLACELISTBYCONTENT";
        public const int nSC_REPLACELISTBYCONTENT = 683;
        public const string sSC_REPLACELISTBYINDEX = "REPLACELISTBYINDEX";
        public const int nSC_REPLACELISTBYINDEX = 684;
        public const string sSC_REVERSELIST = "REVERSELIST";
        public const int nSC_REVERSELIST = 685;
        public const string sSC_SORTLIST = "SORTLIST";
        public const int nSC_SORTLIST = 686;
        public const string sSC_GETLISTMAXVAR = "GETLISTMAXVAR";
        public const int nSC_GETLISTMAXVAR = 687;
        public const string sSC_GETLISTMINVAR = "GETLISTMINVAR";
        public const int nSC_GETLISTMINVAR = 688;
        public const string sSC_BAGITEMTOSTORAGE = "BAGITEMTOSTORAGE";
        public const int nSC_BAGITEMTOSTORAGE = 652;
        public const string sSC_BAGITEMTOSTORAGEIDX = "BAGITEMTOSTORAGEIDX";
        public const int nSC_BAGITEMTOSTORAGEIDX = 653;
        public const string sSC_BAGITEMTOSTORAGEMAKEINDEX = "BAGITEMTOSTORAGEMAKEINDEX";
        public const int nSC_BAGITEMTOSTORAGEMAKEINDEX = 654;
        public const string sSC_BAGITEMTOSTORAGEMAKEINDX = "BAGITEMTOSTORAGEMAKEINDX";
        public const int nSC_BAGITEMTOSTORAGEMAKEINDX = 655;
        public const string sSC_CLEARSTORAGEITEM = "CLEARSTORAGEITEM";
        public const int nSC_CLEARSTORAGEITEM = 699;
        public const string sSC_GETSTORAGEITEMCOUNT = "GETSTORAGEITEMCOUNT";
        public const int nSC_GETSTORAGEITEMCOUNT = 700;
        public const string sSC_GETITEMCOUNT = "GETITEMCOUNT";
        public const int nSC_GETITEMCOUNT = 1010;
        public const string sSC_DELSTORAGEITEM = "DELSTORAGEITEM";
        public const int nSC_DELSTORAGEITEM = 702;
        public const string sSC_GETMAPMONCOUNT = "GETMAPMONCOUNT";
        public const int nSC_GETMAPMONCOUNT = 701;
        public const string sSC_CHECKMAPMONINFO = "CHECKMAPMONINFO";
        public const int nSC_CHECKMAPMONINFO = 706;
        public const string sSC_GETMAPHUMANCOUNT = "GETMAPHUMANCOUNT";
        public const int nSC_GETMAPHUMANCOUNT = 703;
        public const string sSC_GETMAPHUMCOUNT = "GETMAPHUMCOUNT";
        public const int nSC_GETMAPHUMCOUNT = 814;
        public const string sSC_CANCELHEROFORCEPEACEMODE = "CANCELHEROFORCEPEACEMODE";
        public const int nSC_CANCELHEROFORCEPEACEMODE = 656;
        public const string sSC_CANVERIFYCODE = "CANVERIFYCODE";
        public const int nSC_CANVERIFYCODE = 657;
        public const string sSC_CHECKVERIFYCODE = "CHECKVERIFYCODE";
        public const int nSC_CHECKVERIFYCODE = 658;
        public const string sSC_VERIFYCODE = "VERIFYCODE";
        public const int nSC_VERIFYCODE = 659;
        public const string sSC_CHANGEAPPR = "CHANGEAPPR";
        public const int nSC_CHANGEAPPR = 660;
        public const string sSC_CHANGEDAMAGEVALUE = "CHANGEDAMAGEVALUE";
        public const int nSC_CHANGEDAMAGEVALUE = 661;
        public const string sSC_CHANGEHEROLOYAL = "CHANGEHEROLOYAL";
        public const int nSC_CHANGEHEROLOYAL = 662;
        public const string sSC_AUTOTAKEONITEMEX = "AUTOTAKEONITEMEX";
        public const int nSC_AUTOTAKEONITEMEX = 621;
        public const string sSC_STOPTAKEON = "STOPTAKEON";
        public const int nSC_STOPTAKEON = 891;
        public const string sSC_STOPDEALTRY = "STOPDEALTRY";
        public const int nSC_STOPDEALTRY = 900;
        public const string sSC_STOPTAKEOFF = "STOPTAKEOFF";
        public const int nSC_STOPTAKEOFF = 901;
        public const string sSC_STOPUSEBEAD = "STOPUSEBEAD";
        public const int nSC_STOPUSEBEAD = 902;
        public const string sSC_STOPDROPITEM = "STOPDROPITEM";
        public const int nSC_STOPDROPITEM = 921;
        public const string sSC_STOPEXITGUILD = "STOPEXITGUILD";
        public const int nSC_STOPEXITGUILD = 956;
        public const string sSC_STOPHUMANJOINGUILD = "STOPHUMANJOINGUILD";
        public const int nSC_STOPHUMANJOINGUILD = 963;
        public const string sSC_STOPSHOPITEM = "STOPSHOPITEM";
        public const int nSC_STOPSHOPITEM = 964;
        public const string sSC_STOPBUYUSERITEM = "STOPBUYUSERITEM";
        public const int nSC_STOPBUYUSERITEM = 965;
        public const string sSC_STOPAUCTIONBUY = "STOPAUCTIONBUY";
        public const int nSC_STOPAUCTIONBUY = 1033;
        public const string sSC_SETUSERITEMSETTLED = "SETUSERITEMSETTLED";
        public const int nSC_SETUSERITEMSETTLED = 995;
        public const string sSC_STOPSTORAGEITEM = "STOPSTORAGEITEM";
        public const int nSC_STOPSTORAGEITEM = 994;
        public const string sSC_STOPTELEPORT = "STOPTELEPORT";
        public const int nSC_STOPTELEPORT = 993;
        public const string sSC_CHECKMYSHOP = "CHECKMYSHOP";
        public const int nSC_CHECKMYSHOP = 988;
        public const string sSC_CREATEMYSHOP = "CREATEMYSHOP";
        public const int nSC_CREATEMYSHOP = 989;
        public const string sSC_FORBIDMYSHOP = "FORBIDMYSHOP";
        public const int nSC_FORBIDMYSHOP = 990;
        public const string sSC_SHOPSTALL = "SHOPSTALL";
        public const int nSC_SHOPSTALL = 991;
        public const string sSC_CHECKSHOPNAME = "CHECKSHOPNAME";
        public const int nSC_CHECKSHOPNAME = 992;
        public const string sSC_HEROM2ADDUSERITEM = "HEROM2ADDUSERITEM";
        public const int nSC_HEROM2ADDUSERITEM = 996;
        public const string sSC_HEROM2DELUSERITEM = "HEROM2DELUSERITEM";
        public const int nSC_HEROM2DELUSERITEM = 997;
        public const string sSC_HEROM2STARTSHOPSTALL = "HEROM2STARTSHOPSTALL";
        public const int nSC_HEROM2STARTSHOPSTALL = 998;
        public const string sSC_HEROM2STOPSHOPSTALL = "HEROM2STOPSHOPSTALL";
        public const int nSC_HEROM2STOPSHOPSTALL = 999;
        public const string sSC_CHANGEBMZ = "CHANGEBMZ";
        public const int nSC_CHANGEBMZ = 622;
        public const string sSC_CHANGEDRESSEFFECT = "CHANGEDRESSEFFECT";
        public const int nSC_CHANGEDRESSEFFECT = 623;
        public const string sSC_CHANGEHEROJOB = "CHANGEHEROJOB";
        public const int nSC_CHANGEHEROJOB = 624;
        public const string sSC_CHANGEHEROLEVEL = "CHANGEHEROLEVEL";
        public const int nSC_CHANGEHEROLEVEL = 625;
        public const string sSC_CHANGEHEROPKPOINT = "CHANGEHEROPKPOINT";
        public const int nSC_CHANGEHEROPKPOINT = 626;
        public const string sBREAKTIMERECALL = "BREAKTIMERECALL";
        public const int nBREAKTIMERECALL = 29;
        public const string sSENDMSG = "SENDMSG";
        public const int nSENDMSG = 30;
        public const string sCHANGEMODE = "CHANGEMODE";
        public const int nCHANGEMODE = 31;
        public const string sPKPOINT = "PKPOINT";
        public const int nPKPOINT = 32;
        public const string sCHANGEXP = "CHANGEXP";
        public const int nCHANGEXP = 33;
        public const string sSC_RECALLMOB = "RECALLMOB";
        public const int nSC_RECALLMOB = 34;
        public const string sSC_RECALLMOBEX = "RECALLMOBEX";
        public const int nSC_RECALLMOBEX = 888;
        public const string sSC_RECALLMOBEX2 = "RECALLMOBEX2";
        public const int nSC_RECALLMOBEX2 = 798;
        public const string sSC_RECALLSELF = "RECALLSELF";
        public const int nSC_RECALLSELF = 799;
        public const string sSC_RECTMAPEFFECT = "RECTMAPEFFECT";
        public const int nSC_RECTMAPEFFECT = 800;
        public const string sSC_DELMAPEFFECT = "DELMAPEFFECT";
        public const int nSC_DELMAPEFFECT = 881;
        public const string sSC_MAPEFFECT = "MAPEFFECT";
        public const int nSC_MAPEFFECT = 935;
        public const string sSC_SELFMAPEFFECT = "SELFMAPEFFECT";
        public const int nSC_SELFMAPEFFECT = 936;
        public const string sSC_RELEASEMAGIC = "RELEASEMAGIC";
        public const int nSC_RELEASEMAGIC = 801;
        public const string sSC_RELEASEMAGICEX = "RELEASEMAGICEX";
        public const int nSC_RELEASEMAGICEX = 802;
        public const string sSC_RANGEHARM = "RANGEHARM";
        public const int nSC_RANGEHARM = 889;
        public const string sSC_RANGEHARMEX = "RANGEHARMEX";
        public const int nSC_RANGEHARMEX = 890;
        public const string sSC_FILTERGLOBALMSG = "FILTERGLOBALMSG";
        public const int nSC_FILTERGLOBALMSG = 803;
        public const string sKICK = "KICK";
        public const int nKICK = 35;
        public const string sMOVR = "MOVR";
        public const int nMOVR = 50;
        public const string sEXCHANGEMAP = "EXCHANGEMAP";
        public const int nEXCHANGEMAP = 51;
        public const string sRECALLMAP = "RECALLMAP";
        public const int nRECALLMAP = 52;
        public const string sADDBATCH = "ADDBATCH";
        public const int nADDBATCH = 53;
        public const string sBATCHDELAY = "BATCHDELAY";
        public const int nBATCHDELAY = 54;
        public const string sBATCHMOVE = "BATCHMOVE";
        public const int nBATCHMOVE = 55;
        public const string sPLAYDICE = "PLAYDICE";
        public const int nPLAYDICE = 56;
        public const string sSC_PASTEMAP = "PASTEMAP";
        public const int nSC_PASTEMAP = 721;
        public const string sSC_LOADGEN = "LOADGEN";
        public const int nSC_LOADGEN = 45;
        public const string sADDNAMELIST = "ADDNAMELIST";
        public const int nADDNAMELIST = 57;
        public const string sDELNAMELIST = "DELNAMELIST";
        public const int nDELNAMELIST = 58;
        public const string sADDGUILDLIST = "ADDGUILDLIST";
        public const int nADDGUILDLIST = 59;
        public const string sDELGUILDLIST = "DELGUILDLIST";
        public const int nDELGUILDLIST = 60;
        public const string sADDACCOUNTLIST = "ADDACCOUNTLIST";
        public const int nADDACCOUNTLIST = 61;
        public const string sDELACCOUNTLIST = "DELACCOUNTLIST";
        public const int nDELACCOUNTLIST = 62;
        public const string sADDIPLIST = "ADDIPLIST";
        public const int nADDIPLIST = 63;
        public const string sDELIPLIST = "DELIPLIST";
        public const int nDELIPLIST = 64;
        public const string sGOQUEST = "GOQUEST";
        public const int nGOQUEST = 100;
        public const string sENDQUEST = "ENDQUEST";
        public const int nENDQUEST = 101;
        public const string sGOTO = "GOTO";
        public const int nGOTO = 102;
        public const string sSC_WHILE = "WHILE";
        public const int nSC_WHILE = 864;
        public const string sSC_ENDWHILE = "ENDWHILE";
        public const int nSC_ENDWHILE = 865;
        public const string sSC_ENDLOOP = "ENDLOOP";
        public const int nSC_ENDLOOP = 866;
        public const string sSC_HAIRCOLOR = "HAIRCOLOR";
        public const int nSC_HAIRCOLOR = 104;
        public const string sSC_WEARCOLOR = "WEARCOLOR";
        public const int nSC_WEARCOLOR = 105;
        public const string sSC_HAIRSTYLE = "HAIRSTYLE";
        public const int nSC_HAIRSTYLE = 106;
        public const string sSC_MONRECALL = "MONRECALL";
        public const int nSC_MONRECALL = 107;
        public const string sSC_HORSECALL = "HORSECALL";
        public const int nSC_HORSECALL = 108;
        public const string sSC_HAIRRNDCOL = "HAIRRNDCOL";
        public const int nSC_HAIRRNDCOL = 109;
        public const string sSC_SETBODYCOLOR = "SETBODYCOLOR";
        public const int nSC_SETBODYCOLOR = 959;
        public const string sSC_SETMONCOLOR = "SETMONCOLOR";
        public const int nSC_SETMONCOLOR = 961;
        public const string sSC_SETNPCIMAGETIME = "SETNPCIMAGETIME";
        public const int nSC_SETNPCIMAGETIME = 1006;
        public const string sSC_RANDSETDAILYQUEST = "RANDSETDAILYQUEST";
        public const int nSC_RANDSETDAILYQUEST = 110;
        public const string sSC_REFINEWEAPON = "REFINEWEAPON";
        public const int nSC_REFINEWEAPON = 113;
        public const string sSC_RECALLGROUPMEMBERS = "RECALLGROUPMEMBERS";
        public const int nSC_RECALLGROUPMEMBERS = 117;
        public const string sSC_MAPTING = "MAPTING";
        public const int nSC_MAPTING = 118;
        public const string sSC_WRITEWEAPONNAME = "WRITEWEAPONNAME";
        public const int nSC_WRITEWEAPONNAME = 119;
        public const string sSC_DELAYGOTO = "DELAYGOTO";
        public const int nSC_DELAYGOTO = 120;
        public const string sSC_ENABLECMD = "ENABLECMD";
        public const int nSC_ENABLECMD = 121;
        public const string sSC_LINEMSG = "LINEMSG";
        public const int nSC_LINEMSG = 122;
        public const string sSC_EVENTMSG = "EVENTMSG";
        public const int nSC_EVENTMSG = 123;
        public const string sSC_SOUNDMSG = "SOUNDMSG";
        public const int nSC_SOUNDMSG = 124;
        public const string sSC_SETMISSION = "SETMISSION";
        public const int nSC_SETMISSION = 125;
        public const string sSC_CLEARMISSION = "CLEARMISSION";
        public const int nSC_CLEARMISSION = 126;
        public const string sSC_MONPWR = "MONPWR";
        public const int nSC_MONPWR = 127;
        public const string sSC_ENTER_OK = "ENTER_OK";
        public const int nSC_ENTER_OK = 128;
        public const string sSC_ENTER_FAIL = "ENTER_FAIL";
        public const int nSC_ENTER_FAIL = 129;
        public const string sSC_MONADDITEM = "MONADDITEM";
        public const int nSC_MONADDITEM = 130;
        public const string sSC_CHANGEWEATHER = "CHANGEWEATHER";
        public const int nSC_CHANGEWEATHER = 131;
        public const string sSC_CHANGEWEAPONATOM = "CHANGEWEAPONATOM";
        public const int nSC_CHANGEWEAPONATOM = 132;
        public const string sSC_CHECKREPAIRALLGOLD = "CHECKREPAIRALLGOLD";
        public const int nSC_CHECKREPAIRALLGOLD = 712;
        public const string sSC_GETREPAIRCOST = "GETREPAIRCOST";
        public const int nSC_GETREPAIRCOST = 134;
        public const string sSC_KILLHORSE = "KILLHORSE";
        public const int nSC_KILLHORSE = 133;
        public const string sSC_REPAIRITEM = "REPAIRITEM";
        public const int nSC_REPAIRITEM = 135;
        public const string sSC_USEREMERGENCYCLOSE = "USEREMERGENCYCLOSE";
        public const int nSC_USEREMERGENCYCLOSE = 138;
        public const string sSC_BUILDGUILD = "BUILDGUILD";
        public const int nSC_BUILDGUILD = 564;
        public const string sSC_GUILDWAR = "GUILDWAR";
        public const int nSC_GUILDWAR = 565;
        public const string sSC_CHANGEUSERNAME = "CHANGEUSERNAME";
        public const int nSC_CHANGEUSERNAME = 141;
        public const string sSC_CHANGEMONLEVEL = "CHANGEMONLEVEL";
        public const int nSC_CHANGEMONLEVEL = 142;
        public const string sSC_CHANGEMONABILITY = "CHANGEMONABILITY";
        public const int nSC_CHANGEMONABILITY = 722;
        public const string sSC_RECALCMONABILITY = "RECALCMONABILITY";
        public const int nSC_RECALCMONABILITY = 797;
        public const string sSC_CHANGEMAPMONAPPR = "CHANGEMAPMONAPPR";
        public const int nSC_CHANGEMAPMONAPPR = 851;
        public const string sSC_EXITNATION = "EXITNATION";
        public const int nSC_EXITNATION = 856;
        public const string sSC_JOINNATION = "JOINNATION";
        public const int nSC_JOINNATION = 857;
        public const string sSC_SETNATIONKING = "SETNATIONKING";
        public const int nSC_SETNATIONKING = 858;
        public const string sSC_SETNATIONNAME = "SETNATIONNAME";
        public const int nSC_SETNATIONNAME = 859;
        public const string sSC_SETNATIONVALUE = "SETNATIONVALUE";
        public const int nSC_SETNATIONVALUE = 860;
        public const string sSC_NATIONSWAR = "NATIONSWAR";
        public const int nSC_NATIONSWAR = 958;
        public const string sSC_DROPITEMMAP = "DROPITEMMAP";
        public const int nSC_DROPITEMMAP = 143;
        public const string sSC_CLEARITEMMAP = "CLEARITEMMAP";
        public const int nSC_CLEARITEMMAP = 170;
        public const string sSC_PROPOSECASTLEWAR = "PROPOSECASTLEWAR";
        public const int nSC_PROPOSECASTLEWAR = 144;
        public const string sSC_FINISHCASTLEWAR = "FINISHCASTLEWAR";
        public const int nSC_FINISHCASTLEWAR = 145;
        public const string sSC_MOVENPC = "MOVENPC";
        public const int nSC_MOVENPC = 146;
        public const string sSC_SPEAK = "SPEAK";
        public const int nSC_SPEAK = 147;
        public const string sSC_SENDCMD = "SENDCMD";
        public const int nSC_SENDCMD = 148;
        public const string sSC_INCFAME = "INCFAME";
        public const int nSC_INCFAME = 149;
        public const string sSC_DECFAME = "DECFAME";
        public const int nSC_DECFAME = 150;
        public const string sSC_CAPTURECASTLEFLAG = "CAPTURECASTLEFLAG";
        public const int nSC_CAPTURECASTLEFLAG = 151;
        public const string sSC_MAKESHOOTER = "MAKESHOOTER";
        public const int nSC_MAKESHOOTER = 153;
        public const string sSC_KILLSHOOTER = "KILLSHOOTER";
        public const int nSC_KILLSHOOTER = 154;
        public const string sSC_LEAVESHOOTER = "LEAVESHOOTER";
        public const int nSC_LEAVESHOOTER = 155;
        public const string sSC_CHANGEMAPATTR = "CHANGEMAPATTR";
        public const int nSC_CHANGEMAPATTR = 157;
        public const string sSC_RESETMAPATTR = "RESETMAPATTR";
        public const int nSC_RESETMAPATTR = 158;
        public const string sSC_MAKECASTLEDOOR = "MAKECASTLEDOOR";
        public const int nSC_MAKECASTLEDOOR = 159;
        public const string sSC_REPAIRCASTLEDOOR = "REPAIRCASTLEDOOR";
        public const int nSC_REPAIRCASTLEDOOR = 160;
        public const string sSC_CHARGESHOOTER = "CHARGESHOOTER";
        public const int nSC_CHARGESHOOTER = 161;
        public const string sSC_SETAREAATTR = "SETAREAATTR";
        public const int nSC_SETAREAATTR = 162;
        public const string sSC_CLEARDELAYGOTO = "CLEARDELAYGOTO";
        public const int nSC_CLEARDELAYGOTO = 163;
        public const string sSC_TESTFLAG = "TESTFLAG";
        public const int nSC_TESTFLAG = 164;
        public const string sSC_APPLYFLAG = "APPLYFLAG";
        public const int nSC_APPLYFLAG = 165;
        public const string sSC_PASTEFLAG = "PASTEFLAG";
        public const int nSC_PASTEFLAG = 166;
        public const string sSC_GETBACKCASTLEGOLD = "GETBACKCASTLEGOLD";
        public const int nSC_GETBACKCASTLEGOLD = 167;
        public const string sSC_GETBACKUPGITEM = "GETBACKUPGITEM";
        public const int nSC_GETBACKUPGITEM = 168;
        public const string sSC_TINGWAR = "TINGWAR";
        public const int nSC_TINGWAR = 169;
        public const string sSC_SAVEPASSWD = "SAVEPASSWD";
        public const int nSC_SAVEPASSWD = 171;
        public const string sSC_CREATENPC = "CREATENPC";
        public const int nSC_CREATENPC = 172;
        public const string sSC_TAKEBONUS = "TAKEBONUS";
        public const int nSC_TAKEBONUS = 173;
        public const string sSC_SYSMSG = "SYSMSG";
        public const int nSC_SYSMSG = 174;
        public const string sSC_LOADVALUE = "LOADVALUE";
        public const int nSC_LOADVALUE = 175;
        public const string sSC_SAVEVALUE = "SAVEVALUE";
        public const int nSC_SAVEVALUE = 176;
        public const string sSC_SAVELOG = "SAVELOG";
        public const int nSC_SAVELOG = 177;
        public const string sSC_GETMARRIED = "GETMARRIED";
        public const int nSC_GETMARRIED = 178;
        public const string sSC_DIVORCE = "DIVORCE";
        public const int nSC_DIVORCE = 189;
        public const string sSC_CAPTURESAYING = "CAPTURESAYING";
        public const int nSC_CAPTURESAYING = 190;
        public const string sSC_CANCELMARRIAGERING = "CANCELMARRIAGERING";
        public const int nSC_CANCELMARRIAGERING = 191;
        public const string sSC_OPENUSERMARKET = "OPENUSERMARKET";
        public const int nSC_OPENUSERMARKET = 192;
        public const string sSC_SETTYPEUSERMARKET = "SETTYPEUSERMARKET";
        public const int nSC_SETTYPEUSERMARKET = 193;
        public const string sSC_CHECKSOLDITEMSUSERMARKET = "CHECKSOLDITEMSUSERMARKET";
        public const int nSC_CHECKSOLDITEMSUSERMARKET = 194;
        public const string sSC_SETGMEMAP = "SETGMEMAP";
        public const int nSC_SETGMEMAP = 200;
        public const string sSC_SETGMEPOINT = "SETGMEPOINT";
        public const int nSC_SETGMEPOINT = 201;
        public const string sSC_SETGMETIME = "SETGMETIME";
        public const int nSC_SETGMETIME = 209;
        public const string sSC_STARTNEWGME = "STARTNEWGME";
        public const int nSC_STARTNEWGME = 202;
        public const string sSC_MOVETOGMEMAP = "MOVETOGMEMAP";
        public const int nSC_MOVETOGMEMAP = 203;
        public const int mSC_MOVETOGMEMAP = nSC_MOVETOGMEMAP;
        public const string sSC_FINISHGME = "FINISHGME";
        public const int nSC_FINISHGME = 204;
        public const string sSC_CONTINUEGME = "CONTINUEGME";
        public const int nSC_CONTINUEGME = 205;
        public const string sSC_SETGMEPLAYTIME = "SETGMEPLAYTIME";
        public const int nSC_SETGMEPLAYTIME = 206;
        public const string sSC_SETGMEPAUSETIME = "SETGMEPAUSETIME";
        public const int nSC_SETGMEPAUSETIME = 207;
        public const string sSC_SETGMELIMITUSER = "SETGMELIMITUSER";
        public const int nSC_SETGMELIMITUSER = 208;
        public const string sSC_SETEVENTMAP = "SETEVENTMAP";
        public const int nSC_SETEVENTMAP = 210;
        public const string sSC_RESETEVENTMAP = "RESETEVENTMAP";
        public const int nSC_RESETEVENTMAP = 211;
        public const string sSC_TESTREFINEPOINTS = "TESTREFINEPOINTS";
        public const int nSC_TESTREFINEPOINTS = 220;
        public const string sSC_RESETREFINEWEAPON = "RESETREFINEWEAPON";
        public const int nSC_RESETREFINEWEAPON = 221;
        public const string sSC_TESTREFINEACCESSORIES = "TESTREFINEACCESSORIES";
        public const int nSC_TESTREFINEACCESSORIES = 222;
        public const string sSC_REFINEACCESSORIES = "REFINEACCESSORIES";
        public const int nSC_REFINEACCESSORIES = 223;
        public const string sSC_APPLYMONMISSION = "APPLYMONMISSION";
        public const int nSC_APPLYMONMISSION = 225;
        public const string sSC_MAPMOVER = "MAPMOVER";
        public const int nSC_MAPMOVER = 226;
        public const string sSC_ADDSTR = "ADDSTR";
        public const int nSC_ADDSTR = 227;
        public const string sSC_SETEVENTDAMAGE = "SETEVENTDAMAGE";
        public const int nSC_SETEVENTDAMAGE = 228;
        public const string sSC_FORMATSTR = "FORMATSTR";
        public const int nSC_FORMATSTR = 229;
        public const string sSC_CLEARPATH = "CLEARPATH";
        public const int nSC_CLEARPATH = 230;
        public const string sSC_ADDPATH = "ADDPATH";
        public const int nSC_ADDPATH = 231;
        public const string sSC_APPLYPATH = "APPLYPATH";
        public const int nSC_APPLYPATH = 232;
        public const string sSC_MAPSPELL = "MAPSPELL";
        public const int nSC_MAPSPELL = 233;
        public const string sSC_GIVEEXP = "GIVEEXP";
        public const int nSC_GIVEEXP = 234;
        public const string sSC_GROUPMOVE = "GROUPMOVE";
        public const int nSC_GROUPMOVE = 235;
        public const string sSC_GIVEEXPMAP = "GIVEEXPMAP";
        public const int nSC_GIVEEXPMAP = 236;
        public const string sSC_APPLYMONEX = "APPLYMONEX";
        public const int nSC_APPLYMONEX = 237;
        public const string sSC_CLEARNAMELIST = "CLEARNAMELIST";
        public const int nSC_CLEARNAMELIST = 238;
        public const string sSC_TINGCASTLEVISITOR = "TINGCASTLEVISITOR";
        public const int nSC_TINGCASTLEVISITOR = 239;
        public const string sSC_MAKEHEALZONE = "MAKEHEALZONE";
        public const int nSC_MAKEHEALZONE = 561;
        public const string sSC_MAKEDAMAGEZONE = "MAKEDAMAGEZONE";
        public const int nSC_MAKEDAMAGEZONE = 562;
        public const string sSC_CLEARZONE = "CLEARZONE";
        public const int nSC_CLEARZONE = 563;
        public const string sSC_READVALUESQL = "READVALUESQL";
        public const int nSC_READVALUESQL = 566;
        public const string sSC_READSTRINGSQL = "READSTRINGSQL";
        public const int nSC_READSTRINGSQL = 567;
        public const string sSC_WRITEVALUESQL = "WRITEVALUESQL";
        public const int nSC_WRITEVALUESQL = 568;
        public const string sSC_INCVALUESQL = "INCVALUESQL";
        public const int nSC_INCVALUESQL = 569;
        public const string sSC_DECVALUESQL = "DECVALUESQL";
        public const int nSC_DECVALUESQL = 570;
        public const string sSC_UPDATEVALUESQL = "UPDATEVALUESQL";
        public const int nSC_UPDATEVALUESQL = 571;
        public const int nSC_ENABLECMD_COMPAT = 572;
        public const int nSC_ENTER_OK_COMPAT = 573;
        public const int nSC_ENTER_FAIL_COMPAT = 574;
        public const int nSC_MONADDITEM_COMPAT = 575;
        public const int nSC_CHANGEWEAPONATOM_COMPAT = 576;
        public const int nSC_CHANGEUSERNAME_COMPAT = 577;
        public const int nSC_MAKESHOOTER_COMPAT = 578;
        public const int nSC_KILLSHOOTER_COMPAT = 579;
        public const int nSC_LEAVESHOOTER_COMPAT = 580;
        public const int nSC_CHARGESHOOTER_COMPAT = 581;
        public const int nSC_SETAREAATTR_COMPAT = 582;
        public const int nSC_TESTFLAG_COMPAT = 583;
        public const int nSC_APPLYFLAG_COMPAT = 584;
        public const int nSC_PASTEFLAG_COMPAT = 585;
        public const int nSC_SETGMEMAP_COMPAT = 586;
        public const int nSC_SETGMEPOINT_COMPAT = 587;
        public const int nSC_SETGMETIME_COMPAT = 588;
        public const int nSC_STARTNEWGME_COMPAT = 589;
        public const int nSC_FINISHGME_COMPAT = 590;
        public const int nSC_CONTINUEGME_COMPAT = 591;
        public const int nSC_SETGMEPLAYTIME_COMPAT = 592;
        public const int nSC_SETGMEPAUSETIME_COMPAT = 593;
        public const int nSC_SETGMELIMITUSER_COMPAT = 594;
        public const int nSC_SETEVENTMAP_COMPAT = 595;
        public const int nSC_RESETEVENTMAP_COMPAT = 596;
        public const int nSC_TESTREFINEPOINTS_COMPAT = 597;
        public const int nSC_TESTREFINEACCESSORIES_COMPAT = 598;
        public const int nSC_REFINEACCESSORIES_COMPAT = 599;
        public const int nSC_SETEVENTDAMAGE_COMPAT = 600;
        public const int nSC_SETITEMEVENT_COMPAT = 601;
        public const int nSC_REMOVEITEMEVENT_COMPAT = 602;
        public const int nSC_CHECKITEMLIMIT_COMPAT = 603;
        public const int nSC_CHECKITEMLIMITCOUNT_COMPAT = 604;
        public const string sSC_GETDUELMAP = "GETDUELMAP";
        public const int nSC_GETDUELMAP = 605;
        public const int nSC_GETDUELMAP_COMPAT = nSC_GETDUELMAP;
        public const string sSC_CHECKMAPDUELING = "CHECKMAPDUELING";
        public const int nSC_CHECKMAPDUELING = 606;
        public const int nSC_CHECKMAPDUELING_COMPAT = nSC_CHECKMAPDUELING;
        public const string sSC_CHECKHUMDUELING = "CHECKHUMDUELING";
        public const int nSC_CHECKHUMDUELING = 607;
        public const int nSC_CHECKHUMDUELING_COMPAT = nSC_CHECKHUMDUELING;
        public const string sSC_SNOW = "SNOW";
        public const int nSC_SNOW = 608;
        public const int nSC_SNOW_COMPAT = nSC_SNOW;
        public const string sSC_GETDUELITEMS = "GETDUELITEMS";
        public const int nSC_GETDUELITEMS = 609;
        public const int nSC_GETDUELITEMS_COMPAT = nSC_GETDUELITEMS;
        public const string sSC_PLAYSOUND = "PLAYSOUND";
        public const int nSC_PLAYSOUND = 610;
        public const int nSC_PLAYSOUND_COMPAT = nSC_PLAYSOUND;
        public const string sSC_PLAYEFFECT = "PLAYEFFECT";
        public const int nSC_PLAYEFFECT = 933;
        public const string sSC_CLEARPLAYEFFECT = "CLEARPLAYEFFECT";
        public const int nSC_CLEARPLAYEFFECT = 861;
        public const string sSC_STOPPLAYEFFECT = "STOPPLAYEFFECT";
        public const int nSC_STOPPLAYEFFECT = 928;
        public const string sSC_SCREENEFFECT = "SCREENEFFECT";
        public const int nSC_SCREENEFFECT = 934;
        public const string sSC_CLEARSCREENEFFECT = "CLEARSCREENEFFECT";
        public const int nSC_CLEARSCREENEFFECT = 862;
        public const string sSC_STOPSCREENEFFECT = "STOPSCREENEFFECT";
        public const int nSC_STOPSCREENEFFECT = 929;
        public const string sSC_PLAYMP3 = "PLAYMP3";
        public const string sSC_PLAYMUSIC = "PLAYMUSIC";
        public const string sSC_PLAYMUSICEX = "PLAYMUSICEX";
        public const string sSC_PLAYSOUNDEXT = "PLAYSOUNDEXT";
        public const string sSC_STOPSOUND = "STOPSOUND";
        public const string sSC_SCENESHAKE = "SCENESHAKE";
        public const string sSC_PRINTUSETIME = "PRINTUSETIME";
        public const string sSC_PROTECTHP = "PROTECTHP";
        public const string sSC_VIBRATION = "VIBRATION";
        public const int nSC_VIBRATION = 611;
        public const int nSC_VIBRATION_COMPAT = nSC_VIBRATION;
        public const string sSC_GETCHALLENGEBAKITEM = "GETCHALLENGEBAKITEM";
        public const int nSC_GETCHALLENGEBAKITEM = 612;
        public const int nSC_GETCHALLENGEBAKITEM_COMPAT = nSC_GETCHALLENGEBAKITEM;
        public const string sSC_KILLSLAVE = "KILLSLAVE";
        public const int nSC_KILLSLAVE = 260;
        public const string sSC_KILLCALLMOB = "KILLCALLMOB";
        public const int nSC_KILLCALLMOB = 786;
        public const string sSC_KILLMAPMON = "KILLMAPMON";
        public const int nSC_KILLMAPMON = 787;
        public const string sSC_RANDOMKILLMON = "RANDOMKILLMON";
        public const int nSC_RANDOMKILLMON = 788;
        public const string sSC_SETITEMEVENT = "SETITEMEVENT";
        public const int nSC_SETITEMEVENT = 261;
        public const string sSC_REMOVEITEMEVENT = "REMOVEITEMEVENT";
        public const int nSC_REMOVEITEMEVENT = 262;
        public const string sSC_RETURN = "RETURN";
        public const int nSC_RETURN = 263;
        public const string sSC_CLEARCASTLEOWNER = "CLEARCASTLEOWNER";
        public const int nSC_CLEARCASTLEOWNER = 270;
        public const string sSC_DISSOLUTIONGUILD = "DISSOLUTIONGUILD";
        public const int nSC_DISSOLUTIONGUILD = 271;
        public const string sSC_CHANGEGENDER = "CHANGEGENDER";
        public const int nSC_CHANGEGENDER = 272;
        public const string sSC_SETFAME = "SETFAME";
        public const int nSC_SETFAME = 273;
        public const string sSC_CHANGELEVEL = "CHANGELEVEL";
        public const int nSC_CHANGELEVEL = 300;
        public const string sSC_MARRY = "MARRY";
        public const int nSC_MARRY = 301;
        public const string sSC_UNMARRY = "UNMARRY";
        public const int nSC_UNMARRY = 302;
        public const string sSC_GETMARRY = "GETMARRY";
        public const int nSC_GETMARRY = 303;
        public const string sSC_GETMASTER = "GETMASTER";
        public const int nSC_GETMASTER = 304;
        public const string sSC_GETMASTERCOUNT = "GETMASTERCOUNT";
        public const int nSC_GETMASTERCOUNT = 913;
        public const string sSC_GETMASTERLIST = "GETMASTERLIST";
        public const int nSC_GETMASTERLIST = 914;
        public const string sSC_CLEARSKILL = "CLEARSKILL";
        public const int nSC_CLEARSKILL = 305;
        public const string sSC_CLEARHEROALLSKILL = "CLEARHEROALLSKILL";
        public const int nSC_CLEARHEROALLSKILL = 713;
        public const string sSC_CLEARSKILLCD = "CLEARSKILLCD";
        public const int nSC_CLEARSKILLCD = 741;
        public const string sSC_DELNOJOBSKILL = "DELNOJOBSKILL";
        public const int nSC_DELNOJOBSKILL = 306;
        public const string sSC_DELSKILL = "DELSKILL";
        public const int nSC_DELSKILL = 307;
        public const string sSC_ADDSKILL = "ADDSKILL";
        public const int nSC_ADDSKILL = 308;
        public const string sSC_CONVERTSKILL = "CONVERTSKILL";
        public const int nSC_CONVERTSKILL = 716;
        public const string sSC_SKILLLEVEL = "SKILLLEVEL";
        public const int nSC_SKILLLEVEL = 309;
        public const string sSC_GETSKILLKEY = "GETSKILLKEY";
        public const int nSC_GETSKILLKEY = 867;
        public const string sSC_SETSKILLKEY = "SETSKILLKEY";
        public const int nSC_SETSKILLKEY = 868;
        public const string sSC_OPENLASTSKILL = "OPENLASTSKILL";
        public const int nSC_OPENLASTSKILL = 711;
        public const string sSC_READSKILLNG = "READSKILLNG";
        public const int nSC_READSKILLNG = 1008;
        public const string sSC_OPENGAMESHOP = "OPENGAMESHOP";
        public const int nSC_OPENGAMESHOP = 792;
        public const int nSC_PLAYSOUNDEXT = 793;
        public const int nSC_STOPSOUND = 904;
        public const int nSC_SCENESHAKE = 905;
        public const int nSC_PRINTUSETIME = 794;
        public const int nSC_PROTECTHP = 795;
        public const string sSC_CHANGEPKPOINT = "CHANGEPKPOINT";
        public const int nSC_CHANGEPKPOINT = 310;
        public const string sSC_CHANGEEXP = "CHANGEEXP";
        public const int nSC_CHANGEEXP = 311;
        public const string sSC_CHANGEJOB = "CHANGEJOB";
        public const int nSC_CHANGEJOB = 312;
        public const string sSC_MISSION = "MISSION";
        public const int nSC_MISSION = 313;
        public const string sSC_ACTMISSION = "ACTMISSION";
        public const string sSC_MOBPLACE = "MOBPLACE";
        public const int nSC_MOBPLACE = 314;
        public const string sSC_SETMEMBERTYPE = "SETMEMBERTYPE";
        public const int nSC_SETMEMBERTYPE = 315;
        public const string sSC_SETMEMBERLEVEL = "SETMEMBERLEVEL";
        public const int nSC_SETMEMBERLEVEL = 316;
        public const string sSC_GAMEGOLD = "GAMEGOLD";
        public const int nSC_GAMEGOLD = 317;
        public const string sSC_AUTOADDGAMEGOLD = "AUTOADDGAMEGOLD";
        public const int nSC_AUTOADDGAMEGOLD = 318;
        public const string sSC_AUTOSUBGAMEGOLD = "AUTOSUBGAMEGOLD";
        public const int nSC_AUTOSUBGAMEGOLD = 319;
        public const string sSC_CHANGENAMECOLOR = "CHANGENAMECOLOR";
        public const int nSC_CHANGENAMECOLOR = 320;
        public const string sSC_CLEARPASSWORD = "CLEARPASSWORD";
        public const int nSC_CLEARPASSWORD = 321;
        public const string sSC_RENEWLEVEL = "RENEWLEVEL";
        public const int nSC_RENEWLEVEL = 322;
        public const string sSC_KILLMONEXPRATE = "KILLMONEXPRATE";
        public const int nSC_KILLMONEXPRATE = 323;
        public const string sSC_KILLMONBURSTRATE = "KILLMONBURSTRATE";
        public const int nSC_KILLMONBURSTRATE = 920;
        public const string sSC_LOADMONITEMS = "LOADMONITEMS";
        public const int nSC_LOADMONITEMS = 943;
        public const string sSC_RESETMONITEMS = "RESETMONITEMS";
        public const int nSC_RESETMONITEMS = 944;
        public const string sSC_RESETALLMONITEMS = "RESETALLMONITEMS";
        public const int nSC_RESETALLMONITEMS = 945;
        public const string sSC_HIGHLEVELKILLMONFIXEXP = "HIGHLEVELKILLMONFIXEXP";
        public const int nSC_HIGHLEVELKILLMONFIXEXP = 894;
        public const string sSC_POWERRATE = "POWERRATE";
        public const int nSC_POWERRATE = 324;
        public const string sSC_CHANGEMODE = "CHANGEMODE";
        public const int nSC_CHANGEMODE = 325;
        public const string sSC_CHANGEMODEEX = "CHANGEMODEEX";
        public const string sSC_CHANGEPERMISSION = "CHANGEPERMISSION";
        public const int nSC_CHANGEPERMISSION = 326;
        public const string sSC_KILL = "KILL";
        public const int nSC_KILL = 327;
        public const string sSC_KICK = "KICK";
        public const string sSC_EXITGAME = "EXITGAME";
        public const int nSC_KICK = 328;
        public const string sSC_BONUSPOINT = "BONUSPOINT";
        public const int nSC_BONUSPOINT = 329;
        public const string sSC_RESTRENEWLEVEL = "RESTRENEWLEVEL";
        public const int nSC_RESTRENEWLEVEL = 330;
        public const string sSC_DELMARRY = "DELMARRY";
        public const int nSC_DELMARRY = 331;
        public const string sSC_DELMASTER = "DELMASTER";
        public const int nSC_DELMASTER = 332;
        public const string sSC_MASTER = "MASTER";
        public const int nSC_MASTER = 333;
        public const string sSC_UNMASTER = "UNMASTER";
        public const int nSC_UNMASTER = 334;
        public const string sSC_CREDITPOINT = "CREDITPOINT";
        public const int nSC_CREDITPOINT = 335;
        public const string sSC_CLEARNEEDITEMS = "CLEARNEEDITEMS";
        public const int nSC_CLEARNEEDITEMS = 336;
        public const string sSC_CLEARMAKEITEMS = "CLEARMAKEITEMS";
        public const int nSC_CLEARMAEKITEMS = 337;
        public const string sSC_SETSENDMSGFLAG = "SETSENDMSGFLAG";
        public const int nSC_SETSENDMSGFLAG = 338;
        public const string sSC_UPGRADEITEMS = "UPGRADEITEM";
        public const int nSC_UPGRADEITEMS = 339;
        public const string sSC_UPGRADEITEMSEX = "UPGRADEITEMEX";
        public const int nSC_UPGRADEITEMSEX = 340;
        public const string sSC_MONGENEX = "MONGENEX";
        public const int nSC_MONGENEX = 341;
        public const string sSC_CLEARMAPMON = "CLEARMAPMON";
        public const int nSC_CLEARMAPMON = 342;
        public const string sSC_SETMAPMODE = "SETMPAMODE";
        public const int nSC_SETMAPMODE = 343;
        public const string sSC_GAMEPOINT = "GAMEPOINT";
        public const int nSC_GAMEPOINT = 344;
        public const string sSC_PKZONE = "PKZONE";
        public const int nSC_PKZONE = 345;
        public const string sSC_PKZONEX = "PKZONEX";
        public const string sSC_RESTBONUSPOINT = "RESTBONUSPOINT";
        public const int nSC_RESTBONUSPOINT = 346;
        public const string sSC_TAKECASTLEGOLD = "TAKECASTLEGOLD";
        public const int nSC_TAKECASTLEGOLD = 347;
        public const string sSC_HUMANHP = "HUMANHP";
        public const int nSC_HUMANHP = 348;
        public const string sSC_HUMANMP = "HUMANMP";
        public const int nSC_HUMANMP = 349;
        public const string sSC_ADDHPPER = "ADDHPPER";
        public const int nSC_ADDHPPER = 907;
        public const string sSC_ADDHPPEREX = "ADDHPPEREX";
        public const int nSC_ADDHPPEREX = 908;
        public const string sSC_ADDMPPER = "ADDMPPER";
        public const int nSC_ADDMPPER = 909;
        public const string sSC_ADDMPPEREX = "ADDMPPEREX";
        public const int nSC_ADDMPPEREX = 910;
        public const string sSC_BUILDPOINT = "GUILDBUILDPOINT";
        public const int nSC_BUILDPOINT = 350;
        public const string sSC_AURAEPOINT = "GUILDAURAEPOINT";
        public const int nSC_AURAEPOINT = 351;
        public const string sSC_STABILITYPOINT = "GUILDSTABILITYPOINT";
        public const int nSC_STABILITYPOINT = 352;
        public const string sSC_FLOURISHPOINT = "GUILDFLOURISHPOINT";
        public const int nSC_FLOURISHPOINT = 353;
        // 'OPENMAGICBOX'
        public const string sSC_OPENMAGICBOX = "OPENITEMBOX";
        public const int nSC_OPENMAGICBOX = 354;
        public const string sSC_SETRANKLEVELNAME = "SETRANKLEVELNAME";
        public const int nSC_SETRANKLEVELNAME = 355;
        public const string sSC_GMEXECUTE = "GMEXECUTE";
        public const int nSC_GMEXECUTE = 356;
        public const string sSC_MOB = "MOB";
        public const int nSC_MOB = 952;
        public const string sSC_GUILDCHIEFITEMCOUNT = "GUILDCHIEFITEMCOUNT";
        public const int nSC_GUILDCHIEFITEMCOUNT = 357;
        public const string sSC_ADDNAMEDATELIST = "ADDNAMEDATELIST";
        public const int nSC_ADDNAMEDATELIST = 358;
        public const string sSC_ADDNAMEDATETIMELIST = "ADDNAMEDATETIMELIST";
        public const int nSC_ADDNAMEDATETIMELIST = 424;
        public const string sSC_DELNAMEDATELIST = "DELNAMEDATELIST";
        public const int nSC_DELNAMEDATELIST = 359;
        public const string sSC_MOBFIREBURN = "MOBFIREBURN";
        public const int nSC_MOBFIREBURN = 360;
        public const string sSC_MESSAGEBOX = "MESSAGEBOX";
        public const int nSC_MESSAGEBOX = 361;
        public const string sSC_SETSCRIPTFLAG = "SETSCRIPTFLAG";
        // 设置用于NPC输入框操作的控制标志
        public const int nSC_SETSCRIPTFLAG = 362;
        public const string sSC_SETAUTOGETEXP = "SETAUTOGETEXP";
        public const int nSC_SETAUTOGETEXP = 363;
        public const string sSC_VAR = "VAR";
        public const int nSC_VAR = 364;
        public const string sSC_LOADVAR = "LOADVAR";
        public const int nSC_LOADVAR = 365;
        public const string sSC_SAVEVAR = "SAVEVAR";
        public const int nSC_SAVEVAR = 366;
        public const string sSC_CALCVAR = "CALCVAR";
        public const int nSC_CALCVAR = 367;
        public const string sSC_FORMULATION = "FORMULATION";
        public const int nSC_FORMULATION = 828;
        public const string sSC_LOOPGOTO = "LOOPGOTO";
        public const int nSC_LOOPGOTO = 829;
        public const string sSC_SETBLASTHITRATE = "SETBLASTHITRATE";
        public const int nSC_SETBLASTHITRATE = 830;
        public const string sSC_SETGUILDMASTER = "SETGUILDMASTER";
        public const int nSC_SETGUILDMASTER = 831;
        public const string sSC_GUILDRECALL = "GUILDRECALL";
        public const int nSC_GUILDRECALL = 368;
        public const string sSC_GETGROUPCOUNT = "GETGROUPCOUNT";
        public const int nSC_GETGROUPCOUNT = 915;
        public const string sSC_EXITGROUP = "EXITGROUP";
        public const int nSC_EXITGROUP = 916;
        public const string sSC_DELETEGROUPMENBER = "DELETEGROUPMENBER";
        public const int nSC_DELETEGROUPMENBER = 918;
        public const string sSC_CREATGROUP = "CREATGROUP";
        public const int nSC_CREATGROUP = 919;
        public const string sSC_GROUPADDLIST = "GROUPADDLIST";
        public const int nSC_GROUPADDLIST = 369;
        public const string sSC_CLEARLIST = "CLEARLIST";
        public const int nSC_CLEARLIST = 370;
        public const string sSC_GROUPRECALL = "GROUPRECALL";
        public const int nSC_GROUPRECALL = 371;
        public const string sSC_GROUPMOVEMAP = "GROUPMOVEMAP";
        public const int nSC_GROUPMOVEMAP = 372;
        public const string sSC_GROUPMAPMOVE = "GROUPMAPMOVE";
        public const int nSC_GROUPMAPMOVE = 374;
        public const string sSC_GUILDMOVE = "GUILDMOVE";
        public const int nSC_GUILDMOVE = 422;
        public const string sSC_GUILDMAPMOVE = "GUILDMAPMOVE";
        public const int nSC_GUILDMAPMOVE = 423;
        public const string sSC_SAVESLAVES = "SAVESLAVES";
        public const int nSC_SAVESLAVES = 373;
        // =========================================================
        public const string sCHECKUSERDATE = "CHECKUSERDATE";
        // 检查会员时间
        public const int nCHECKUSERDATE = 375;
        public const string sADDUSERDATE = "ADDUSERDATE";
        // 加入会员人物及时间
        public const int nADDUSERDATE = 376;
        public const string sDELUSERDATE = "DELUSERDATE";
        // 删除会员人物及时间
        public const int nDELUSERDATE = 377;
        public const string sSC_OffLine = "OFFLINE";
        // 增加挂机
        public const int nSC_OffLine = 379;
        public const string sSC_REPAIRALL = "REPAIRALL";
        // 特修身上所有装备
        public const int nSC_REPAIRALL = 380;
        public const string sSC_SETRANDOMNO = "SETRANDOMNO";
        // 产生一个随机数字
        public const int nSC_SETRANDOMNO = 381;
        public const string sSC_QUERYBAGITEMS = "QUERYBAGITEMS";
        public const string sSC_REFRESHBAG = "REFRESHBAG";
        // 刷新包裹物品命令
        public const int nSC_QUERYBAGITEMS = 382;
        public const string sSC_ISHIGH = "ISHIGH";
        public const int nSC_ISHIGH = 383;
        /// <summary>
        /// 将指定物品刷新到指定地图坐标范围内
        /// </summary>
        public const string sTHROWITEM = "THROWITEM";
        public const string sDROPITEMMAP = "DROPITEMMAP";
        public const int nTHROWITEM = 384;
        public const string sSC_SETTHROWITEMFROM = "SETTHROWITEMFROM";
        public const int nSC_SETTHROWITEMFROM = 977;
        public const string sGETDUMMYNAME = "GETDUMMYNAME";
        public const int nGETDUMMYNAME = 385;
        public const string sSC_QUERYVALUE = "QUERYVALUE";
        public const int nSC_QUERYVALUE = 386;
        public const string sSC_QUERYITEMDLG = "QUERYITEMDLG";
        public const int nSC_QUERYITEMDLG = 387;
        public const string sSC_UPGRADEDLGITEM = "UPGRADEDLGITEM";
        public const int nSC_UPGRADEDLGITEM = 388;
        public const string sSC_GETDLGITEMVALUE = "GETDLGITEMVALUE";
        public const int nSC_GETDLGITEMVALUE = 475;
        public const string sSC_TAKEDLGITEM = "TAKEDLGITEM";
        public const int nSC_TAKEDLGITEM = 476;
        public const string sSC_OPENUPGRADEDLG = "OPENUPGRADEDLG";
        public const string sSC_OPENUPGRADEDIALOG = "OPENUPGRADEDIALOG";
        public const int nSC_OPENUPGRADEDLG = 477;
        public const string sSC_OPENITEMBOXEX = "OPENITEMBOXEX";
        public const int nSC_OPENITEMBOXEX = 478;
        public const string sSC_OPENBOOK = "OPENBOOK";
        public const int nSC_OPENBOOK = 559;
        public const string sSC_OPENBOX = "OPENBOX";
        public const int nSC_OPENBOX = 560;
        public const string sSC_OPENHUMDLG = "OPENHUMDLG";
        public const int nSC_OPENHUMDLG = 966;
        public const string sSC_OPENHERODLG = "OPENHERODLG";
        public const int nSC_OPENHERODLG = 967;
        public const string sSC_OPENBOOKS = "OPENBOOKS";
        public const int nSC_OPENBOOKS = 968;
        public const string sSC_OPENDRAGONBOX = "OPENDRAGONBOX";
        public const int nSC_OPENDRAGONBOX = 969;
        public const string sSC_OPENMISSIONDLG = "OPENMISSIONDLG";
        public const int nSC_OPENMISSIONDLG = 970;
        public const string sSC_REFRESHMISSPAGE = "REFRESHMISSPAGE";
        public const int nSC_REFRESHMISSPAGE = 1034;
        public const string sSC_OPENDLG = "OPENDLG";
        public const int nSC_OPENDLG = 971;
        public const string sSC_OPENPLAYDRINK = "OPENPLAYDRINK";
        public const int nSC_OPENPLAYDRINK = 1046;
        public const string sSC_PLAYDRINKMSG = "PLAYDRINKMSG";
        public const int nSC_PLAYDRINKMSG = 1047;
        public const string sSC_CLOSEDRINK = "CLOSEDRINK";
        public const int nSC_CLOSEDRINK = 1048;
        public const string sSC_SHOWGODBLESS = "SHOWGODBLESS";
        public const int nSC_SHOWGODBLESS = 1049;
        public const string sSC_OPENGODBLESS = "OPENGODBLESS";
        public const int nSC_OPENGODBLESS = 1050;
        public const string sSC_CLOSEGODBLESS = "CLOSEGODBLESS";
        public const int nSC_CLOSEGODBLESS = 1051;
        public const string sSC_CHECKSHOWGODBLESS = "CHECKSHOWGODBLESS";
        public const int nSC_CHECKSHOWGODBLESS = 1052;
        public const string sSC_CHECKOPENGODBLESS = "CHECKOPENGODBLESS";
        public const int nSC_CHECKOPENGODBLESS = 1053;
        public const string sSC_SETSNDACASKET = "SETSNDACASKET";
        public const int nSC_SETSNDACASKET = 1054;
        public const string sSC_CANMOVEECTYPE = "CANMOVEECTYPE";
        public const int nSC_CANMOVEECTYPE = 1055;
        public const string sSC_CREATEECTYPE = "CREATEECTYPE";
        public const int nSC_CREATEECTYPE = 1056;
        public const string sSC_MOVEECTYPE = "MOVEECTYPE";
        public const int nSC_MOVEECTYPE = 1057;
        public const string sSC_MOVEGROUPECTYPE = "MOVEGROUPECTYPE";
        public const int nSC_MOVEGROUPECTYPE = 1058;
        public const string sSC_MOBECTYPEMON = "MOBECTYPEMON";
        public const int nSC_MOBECTYPEMON = 1059;
        public const string sSC_TAKEONITEM = "TAKEONITEM";
        public const int nSC_TAKEONITEM = 479;
        public const string sSC_GETUSERITEMNAME = "GETUSERITEMNAME";
        public const int nSC_GETUSERITEMNAME = 480;
        public const string sSC_TAKEOFFITEM = "TAKEOFFITEM";
        public const int nSC_TAKEOFFITEM = 481;
        public const string sSC_RECALLHUMAN = "RECALLHUMAN";
        public const int nSC_RECALLHUMAN = 482;
        public const string sSC_REGOTO = "REGOTO";
        public const int nSC_REGOTO = 483;
        public const string sSC_SENDMOVEMSG = "SENDMOVEMSG";
        public const int nSC_SENDMOVEMSG = 484;
        public const string sSC_SUPERMOVEMSG = "SUPERMOVEMSG";
        public const int nSC_SUPERMOVEMSG = 932;
        public const string sSC_TAKEMINE = "TAKEMINE";
        public const int nSC_TAKEMINE = 485;
        public const string sSC_TAKEITEMLIST = "TAKEITEMLIST";
        public const int nSC_TAKEITEMLIST = 486;
        public const string sSC_CANUSEITEM = "CANUSEITEM";
        public const int nSC_CANUSEITEM = 487;
        public const string sSC_CHANGEITEMVALUE = "CHANGEITEMVALUE";
        public const int nSC_CHANGEITEMVALUE = 488;
        public const string sSC_CHANGEITEMNEWADDVALUE = "CHANGEITEMNEWADDVALUE";
        public const int nSC_CHANGEITEMNEWADDVALUE = 557;
        public const string sSC_SETNEWITEMVALUE = "SETNEWITEMVALUE";
        public const int nSC_SETNEWITEMVALUE = 779;
        public const string sSC_SETCUSTOMITEMVALUE = "SETCUSTOMITEMVALUE";
        public const int nSC_SETCUSTOMITEMVALUE = 1037;
        public const string sSC_SETCUSTOMITEMABIL = "SETCUSTOMITEMABIL";
        public const int nSC_SETCUSTOMITEMABIL = 1039;
        public const string sSC_SETCUSTOMITEMPROGRESSBAR = "SETCUSTOMITEMPROGRESSBAR";
        public const int nSC_SETCUSTOMITEMPROGRESSBAR = 1042;
        public const string sSC_SETCUSTOMITEMPROGRESSBARVALUE = "SETCUSTOMITEMPROGRESSBARVALUE";
        public const int nSC_SETCUSTOMITEMPROGRESSBARVALUE = 1043;
        public const string sSC_SETCUSTOMITEMTEXT = "SETCUSTOMITEMTEXT";
        public const int nSC_SETCUSTOMITEMTEXT = 1044;
        public const string sSC_SETCUSTOMITEMTEXTCOLOR = "SETCUSTOMITEMTEXTCOLOR";
        public const int nSC_SETCUSTOMITEMTEXTCOLOR = 1045;
        public const string sSC_SETNEWITEMVALUEEX = "SETNEWITEMVALUEEX";
        public const int nSC_SETNEWITEMVALUEEX = 1009;
        public const string sSC_CHANGEITEMS = "CHANGEITEMS";
        public const int nSC_CHANGEITEMS = 558;
        public const string sSC_CHANGEITEMDURA = "CHANGEITEMDURA";
        public const int nSC_CHANGEITEMDURA = 489;
        public const string sSC_BINDBAGITEM = "BINDBAGITEM";
        public const int nSC_BINDBAGITEM = 490;
        public const string sSC_RANDOMUPGRADEITEM = "RANDOMUPGRADEITEM";
        public const int nSC_RANDOMUPGRADEITEM = 491;
        public const string sSC_LOCK = "LOCK";
        public const int nSC_LOCK = 492;
        public const string sSC_UNLOCK = "UNLOCK";
        public const int nSC_UNLOCK = 493;
        public const string sSC_GOTOLABEL = "GOTOLABEL";
        public const int nSC_GOTOLABEL = 494;
        public const string sSC_GOTOLABELEX = "GOTOLABELEX";
        public const int nSC_GOTOLABELEX = 495;
        public const string sSC_HCALL = "HCALL";
        public const int nSC_HCALL = 496;
        public const string sSC_ADDGUILDNAMEDATELIST = "ADDGUILDNAMEDATELIST";
        public const int nSC_ADDGUILDNAMEDATELIST = 497;
        public const string sSC_DELGUILDNAMEDATELIST = "DELGUILDNAMEDATELIST";
        public const int nSC_DELGUILDNAMEDATELIST = 498;
        public const string sSC_GUILDMEMBERMAXLIMIT = "GUILDMEMBERMAXLIMIT";
        public const int nSC_GUILDMEMBERMAXLIMIT = 499;
        public const string sSC_SHOWRANKLEVLNAME = "SHOWRANKLEVLNAME";
        public const int nSC_SHOWRANKLEVLNAME = 500;
        public const string sSC_LOADROBOTCONFIG = "LOADROBOTCONFIG";
        public const int nSC_LOADROBOTCONFIG = 501;
        public const string sSC_ADDGUILDMEMBER = "ADDGUILDMEMBER";
        public const int nSC_ADDGUILDMEMBER = 502;
        public const string sSC_DELGUILDMEMBER = "DELGUILDMEMBER";
        public const int nSC_DELGUILDMEMBER = 503;
        public const string sSC_SENDDELAYMSG = "SENDDELAYMSG";
        public const int nSC_SENDDELAYMSG = 504;
        public const string sSC_CHANGEHEARMSGCOLOR = "CHANGEHEARMSGCOLOR";
        public const int nSC_CHANGEHEARMSGCOLOR = 505;
        public const string sSC_CREATEGROUPFAIL = "CREATEGROUPFAIL";
        public const int nSC_CREATEGROUPFAIL = 506;
        public const string sSC_OFFLINEPLAY = "OFFLINEPLAY";
        public const int nSC_OFFLINEPLAY = 507;
        public const string sSC_SETOFFLINEPLAY = "SETOFFLINEPLAY";
        public const int nSC_SETOFFLINEPLAY = 614;
        public const string sSC_OPENBIGDIALOGBOX = "OPENBIGDIALOGBOX";
        public const int nSC_OPENBIGDIALOGBOX = 508;
        public const string sSC_CLOSEBIGDIALOGBOX = "CLOSEBIGDIALOGBOX";
        public const int nSC_CLOSEBIGDIALOGBOX = 509;
        public const string sSC_CHANGERECOMMENDGAMEGOLD = "CHANGERECOMMENDGAMEGOLD";
        public const int nSC_CHANGERECOMMENDGAMEGOLD = 510;
        public const string sSC_CHANGENEWSTATUS = "CHANGENEWSTATUS";
        public const int nSC_CHANGENEWSTATUS = 511;
        public const string sSC_DETOXIFCATION = "DETOXIFCATION";
        public const int nSC_DETOXIFCATION = 917;
        public const string sSC_USEBONUSPOINT = "USEBONUSPOINT";
        public const int nSC_USEBONUSPOINT = 547;
        public const string sSC_SETDUMMYHERONAME = "SETDUMMYHERONAME";
        public const int nSC_SETDUMMYHERONAME = 548;
        public const string sSC_DELNPC = "DELNPC";
        public const int nSC_DELNPC = 549;
        public const string sSC_TIMEOPEN = "TIMEOPEN";
        public const int nSC_TIMEOPEN = 550;
        public const string sSC_TIMECLOSE = "TIMECLOSE";
        public const int nSC_TIMECLOSE = 551;
        public const string sSC_ADDFUNITEMDURA = "ADDFUNITEMDURA";
        public const int nSC_ADDFUNITEMDURA = 552;
        public const int nSC_CHANGEMODEEX = 553;
        public const string sSC_STARTTAKEGOLD = "STARTTAKEGOLD";
        public const int nSC_STARTTAKEGOLD = 554;
        public const string sSC_GOLDCOUNT = "GOLDCOUNT";
        public const int nSC_GOLDCOUNT = 615;
        public const string sSC_CHANGEHUMABILITY = "CHANGEHUMABILITY";
        public const int nSC_CHANGEHUMABILITY = 512;
        public const string sSC_CHANGEHUMABILITYEX = "CHANGEHUMABILITYEX";
        public const int nSC_CHANGEHUMABILITYEX = 717;
        public const string sSC_CHANGEHUMABILITYPERCENTAGE = "CHANGEHUMABILITYPERCENTAGE";
        public const int nSC_CHANGEHUMABILITYPERCENTAGE = 718;
        public const string sSC_LOCKUPDATEABIL = "LOCKUPDATEABIL";
        public const int nSC_LOCKUPDATEABIL = 879;
        public const string sSC_UPDATEABIL = "UPDATEABIL";
        public const int nSC_UPDATEABIL = 880;
        public const string sSC_CHANGEHUMGROUPITEMRATE = "CHANGEHUMGROUPITEMRATE";
        public const int nSC_CHANGEHUMGROUPITEMRATE = 719;
        public const string sSC_CHANGEITEMINDEX = "CHANGEITEMINDEX";
        public const int nSC_CHANGEITEMINDEX = 720;
        public const string sSC_CHANGEITEMUPGRADECOUNT = "CHANGEITEMUPGRADECOUNT";
        public const string sSC_CHANGEITEMTRAININGCOUNT = "CHANGEITEMTRAININGCOUNT";
        public const int nSC_CHANGEITEMTRAININGCOUNT = 869;
        public const string sSC_CHANGEUSEITEMSTARSLEVEL = "CHANGEUSEITEMSTARSLEVEL";
        public const int nSC_CHANGEUSEITEMSTARSLEVEL = 513;
        public const string sSC_CHANGEBAGITEMSTARSLEVEL = "CHANGEBAGITEMSTARSLEVEL";
        public const int nSC_CHANGEBAGITEMSTARSLEVEL = 514;
        public const string sSC_CLEARSTONEUPGRADE = "CLEARSTONEUPGRADE";
        public const int nSC_CLEARSTONEUPGRADE = 515;
        public const string sSC_ACTVARLIST = "ACTVARLIST";
        public const int nSC_ACTVARLIST = 516;
        public const string sSC_SORTHUMVARTOLIST = "SORTHUMVARTOLIST";
        public const int nSC_SORTHUMVARTOLIST = 517;
        public const string sSC_SORTHUMVARTOLISTEX = "SORTHUMVARTOLISTEX";
        public const int nSC_SORTHUMVARTOLISTEX = 518;
        public const string sSC_DUMMYLOGON = "DUMMYLOGON";
        public const int nSC_DUMMYLOGON = 519;
        public const string sSC_AILOGON = "AILOGON";
        public const int nSC_AILOGON = 520;
        public const string sSC_AILOGONEX = "AILOGONEX";
        public const int nSC_AILOGONEX = 521;
        public const string sSC_SETDUMMYCONFIGFILENAME = "SETDUMMYCONFIGFILENAME";
        public const int nSC_SETDUMMYCONFIGFILENAME = 522;
        public const string sSC_LOADDUMMYCONFIGFILE = "LOADDUMMYCONFIGFILE";
        public const int nSC_LOADDUMMYCONFIGFILE = 523;
        public const string sSC_SETDUMMYPICKITEM = "SETDUMMYPICKITEM";
        public const int nSC_SETDUMMYPICKITEM = 922;
        public const string sSC_SETDUMMYPICKITEMFILE = "SETDUMMYPICKITEMFILE";
        public const int nSC_SETDUMMYPICKITEMFILE = 923;
        public const string sSC_DUMMYSTART = "DUMMYSTART";
        public const int nSC_DUMMYSTART = 524;
        public const string sSC_DUMMYSTOP = "DUMMYSTOP";
        public const int nSC_DUMMYSTOP = 525;
        public const string sSC_AISTART = "AISTART";
        public const int nSC_AISTART = 526;
        public const string sSC_AISTOP = "AISTOP";
        public const int nSC_AISTOP = 527;
        public const string sSC_DUMMYAUTOTARGET = "DUMMYAUTOTARGET";
        public const int nSC_DUMMYAUTOTARGET = 528;
        public const string sSC_AUTOUSEMAGIC = "AUTOUSEMAGIC";
        public const int nSC_AUTOUSEMAGIC = 529;
        public const string sSC_STOPAUTOUSEMAGIC = "STOPAUTOUSEMAGIC";
        public const int nSC_STOPAUTOUSEMAGIC = 689;
        public const string sSC_STOPM2MAKEMON = "STOPM2MAKEMON";
        public const int nSC_STOPM2MAKEMON = 690;
        public const string sSC_CHECKSTOPM2MAKEMON = "CHECKSTOPM2MAKEMON";
        public const int nSC_CHECKSTOPM2MAKEMON = 691;
        public const string sSC_AUTOGOTOXY = "AUTOGOTOXY";
        public const int nSC_AUTOGOTOXY = 530;
        public const string sSC_GOTONOW = "GOTONOW";
        public const int nSC_GOTONOW = 882;
        public const string sSC_GETCALLMOB = "GETCALLMOB";
        public const int nSC_GETCALLMOB = 531;
        public const string sSC_LINKPICKUPITEM = "LINKPICKUPITEM";
        public const int nSC_LINKPICKUPITEM = 532;
        public const string sSC_FORCEPICKITEM = "FORCEPICKITEM";
        public const int nSC_FORCEPICKITEM = 810;
        public const string sSC_OPENAUTOPICKITEM = "OPENAUTOPICKITEM";
        public const int nSC_OPENAUTOPICKITEM = 811;
        public const string sSC_CLOSEAUTOPICKITEM = "CLOSEAUTOPICKITEM";
        public const int nSC_CLOSEAUTOPICKITEM = 812;
        public const string sSC_OPENAUTOUSEPICKITEM = "OPENAUTOUSEPICKITEM";
        public const int nSC_OPENAUTOUSEPICKITEM = 946;
        public const string sSC_CLOSEAUTOUSEPICKITEM = "CLOSEAUTOUSEPICKITEM";
        public const int nSC_CLOSEAUTOUSEPICKITEM = 947;
        public const string sSC_ENABLEUSECLIENTPICKITEMS = "ENABLEUSECLIENTPICKITEMS";
        public const int nSC_ENABLEUSECLIENTPICKITEMS = 884;
        public const string sSC_NOAUTORANGEPICKITEM = "NOAUTORANGEPICKITEM";
        public const int nSC_NOAUTORANGEPICKITEM = 813;
        public const string sSC_LINKGIVEITEM = "LINKGIVEITEM";
        public const int nSC_LINKGIVEITEM = 697;
        public const string sSC_CLEARLINKITEM = "CLEARLINKITEM";
        public const int nSC_CLEARLINKITEM = 698;
        public const string sSC_GIVEFOUNDRYITEM = "GIVEFOUNDRYITEM";
        public const int nSC_GIVEFOUNDRYITEM = 533;
        public const string sSC_SHOWFOUNDRYITEM = "SHOWFOUNDRYITEM";
        public const int nSC_SHOWFOUNDRYITEM = 534;
        public const string sSC_CHANGERANGEMONPOS = "CHANGERANGEMONPOS";
        public const int nSC_CHANGERANGEMONPOS = 535;
        public const string sSC_ADDRANDOMMAPGATE = "ADDRANDOMMAPGATE";
        public const int nSC_ADDRANDOMMAPGATE = 536;
        public const string sSC_DELRANDOMMAPGATE = "DELRANDOMMAPGATE";
        public const int nSC_DELRANDOMMAPGATE = 537;
        public const string sSC_GETRANDOMMAPGATE = "GETRANDOMMAPGATE";
        public const int nSC_GETRANDOMMAPGATE = 538;
        public const string sSC_ADDMAPGATE = "ADDMAPGATE";
        public const int nSC_ADDMAPGATE = 974;
        public const string sSC_DELMAPGATE = "DELMAPGATE";
        public const int nSC_DELMAPGATE = 975;
        public const string sSC_GETMAPGATE = "GETMAPGATE";
        public const int nSC_GETMAPGATE = 976;
        public const string sSC_GETMAPROUTEINFO = "GETMAPROUTEINFO";
        public const int nSC_GETMAPROUTEINFO = 539;
        public const string sSC_RECLAIMITEM = "RECLAIMITEM";
        public const int nSC_RECLAIMITEM = 540;
        public const string sSC_CHALLENGMAPMOVE = "CHALLENGMAPMOVE";
        public const int nSC_CHALLENGMAPMOVE = 541;
        public const string sSC_CHANGEGUILDMASTER = "CHANGEGUILDMASTER";
        public const int nSC_CHANGEGUILDMASTER = 542;
        public const string sSC_SPELL = "SPELL";
        public const int nSC_SPELL = 543;
        public const string sSC_ADDMAPMAGICEVENT = "ADDMAPMAGICEVENT";
        public const int nSC_ADDMAPMAGICEVENT = 544;
        public const string sSC_RANDOMADDMAPMAGICEVENT = "RANDOMADDMAPMAGICEVENT";
        public const int nSC_RANDOMADDMAPMAGICEVENT = 545;
        public const string sSC_CHECKRANGEMAPMAGICEVENTCOUNT = "CHECKRANGEMAPMAGICEVENTCOUNT";
        public const int nSC_CHECKRANGEMAPMAGICEVENTCOUNT = 546;
        public const string sSC_ABILITYADD = "ABILITYADD";
        public const int nSC_ABILITYADD = 389;
        public const string sSC_HABILITYADD = "H.ABILITYADD";
        public const int nSC_HABILITYADD = 390;
        public const string sSC_ADDLINELIST = "ADDLINELIST";
        public const int nSC_ADDLINELIST = 613;
        public const string sSC_DELLINELIST = "DELLINELIST";
        public const int nSC_DELLINELIST = 391;
        public const string sSC_SENDSCROLLMSG = "SENDSCROLLMSG";
        public const int nSC_SENDSCROLLMSG = 392;
        public const string sSC_SENDCENTERMSG = "SENDCENTERMSG";
        public const int nSC_SENDCENTERMSG = 415;
        public const string sSC_SENDNEWLINEMSG = "SENDNEWLINEMSG";
        public const int nSC_SENDNEWLINEMSG = 930;
        public const string sSC_SENDCLIENTTITLEMSG = "SENDCLIENTTITLEMSG";
        public const int nSC_SENDCLIENTTITLEMSG = 937;
        public const string sSC_SENDTOPCHATBOARDMSG = "SENDTOPCHATBOARDMSG";
        public const int nSC_SENDTOPCHATBOARDMSG = 938;
        public const string sSC_SHOWCUSTOMBUTTON = "SHOWCUSTOMBUTTON";
        public const int nSC_SHOWCUSTOMBUTTON = 948;
        public const string sSC_CHANGEBODYSIZE = "CHANGEBODYSIZE";
        public const int nSC_CHANGEBODYSIZE = 1015;
        public const string sSC_CHANGEGAMEPETBODYSIZE = "CHANGEGAMEPETBODYSIZE";
        public const int nSC_CHANGEGAMEPETBODYSIZE = 1016;
        public const string sSC_CHANGEMAPMONBODYSIZE = "CHANGEMAPMONBODYSIZE";
        public const int nSC_CHANGEMAPMONBODYSIZE = 1017;
        public const string sSC_CHANGESLAVEBODYSIZE = "CHANGESLAVEBODYSIZE";
        public const int nSC_CHANGESLAVEBODYSIZE = 1018;
        public const string sSC_SETTEMPDBMODE = "SETTEMPDBMODE";
        public const int nSC_SETTEMPDBMODE = 1019;
        public const string sSC_ADDNUMBERBUTTON = "ADDNUMBERBUTTON";
        public const int nSC_ADDNUMBERBUTTON = 1020;
        public const string sSC_DELNUMBERBUTTON = "DELNUMBERBUTTON";
        public const int nSC_DELNUMBERBUTTON = 1021;
        public const string sSC_ADDBUTTON = "ADDBUTTON";
        public const int nSC_ADDBUTTON = 1022;
        public const string sSC_DELBUTTON = "DELBUTTON";
        public const int nSC_DELBUTTON = 1023;
        public const string sSC_SHOWPHANTOM = "SHOWPHANTOM";
        public const int nSC_SHOWPHANTOM = 1024;
        public const string sSC_MAPTOGGLE = "MAPTOGGLE";
        public const int nSC_MAPTOGGLE = 1025;
        public const string sSC_ADDARRBUTTON = "ADDARRBUTTON";
        public const int nSC_ADDARRBUTTON = 1026;
        public const string sSC_SETCLIENTBUFF = "SETCLIENTBUFF";
        public const int nSC_SETCLIENTBUFF = 1027;
        public const string sSC_CLOSECLIENTBUFF = "CLOSECLIENTBUFF";
        public const int nSC_CLOSECLIENTBUFF = 1028;
        public const string sSC_SHOWCLIENTBUFF = "SHOWCLIENTBUFF";
        public const int nSC_SHOWCLIENTBUFF = 1029;
        public const string sSC_SETARRBUFF = "SETARRBUFF";
        public const int nSC_SETARRBUFF = 1030;
        public const string sSC_CLOSEARRBUFF = "CLOSEARRBUFF";
        public const int nSC_CLOSEARRBUFF = 1031;
        public const string sSC_SHOWARRBUFF = "SHOWARRBUFF";
        public const int nSC_SHOWARRBUFF = 1032;
        public const string sSC_SENDMOVEHINTMSG = "SENDMOVEHINTMSG";
        public const int nSC_SENDMOVEHINTMSG = 949;
        public const string sSC_PREVIEWMONDROPITEM = "PREVIEWMONDROPITEM";
        public const int nSC_PREVIEWMONDROPITEM = 950;
        public const string sSC_PREVIEWMONDROPITEMREFRESH = "PREVIEWMONDROPITEMREFRESH";
        public const int nSC_PREVIEWMONDROPITEMREFRESH = 951;
        public const string sSC_SETSHADOWSHOW = "SETSHADOWSHOW";
        public const int nSC_SETSHADOWSHOW = 939;
        public const string sSC_QUERYUSERSTATE = "QUERYUSERSTATE";
        public const int nSC_QUERYUSERSTATE = 940;
        public const string sSC_QUERYUSERSTATEEX = "QUERYUSERSTATEEX";
        public const int nSC_QUERYUSERSTATEEX = 941;
        public const string sSC_STOPQUERYUSERSTATE = "STOPQUERYUSERSTATE";
        public const int nSC_STOPQUERYUSERSTATE = 962;
        public const string sSC_THROUGHHUM = "THROUGHHUM";
        public const int nSC_THROUGHHUM = 942;
        public const string sSC_SETTARGET = "SETTARGET";
        public const int nSC_SETTARGET = 931;
        public const string sSC_SETCURRTARGET = "SETCURRTARGET";
        public const int nSC_SETCURRTARGET = 954;
        public const string sSC_CHANGESTATE = "CHANGESTATE";
        public const int nSC_CHANGESTATE = 955;
        public const string sSC_TESTSTATUS = "TESTSTATUS";
        public const int nSC_TESTSTATUS = 973;
        public const string sSC_DOTAUNT = "DOTAUNT";
        public const int nSC_DOTAUNT = 957;
        public const string sSC_SENDCOLORMSG = "SENDCOLORMSG";
        public const int nSC_SENDCOLORMSG = 421;
        public const string sSC_WEBBROWSER = "WEBBROWSER";
        public const int nSC_WEBBROWSER = 393;
        public const string sSC_WEBBROWSERTEST = "WEBBROWSERTEST";
        public const int nSC_WEBBROWSERTEST = 873;
        public const string sSC_GUIDE = "GUIDE";
        public const int nSC_GUIDE = 883;
        public const string sSC_RECALLHERO = "RECALLHERO";
        public const int nSC_RECALLHERO = 394;
        public const string sSC_CREATEHERO = "CREATEHERO";
        public const int nSC_CREATEHERO = 1011;
        public const string sSC_DELETEHERO = "DELETEHERO";
        public const int nSC_DELETEHERO = 846;
        public const string sSC_ASSESSMENTHERO = "ASSESSMENTHERO";
        public const int nSC_ASSESSMENTHERO = 982;
        public const string sSC_GETHERO = "GETHERO";
        public const int nSC_GETHERO = 984;
        public const string sSC_SAVEHERO = "SAVEHERO";
        public const int nSC_SAVEHERO = 985;
        public const string sSC_TAKEHERO = "TAKEHERO";
        public const int nSC_TAKEHERO = 871;
        public const string sSC_OPENHEROAUTOPRACTICE = "OPENHEROAUTOPRACTICE";
        public const int nSC_OPENHEROAUTOPRACTICE = 1013;
        public const string sSC_STOPHEROAUTOPRACTICE = "STOPHEROAUTOPRACTICE";
        public const int nSC_STOPHEROAUTOPRACTICE = 1014;
        public const string sSC_HEROLOGINOUT = "HEROLOGINOUT";
        public const string sSC_TAKEPOSW = "TAKEPOSW";
        public const int nSC_TAKEPOSW = 872;
        public const string sSC_CHANGEATTATCKMODE = "CHANGEATTATCKMODE";
        public const int nSC_CHANGEATTATCKMODE = 395;
        public const string sSC_SETHUMATTACKMODE = "SETHUMATTACKMODE";
        public const string sSC_NOSWITCHATTACKMODE = "NOSWITCHATTACKMODE";
        public const int nSC_NOSWITCHATTACKMODE = 953;
        public const string sSC_INTTOSTR = "INTTOSTR";
        public const int nSC_INTTOSTR = 396;
        public const string sSC_STRTOINT = "STRTOINT";
        public const int nSC_STRTOINT = 397;
        public const string sSC_ENCODETEXT = "ENCODETEXT";
        public const int nSC_ENCODETEXT = 398;
        public const string sSC_DECODETEXT = "DECODETEXT";
        public const int nSC_DECODETEXT = 399;
        public const string sSC_GETSTRINGPOS = "GETSTRINGPOS";
        public const int nSC_GETSTRINGPOS = 400;
        public const string sSC_GETSTRINGPOSEX = "GETSTRINGPOSEX";
        public const int nSC_GETSTRINGPOSEX = 648;
        public const string sSC_CACHEGETSTRINGPOSEX = "CACHEGETSTRINGPOSEX";
        public const int nSC_CACHEGETSTRINGPOSEX = 649;
        public const string sSC_TEXTLENGTH = "TEXTLENGTH";
        public const int nSC_TEXTLENGTH = 669;
        public const string sSC_TEXTREPLACE = "TEXTREPLACE";
        public const int nSC_TEXTREPLACE = 670;
        public const string sSC_TEXTLENGTHW = "TEXTLENGTHW";
        public const int nSC_TEXTLENGTHW = 671;
        public const string sSC_TEXTPOS = "TEXTPOS";
        public const int nSC_TEXTPOS = 672;
        public const string sSC_TEXTPOSW = "TEXTPOSW";
        public const int nSC_TEXTPOSW = 673;
        public const string sSC_TEXTCOPY = "TEXTCOPY";
        public const int nSC_TEXTCOPY = 674;
        public const string sSC_TEXTCOPYW = "TEXTCOPYW";
        public const int nSC_TEXTCOPYW = 675;
        public const string sSC_EXTRACTSTRINGEX = "EXTRACTSTRINGEX";
        public const int nSC_EXTRACTSTRINGEX = 676;
        public const string sSC_EXTRACTSTRING = "EXTRACTSTRING";
        public const int nSC_EXTRACTSTRING = 677;
        public const string sSC_RANDOMSPLIT = "RANDOMSPLIT";
        public const int nSC_RANDOMSPLIT = 789;
        public const string sSC_SETSTRINGBLANK = "SETSTRINGBLANK";
        public const int nSC_SETSTRINGBLANK = 401;
        public const string sSC_CLEARVAR = "CLEARVAR";
        public const int nSC_CLEARVAR = 641;
        public const string sSC_CLEARVARP = "CLEARVARP";
        public const int nSC_CLEARVARP = 642;
        public const string sSC_ANSIREPLACETEXT = "ANSIREPLACETEXT";
        public const int nSC_ANSIREPLACETEXT = 402;
        public const string sSC_GETRANDOMTEXT = "GETRANDOMTEXT";
        public const int nSC_GETRANDOMTEXT = 403;
        public const string sSC_READRANDOMSTR = "READRANDOMSTR";
        public const int nSC_READRANDOMSTR = 404;
        public const string sSC_ADDTEXTLIST = "ADDTEXTLIST";
        public const int nSC_ADDTEXTLIST = 405;
        public const string sSC_DELTEXTLIST = "DELTEXTLIST";
        public const int nSC_DELTEXTLIST = 406;
        public const string sSC_ADDTEXTLISTEX = "ADDTEXTLISTEX";
        public const int nSC_ADDTEXTLISTEX = 407;
        public const string sSC_CREATEFILE = "CREATEFILE";
        public const int nSC_CREATEFILE = 408;
        public const string sSC_FORCEDIRECTORIES = "FORCEDIRECTORIES";
        public const int nSC_FORCEDIRECTORIES = 409;
        public const string sSC_READ = "READ";
        public const int nSC_READ = 410;
        public const string sSC_WRITE = "WRITE";
        public const int nSC_WRITE = 411;
        public const string sSC_GETLISTSTRING = "GETLISTSTRING";
        public const int nSC_GETLISTSTRING = 412;
        public const string sSC_SETITEMSTATE = "SETITEMSTATE";
        public const int nSC_SETITEMSTATE = 413;
        public const string sSC_GIVESTATEITEM = "GIVESTATEITEM";
        public const int nSC_GIVESTATEITEM = 414;
        public const string sSC_COPYFILE = "COPYFILE";
        public const int nSC_COPYFILE = 627;
        public const string sSC_DELTEXTLISTLINE = "DELTEXTLISTLINE";
        public const int nSC_DELTEXTLISTLINE = 628;
        public const string sSC_GETTEXTLINECOUNT = "GETTEXTLINECOUNT";
        public const int nSC_GETTEXTLINECOUNT = 629;
        public const string sSC_INSERTLINE = "INSERTLINE";
        public const int nSC_INSERTLINE = 630;
        public const string sSC_GETCACHERANDOMTEXT = "GETCACHERANDOMTEXT";
        public const int nSC_GETCACHERANDOMTEXT = 631;
        public const string sSC_WRITELINE = "WRITELINE";
        public const int nSC_WRITELINE = 645;
        public const string sSC_TEXTSPLIT = "TEXTSPLIT";
        public const int nSC_TEXTSPLIT = 646;
        public const string sSC_GETINTERVAL = "GETINTERVAL";
        public const int nSC_GETINTERVAL = 647;
        public const string sSC_EXCHANGELINETEXT = "EXCHANGELINETEXT";
        public const int nSC_EXCHANGELINETEXT = 643;
        public const string sSC_CACHEEXCHANGELINETEXT = "CACHEEXCHANGELINETEXT";
        public const int nSC_CACHEEXCHANGELINETEXT = 644;
        public const string sSC_DELCONFIGFILEITEM = "DELCONFIGFILEITEM";
        public const int nSC_DELCONFIGFILEITEM = 632;
        public const string sSC_DELCONFIGFILESECTION = "DELCONFIGFILESECTION";
        public const int nSC_DELCONFIGFILESECTION = 633;
        public const string sSC_READCONFIGFILEITEM = "READCONFIGFILEITEM";
        public const int nSC_READCONFIGFILEITEM = 634;
        public const string sSC_WRITECONFIGFILEITEM = "WRITECONFIGFILEITEM";
        public const int nSC_WRITECONFIGFILEITEM = 635;
        public const string sSC_READCACHECONFIGFILEITEM = "READCACHECONFIGFILEITEM";
        public const int nSC_READCACHECONFIGFILEITEM = 636;
        public const string sSC_WRITECACHECONFIGFILEITEM = "WRITECACHECONFIGFILEITEM";
        public const int nSC_WRITECACHECONFIGFILEITEM = 637;
        public const string sSC_DELCACHECONFIGFILEITEM = "DELCACHECONFIGFILEITEM";
        public const int nSC_DELCACHECONFIGFILEITEM = 639;
        public const string sSC_DELCACHECONFIGFILESECTION = "DELCACHECONFIGFILESECTION";
        public const int nSC_DELCACHECONFIGFILESECTION = 640;
        public const string sSC_REALIVE = "REALIVE";
        public const int nSC_REALIVE = 638;
        public const string sSC_CHECKDEATH = "CHECKDEATH";
        public const int nSC_CHECKDEATH = 429;
        public const string sSC_TAGMAPINFO = "TAGMAPINFO";
        public const int nSC_TAGMAPINFO = 416;
        public const string sSC_TAGMAPMOVE = "TAGMAPMOVE";
        public const int nSC_TAGMAPMOVE = 417;
        public const string sSC_CLEARREMEMBER = "CLEARREMEMBER";
        public const int nSC_CLEARREMEMBER = 418;
        public const string sSC_SETONTIMER = "SETONTIMER";
        public const int nSC_SETONTIMER = 419;
        public const string sSC_SETOFFTIMER = "SETOFFTIMER";
        public const int nSC_SETOFFTIMER = 420;
        public const string sSC_SETONTIMEREX = "SETONTIMEREX";
        public const int nSC_SETONTIMEREX = 790;
        public const string sSC_SETOFFTIMEREX = "SETOFFTIMEREX";
        public const int nSC_SETOFFTIMEREX = 791;
        /// <summary>
        /// 开通元宝交易
        /// </summary>
        public const string sOPENYBDEAL = "OPENYBDEAL";
        /// <summary>
        /// 查询正在出售的物品
        /// </summary>        
        public const int nOPENYBDEAL = 252;
        public const string sQUERYYBSELL = "QUERYYBSELL";
        /// <summary>
        /// 查询可以的购买物品
        /// </summary>        
        public const int nQUERYYBSELL = 253;
        public const string sQUERYYBDEAL = "QUERYYBDEAL";
        public const int nQUERYYBDEAL = 254;
        /// <summary>
        /// 延时跳转
        /// </summary>
        public const string sDELAYGOTO = "DELAYGOTO";
        public const string sDELAYCALL = "DELAYCALL";
        public const int nDELAYGOTO = 255;
        public const string sCLEARDELAYGOTO = "CLEARDELAYGOTO";
        public const int nCLEARDELAYGOTO = 256;
        /// <summary>
        /// 检查已杀死怪物
        /// </summary>
        public const string sSCHECKDEATHPLAYMON = "CHECKDEATHPLAYMON";
        /// <summary>
        /// 检查已杀死怪物
        /// </summary>
        public const string sSCHECKKILLMOBNAME = "CHECKKILLMONNAME";
        public const int nSCHECKDEATHPLAYMON = 257;
        public const int nSCHECKKILLMOBNAME = 258;
        public const string sSC_CHECKKILLSLAVENAME = "CHECKKILLSLAVENAME";
        public const int nSC_CHECKKILLSLAVENAME = 259;
        public const string sSC_ISSPACELOCK = "ISSPACELOCK";
        public const string sSC_CHECKSTATIONTIME = "CHECKSTATIONTIME";
        public const int nSC_CHECKSTATIONTIME = 445;
        public const string sSC_CHECKRANGEROUPCOUNT = "CHECKRANGEROUPCOUNT";
        public const int nSC_CHECKRANGEROUPCOUNT = 446;
        public const string sSC_CHECKSLAVERANGE = "CHECKSLAVERANGE";
        public const int nSC_CHECKSLAVERANGE = 447;
        public const string sSC_SETMASKED = "SETMASKED";
        public const int nSC_SETMASKED = 456;
        public const string sSC_RANDOMMOVE = "RANDOMMOVE";
        public const int nSC_RANDOMMOVE = 457;
        public const string sSC_GOHOME = "GOHOME";
        public const int nSC_GOHOME = 458;
        public const string sSC_OPENHOMEPAGE = "OPENHOMEPAGE";
        public const int nSC_OPENHOMEPAGE = 459;
        public const string sSC_OPENURL = "OPENURL";
        public const string sSC_OPENWEBSITE = "OPENWEBSITE";
        public const string sSC_KICKALL = "KICKALL";
        public const int nSC_KICKALL = 460;
        public const string sSC_KICKALLPLAY = "KICKALLPLAY";
        public const string sSC_KICKOFFLINE = "KICKOFFLINE";
        public const int nSC_KICKOFFLINE = 461;
        public const string sSC_SHOWEFFECT = "SHOWEFFECT";
        public const int nSC_SHOWEFFECT = 462;
        public const string sSC_ENABLESENDSAY = "ENABLESENDSAY";
        public const int nSC_ENABLESENDSAY = 463;
        public const string sSC_GETPOSENAME = "GETPOSENAME";
        public const int nSC_GETPOSENAME = 464;
        public const string sSC_GETOPPOSITEHUMNAME = "GETOPPOSITEHUMNAME";
        public const string sSC_ADDBLOCKIPLIST = "ADDBLOCKIPLIST";
        public const int nSC_ADDBLOCKIPLIST = 465;
        public const string sSC_CHANGEIPADDRESS = "CHANGEIPADDRESS";
        public const int nSC_CHANGEIPADDRESS = 466;
        public const string sSC_HORSERIDINGBAN = "HORSERIDINGBAN";
        public const int nSC_HORSERIDINGBAN = 467;
        public const string sSC_KILLSLAVENAME = "KILLSLAVENAME";
        public const int nSC_KILLSLAVENAME = 468;
        public const string sSC_CHANGESLAVEABILITY = "CHANGESLAVEABILITY";
        public const int nSC_CHANGESLAVEABILITY = 723;
        public const string sSC_CHANGESLAVEABILITYEX = "CHANGESLAVEABILITYEX";
        public const int nSC_CHANGESLAVEABILITYEX = 724;
        public const string sSC_RECALCSLAVEABILITY = "RECALCSLAVEABILITY";
        public const int nSC_RECALCSLAVEABILITY = 796;
        public const string sSC_CHANGESLAVEAPPR = "CHANGESLAVEAPPR";
        public const int nSC_CHANGESLAVEAPPR = 725;
        public const string sSC_CHANGESLAVELEVEL = "CHANGESLAVELEVEL";
        public const int nSC_CHANGESLAVELEVEL = 726;
        public const string sSC_CHANGESPEED = "CHANGESPEED";
        public const int nSC_CHANGESPEED = 727;
        public const string sSC_SETANGRYVALUE = "SETANGRYVALUE";
        public const int nSC_SETANGRYVALUE = 729;
        public const string sSC_DECADDANGRYVALUETIME = "DECADDANGRYVALUETIME";
        public const int nSC_DECADDANGRYVALUETIME = 863;
        public const string sSC_CHANGESLAVENAMECOLOR = "CHANGESLAVENAMECOLOR";
        public const int nSC_CHANGESLAVENAMECOLOR = 469;
        public const string sSC_GETSLAVEPOSITION = "GETSLAVEPOSITION";
        public const int nSC_GETSLAVEPOSITION = 694;
        public const string sSC_GETUPGRADECOUNT = "GETUPGRADECOUNT";
        public const int nSC_GETUPGRADECOUNT = 695;
        public const string sSC_UPDATEITEM = "UPDATEITEM";
        public const int nSC_UPDATEITEM = 774;
        public const string sSC_LOCKUPDATEITEM = "LOCKUPDATEITEM";
        public const int nSC_LOCKUPDATEITEM = 1035;
        public const string sSC_HUMANDROPUSEITEM = "HUMANDROPUSEITEM";
        public const int nSC_HUMANDROPUSEITEM = 775;
        public const string sSC_HIDEMODEEX = "HIDEMODEEX";
        public const int nSC_HIDEMODEEX = 776;
        public const string sSC_CHANGETRANPOINT = "CHANGETRANPOINT";
        public const int nSC_CHANGETRANPOINT = 696;
        public const string sSC_MAPKILLMONEXPRATE = "MAPKILLMONEXPRATE";
        public const int nSC_MAPKILLMONEXPRATE = 470;
        public const string sSC_SETITEMSLIGHT = "SETITEMSLIGHT";
        public const int nSC_SETITEMSLIGHT = 471;
        public const string sSC_SETITEMSLIGHTEX = "SETITEMSLIGHTEX";
        public const int nSC_SETITEMSLIGHTEX = 472;
        public const string sSC_SETSHOWITEMMSG = "SETSHOWITEMMSG";
        public const int nSC_SETSHOWITEMMSG = 473;
        public const string sSC_SETSHOPITEMPRICERATE = "SETSHOPITEMPRICERATE";
        public const int nSC_SETSHOPITEMPRICERATE = 474;

        // =================================================================
        /// <summary>
        /// 元宝寄售:出售物品
        /// </summary>
        public const string sDealYBme = "@dealybme";
        /// <summary>
        /// 元宝寄售
        /// </summary>        
        public const string sybdeal = "@ybdeal";


        public const string sOFFLINEMSG = "@@offlinemsg";
        // 增加挂机
        public const string sSL_SENDMSG = "@@sendmsg";
        public const string sSUPERREPAIR = "@s_repair";
        public const string sSUPERREPAIROK = "~@s_repair";
        public const string sSUPERREPAIRFAIL = "@fail_s_repair";
        public const string sREPAIR = "@repair";
        public const string sREPAIROK = "~@repair";
        public const string sBUY = "@buy";
        public const string sSELL = "@sell";
        public const string sMAKEDURG = "@makedrug";
        public const string sPRICES = "@prices";
        public const string sSTORAGE = "@storage";
        public const string sGETBACK = "@getback";
        public const string sUPGRADENOW = "@upgradenow";
        public const string sUPGRADEING = "~@upgradenow_ing";
        public const string sUPGRADEOK = "~@upgradenow_ok";
        public const string sUPGRADEFAIL = "~@upgradenow_fail";
        public const string sGETBACKUPGNOW = "@getbackupgnow";
        public const string sGETBACKUPGOK = "~@getbackupgnow_ok";
        public const string sGETBACKUPGFAIL = "~@getbackupgnow_fail";
        public const string sGETBACKUPGFULL = "~@getbackupgnow_bagfull";
        public const string sGETBACKUPGING = "~@getbackupgnow_ing";
        public const string sEXIT = "@exit";
        public const string sBACK = "@back";
        public const string sMAIN = "@main";
        public const string sFAILMAIN = "~@main";
        public const string sGETMASTER = "@@getmaster";
        public const string sGETMARRY = "@@getmarry";
        public const string sDEALGOLD = "@@dealgold";
        public const string sUSEITEMNAME = "@@useitemname";
        public const string sBUILDGUILDNOW = "@@buildguildnow";
        public const string sGUILDNAMEFILTER = "@GuildNameFilter";
        public const string sSHOPNAMEFILTER = "@ShopNameFilter";
        public const string sSCL_GUILDWAR = "@@guildwar";
        public const string sDONATE = "@@donate";
        public const string sREQUESTCASTLEWAR = "@requestcastlewarnow";
        public const string sCASTLENAME = "@@castlename";
        public const string sWITHDRAWAL = "@@withdrawal";
        public const string sRECEIPTS = "@@receipts";
        public const string sOPENMAINDOOR = "@openmaindoor";
        public const string sCLOSEMAINDOOR = "@closemaindoor";
        public const string sREPAIRDOORNOW = "@repairdoornow";
        public const string sREPAIRWALLNOW1 = "@repairwallnow1";
        public const string sREPAIRWALLNOW2 = "@repairwallnow2";
        public const string sREPAIRWALLNOW3 = "@repairwallnow3";
        public const string sHIREARCHERNOW = "@hirearchernow";
        public const string sHIREGUARDNOW = "@hireguardnow";
        public const string sHIREGUARDOK = "@hireguardok";
        public const string sMarket_Def = "Market_Def";
        public const string sNpc_def = "Npc_def";
        public const string g_sGameLogMsg1 = "{0}\09{1}\09{2}\09{3}\09{4}\09{5}\09{6}\09{7}\09{8}";
        public const string g_sHumanDieEvent = "人物死亡事件";
        public const string g_sHitOverSpeed = "[攻击超速] {0} 间隔:{1} 数量:{2}";
        public const string g_sRunOverSpeed = "[跑步超速] {0} 间隔:{1} 数量:{2}";
        public const string g_sWalkOverSpeed = "[行走超速] {0} 间隔:{1} 数量:{2}";
        public const string g_sSpellOverSpeed = "[魔法超速] {0} 间隔:{1} 数量:{2}";
        public const string g_sBunOverSpeed = "[游戏超速] {0} 间隔:{1} 数量:{2}";
        public const string g_sGameCommandPermissionTooLow = "权限不够!!!";
        public const string g_sGameCommandParamUnKnow = "命令格式: @{0} {1}";
        public const string g_sGameCommandMoveHelpMsg = "地图号";
        public const string g_sGameCommandPositionMoveHelpMsg = "地图号 座标X 座标Y";
        public const string g_sGameCommandPositionMoveCanotMoveToMap = "无法移动到地图: {0} X:{1} Y:{2}";
        public const string g_sGameCommandInfoHelpMsg = "人物名称";
        public const string g_sNowNotOnLineOrOnOtherServer = "{0} 现在不在线，或在其它服务器上!!!";
        public const string g_sGameCommandMobCountHelpMsg = "地图号";
        public const string g_sGameCommandMobCountMapNotFound = "指定的地图不存在!!!";
        public const string g_sGameCommandMobCountMonsterCount = "怪物数量：{0}";
        public const string g_sGameCommandHumanCountHelpMsg = "地图号";
        public const string g_sGameCommandKickHumanHelpMsg = "人物名称";
        public const string g_sGameCommandTingHelpMsg = "人物名称";
        public const string g_sGameCommandSuperTingHelpMsg = "人物名称 范围(0-10)";
        public const string g_sGameCommandMapMoveHelpMsg = "源地图  目标地图";
        public const string g_sGameCommandMapMoveMapNotFound = "地图{0}不存在!!!";
        public const string g_sGameCommandShutupHelpMsg = "人物名称  时间长度(分钟)";
        public const string g_sGameCommandShutupHumanMsg = "{0} 已被禁言{1}分钟";
        public const string g_sGameCommandGamePointHelpMsg = "人物名称 控制符(+,-,=) 游戏点数(1-100000000)";
        public const string g_sGameCommandGamePointHumanMsg = "你的游戏点已增加{0}点，当前总点数为{1}点。";
        public const string g_sGameCommandGamePointGMMsg = "{0}的游戏点已增加{1}点，当前总点数为{2}点。";
        public const string g_sGameCommandCreditPointHelpMsg = "人物名称 控制符(+,-,=) 声望点数(0-255)";
        public const string g_sGameCommandCreditPointHumanMsg = "你的声望点已增加{0}点，当前总声望点数为{1}点。";
        public const string g_sGameCommandCreditPointGMMsg = "{0}的声望点已增加{1}点，当前总声望点数为{2}点。";
        public const string g_sGameCommandGameGoldHelpMsg = " 人物名称 控制符(+,-,=) 游戏币(1-200000000)";
        public const string g_sGameCommandGameGoldHumanMsg = "你的{0}已增加{1}，当前拥有{2}{3}。";
        public const string g_sGameCommandGameGoldGMMsg = "{0}的{1}已增加{2}，当前拥有{3}{4}。";
        public const string g_sGameCommandMapInfoMsg = "地图名称: {0}({1})";
        public const string g_sGameCommandMapInfoSizeMsg = "地图大小: X({0}) Y({1})";
        public const string g_sGameCommandShutupReleaseHelpMsg = "人物名称";
        public const string g_sGameCommandShutupReleaseCanSendMsg = "你已经恢复聊天功能!!!";
        public const string g_sGameCommandShutupReleaseHumanCanSendMsg = "{0} 已经恢复聊天。";
        public const string g_sGameCommandShutupListIsNullMsg = "禁言列表为空!!!";
        public const string g_sGameCommandLevelConsoleMsg = "[等级调整] {0} ({1} -> {2})";
        public const string g_sGameCommandSbkGoldHelpMsg = "城堡名称 控制符(=、-、+) 金币数(1-100000000)";
        public const string g_sGameCommandSbkGoldCastleNotFoundMsg = "城堡{0}未找到!!!";
        public const string g_sGameCommandSbkGoldShowMsg = "{0}的金币数为: {1} 今天收入: {2}";
        public const string g_sGameCommandRecallHelpMsg = "人物名称";
        public const string g_sGameCommandReGotoHelpMsg = "人物名称";
        public const string g_sGameCommandShowHumanFlagHelpMsg = "人物名称 标识号";
        public const string g_sGameCommandShowHumanFlagONMsg = "{0}: [{1}] = ON";
        public const string g_sGameCommandShowHumanFlagOFFMsg = "{0}: [{1}] = OFF";
        public const string g_sGameCommandShowHumanUnitHelpMsg = "人物名称 单元号";
        public const string g_sGameCommandShowHumanUnitONMsg = "{0}: [{1}] = ON";
        public const string g_sGameCommandShowHumanUnitOFFMsg = "{0}: [{1}] = OFF";
        public const string g_sGameCommandMobHelpMsg = "怪物名称 数量 等级";
        public const string g_sGameCommandMobMsg = "怪物名称不正确或其它未问题!!!";
        public const string g_sGameCommandMobNpcHelpMsg = "NPC名称 脚本文件名 外形(数字) 属沙城(0,1)";
        public const string g_sGameCommandNpcScriptHelpMsg = "？？？？";
        public const string g_sGameCommandDelNpcMsg = "命令使用方法不正确，必须与NPC面对面，才能使用此命令!!!";
        public const string g_sGameCommandRecallMobHelpMsg = "怪物名称 数量 等级";
        public const string g_sGameCommandLuckPointHelpMsg = "人物名称 控制符 幸运点数";
        public const string g_sGameCommandLuckPointMsg = "{0} 的幸运点数为:{1}/{2} 幸运值为:{3}";
        public const string g_sGameCommandLotteryTicketMsg = "已中彩票数:{0} 未中彩票数:{1} 一等奖:{2} 二等奖:{3} 三等奖:{4} 四等奖:{5} 五等奖:{6} 六等奖:{7} ";
        public const string g_sGameCommandReloadGuildHelpMsg = "行会名称";
        public const string g_sGameCommandReloadGuildOnMasterserver = "此命令只能在主游戏服务器上执行!!!";
        public const string g_sGameCommandReloadGuildNotFoundGuildMsg = "未找到行会{0}!!!";
        public const string g_sGameCommandReloadGuildSuccessMsg = "行会{0}重加载成功...";
        public const string g_sGameCommandReloadLineNoticeSuccessMsg = "重新加载公告设置信息完成。";
        public const string g_sGameCommandReloadLineNoticeFailMsg = "重新加载公告设置信息失败!!!";
        public const string g_sGameCommandFreePKHelpMsg = "人物名称";
        public const string g_sGameCommandFreePKHumanMsg = "你的PK值已经被清除...";
        public const string g_sGameCommandFreePKMsg = "{0}的PK值已经被清除...";
        public const string g_sGameCommandPKPointHelpMsg = "人物名称";
        public const string g_sGameCommandPKPointMsg = "{0}的PK点数为:{1}";
        public const string g_sGameCommandIncPkPointHelpMsg = "人物名称 PK点数";
        public const string g_sGameCommandIncPkPointAddPointMsg = "{0}的PK值已增加%d点...";
        public const string g_sGameCommandIncPkPointDecPointMsg = "{0}的PK值已减少%d点...";
        public const string g_sGameCommandHumanLocalHelpMsg = "人物名称";
        public const string g_sGameCommandHumanLocalMsg = "{0}来自:{1}";
        public const string g_sGameCommandPrvMsgHelpMsg = "人物名称";
        public const string g_sGameCommandPrvMsgUnLimitMsg = "{0} 已从禁止私聊列表中删除...";
        public const string g_sGameCommandPrvMsgLimitMsg = "{0} 已被加入禁止私聊列表...";
        public const string g_sGamecommandMakeHelpMsg = " 物品名称  数量";
        public const string g_sGamecommandMakeItemNameOrPerMissionNot = "输入的物品名称不正确，或权限不够!!!";
        public const string g_sGamecommandMakeInCastleWarRange = "攻城区域，禁止使用此功能!!!";
        public const string g_sGamecommandMakeInSafeZoneRange = "非安全区，禁止使用此功能!!!";
        public const string g_sGamecommandMakeItemNameNotFound = "{0} 物品名称不正确!!!";
        public const string g_sGamecommandSuperMakeHelpMsg = "身上没指定物品!!!";
        public const string g_sGameCommandViewWhisperHelpMsg = " 人物名称";
        public const string g_sGameCommandViewWhisperMsg1 = "已停止侦听{0}的私聊信息...";
        public const string g_sGameCommandViewWhisperMsg2 = "正在侦听{0}的私聊信息...";
        public const string g_sGameCommandReAliveHelpMsg = " 人物名称";
        public const string g_sGameCommandReAliveMsg = "{0} 已获重生.";
        public const string g_sGameCommandChangeJobHelpMsg = " 人物名称 职业类型(Warr Wizard Taos)";
        public const string g_sGameCommandChangeJobMsg = "{0} 的职业更改成功。";
        public const string g_sGameCommandChangeJobHumanMsg = "职业更改成功。";
        public const string g_sGameCommandTestGetBagItemsHelpMsg = "(用于测试升级武器方面参数)";
        public const string g_sGameCommandShowUseItemInfoHelpMsg = "人物名称";
        public const string g_sGameCommandBindUseItemHelpMsg = "人物名称 物品类型 绑定方法";
        public const string g_sGameCommandBindUseItemNoItemMsg = "{0}的{1}没有戴物品!!!";
        public const string g_sGameCommandBindUseItemAlreadBindMsg = "{0}的{1}上的物品早已绑定过了!!!";
        public const string g_sGameCommandMobFireBurnHelpMsg = "命令格式: {0} {1} {2} {3} {4} {5} {6}";
        public const string g_sGameCommandMobFireBurnMapNotFountMsg = "地图{0} 不存在";
        public static string sGetSellOffGlod = "{0} {1}增加";
        public const string U_DRESSNAME = "衣服";
        public const string U_WEAPONNAME = "武器";
        public const string U_RIGHTHANDNAME = "照明物";
        public const string U_NECKLACENAME = "项链";
        public const string U_HELMETNAME = "头盔";
        public const string U_ARMRINGLNAME = "左手镯";
        public const string U_ARMRINGRNAME = "右手镯";
        public const string U_RINGLNAME = "左戒指";
        public const string U_RINGRNAME = "右戒指";
        public const string U_BUJUKNAME = "物品";
        public const string U_BELTNAME = "腰带";
        public const string U_BOOTSNAME = "鞋子";
        public const string U_CHARMNAME = "宝石";

        #endregion

        static M2Share()
        {
            //todo 优化配置文件读取方式
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                sConfigPath = "/Volumes/Data/MirServer/Mir200";
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) || RuntimeInformation.IsOSPlatform(OSPlatform.FreeBSD))
            {
                sConfigPath = "/opt/MirServer/Mir200";
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                sConfigPath = AppContext.BaseDirectory;
            }
            else
            {
                throw new Exception("不受支持的操作系统");
            }
            ResetConfigFiles(sConfigPath);
            LogSystem = new MirLog();
            g_Config = new GameSvrConfig();
            RandomNumber = RandomNumber.GetInstance();
        }

        public static void ResetConfigPathForValidation(string configPath)
        {
            if (string.IsNullOrWhiteSpace(configPath))
            {
                throw new ArgumentException("配置根目录不能为空。", nameof(configPath));
            }

            sConfigPath = Path.GetFullPath(configPath);
            ResetConfigFiles(sConfigPath);
        }

        private static void ResetConfigFiles(string configPath)
        {
            ServerConf = new ServerConfig(Path.Combine(configPath, sConfigFileName));
            CommandConf = new GameCmdConfig(Path.Combine(configPath, sCommandFileName));
            StringConf = new StringConfig(Path.Combine(configPath, sStringFileName));
            ExpConf = new ExpsConfig(Path.Combine(configPath, sExpConfigFileName));
            GlobalConf = new GlobalConfig(Path.Combine(configPath, sGlobalConfigFileName));
        }

        public static string GetGoodTick => string.Format(sSTATUS_GOOD, HUtil32.GetTickCount());

        public static void CopyStdItemToOStdItem(TStdItem StdItem, TOStdItem OStdItem)
        {
            OStdItem.Name = StdItem.Name;
            OStdItem.StdMode = StdItem.StdMode;
            OStdItem.Shape = StdItem.Shape;
            OStdItem.Weight = StdItem.Weight;
            OStdItem.AniCount = StdItem.AniCount;
            OStdItem.Source = (byte)StdItem.Source;
            OStdItem.Reserved = StdItem.reserved;
            OStdItem.NeedIdentify = StdItem.NeedIdentify;
            OStdItem.Looks = StdItem.Looks;
            OStdItem.DuraMax = (ushort)StdItem.DuraMax;
            OStdItem.AC = HUtil32.MakeWord(HUtil32._MIN(byte.MaxValue, HUtil32.LoWord(StdItem.AC)), HUtil32._MIN(byte.MaxValue, HUtil32.HiWord(StdItem.AC)));
            OStdItem.MAC = HUtil32.MakeWord(HUtil32._MIN(byte.MaxValue, HUtil32.LoWord(StdItem.MAC)), HUtil32._MIN(byte.MaxValue, HUtil32.HiWord(StdItem.MAC)));
            OStdItem.DC = HUtil32.MakeWord(HUtil32._MIN(byte.MaxValue, HUtil32.LoWord(StdItem.DC)), HUtil32._MIN(byte.MaxValue, HUtil32.HiWord(StdItem.DC)));
            OStdItem.MC = HUtil32.MakeWord(HUtil32._MIN(byte.MaxValue, HUtil32.LoWord(StdItem.MC)), HUtil32._MIN(byte.MaxValue, HUtil32.HiWord(StdItem.MC)));
            OStdItem.SC = HUtil32.MakeWord(HUtil32._MIN(byte.MaxValue, HUtil32.LoWord(StdItem.SC)), HUtil32._MIN(byte.MaxValue, HUtil32.HiWord(StdItem.SC)));
            OStdItem.Need = (byte)StdItem.Need;
            OStdItem.NeedLevel = (byte)StdItem.NeedLevel;
            OStdItem.Price = (int)StdItem.Price;
        }

        public static bool LoadLineNotice(string FileName)
        {
            var result = false;
            int i;
            string sText;
            StringList LoadList = null;
            const string logicalKey = "RootConfigs/LineMessage";

            LineNoticeList.Clear();
            if (TryLoadCSharpLineNotice())
            {
                return true;
            }

            if (File.Exists(FileName))
            {
                if (!ScriptModePolicy.CanRunTxtScript(logicalKey))
                {
                    TxtUsageTracker.RecordBlockedReadKey(logicalKey, "M2Share.LoadLineNotice");
                    MainOutMessage("[Scripts] 当前模式为仅 C#，跳过公告配置 txt: " + logicalKey);
                    return false;
                }

                TxtUsageTracker.RecordReadKey(logicalKey, "M2Share.LoadLineNotice");
                LoadList = new StringList();
                LoadList.LoadFromFile(FileName);
                i = 0;
                while (true)
                {
                    if (LoadList.Count <= i)
                    {
                        break;
                    }
                    sText = LoadList[i].Trim();
                    if (string.IsNullOrEmpty(sText))
                    {
                        LoadList.RemoveAt(i);
                        continue;
                    }
                    LineNoticeList.Add(sText);
                    i++;
                }
                result = true;
            }
            return result;
        }

        public static bool LoadAbuseInformation(string fileName)
        {
            int lineCount = 0;
            var result = false;
            var sText = string.Empty;
            if (File.Exists(fileName))
            {
                AbuseTextList ??= new StringList();
                AbuseTextList.Clear();
                AbuseTextList.LoadFromFile(fileName);
                while (true)
                {
                    if (AbuseTextList.Count <= lineCount)
                    {
                        break;
                    }

                    sText = AbuseTextList[lineCount].Trim();
                    if (sText == "")
                    {
                        AbuseTextList.RemoveAt(lineCount);
                        continue;
                    }

                    lineCount++;
                }

                result = true;
            }

            return result;
        }

        private static bool TryLoadCSharpLineNotice()
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var definition = CSharpScriptManager?.CurrentRegistry?.RootConfigs?.LineMessages;
            if (definition == null)
            {
                return false;
            }

            foreach (var line in definition.Lines)
            {
                var text = (line ?? string.Empty).Trim();
                if (text.Length > 0)
                {
                    LineNoticeList.Add(text);
                }
            }

            MainOutMessage("[CSharpScripts] 已从 C# RootConfig.LineMessage 加载公告提示: " + LineNoticeList.Count);
            return true;
        }

        /// <summary>
        /// 随机获取其他服务器
        /// </summary>
        /// <param name="btServerIndex"></param>
        /// <param name="sIPaddr"></param>
        /// <param name="nPort"></param>
        /// <returns></returns>
        public static bool GetMultiServerAddrPort(byte btServerIndex, ref string sIPaddr, ref int nPort)
        {
            TRouteInfo RouteInfo;
            var result = false;
            for (var i = 0; i < ServerTableList.Length; i++)
            {
                RouteInfo = ServerTableList[i];
                if (RouteInfo == null)
                {
                    continue;
                }
                if (RouteInfo.nGateCount <= 0)
                {
                    continue;
                }
                if (RouteInfo.nServerIdx == btServerIndex)
                {
                    sIPaddr = GetRandpmRoute(RouteInfo, ref nPort);
                    result = true;
                    break;
                }
            }
            return result;
        }

        private static string GetRandpmRoute(TRouteInfo RouteInfo, ref int nGatePort)
        {
            var nC = RandomNumber.Random(RouteInfo.nGateCount);
            nGatePort = RouteInfo.nGameGatePort[nC];
            return RouteInfo.sGameGateIP[nC];
        }

        public static void MainOutMessage(string Msg)
        {
            MainOutMessage(Msg, MessageType.Success, MessageLevel.None, ConsoleColor.White);
        }

        public static void MainOutMessage(string Msg, MessageType messageType = MessageType.Success, MessageLevel messageLevel = MessageLevel.None, ConsoleColor messageColor = ConsoleColor.White)
        {
            if (LogSystem != null)
            {
                LogSystem.LogInfo(Msg, messageType, messageLevel: messageLevel, messageColor: messageColor);
                return;
            }

            WriteBootstrapStructuredLog(
                ResolveStructuredSeverity(messageType, messageLevel),
                "Legacy",
                "Legacy.Message",
                Msg,
                default);
        }

        public static void ErrorMessage(string Msg, MessageType messageType = MessageType.Error, MessageLevel messageLevel = MessageLevel.None, ConsoleColor messageColor = ConsoleColor.Red)
        {
            if (LogSystem != null)
            {
                LogSystem.LogStructured(
                    StructuredLogSeverity.Error,
                    "Legacy",
                    "Legacy.Error",
                    Msg,
                    messageColor: messageColor);
                return;
            }

            WriteBootstrapStructuredLog(
                StructuredLogSeverity.Error,
                "Legacy",
                "Legacy.Error",
                Msg,
                default);
        }

        public static bool IsStructuredLogEnabled(StructuredLogSeverity severity)
        {
            return LogSystem == null || LogSystem.IsEnabled(severity);
        }

        public static void LogStructured(
            StructuredLogSeverity severity,
            string category,
            string eventName,
            string message,
            StructuredLogFields fields = default)
        {
            if (LogSystem != null)
            {
                LogSystem.LogStructured(severity, category, eventName, message, fields);
                return;
            }

            WriteBootstrapStructuredLog(severity, category, eventName, message, fields);
        }

        public static void LogException(string category, string eventName, Exception exception, string message = null)
        {
            var fields = exception == null
                ? default
                : new StructuredLogFields(
                    StructuredLogField.Text(
                        "exceptionType",
                        exception.GetType().FullName ?? exception.GetType().Name),
                    StructuredLogField.Integer("hResult", exception.HResult));
            string detail = exception == null
                ? message ?? string.Empty
                : string.IsNullOrWhiteSpace(message)
                    ? exception.ToString()
                    : message + Environment.NewLine + exception;
            LogStructured(StructuredLogSeverity.Error, category, eventName, detail, fields);
        }

        private static void WriteBootstrapStructuredLog(
            StructuredLogSeverity severity,
            string category,
            string eventName,
            string message,
            StructuredLogFields fields)
        {
            var entry = new StructuredLogEntry(
                DateTimeOffset.UtcNow,
                0,
                severity,
                "GameSvr",
                category,
                eventName,
                message,
                fields);
            TextWriter writer = severity >= StructuredLogSeverity.Error ? Console.Error : Console.Out;
            writer.Write(StructuredLogMessageFormatter.Format(entry));
        }

        private static StructuredLogSeverity ResolveStructuredSeverity(
            MessageType messageType,
            MessageLevel messageLevel)
        {
            if (messageType == MessageType.Error)
            {
                return StructuredLogSeverity.Error;
            }

            return messageLevel switch
            {
                MessageLevel.Hihg => StructuredLogSeverity.Critical,
                MessageLevel.Low => StructuredLogSeverity.Debug,
                _ => StructuredLogSeverity.Information
            };
        }

        public static int GetExVersionNO(int nVersionDate, ref int nOldVerstionDate)
        {
            var result = 0;
            if (nVersionDate > 100000000)
            {
                while (nVersionDate > 100000000)
                {
                    nVersionDate -= 100000000;
                    result += 100000000;
                }
            }
            nOldVerstionDate = nVersionDate;
            return result;
        }

        public static byte GetNextDirection(int sx, int sy, int dx, int dy)
        {
            int flagx;
            int flagy;
            byte result = Grobal2.DR_DOWN;
            if (sx < dx)
            {
                flagx = 1;
            }
            else if (sx == dx)
            {
                flagx = 0;
            }
            else
            {
                flagx = -1;
            }
            if (Math.Abs(sy - dy) > 2)
            {
                if (sx >= dx - 1 && sx <= dx + 1)
                {
                    flagx = 0;
                }
            }
            if (sy < dy)
            {
                flagy = 1;
            }
            else if (sy == dy)
            {
                flagy = 0;
            }
            else
            {
                flagy = -1;
            }
            if (Math.Abs(sx - dx) > 2)
            {
                if (sy > dy - 1 && sy <= dy + 1)
                {
                    flagy = 0;
                }
            }
            if (flagx == 0 && flagy == -1)
            {
                result = Grobal2.DR_UP;
            }
            if (flagx == 1 && flagy == -1)
            {
                result = Grobal2.DR_UPRIGHT;
            }
            if (flagx == 1 && flagy == 0)
            {
                result = Grobal2.DR_RIGHT;
            }
            if (flagx == 1 && flagy == 1)
            {
                result = Grobal2.DR_DOWNRIGHT;
            }
            if (flagx == 0 && flagy == 1)
            {
                result = Grobal2.DR_DOWN;
            }
            if (flagx == -1 && flagy == 1)
            {
                result = Grobal2.DR_DOWNLEFT;
            }
            if (flagx == -1 && flagy == 0)
            {
                result = Grobal2.DR_LEFT;
            }
            if (flagx == -1 && flagy == -1)
            {
                result = Grobal2.DR_UPLEFT;
            }
            return result;
        }

        public static bool CheckUserItems(int nIdx, GoodItem StdItem)
        {
            var result = false;
            switch (nIdx)
            {
                case Grobal2.U_DRESS:
                    if (StdItem.StdMode == 10 || StdItem.StdMode == 11)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_WEAPON:
                    if (StdItem.StdMode == 5 || StdItem.StdMode == 6)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_RIGHTHAND:
                    if (StdItem.StdMode == 29 || StdItem.StdMode == 30 || StdItem.StdMode == 28)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_NECKLACE:
                    if (StdItem.StdMode == 19 || StdItem.StdMode == 20 || StdItem.StdMode == 21)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_HELMET:
                    if (StdItem.StdMode == 15)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_ARMRINGL:
                    if (StdItem.StdMode == 24 || StdItem.StdMode == 25 || StdItem.StdMode == 26)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_ARMRINGR:
                    if (StdItem.StdMode == 24 || StdItem.StdMode == 26)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_RINGL:
                case Grobal2.U_RINGR:
                    if (StdItem.StdMode == 22 || StdItem.StdMode == 23)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_BUJUK:
                    if (StdItem.StdMode == 25 || StdItem.StdMode == 51)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_BELT:
                    if (StdItem.StdMode == 54 || StdItem.StdMode == 64)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_BOOTS:
                    if (StdItem.StdMode == 52 || StdItem.StdMode == 62)
                    {
                        result = true;
                    }
                    break;
                case Grobal2.U_CHARM:
                    if (StdItem.StdMode == 53 || StdItem.StdMode == 63)
                    {
                        result = true;
                    }
                    break;
            }
            return result;
        }

        public static DateTime AddDateTimeOfDay(DateTime DateTime, int nDay)
        {
            var result = DateTime.Now;
            //if (nDay > 0)
            //{
            //    nDay -= 1;
            //    Year = DateTime.Year;
            //    Month = DateTime.Month;
            //    Day = DateTime.Day;
            //    while (true)
            //    {
            //        if (MonthDays[false][Month] >= (Day + nDay))
            //        {
            //            break;
            //        }
            //        nDay = (Day + nDay) - MonthDays[false][Month] - 1;
            //        Day = 1;
            //        if (Month <= 11)
            //        {
            //            Month ++;
            //            continue;
            //        }
            //        Month = 1;
            //        if (Year == 99)
            //        {
            //            Year = 2000;
            //            continue;
            //        }
            //        Year ++;
            //    }
            //    Day += nDay;
            //    result = new DateTime(Year, Month ,Day);
            //}
            //else
            //{
            //    result = DateTime;
            //}
            return result;
        }

        public static ushort GetGoldShape(int nGold)
        {
            ushort result = 112;
            if (nGold >= 30)
            {
                result = 113;
            }
            if (nGold >= 70)
            {
                result = 114;
            }
            if (nGold >= 300)
            {
                result = 115;
            }
            if (nGold >= 1000)
            {
                result = 116;
            }
            return result;
        }

        // 金币在地上显示的外形ID
        public static int GetRandomLook(int nBaseLook, int nRage)
        {
            var result = nBaseLook + RandomNumber.Random(nRage);
            return result;
        }

        public static bool CheckGuildName(string sGuildName)
        {
            var result = true;
            if (sGuildName.Length > g_Config.nGuildNameLen)
            {
                result = false;
                return result;
            }
            for (var i = 0; i <= sGuildName.Length - 1; i++)
            {
                if (sGuildName[i] < '0' || sGuildName[i] == '/' || sGuildName[i] == '\\' || sGuildName[i] == ':' || sGuildName[i] == '*' || sGuildName[i] == ' '
                    || sGuildName[i] == '\"' || sGuildName[i] == '\'' || sGuildName[i] == '<' || sGuildName[i] == '|' || sGuildName[i] == '?' || sGuildName[i] == '>')
                {
                    result = false;
                }
            }
            return result;
        }

        private static readonly object ItemNumberLock = new();

        public static int GetItemNumber()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ItemNumberLock, 21, "GameSvr/M2Share.cs :: ItemNumberLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    g_Config.nItemNumber++;
                    if (g_Config.nItemNumber > int.MaxValue / 2 - 1)
                    {
                        g_Config.nItemNumber = 1;
                    }
                    return g_Config.nItemNumber;
                }
            }
        }

        public static int GetItemNumberEx()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ItemNumberLock, 21, "GameSvr/M2Share.cs :: ItemNumberLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    g_Config.nItemNumberEx++;
                    if (g_Config.nItemNumberEx < int.MaxValue / 2)
                    {
                        g_Config.nItemNumberEx = int.MaxValue / 2;
                    }
                    if (g_Config.nItemNumberEx > int.MaxValue - 1)
                    {
                        g_Config.nItemNumberEx = int.MaxValue / 2;
                    }
                    return g_Config.nItemNumberEx;
                }
            }
        }

        public static string FilterShowName(string sName)
        {
            var result = "";
            var sC = "";
            var bo11 = false;
            if (string.IsNullOrEmpty(sName))
            {
                return sName;
            }
            for (var i = 0; i <= sName.Length - 1; i++)
            {
                if (sName[i] >= '0' && sName[i] <= '9' || sName[i] == '-')
                {
                    result = sName.Substring(0, i);
                    sC = sName.Substring(i, sName.Length - i);
                    bo11 = true;
                    break;
                }
            }
            if (!bo11)
            {
                result = sName;
            }
            return result;
        }

        public static byte sub_4B2F80(int nDir, int nRage)
        {
            return (byte)((nDir + nRage) % 8);
        }

        /// <summary>
        /// 获取服务器变量
        /// </summary>
        /// <param name="sText"></param>
        /// <returns></returns>
        public static int GetValNameNo(string sText)
        {
            return ScriptVariableLookupCache.GetValNameNumber(sText, ParseValNameNo);
        }

        internal static int ParseValNameNo(string sText)
        {
            var result = -1;
            int nValNo;
            if (sText.Length >= 2)
            {
                var valType = char.ToUpper(sText[0]);
                switch (valType)
                {
                    case 'P':
                        if (sText.Length == 4)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 3), -1);
                            if ((nValNo >= 100) && (nValNo < 1000))
                            {
                                result = nValNo + 6600;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo;
                            }
                        }
                        break;
                    case 'G':
                        if (sText.Length == 4)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 3), -1);
                            if ((nValNo < 500) && (nValNo > 99))
                            {
                                result = nValNo + 700;
                            }
                            else if ((nValNo >= 500) && (nValNo < 1000))
                            {
                                result = nValNo + 2900;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo + 100;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo + 100;
                            }
                        }
                        break;
                    case 'M':
                        if (sText.Length == 4)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 3), -1);
                            if ((nValNo >= 100) && (nValNo < 1000))
                            {
                                result = nValNo + 4800;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo + 300;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo + 300;
                            }
                        }
                        break;
                    case 'I':
                        if (sText.Length == 4)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 3), -1);
                            if ((nValNo >= 100) && (nValNo < 1000))
                            {
                                result = nValNo + 3900;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo + 400;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo + 400;
                            }
                        }
                        break;
                    case 'D':
                        if (sText.Length == 4)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 3), -1);
                            if ((nValNo >= 100) && (nValNo < 1000))
                            {
                                result = nValNo + 2400;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo + 200;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo + 200;
                            }
                        }
                        break;
                    case 'N':
                        if (sText.Length == 4)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 3), -1);
                            if ((nValNo >= 100) && (nValNo < 1000))
                            {
                                result = nValNo + 5700;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo + 500;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo + 500;
                            }
                        }
                        break;
                    case 'S':
                        if (sText.Length == 4)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 3), -1);
                            if ((nValNo >= 100) && (nValNo < 1000))
                            {
                                result = nValNo + 7500;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(2 - 1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo + 600;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo + 600;
                            }
                        }
                        break;
                    case 'A':
                        if (sText.Length == 4)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(1, 3), -1);
                            if ((nValNo < 500) && (nValNo > 99))
                            {
                                result = nValNo + 1100;
                            }
                            else if ((nValNo >= 500) && (nValNo < 1000))
                            {
                                result = nValNo + 1500;
                            }
                        }
                        else
                        {
                            if (sText.Length == 3)
                            {
                                nValNo = HUtil32.Str_ToInt(sText.Substring(1, 2), -1);
                                if ((nValNo >= 0) && (nValNo < 100))
                                {
                                    result = nValNo + 700;
                                }
                            }
                            else if (sText.Length == 2)
                            {
                                nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                                if ((nValNo >= 0) && (nValNo < 10))
                                {
                                    result = nValNo + 700;
                                }
                            }
                        }
                        break;
                    case 'T':
                        if (sText.Length == 4)
                        {
                            if (TryParseVariableIndex(sText.Substring(1, 3), out nValNo) && (nValNo >= 100) && (nValNo < PlayerTValCount))
                            {
                                result = PlayerTValNoBase + nValNo;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            if (TryParseVariableIndex(sText.Substring(1, 2), out nValNo) && (nValNo >= 0) && (nValNo < 100))
                            {
                                result = PlayerTValNoBase + nValNo;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            if (TryParseVariableIndex(sText[1].ToString(), out nValNo) && (nValNo >= 0) && (nValNo < 10))
                            {
                                result = PlayerTValNoBase + nValNo;
                            }
                        }
                        break;
                    case 'U':
                        if (sText.Length == 4)
                        {
                            if (TryParseVariableIndex(sText.Substring(1, 3), out nValNo) && (nValNo >= 100) && (nValNo < PlayerUValCount))
                            {
                                result = PlayerUValNoBase + nValNo;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            if (TryParseVariableIndex(sText.Substring(1, 2), out nValNo) && (nValNo >= 0) && (nValNo < 100))
                            {
                                result = PlayerUValNoBase + nValNo;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            if (TryParseVariableIndex(sText[1].ToString(), out nValNo) && (nValNo >= 0) && (nValNo < 10))
                            {
                                result = PlayerUValNoBase + nValNo;
                            }
                        }
                        break;
                    case 'J':
                        if (sText.Length == 4)
                        {
                            if (TryParseVariableIndex(sText.Substring(1, 3), out nValNo) && (nValNo >= 100) && (nValNo < PlayerJValCount))
                            {
                                result = PlayerJValNoBase + nValNo;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            if (TryParseVariableIndex(sText.Substring(1, 2), out nValNo) && (nValNo >= 0) && (nValNo < 100))
                            {
                                result = PlayerJValNoBase + nValNo;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            if (TryParseVariableIndex(sText[1].ToString(), out nValNo) && (nValNo >= 0) && (nValNo < 10))
                            {
                                result = PlayerJValNoBase + nValNo;
                            }
                        }
                        break;
                    case 'Z':
                        if (sText.Length == 4)
                        {
                            if (TryParseVariableIndex(sText.Substring(1, 3), out nValNo) && (nValNo >= 100) && (nValNo < PlayerZValCount))
                            {
                                result = PlayerZValNoBase + nValNo;
                            }
                        }
                        else if (sText.Length == 3)
                        {
                            if (TryParseVariableIndex(sText.Substring(1, 2), out nValNo) && (nValNo >= 0) && (nValNo < 100))
                            {
                                result = PlayerZValNoBase + nValNo;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            if (TryParseVariableIndex(sText[1].ToString(), out nValNo) && (nValNo >= 0) && (nValNo < 10))
                            {
                                result = PlayerZValNoBase + nValNo;
                            }
                        }
                        break;
                    case 'E':
                        if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(2 - 1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo + 1600;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo + 1600;
                            }
                        }
                        break;
                    case 'W':
                        if (sText.Length == 3)
                        {
                            nValNo = HUtil32.Str_ToInt(sText.Substring(2 - 1, 2), -1);
                            if ((nValNo >= 0) && (nValNo < 100))
                            {
                                result = nValNo + 1700;
                            }
                        }
                        else if (sText.Length == 2)
                        {
                            nValNo = HUtil32.Str_ToInt(sText[1].ToString(), -1);
                            if ((nValNo >= 0) && (nValNo < 10))
                            {
                                result = nValNo + 1700;
                            }
                        }
                        break;
                }
            }
            return result;
        }

        public static string NormalizeShopName(string shopName)
        {
            return (shopName ?? string.Empty).Trim();
        }

        public static bool IsValidShopName(string shopName)
        {
            var normalizedShopName = NormalizeShopName(shopName);
            if (normalizedShopName.Length == 0 || normalizedShopName.Length > 30)
            {
                return false;
            }

            for (var i = 0; i < normalizedShopName.Length; i++)
            {
                if (char.IsControl(normalizedShopName[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsShopNameInUse(string shopName)
        {
            var normalizedShopName = NormalizeShopName(shopName);
            if (normalizedShopName.Length == 0 || UserEngine == null)
            {
                return false;
            }

            foreach (var playObject in UserEngine.PlayObjects)
            {
                if (playObject?.bo_YBDEAL == true
                    && string.Equals(
                        NormalizeShopName(playObject.m_sMyShopName),
                        normalizedShopName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryParseVariableIndex(string text, out int value)
        {
            value = -1;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            for (var i = 0; i < text.Length; i++)
            {
                if (!char.IsDigit(text[i]))
                {
                    return false;
                }
            }
            return int.TryParse(text, out value);
        }

        public const int PlayerTValNoBase = 8500;
        public const int PlayerTValCount = 600;
        public const int PlayerUValNoBase = 9100;
        public const int PlayerUValCount = 600;
        public const int PlayerJValNoBase = 9700;
        public const int PlayerJValCount = 500;
        public const int PlayerZValNoBase = 10200;
        public const int PlayerZValCount = 500;

        public static bool IsHighGlobalGValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, 800, 1199)
                || HUtil32.RangeInDefined(valNo, 3400, 3899);
        }

        public static int GetHighGlobalGValIndex(int valNo)
        {
            if (HUtil32.RangeInDefined(valNo, 800, 1199))
            {
                return valNo - 700;
            }
            if (HUtil32.RangeInDefined(valNo, 3400, 3899))
            {
                return valNo - 2900;
            }
            return -1;
        }

        public static bool TryGetGlobalGValIndex(int valNo, out int index)
        {
            if (HUtil32.RangeInDefined(valNo, 100, 199))
            {
                index = valNo - 100;
                return true;
            }

            index = GetHighGlobalGValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerPValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, 0, 99)
                || HUtil32.RangeInDefined(valNo, 6700, 7599);
        }

        public static int GetPlayerPValIndex(int valNo)
        {
            if (HUtil32.RangeInDefined(valNo, 0, 99))
            {
                return valNo;
            }
            if (HUtil32.RangeInDefined(valNo, 6700, 7599))
            {
                return valNo - 6600;
            }
            return -1;
        }

        public static bool TryGetPlayerPValIndex(int valNo, out int index)
        {
            index = GetPlayerPValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerDValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, 200, 299)
                || HUtil32.RangeInDefined(valNo, 2500, 3399);
        }

        public static int GetPlayerDValIndex(int valNo)
        {
            if (HUtil32.RangeInDefined(valNo, 200, 299))
            {
                return valNo - 200;
            }
            if (HUtil32.RangeInDefined(valNo, 2500, 3399))
            {
                return valNo - 2400;
            }
            return -1;
        }

        public static bool TryGetPlayerDValIndex(int valNo, out int index)
        {
            index = GetPlayerDValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerMValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, 300, 399)
                || HUtil32.RangeInDefined(valNo, 4900, 5799);
        }

        public static int GetPlayerMValIndex(int valNo)
        {
            if (HUtil32.RangeInDefined(valNo, 300, 399))
            {
                return valNo - 300;
            }
            if (HUtil32.RangeInDefined(valNo, 4900, 5799))
            {
                return valNo - 4800;
            }
            return -1;
        }

        public static bool TryGetPlayerMValIndex(int valNo, out int index)
        {
            index = GetPlayerMValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerNValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, 500, 599)
                || HUtil32.RangeInDefined(valNo, 5800, 6699);
        }

        public static int GetPlayerNValIndex(int valNo)
        {
            if (HUtil32.RangeInDefined(valNo, 500, 599))
            {
                return valNo - 500;
            }
            if (HUtil32.RangeInDefined(valNo, 5800, 6699))
            {
                return valNo - 5700;
            }
            return -1;
        }

        public static bool TryGetPlayerNValIndex(int valNo, out int index)
        {
            index = GetPlayerNValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerSValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, 600, 699)
                || HUtil32.RangeInDefined(valNo, 7600, 8499);
        }

        public static int GetPlayerSValIndex(int valNo)
        {
            if (HUtil32.RangeInDefined(valNo, 600, 699))
            {
                return valNo - 600;
            }
            if (HUtil32.RangeInDefined(valNo, 7600, 8499))
            {
                return valNo - 7500;
            }
            return -1;
        }

        public static bool TryGetPlayerSValIndex(int valNo, out int index)
        {
            index = GetPlayerSValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerTValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, PlayerTValNoBase, PlayerTValNoBase + PlayerTValCount - 1);
        }

        public static int GetPlayerTValIndex(int valNo)
        {
            if (IsPlayerTValNo(valNo))
            {
                return valNo - PlayerTValNoBase;
            }
            return -1;
        }

        public static bool TryGetPlayerTValIndex(int valNo, out int index)
        {
            index = GetPlayerTValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerUValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, PlayerUValNoBase, PlayerUValNoBase + PlayerUValCount - 1);
        }

        public static int GetPlayerUValIndex(int valNo)
        {
            if (IsPlayerUValNo(valNo))
            {
                return valNo - PlayerUValNoBase;
            }
            return -1;
        }

        public static bool TryGetPlayerUValIndex(int valNo, out int index)
        {
            index = GetPlayerUValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerJValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, PlayerJValNoBase, PlayerJValNoBase + PlayerJValCount - 1);
        }

        public static int GetPlayerJValIndex(int valNo)
        {
            if (IsPlayerJValNo(valNo))
            {
                return valNo - PlayerJValNoBase;
            }
            return -1;
        }

        public static bool TryGetPlayerJValIndex(int valNo, out int index)
        {
            index = GetPlayerJValIndex(valNo);
            return index >= 0;
        }

        public static bool IsPlayerZValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, PlayerZValNoBase, PlayerZValNoBase + PlayerZValCount - 1);
        }

        public static int GetPlayerZValIndex(int valNo)
        {
            if (IsPlayerZValNo(valNo))
            {
                return valNo - PlayerZValNoBase;
            }
            return -1;
        }

        public static bool TryGetPlayerZValIndex(int valNo, out int index)
        {
            index = GetPlayerZValIndex(valNo);
            return index >= 0;
        }

        public static bool IsGlobalIValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, 400, 499)
                || HUtil32.RangeInDefined(valNo, 4000, 4899);
        }

        public static int GetGlobalIValIndex(int valNo)
        {
            if (HUtil32.RangeInDefined(valNo, 400, 499))
            {
                return valNo - 400;
            }
            if (HUtil32.RangeInDefined(valNo, 4000, 4899))
            {
                return valNo - 3900;
            }
            return -1;
        }

        public static bool TryGetGlobalIValIndex(int valNo, out int index)
        {
            index = GetGlobalIValIndex(valNo);
            return index >= 0;
        }

        public static bool IsHighGlobalAValNo(int valNo)
        {
            return HUtil32.RangeInDefined(valNo, 1200, 1599)
                || HUtil32.RangeInDefined(valNo, 2000, 2499);
        }

        public static int GetHighGlobalAValIndex(int valNo)
        {
            if (HUtil32.RangeInDefined(valNo, 1200, 1599))
            {
                return valNo - 1100;
            }
            if (HUtil32.RangeInDefined(valNo, 2000, 2499))
            {
                return valNo - 1500;
            }
            return -1;
        }

        public static bool TryGetGlobalAValIndex(int valNo, out int index)
        {
            if (HUtil32.RangeInDefined(valNo, 700, 799))
            {
                index = valNo - 700;
                return true;
            }

            index = GetHighGlobalAValIndex(valNo);
            return index >= 0;
        }

        public static bool IsAccessory(int nIndex)
        {
            var Item = UserEngine.GetStdItem(nIndex);
            return HotPathValueSets.IsAccessoryMode(Item.StdMode);
        }

        public static IList<TMakeItem> GetMakeItemInfo(string sItemName)
        {
            if (g_MakeItemList.TryGetValue(sItemName, out var itemList))
            {
                return itemList;
            }

            foreach (var item in g_MakeItemList)
            {
                if (string.Equals(item.Key, sItemName, StringComparison.OrdinalIgnoreCase))
                {
                    return item.Value;
                }
            }

            return null;
        }

        public static string GetStartPointInfo(int nIndex, ref short nX, ref short nY)
        {
            var result = string.Empty;
            nX = 0;
            nY = 0;
            if (nIndex >= 0 && nIndex < StartPointList.Count)
            {
                var StartPoint = StartPointList[nIndex];
                if (StartPoint != null)
                {
                    nX = StartPoint.m_nCurrX;
                    nY = StartPoint.m_nCurrY;
                    result = StartPoint.m_sMapName;
                }
            }
            return result;
        }

        public static void AddGameDataLog(string sMsg)
        {
            EnqueueBestEffortAuditRecord("GameData", LogStringList, sMsg);
        }

        public static void AddLogonCostLog(string sMsg)
        {
            EnqueueBestEffortAuditRecord("LogonCost", LogonCostLogList, sMsg);
        }

        private static void EnqueueBestEffortAuditRecord(string streamKey, List<string> target, string message)
        {
            TFrontEngine frontEngine = FrontEngine;
            if (frontEngine == null)
            {
                AppendBoundedAuditRecord(target, message);
                return;
            }

            if (frontEngine.TryEnqueueAuditWrite(
                    streamKey,
                    "RetainAuditRecord",
                    () =>
                    {
                        AppendBoundedAuditRecord(target, message);
                        return true;
                    },
                    out string rejectionReason))
            {
                return;
            }

            long rejected = System.Threading.Interlocked.Increment(ref _auditWriteRejected);
            if ((rejected & AuditRejectLogSampleMask) == 1)
            {
                ErrorMessage($"[AUDIT-BACKPRESSURE] stream={streamKey} rejected={rejected} reason={rejectionReason}");
            }
        }

        private static void AppendBoundedAuditRecord(List<string> target, string message)
        {
            if (target == null)
            {
                return;
            }

            HUtil32.EnterCriticalSection(LogMsgCriticalSection);
            try
            {
                if (target.Count >= LegacyAuditRetentionCapacity)
                {
                    int removeCount = Math.Min(1024, target.Count - LegacyAuditRetentionCapacity + 1);
                    target.RemoveRange(0, removeCount);
                }
                target.Add(message ?? string.Empty);
            }
            finally
            {
                HUtil32.LeaveCriticalSection(LogMsgCriticalSection);
            }
        }

        internal static long AuditWriteRejectedForValidation => System.Threading.Interlocked.Read(ref _auditWriteRejected);

        public static void TrimStringList(StringList sList)
        {
            int n8;
            string sC;
            n8 = 0;
            while (true)
            {
                if (sList.Count <= n8)
                {
                    break;
                }
                sC = sList[n8].Trim();
                if (sC == "")
                {
                    sList.RemoveAt(n8);
                    continue;
                }
                n8++;
            }
        }

        private static bool LoadSimpleNameList(string logicalKey, string fileName, IList<string> targetList)
        {
            if (targetList == null)
            {
                return false;
            }

            targetList.Clear();
            if (TryLoadCSharpNameList(logicalKey, targetList))
            {
                return true;
            }

            if (!File.Exists(fileName))
            {
                return false;
            }

            if (!ScriptModePolicy.CanRunTxtScript(logicalKey))
            {
                TxtUsageTracker.RecordBlockedReadKey(logicalKey, "M2Share.LoadSimpleNameList");
                MainOutMessage("[Scripts] 当前模式为仅 C#，跳过名单 txt: " + logicalKey);
                return false;
            }

            TxtUsageTracker.RecordReadKey(logicalKey, "M2Share.LoadSimpleNameList");
            using var loadList = new StringList();
            loadList.LoadFromFile(fileName);
            for (var i = 0; i < loadList.Count; i++)
            {
                var text = (loadList[i] ?? string.Empty).Trim();
                if (text.Length == 0 || text.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                targetList.Add(text);
            }

            return true;
        }

        private static bool TryLoadCSharpNameList(string logicalKey, IList<string> targetList)
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var registry = CSharpScriptManager?.CurrentRegistry;
            if (registry == null || registry.NameLists.Count <= 0 || targetList == null)
            {
                return false;
            }

            var provider = new CSharpNameListProvider(registry.NameLists.Definitions);
            var definition = provider.GetByKey(logicalKey);
            if (definition == null)
            {
                return false;
            }

            foreach (var value in definition.Values)
            {
                var text = (value ?? string.Empty).Trim();
                if (text.Length > 0)
                {
                    targetList.Add(text);
                }
            }

            MainOutMessage("[CSharpScripts] 已从 C# NameList 加载 " + logicalKey + ": " + targetList.Count);
            return true;
        }

        private static bool LoadDisabledChars(string logicalKey, string fileName, IList<string> targetList)
        {
            if (targetList == null)
            {
                return false;
            }

            targetList.Clear();
            if (TryLoadCSharpDisabledChars(targetList))
            {
                return true;
            }

            if (!File.Exists(fileName))
            {
                return false;
            }

            if (!ScriptModePolicy.CanRunTxtScript(logicalKey))
            {
                TxtUsageTracker.RecordBlockedReadKey(logicalKey, "M2Share.LoadDisabledChars");
                MainOutMessage("[Scripts] 当前模式为仅 C#，跳过禁登角色 txt: " + logicalKey);
                return false;
            }

            TxtUsageTracker.RecordReadKey(logicalKey, "M2Share.LoadDisabledChars");
            using var loadList = new StringList();
            loadList.LoadFromFile(fileName);
            for (var i = 0; i < loadList.Count; i++)
            {
                var text = (loadList[i] ?? string.Empty).Trim();
                if (text.Length == 0 || text.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                targetList.Add(text);
            }

            return true;
        }

        private static bool TryLoadCSharpDisabledChars(IList<string> targetList)
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var definition = CSharpScriptManager?.CurrentRegistry?.RootConfigs?.DisabledChars;
            if (definition == null || targetList == null)
            {
                return false;
            }

            foreach (var value in definition.Values)
            {
                var text = (value ?? string.Empty).Trim();
                if (text.Length > 0 && !text.StartsWith(";", StringComparison.Ordinal))
                {
                    targetList.Add(text);
                }
            }

            MainOutMessage("[CSharpScripts] 已从 C# RootConfig.DisabledChars 加载禁登角色: " + targetList.Count);
            return true;
        }

        private static bool ContainsNameListValue(IList<string> list, string value)
        {
            if (list == null || string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var text = value.Trim();
            for (var i = 0; i < list.Count; i++)
            {
                if (string.Equals((list[i] ?? string.Empty).Trim(), text, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool SaveRuntimeNameList(string logicalKey, IList<string> sourceList)
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                MainOutMessage("[Scripts] 当前模式为仅 txt，跳过 C# 运行期名单保存: " + logicalKey);
                return false;
            }

            if (!LogicKey.TryNormalize(logicalKey, out var normalizedKey))
            {
                return false;
            }

            var registry = CSharpScriptManager?.CurrentRegistry;
            if (registry == null)
            {
                MainOutMessage("[CSharpScripts] 运行期名单保存失败，C# ScriptManager 未初始化: " + logicalKey);
                return false;
            }

            if (registry.NameLists.TryGet(normalizedKey, out var definition))
            {
                definition.Clear();
            }
            else
            {
                definition = new NameListDefinition(normalizedKey);
                registry.NameLists.Register(definition);
            }

            foreach (var value in sourceList ?? Array.Empty<string>())
            {
                var text = (value ?? string.Empty).Trim();
                if (text.Length > 0)
                {
                    definition.Add(text);
                }
            }

            registry.MarkRuntimeNameListState(definition.Key);
            CSharpScriptManager.SaveRuntimeState();
            MainOutMessage("[CSharpScripts] 已保存运行期 C# NameList: " + definition.Key + ", count=" + definition.Values.Count);
            return true;
        }

        private static bool SaveNameList(string logicalKey, string fileName, IList<string> sourceList)
        {
            if (ScriptModePolicy.ShouldRunCSharp())
            {
                return SaveRuntimeNameList(logicalKey, sourceList);
            }

            return SaveTxtNameList(fileName, sourceList);
        }

        private static bool SaveTxtNameList(string fileName, IList<string> sourceList)
        {
            try
            {
                var path = ResolveEnvirFile(fileName);
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using var saveList = new StringList();
                foreach (var value in sourceList ?? Array.Empty<string>())
                {
                    var text = (value ?? string.Empty).Trim();
                    if (text.Length > 0)
                    {
                        saveList.Add(text);
                    }
                }

                saveList.SaveToFile(path);
                MainOutMessage("[Scripts] 已保存 txt 名单: " + fileName + ", count=" + saveList.Count);
                return true;
            }
            catch (Exception ex)
            {
                MainOutMessage("[Scripts] 保存 txt 名单失败: " + fileName + " " + ex.Message);
                return false;
            }
        }

        private static bool SaveUtf8Lines(string fileName, IList<string> lines)
        {
            try
            {
                var path = ResolveEnvirFile(fileName);
                var directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllLines(path, lines ?? Array.Empty<string>(), Encoding.UTF8);
                MainOutMessage("[Scripts] 已保存 UTF-8 txt: " + fileName + ", count=" + (lines?.Count ?? 0));
                return true;
            }
            catch (Exception ex)
            {
                MainOutMessage("[Scripts] 保存 UTF-8 txt 失败: " + fileName + " " + ex.Message);
                return false;
            }
        }

        public static bool CanMakeItem(string sItemName)
        {
            if (ContainsNameListValue(g_DisableMakeItemList, sItemName))
            {
                return false;
            }

            return ContainsNameListValue(g_EnableMakeItemList, sItemName);
        }

        public static bool CanMoveMap(string sMapName)
        {
            return !ContainsNameListValue(g_DisableMoveMapList, sMapName);
        }

        public static bool CanSellItem(string sItemName)
        {
            return !ContainsNameListValue(g_DisableSellOffList, sItemName);
        }

        public static bool LoadItemBindIPaddr()
        {
            g_ItemBindIPaddr ??= new List<TItemBind>();
            return LoadItemBindList("NameLists/ItemBindIPaddr", "ItemBindIPaddr.txt", g_ItemBindIPaddr);
        }

        public static bool SaveItemBindIPaddr()
        {
            g_ItemBindIPaddr ??= new List<TItemBind>();
            return SaveItemBindList("NameLists/ItemBindIPaddr", "ItemBindIPaddr.txt", g_ItemBindIPaddr);
        }

        public static bool LoadItemBindAccount()
        {
            g_ItemBindAccount ??= new List<TItemBind>();
            return LoadItemBindList("NameLists/ItemBindAccount", "ItemBindAccount.txt", g_ItemBindAccount);
        }

        public static bool SaveItemBindAccount()
        {
            g_ItemBindAccount ??= new List<TItemBind>();
            return SaveItemBindList("NameLists/ItemBindAccount", "ItemBindAccount.txt", g_ItemBindAccount);
        }

        public static bool LoadItemBindCharName()
        {
            g_ItemBindCharName ??= new List<TItemBind>();
            return LoadItemBindList("NameLists/ItemBindChrName", "ItemBindChrName.txt", g_ItemBindCharName);
        }

        public static bool SaveItemBindCharName()
        {
            g_ItemBindCharName ??= new List<TItemBind>();
            return SaveItemBindList("NameLists/ItemBindChrName", "ItemBindChrName.txt", g_ItemBindCharName);
        }

        public static bool LoadItemStateList()
        {
            g_ItemStateList ??= new List<TItemState>();
            g_ItemStateList.Clear();

            try
            {
                var path = ResolveEnvirFile("ItemStateList.txt");
                if (!File.Exists(path))
                {
                    SaveUtf8Lines("ItemStateList.txt", Array.Empty<string>());
                    return false;
                }

                if (!ScriptModePolicy.CanRunTxtScript("ItemStateList.txt"))
                {
                    TxtUsageTracker.RecordBlockedReadKey("ItemStateList.txt", "M2Share.LoadItemStateList");
                    MainOutMessage("[Scripts] 当前模式为仅 C#，跳过物品状态 txt: ItemStateList.txt");
                    return false;
                }

                TxtUsageTracker.RecordReadKey("ItemStateList.txt", "M2Share.LoadItemStateList");
                foreach (var line in File.ReadLines(path, Encoding.UTF8))
                {
                    if (TryParseItemStateLine(line, out var itemState))
                    {
                        g_ItemStateList.Add(itemState);
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                MainOutMessage("[ItemState] 加载物品状态文件失败: ItemStateList.txt " + ex.Message);
                return false;
            }
        }

        public static bool SaveItemStateList()
        {
            g_ItemStateList ??= new List<TItemState>();
            var lines = new List<string>();
            HUtil32.EnterCriticalSection(g_ItemStateList);
            try
            {
                foreach (var itemState in g_ItemStateList)
                {
                    if (itemState.nItemIdx <= 0 || itemState.nMakeIdex <= 0 || itemState.nState < 0)
                    {
                        continue;
                    }

                    lines.Add(itemState.nItemIdx + "\t" + itemState.nMakeIdex + "\t" + itemState.nState);
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(g_ItemStateList);
            }

            return SaveUtf8Lines("ItemStateList.txt", lines);
        }

        public const int ItemStateDenyDrop = 1 << 0;
        public const int ItemStateDenyDeal = 1 << 1;
        public const int ItemStateDenyStorage = 1 << 2;
        public const int ItemStateDenyRepair = 1 << 3;
        public const int ItemStateDenySell = 1 << 4;
        public const int ItemStateDenyDieDrop = 1 << 5;
        public const int ItemStateDropDisappear = 1 << 6;
        public const int ItemStateMustDieDrop = 1 << 7;

        public static bool TryGetItemStateFlag(int stateType, out int stateFlag)
        {
            stateFlag = 0;
            if (stateType < 0 || stateType > 7)
            {
                return false;
            }

            stateFlag = 1 << stateType;
            return true;
        }

        public static int GetItemState(TUserItem userItem)
        {
            if (g_ItemStateList == null || userItem == null || userItem.wIndex <= 0 || userItem.MakeIndex <= 0)
            {
                return 0;
            }

            HUtil32.EnterCriticalSection(g_ItemStateList);
            try
            {
                for (var i = 0; i < g_ItemStateList.Count; i++)
                {
                    var itemState = g_ItemStateList[i];
                    if (itemState.nItemIdx == userItem.wIndex && itemState.nMakeIdex == userItem.MakeIndex)
                    {
                        return itemState.nState;
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(g_ItemStateList);
            }

            return 0;
        }

        public static bool HasItemState(TUserItem userItem, int stateFlag)
        {
            return stateFlag > 0 && (GetItemState(userItem) & stateFlag) != 0;
        }

        public static bool HasItemStateType(TUserItem userItem, int stateType)
        {
            return TryGetItemStateFlag(stateType, out var stateFlag) && HasItemState(userItem, stateFlag);
        }

        public static void SetItemState(TUserItem userItem, int stateMask)
        {
            g_ItemStateList ??= new List<TItemState>();
            if (userItem == null || userItem.wIndex <= 0 || userItem.MakeIndex <= 0)
            {
                return;
            }

            HUtil32.EnterCriticalSection(g_ItemStateList);
            try
            {
                for (var i = g_ItemStateList.Count - 1; i >= 0; i--)
                {
                    var itemState = g_ItemStateList[i];
                    if (itemState.nItemIdx != userItem.wIndex || itemState.nMakeIdex != userItem.MakeIndex)
                    {
                        continue;
                    }

                    if (stateMask <= 0)
                    {
                        g_ItemStateList.RemoveAt(i);
                    }
                    else
                    {
                        itemState.nState = stateMask;
                        g_ItemStateList[i] = itemState;
                    }
                    return;
                }

                if (stateMask > 0)
                {
                    g_ItemStateList.Insert(0, new TItemState
                    {
                        nItemIdx = userItem.wIndex,
                        nMakeIdex = userItem.MakeIndex,
                        nState = stateMask
                    });
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(g_ItemStateList);
            }
        }

        private static bool LoadItemBindList(string logicalKey, string fileName, IList<TItemBind> target)
        {
            if (target == null)
            {
                return false;
            }

            target.Clear();
            if (TryLoadCSharpItemBindList(logicalKey, target))
            {
                return true;
            }

            try
            {
                var path = ResolveEnvirFile(fileName);
                if (!File.Exists(path))
                {
                    return false;
                }

                if (!ScriptModePolicy.CanRunTxtScript(logicalKey))
                {
                    TxtUsageTracker.RecordBlockedReadKey(logicalKey, "M2Share.LoadItemBindList");
                    MainOutMessage("[Scripts] 当前模式为仅 C#，跳过物品绑定名单 txt: " + logicalKey);
                    return false;
                }

                TxtUsageTracker.RecordReadKey(logicalKey, "M2Share.LoadItemBindList");
                foreach (var line in File.ReadLines(path, Encoding.UTF8))
                {
                    if (TryParseItemBindLine(line, out var itemBind))
                    {
                        target.Add(itemBind);
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                MainOutMessage("[ItemBind] 加载绑定文件失败: " + fileName + " " + ex.Message);
                return false;
            }
        }

        private static bool TryLoadCSharpItemBindList(string logicalKey, IList<TItemBind> target)
        {
            var lines = new List<string>();
            if (!TryLoadCSharpNameList(logicalKey, lines))
            {
                return false;
            }

            target.Clear();
            foreach (var line in lines)
            {
                if (TryParseItemBindLine(line, out var itemBind))
                {
                    target.Add(itemBind);
                }
            }

            MainOutMessage("[CSharpScripts] 已从 C# NameList 加载物品绑定名单 " + logicalKey + ": " + target.Count);
            return true;
        }

        private static bool SaveItemBindList(string logicalKey, string fileName, IList<TItemBind> source)
        {
            var lines = new List<string>();
            if (source != null)
            {
                foreach (var itemBind in source)
                {
                    if (itemBind.nItemIdx <= 0 || itemBind.nMakeIdex <= 0 || string.IsNullOrWhiteSpace(itemBind.sBindName))
                    {
                        continue;
                    }

                    lines.Add(itemBind.nItemIdx + "\t" + itemBind.nMakeIdex + "\t" + itemBind.sBindName.Trim());
                }
            }

            if (ScriptModePolicy.ShouldRunCSharp())
            {
                return SaveRuntimeNameList(logicalKey, lines);
            }

            return SaveUtf8Lines(fileName, lines);
        }

        private static bool TryParseItemBindLine(string line, out TItemBind itemBind)
        {
            itemBind = default;
            var trimmed = line?.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith(";") || trimmed.StartsWith("#"))
            {
                return false;
            }

            var parts = trimmed.Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3
                || !int.TryParse(parts[0], out var itemIndex)
                || !int.TryParse(parts[1], out var makeIndex)
                || itemIndex <= 0
                || makeIndex <= 0)
            {
                return false;
            }

            itemBind = new TItemBind
            {
                nItemIdx = itemIndex,
                nMakeIdex = makeIndex,
                sBindName = parts[2]
            };
            return true;
        }

        private static bool TryParseItemStateLine(string line, out TItemState itemState)
        {
            itemState = default;
            var trimmed = line?.Trim();
            if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith(";") || trimmed.StartsWith("#"))
            {
                return false;
            }

            var parts = trimmed.Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3
                || !int.TryParse(parts[0], out var itemIndex)
                || !int.TryParse(parts[1], out var makeIndex)
                || !int.TryParse(parts[2], out var state)
                || itemIndex <= 0
                || makeIndex <= 0
                || state < 0)
            {
                return false;
            }

            itemState = new TItemState
            {
                nItemIdx = itemIndex,
                nMakeIdex = makeIndex,
                nState = state
            };
            return true;
        }

        private static string ResolveEnvirFile(string fileName)
        {
            var basePath = string.IsNullOrWhiteSpace(sConfigPath) ? AppContext.BaseDirectory : sConfigPath;
            var envirDir = g_Config?.sEnvirDir ?? ".\\Envir\\";
            return Path.GetFullPath(Path.Combine(basePath, envirDir, fileName));
        }

        public static bool LoadDisableMakeItem()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DisableMakeItem.txt");
            return LoadSimpleNameList("NameLists/DisableMakeItem", sFileName, g_DisableMakeItemList);
        }

        public static bool SaveDisableMakeItem()
        {
            return SaveNameList("NameLists/DisableMakeItem", "DisableMakeItem.txt", g_DisableMakeItemList);
        }

        public static bool LoadUnMasterList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "UnMaster.txt");
            return LoadSimpleNameList("NameLists/UnMasterList", sFileName, g_UnMasterList);
        }

        public static bool SaveUnMasterList()
        {
            return SaveNameList("NameLists/UnMasterList", "UnMaster.txt", g_UnMasterList);
        }

        public static bool LoadUnForceMasterList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "UnForceMaster.txt");
            return LoadSimpleNameList("NameLists/UnForceMasterList", sFileName, g_UnForceMasterList);
        }

        public static bool SaveUnForceMasterList()
        {
            return SaveNameList("NameLists/UnForceMasterList", "UnForceMaster.txt", g_UnForceMasterList);
        }

        public static bool LoadEnableMakeItem()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "EnableMakeItem.txt");
            return LoadSimpleNameList("NameLists/EnableMakeItem", sFileName, g_EnableMakeItemList);
        }

        public static bool SaveEnableMakeItem()
        {
            return SaveNameList("NameLists/EnableMakeItem", "EnableMakeItem.txt", g_EnableMakeItemList);
        }

        public static bool LoadDisableMoveMap()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DisableMoveMap.txt");
            return LoadSimpleNameList("NameLists/DisableMoveMap", sFileName, g_DisableMoveMapList);
        }

        public static bool SaveDisableMoveMap()
        {
            return SaveNameList("NameLists/DisableMoveMap", "DisableMoveMap.txt", g_DisableMoveMapList);
        }

        public static bool LoadAllowSellOffItem()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DisableSellOffItem.txt");
            return LoadSimpleNameList("NameLists/DisableSellOffItem", sFileName, g_DisableSellOffList);
        }

        public static bool SaveAllowSellOffItem()
        {
            return SaveNameList("NameLists/DisableSellOffItem", "DisableSellOffItem.txt", g_DisableSellOffList);
        }

        public static bool SaveChatLog()
        {
            //if (File.Exists(sFileName))
            //{
            //    LoadList.LoadFromFile(sFileName);
            //    g_ChatLoggingList.Add(LoadList);
            //    //LoadList.Free;
            //}
            //else
            //{
            //    g_ChatLoggingList.__Lock();
            //}
            //try {
            //    g_ChatLoggingList.SaveToFile(sFileName);
            //} finally {
            //    g_ChatLoggingList.UnLock();
            //}
            return true;
        }

        public static int GetUseItemIdx(string sName)
        {
            int result = -1;
            if (string.Compare(sName, U_DRESSNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 0;
            }
            else if (string.Compare(sName, U_WEAPONNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 1;
            }
            else if (string.Compare(sName, U_RIGHTHANDNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 2;
            }
            else if (string.Compare(sName, U_NECKLACENAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 3;
            }
            else if (string.Compare(sName, U_HELMETNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 4;
            }
            else if (string.Compare(sName, U_ARMRINGLNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 5;
            }
            else if (string.Compare(sName, U_ARMRINGRNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 6;
            }
            else if (string.Compare(sName, U_RINGLNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 7;
            }
            else if (string.Compare(sName, U_RINGRNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 8;
            }
            else if (string.Compare(sName, U_BUJUKNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 9;
            }
            else if (string.Compare(sName, U_BELTNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 10;
            }
            else if (string.Compare(sName, U_BOOTSNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 11;
            }
            else if (string.Compare(sName, U_CHARMNAME, StringComparison.OrdinalIgnoreCase) == 0)
            {
                result = 12;
            }
            return result;
        }

        public static string GetUseItemName(int nIndex)
        {
            var result = string.Empty;
            switch (nIndex)
            {
                case 0:
                    result = U_DRESSNAME;
                    break;
                case 1:
                    result = U_WEAPONNAME;
                    break;
                case 2:
                    result = U_RIGHTHANDNAME;
                    break;
                case 3:
                    result = U_NECKLACENAME;
                    break;
                case 4:
                    result = U_HELMETNAME;
                    break;
                case 5:
                    result = U_ARMRINGLNAME;
                    break;
                case 6:
                    result = U_ARMRINGRNAME;
                    break;
                case 7:
                    result = U_RINGLNAME;
                    break;
                case 8:
                    result = U_RINGRNAME;
                    break;
                case 9:
                    result = U_BUJUKNAME;
                    break;
                case 10:
                    result = U_BELTNAME;
                    break;
                case 11:
                    result = U_BOOTSNAME;
                    break;
                case 12:
                    result = U_CHARMNAME;
                    break;
            }
            return result;
        }

        public static bool LoadDisableSendMsgList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DisableSendMsgList.txt");
            return LoadSimpleNameList("NameLists/DisableSendMsgList", sFileName, g_DisableSendMsgList);
        }

        public static bool LoadMonDropLimitList()
        {
            var fileName = ResolveMonDropLimitListFile();
            EnsureMonDropLimitDictionary();
            EnsureMonDropLimitLoadWarnings();
            g_MonDropLimitLIst.Clear();
            g_MonDropLimitLoadWarnings.Clear();

            try
            {
                var directory = Path.GetDirectoryName(fileName);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                if (!File.Exists(fileName))
                {
                    File.WriteAllText(fileName, string.Empty, ConfigTextEncoding.Utf8WithoutBom.Encoding);
                    return true;
                }

                var encoding = ConfigTextEncoding.DetectFile(fileName);
                using var reader = ConfigTextEncoding.OpenReader(fileName, encoding);
                string lineText;
                var lineNumber = 0;
                while ((lineText = reader.ReadLine()) != null)
                {
                    lineNumber++;
                    if (!TryParseMonDropLimitLine(lineText, lineNumber, out var itemName, out var itemCount, out var warning))
                    {
                        AddMonDropLimitLoadWarning(warning);
                        continue;
                    }

                    g_MonDropLimitLIst[itemName] = new TMonDrop
                    {
                        sItemName = itemName,
                        nDropCount = 0,
                        nNoDropCount = 0,
                        nCountLimit = itemCount
                    };
                }

                return true;
            }
            catch (Exception ex)
            {
                MainOutMessage("加载 MonDropLimitList.txt 失败: " + ex.Message);
                return false;
            }
        }

        public static bool SaveMonDropLimitList()
        {
            var fileName = ResolveMonDropLimitListFile();
            EnsureMonDropLimitDictionary();

            try
            {
                var directory = Path.GetDirectoryName(fileName);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var encoding = File.Exists(fileName) && new FileInfo(fileName).Length > 0
                    ? ConfigTextEncoding.DetectFile(fileName)
                    : ConfigTextEncoding.Utf8WithoutBom;
                using var writer = new StreamWriter(
                    File.Open(fileName, FileMode.Create, FileAccess.Write, FileShare.ReadWrite),
                    encoding.Encoding);

                foreach (var pair in g_MonDropLimitLIst.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
                {
                    var monDrop = pair.Value;
                    if (monDrop == null || monDrop.nCountLimit < 0)
                    {
                        continue;
                    }

                    var itemName = string.IsNullOrWhiteSpace(monDrop.sItemName) ? pair.Key : monDrop.sItemName.Trim();
                    if (string.IsNullOrWhiteSpace(itemName))
                    {
                        continue;
                    }

                    writer.Write(itemName);
                    writer.Write('\t');
                    writer.Write(monDrop.nCountLimit);
                    writer.WriteLine();
                }

                return true;
            }
            catch (Exception ex)
            {
                MainOutMessage("保存 MonDropLimitList.txt 失败: " + ex.Message);
                return false;
            }
        }

        public static bool CanDropMonDropLimitItem(string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return true;
            }

            EnsureMonDropLimitDictionary();
            if (!g_MonDropLimitLIst.TryGetValue(itemName.Trim(), out var monDrop) || monDrop == null)
            {
                return true;
            }

            if (monDrop.nDropCount < monDrop.nCountLimit)
            {
                return true;
            }

            monDrop.nNoDropCount++;
            g_MonDropLimitLIst[itemName.Trim()] = monDrop;
            return false;
        }

        public static void RecordMonDropLimitDrop(string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return;
            }

            EnsureMonDropLimitDictionary();
            if (!g_MonDropLimitLIst.TryGetValue(itemName.Trim(), out var monDrop) || monDrop == null)
            {
                return;
            }

            if (monDrop.nDropCount < int.MaxValue)
            {
                monDrop.nDropCount++;
            }

            g_MonDropLimitLIst[itemName.Trim()] = monDrop;
        }

        private static string ResolveMonDropLimitListFile()
        {
            var basePath = string.IsNullOrWhiteSpace(sConfigPath) ? AppContext.BaseDirectory : sConfigPath;
            var envirDir = g_Config?.sEnvirDir ?? ".\\Envir\\";
            return Path.GetFullPath(Path.Combine(basePath, envirDir, "MonDropLimitList.txt"));
        }

        private static void EnsureMonDropLimitDictionary()
        {
            if (g_MonDropLimitLIst == null)
            {
                g_MonDropLimitLIst = new Dictionary<string, TMonDrop>(StringComparer.OrdinalIgnoreCase);
                return;
            }

            if (!ReferenceEquals(g_MonDropLimitLIst.Comparer, StringComparer.OrdinalIgnoreCase))
            {
                g_MonDropLimitLIst = new Dictionary<string, TMonDrop>(g_MonDropLimitLIst, StringComparer.OrdinalIgnoreCase);
            }
        }

        private static void EnsureMonDropLimitLoadWarnings()
        {
            g_MonDropLimitLoadWarnings ??= new List<string>();
        }

        private static void AddMonDropLimitLoadWarning(string warning)
        {
            if (string.IsNullOrWhiteSpace(warning))
            {
                return;
            }

            EnsureMonDropLimitLoadWarnings();
            g_MonDropLimitLoadWarnings.Add(warning);
            MainOutMessage("[MonDropLimitList] WARN " + warning);
        }

        private static bool TryParseMonDropLimitLine(
            string lineText,
            int lineNumber,
            out string itemName,
            out int itemCount,
            out string warning)
        {
            itemName = string.Empty;
            itemCount = 0;
            warning = string.Empty;

            var trimmed = (lineText ?? string.Empty).Trim();
            if (trimmed.Length == 0
                || trimmed.StartsWith(";", StringComparison.Ordinal)
                || trimmed.StartsWith("#", StringComparison.Ordinal)
                || trimmed.StartsWith("//", StringComparison.Ordinal))
            {
                return false;
            }

            var parts = trimmed.Split(new[] { ' ', '/', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2)
            {
                warning = "第 " + lineNumber + " 行字段不足，已跳过。内容=" + TrimMonDropLimitDiagnosticLine(trimmed);
                return false;
            }

            itemName = parts[0].Trim();
            if (itemName.Length == 0)
            {
                warning = "第 " + lineNumber + " 行物品名为空，已跳过。内容=" + TrimMonDropLimitDiagnosticLine(trimmed);
                return false;
            }

            if (!int.TryParse(parts[1].Trim(), out itemCount) || itemCount < 0)
            {
                warning = "第 " + lineNumber + " 行限制数量非法，已跳过。内容=" + TrimMonDropLimitDiagnosticLine(trimmed);
                return false;
            }

            return true;
        }

        private static string TrimMonDropLimitDiagnosticLine(string lineText)
        {
            if (string.IsNullOrEmpty(lineText) || lineText.Length <= 120)
            {
                return lineText ?? string.Empty;
            }

            return lineText.Substring(0, 120);
        }

        public static bool LoadDisableTakeOffList()
        {
            var sItemName = string.Empty;
            var result = false;
            var sItemIdx = string.Empty;
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DisableTakeOffList.txt");
            g_DisableTakeOffList ??= new List<string>();
            g_DisableTakeOffList.Clear();
            if (File.Exists(sFileName))
            {
                var LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    var sLineText = LoadList[i].Trim();
                    if (string.IsNullOrEmpty(sLineText)
                        || sLineText[0] == ';'
                        || sLineText[0] == '#'
                        || sLineText.StartsWith("//", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    sLineText = HUtil32.GetValidStr3(sLineText, ref sItemName, new string[] { " ", "/", ",", "\t" });
                    HUtil32.GetValidStr3(sLineText, ref sItemIdx, new string[] { " ", "/", ",", "\t" });
                    var nItemIdx = HUtil32.Str_ToInt(sItemIdx, -1);
                    if (!string.IsNullOrEmpty(sItemName) && nItemIdx >= 0)
                    {
                        g_DisableTakeOffList.Add(nItemIdx + "\t" + sItemName);
                    }
                }

                result = true;
            }
            return result;
        }

        public static bool SaveDisableTakeOffList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DisableTakeOffList.txt");
            var saveList = new StringList();
            if (g_DisableTakeOffList != null)
            {
                for (var i = 0; i < g_DisableTakeOffList.Count; i++)
                {
                    saveList.Add(g_DisableTakeOffList[i]);
                }
            }

            saveList.SaveToFile(sFileName);
            return true;
        }

        public static bool InDisableTakeOffList(int nItemIdx)
        {
            if (g_DisableTakeOffList == null || g_DisableTakeOffList.Count == 0)
            {
                return false;
            }

            var targetIndex = nItemIdx - 1;
            for (var i = 0; i < g_DisableTakeOffList.Count; i++)
            {
                var line = g_DisableTakeOffList[i] ?? string.Empty;
                var indexText = string.Empty;
                HUtil32.GetValidStr3(line.Trim(), ref indexText, new string[] { " ", "/", ",", "\t" });
                if (HUtil32.Str_ToInt(indexText, -1) == targetIndex)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool SaveDisableSendMsgList()
        {
            return SaveNameList("NameLists/DisableSendMsgList", "DisableSendMsgList.txt", g_DisableSendMsgList);
        }

        public static bool GetDisableSendMsgList(string sHumanName)
        {
            return ContainsNameListValue(g_DisableSendMsgList, sHumanName);
        }

        public static bool AddDisableSendMsgList(string sHumanName)
        {
            if (string.IsNullOrWhiteSpace(sHumanName))
            {
                return false;
            }

            g_DisableSendMsgList ??= new List<string>();
            var text = sHumanName.Trim();
            if (!ContainsNameListValue(g_DisableSendMsgList, text))
            {
                g_DisableSendMsgList.Add(text);
            }

            return SaveDisableSendMsgList();
        }

        public static bool RemoveDisableSendMsgList(string sHumanName)
        {
            if (g_DisableSendMsgList == null || string.IsNullOrWhiteSpace(sHumanName))
            {
                return false;
            }

            var removed = false;
            var text = sHumanName.Trim();
            for (var i = g_DisableSendMsgList.Count - 1; i >= 0; i--)
            {
                if (!string.Equals((g_DisableSendMsgList[i] ?? string.Empty).Trim(), text, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                g_DisableSendMsgList.RemoveAt(i);
                removed = true;
            }

            if (removed)
            {
                SaveDisableSendMsgList();
            }

            return removed;
        }

        public static bool LoadGameLogItemNameList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "GameLogItemNameList.txt");
            return LoadSimpleNameList("NameLists/GameLogItemNameList", sFileName, g_GameLogItemNameList);
        }

        public static byte GetGameLogItemNameList(string sItemName)
        {
            return ContainsNameListValue(g_GameLogItemNameList, sItemName) ? (byte)1 : (byte)0;
        }

        public static bool SaveGameLogItemNameList()
        {
            return SaveNameList("NameLists/GameLogItemNameList", "GameLogItemNameList.txt", g_GameLogItemNameList);
        }

        public static bool LoadDenyIPAddrList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DenyIPAddrList.txt");
            return LoadSimpleNameList("NameLists/DenyIPAddrList", sFileName, g_DenyIPAddrList);
        }

        public static bool GetDenyIPAddrList(string sIPaddr)
        {
            return ContainsNameListValue(g_DenyIPAddrList, sIPaddr);
        }

        public static bool AddDenyIPAddrList(string sIPaddr, bool persistent)
        {
            if (string.IsNullOrWhiteSpace(sIPaddr))
            {
                return false;
            }

            g_DenyIPAddrList ??= new List<string>();
            var text = sIPaddr.Trim();
            if (!ContainsNameListValue(g_DenyIPAddrList, text))
            {
                g_DenyIPAddrList.Add(text);
            }

            return !persistent || SaveDenyIPAddrList();
        }

        public static bool RemoveDenyIPAddrList(string sIPaddr)
        {
            if (g_DenyIPAddrList == null || string.IsNullOrWhiteSpace(sIPaddr))
            {
                return false;
            }

            var removed = false;
            var text = sIPaddr.Trim();
            for (var i = g_DenyIPAddrList.Count - 1; i >= 0; i--)
            {
                if (!string.Equals((g_DenyIPAddrList[i] ?? string.Empty).Trim(), text, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                g_DenyIPAddrList.RemoveAt(i);
                removed = true;
            }

            if (removed)
            {
                SaveDenyIPAddrList();
            }

            return removed;
        }

        public static bool SaveDenyIPAddrList()
        {
            return SaveNameList("NameLists/DenyIPAddrList", "DenyIPAddrList.txt", g_DenyIPAddrList);
        }

        public static bool LoadDenyChrNameList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DenyChrNameList.txt");
            return LoadSimpleNameList("NameLists/DenyChrNameList", sFileName, g_DenyChrNameList);
        }

        public static bool LoadDisabledChars()
        {
            const string logicalKey = "RootConfigs/DisabledChars";
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DisabledChars.txt");
            return LoadDisabledChars(logicalKey, sFileName, g_DisabledCharNameList);
        }

        public static bool GetDenyChrNameList(string sChrName)
        {
            return ContainsNameListValue(g_DenyChrNameList, sChrName)
                || ContainsNameListValue(g_DisabledCharNameList, sChrName);
        }

        public static bool AddDenyChrNameList(string sChrName, bool persistent)
        {
            if (string.IsNullOrWhiteSpace(sChrName))
            {
                return false;
            }

            g_DenyChrNameList ??= new List<string>();
            var text = sChrName.Trim();
            if (!ContainsNameListValue(g_DenyChrNameList, text))
            {
                g_DenyChrNameList.Add(text);
            }

            return !persistent || SaveDenyChrNameList();
        }

        public static bool RemoveDenyChrNameList(string sChrName)
        {
            if (g_DenyChrNameList == null || string.IsNullOrWhiteSpace(sChrName))
            {
                return false;
            }

            var removed = false;
            var text = sChrName.Trim();
            for (var i = g_DenyChrNameList.Count - 1; i >= 0; i--)
            {
                if (!string.Equals((g_DenyChrNameList[i] ?? string.Empty).Trim(), text, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                g_DenyChrNameList.RemoveAt(i);
                removed = true;
            }

            if (removed)
            {
                SaveDenyChrNameList();
            }

            return removed;
        }

        public static bool SaveDenyChrNameList()
        {
            return SaveNameList("NameLists/DenyChrNameList", "DenyChrNameList.txt", g_DenyChrNameList);
        }

        public static bool LoadDenyAccountList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "DenyAccountList.txt");
            return LoadSimpleNameList("NameLists/DenyAccountList", sFileName, g_DenyAccountList);
        }

        public static bool GetDenyAccountList(string sAccount)
        {
            return ContainsNameListValue(g_DenyAccountList, sAccount);
        }

        public static bool AddDenyAccountList(string sAccount, bool persistent)
        {
            if (string.IsNullOrWhiteSpace(sAccount))
            {
                return false;
            }

            g_DenyAccountList ??= new List<string>();
            var text = sAccount.Trim();
            if (!ContainsNameListValue(g_DenyAccountList, text))
            {
                g_DenyAccountList.Add(text);
            }

            return !persistent || SaveDenyAccountList();
        }

        public static bool RemoveDenyAccountList(string sAccount)
        {
            if (g_DenyAccountList == null || string.IsNullOrWhiteSpace(sAccount))
            {
                return false;
            }

            var removed = false;
            var text = sAccount.Trim();
            for (var i = g_DenyAccountList.Count - 1; i >= 0; i--)
            {
                if (!string.Equals((g_DenyAccountList[i] ?? string.Empty).Trim(), text, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                g_DenyAccountList.RemoveAt(i);
                removed = true;
            }

            if (removed)
            {
                SaveDenyAccountList();
            }

            return removed;
        }

        public static bool SaveDenyAccountList()
        {
            return SaveNameList("NameLists/DenyAccountList", "DenyAccountList.txt", g_DenyAccountList);
        }

        public static bool LoadNoClearMonList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "NoClearMonList.txt");
            return LoadSimpleNameList("NameLists/NoClearMonList", sFileName, g_NoClearMonLIst);
        }

        public static bool LoadNoHptoexpMonList()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "NoHptoExpMonList.txt");
            return LoadSimpleNameList("NameLists/NoHptoExpMonList", sFileName, g_NoHptoexpMonLIst);
        }

        public static bool GetNoHptoexpMonList(string sMonName)
        {
            return ContainsNameListValue(g_NoHptoexpMonLIst, sMonName);
        }

        public static bool GetNoClearMonList(string sMonName)
        {
            return ContainsNameListValue(g_NoClearMonLIst, sMonName);
        }

        public static bool SaveNoHptoexpMonList()
        {
            return SaveNameList("NameLists/NoHptoExpMonList", "NoHptoExpMonList.txt", g_NoHptoexpMonLIst);
        }

        public static bool SaveNoClearMonList()
        {
            return SaveNameList("NameLists/NoClearMonList", "NoClearMonList.txt", g_NoClearMonLIst);
        }

        public static bool LoadMonSayMsg()
        {
            var sStatus = string.Empty;
            var sRate = string.Empty;
            var sColor = string.Empty;
            var sMonName = string.Empty;
            var sSayMsg = string.Empty;
            int nStatus;
            int nRate;
            int nColor;
            StringList LoadList;
            string sLineText;
            TMonSayMsg MonSayMsg;
            var result = false;
            var sFileName = Path.Combine(M2Share.sConfigPath, g_Config.sEnvirDir, "MonSayMsg.txt");
            if (File.Exists(sFileName))
            {
                g_MonSayMsgList ??= new Dictionary<string, IList<TMonSayMsg>>(StringComparer.OrdinalIgnoreCase);
                g_MonSayMsgList.Clear();
                LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sLineText = LoadList[i].Trim();
                    if (sLineText != ""
                        && sLineText[0] != ';'
                        && sLineText[0] != '#'
                        && !sLineText.StartsWith("//", StringComparison.Ordinal))
                    {
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sStatus, new string[] { " ", "/", ",", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sRate, new string[] { " ", "/", ",", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sColor, new string[] { " ", "/", ",", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sMonName, new string[] { " ", "/", ",", "\t" });
                        sSayMsg = sLineText.Trim();
                        if (sStatus != "" && sRate != "" && sColor != "" && sMonName != "" && sSayMsg != "")
                        {
                            nStatus = HUtil32.Str_ToInt(sStatus, -1);
                            nRate = HUtil32.Str_ToInt(sRate, -1);
                            nColor = HUtil32.Str_ToInt(sColor, -1);
                            if (nStatus >= 0 && nRate >= 0 && nColor >= 0)
                            {
                                MonSayMsg = new TMonSayMsg();
                                switch (nStatus)
                                {
                                    case 0:
                                        MonSayMsg.State = MonStatus.KillHuman;
                                        break;
                                    case 1:
                                        MonSayMsg.State = MonStatus.UnderFire;
                                        break;
                                    case 2:
                                        MonSayMsg.State = MonStatus.Die;
                                        break;
                                    case 3:
                                        MonSayMsg.State = MonStatus.MonGen;
                                        break;
                                    default:
                                        MonSayMsg.State = MonStatus.UnderFire;
                                        break;
                                }
                                switch (nColor)
                                {
                                    case 0:
                                        MonSayMsg.Color = MsgColor.Red;
                                        break;
                                    case 1:
                                        MonSayMsg.Color = MsgColor.Green;
                                        break;
                                    case 2:
                                        MonSayMsg.Color = MsgColor.Blue;
                                        break;
                                    case 3:
                                        MonSayMsg.Color = MsgColor.White;
                                        break;
                                    default:
                                        MonSayMsg.Color = MsgColor.White;
                                        break;
                                }
                                MonSayMsg.nRate = nRate;
                                MonSayMsg.sSayMsg = sSayMsg;
                                if (!g_MonSayMsgList.TryGetValue(sMonName, out var monSayList))
                                {
                                    monSayList = new List<TMonSayMsg>();
                                    g_MonSayMsgList[sMonName] = monSayList;
                                }

                                monSayList.Add(MonSayMsg);
                            }
                        }
                    }
                }
                //LoadList.Free;
                result = true;
            }
            return result;
        }

        public static void LoadConfig()
        {
            ServerConf.LoadConfig();
            StringConf.LoadString();
            ExpConf.LoadConfig();
            GlobalConf.LoadConfig();
        }

        public static void SaveGlobalConfig()
        {
            GlobalConf?.SaveConfig();
        }

        public static string GetIPLocal(string sIPaddr)
        {
            return "未知!!!";
        }

        // 是否记录物品日志
        // 返回 FALSE 为记录
        // 返回 TRUE  为不记录
        public static bool IsCheapStuff(byte tByte)
        {
            bool result;
            if (tByte < 0)
            {
                result = true;
            }
            else
            {
                result = false;
            }
            return result;
        }

        // sIPaddr 为当前IP
        // dIPaddr 为要比较的IP
        // * 号为通配符
        public static bool CompareIPaddr(string sIPaddr, string dIPaddr)
        {
            var result = false;
            if (sIPaddr == "" || dIPaddr == "")
            {
                return result;
            }
            if (dIPaddr[1] == '*')
            {
                result = true;
                return result;
            }
            var nPos = dIPaddr.IndexOf('*');
            if (nPos > 0)
            {
                result = HUtil32.CompareLStr(sIPaddr, dIPaddr, nPos - 1);
            }
            else
            {
                result = sIPaddr.CompareTo(dIPaddr) == 0;
            }
            return result;
        }
    }
}
