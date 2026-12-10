using GameSvr.CommandSystem;
using GameSvr.Runtime;
using GameSvr.Scripting;
using Robot.GameSvrAdapter;
using System.Collections.Concurrent;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public class GameApp : ServerBase
    {
        private readonly GameRuntimeServices _runtimeServices;

        public GameApp()
            : this(M2Share.RuntimeServices)
        {
        }

        public GameApp(GameRuntimeServices runtimeServices)
        {
            _runtimeServices = runtimeServices ?? throw new ArgumentNullException(nameof(runtimeServices));
        }

        public void Initialize()
        {
            int nCode;
            M2Share.LocalDB = new LocalDB();
            M2Share.CommonDB = new CommonDB();
            M2Share.LoadGameLogItemNameList();
            M2Share.LoadDenyIPAddrList();
            M2Share.LoadDenyAccountList();
            M2Share.LoadDenyChrNameList();
            M2Share.LoadDisabledChars();
            M2Share.LoadNoClearMonList();
            M2Share.LoadNoHptoexpMonList();
            M2Share.MainOutMessage("正在加载物品数据库...");
            nCode = M2Share.CommonDB.LoadItemsDB();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("物品数据库加载失败!!!" + "Code: " + nCode);
                return;
            }
            M2Share.MainOutMessage($"物品数据库加载成功({M2Share.UserEngine.StdItemList.Count})...");
            M2Share.MainOutMessage("正在加载数据图文件...");
            nCode = Maps.LoadMinMap();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("小地图数据加载失败!!!" + "Code: " + nCode);
                return;
            }
            M2Share.MainOutMessage("小地图数据加载成功...");
            M2Share.MainOutMessage("正在加载地图数据...");
            nCode = Maps.LoadMapInfo();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("地图数据加载失败!!!" + "Code: " + nCode);
                return;
            }
            M2Share.MainOutMessage($"地图数据加载成功({M2Share.MapManager.Maps.Count})...");
            M2Share.MainOutMessage("正在加载怪物数据库...");
            nCode = M2Share.CommonDB.LoadMonsterDB();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("加载怪物数据库失败!!!" + "Code: " + nCode);
                return;
            }
            M2Share.MainOutMessage($"加载怪物数据库成功({M2Share.UserEngine.MonsterList.Count})...");
            M2Share.MainOutMessage("正在加载技能数据库...");
            nCode = M2Share.CommonDB.LoadMagicDB();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("加载技能数据库失败!!!" + "Code: " + nCode);
                return;
            }
            M2Share.MainOutMessage($"加载技能数据库成功({M2Share.UserEngine.m_MagicList.Count})...");
            M2Share.MainOutMessage("正在加载怪物刷新配置信息...");
            nCode = M2Share.LocalDB.LoadMonGen();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("加载怪物刷新配置信息失败!!!" + "Code: " + nCode);
                return;
            }
            M2Share.MainOutMessage($"加载怪物刷新配置信息成功({M2Share.UserEngine.m_MonGenList.Count})...");
            M2Share.MainOutMessage("正加载怪物说话配置信息...");
            M2Share.LoadMonSayMsg();
            M2Share.MainOutMessage($"加载怪物说话配置信息成功({M2Share.g_MonSayMsgList.Count})...");
            M2Share.LoadDisableTakeOffList();
            M2Share.LoadMonDropLimitList();
            LoadEnvirRuntimeData();
            M2Share.LoadDisableMakeItem();
            M2Share.LoadEnableMakeItem();
            M2Share.LoadAllowSellOffItem();
            M2Share.LoadDisableMoveMap();
            M2Share.ItemUnit.LoadCustomItemName();
            M2Share.LoadDisableSendMsgList();
            M2Share.LoadItemBindIPaddr();
            M2Share.LoadItemBindAccount();
            M2Share.LoadItemBindCharName();
            M2Share.LoadItemStateList();
            M2Share.LoadUnMasterList();
            M2Share.LoadUnForceMasterList();
            M2Share.MainOutMessage("正在加载捆装物品信息...");
            nCode = M2Share.LocalDB.LoadUnbindList();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("加载捆装物品信息失败!!!" + "Code: " + nCode);
                return;
            }
            M2Share.MainOutMessage("加载捆装物品信息成功...");
            M2Share.MainOutMessage("加载物品寄售系统...");
            M2Share.CommonDB.LoadSellOffItemList();
            M2Share.MainOutMessage("正在加载客户端商城配置...");
            var gameShopLoad = GameShopService.LoadFromEnvir(requireShopData: true);
            if (!gameShopLoad.Success)
            {
                M2Share.MainOutMessage("客户端商城配置加载失败!!! " + gameShopLoad.GetSummary());
                return;
            }
            M2Share.MainOutMessage("客户端商城配置加载成功(" + gameShopLoad.ShopItemCount + "/" + gameShopLoad.SaleItemCount + ")...");
            M2Share.MainOutMessage("正在加载任务地图信息...");
            nCode = M2Share.LocalDB.LoadMapQuest();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("加载任务地图信息失败!!!");
                return;
            }
            M2Share.MainOutMessage("加载任务地图信息成功...");
            M2Share.MainOutMessage("正在加载任务说明信息...");
            nCode = M2Share.LocalDB.LoadQuestDiary();
            if (nCode < 0)
            {
                M2Share.MainOutMessage("加载任务说明信息失败!!!");
                return;
            }
            M2Share.MainOutMessage("加载任务说明信息成功...");
            if (M2Share.LoadAbuseInformation(".\\abuse.txt"))
            {
                M2Share.MainOutMessage("加载文字过滤信息成功...");
            }
            M2Share.MainOutMessage("正在加载公告提示信息...");
            if (!M2Share.LoadLineNotice(Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sNoticeDir, "LineNotice.txt")))
            {
                M2Share.MainOutMessage("加载公告提示信息失败!!!");
            }
            M2Share.MainOutMessage("加载公告提示信息成功...");
            M2Share.LocalDB.LoadAdminList();
            M2Share.MainOutMessage("管理员列表加载成功...");
            M2Share.GuildManager.LoadGuildInfo();
            M2Share.MainOutMessage("行会列表加载成功...");
            M2Share.CastleManager.LoadCastleList();
            M2Share.MainOutMessage("城堡列表加载成功...");
            M2Share.CastleManager.Initialize();
            M2Share.MainOutMessage("城堡城初始完成...");
            if (M2Share.nServerIndex == 0)
            {
                SnapsmService.Instance.StartSnapsServer();
                M2Share.MainOutMessage("当前服务器运行主节点模式...");
            }
            else
            {
                SnapsmClient.Instance.ConnectMsgServer();
                M2Share.MainOutMessage($"当前运行从节点模式...[{M2Share.g_Config.sMsgSrvAddr}:{M2Share.g_Config.nMsgSrvPort}]");
            }
        }

        public int ValidateBasicDatabase(GameDatabaseStartupOptions databaseOptions = null)
        {
            try
            {
                M2Share.MainOutMessage("[数据库验证] 开始初始化 GameSvr 基础环境...");
                InitializeServer(databaseOptions);
                StartScripts();

                M2Share.LocalDB = new LocalDB();
                M2Share.CommonDB = new CommonDB();
                M2Share.LoadGameLogItemNameList();

                var itemResult = M2Share.CommonDB.LoadItemsDB();
                if (itemResult < 0 || M2Share.UserEngine.StdItemList.Count == 0)
                {
                    ReportBasicDatabaseFailure(
                        "物品基础表读取失败",
                        itemResult,
                        M2Share.UserEngine.StdItemList.Count);
                    return 1;
                }

                var monsterResult = M2Share.CommonDB.LoadMonsterDB();
                if (monsterResult <= 0 || M2Share.UserEngine.MonsterList.Count == 0)
                {
                    ReportBasicDatabaseFailure(
                        "怪物基础表读取失败",
                        monsterResult,
                        M2Share.UserEngine.MonsterList.Count);
                    return 1;
                }

                var magicResult = M2Share.CommonDB.LoadMagicDB();
                if (magicResult < 0 || M2Share.UserEngine.m_MagicList.Count == 0)
                {
                    ReportBasicDatabaseFailure(
                        "技能基础表读取失败",
                        magicResult,
                        M2Share.UserEngine.m_MagicList.Count);
                    return 1;
                }

                M2Share.CommonDB.LoadSellOffItemList();
                M2Share.MainOutMessage("[数据库验证] 基础数据库读取成功。"
                    + " Provider=" + DatabaseConfig.NormalizeProviderName(M2Share.g_Config.sDBType)
                    + " Items=" + M2Share.UserEngine.StdItemList.Count
                    + " Monsters=" + M2Share.UserEngine.MonsterList.Count
                    + " Magics=" + M2Share.UserEngine.m_MagicList.Count
                    + " SellOff=" + M2Share.SellOffMarket.Count);
                return 0;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("[数据库验证] 基础数据库读取异常: " + ex);
                return 1;
            }
            finally
            {
                StopCSharpScripts();
            }
        }

        private static void ReportBasicDatabaseFailure(string reason, int code, int count)
        {
            var message = "[数据库验证] "
                + reason
                + "，Code="
                + code
                + " Count="
                + count
                + " Provider="
                + DatabaseConfig.NormalizeProviderName(M2Share.g_Config.sDBType)
                + "。请确认当前数据库已导入 TBL_StdItems/TBL_Monsters/TBL_Magics 等基础数据。";
            M2Share.ErrorMessage(message);
            Console.Error.WriteLine(message);
        }

        public int ValidateScriptModeStartup(
            GameDatabaseStartupOptions databaseOptions = null,
            bool failOnCSharpTextFileUsage = false,
            int maxCSharpTextFileDetails = 30)
        {
            try
            {
                M2Share.MainOutMessage("[ScriptModeStartup] 开始初始化 GameSvr 脚本启动链路...");
                InitializeServer(databaseOptions);
                StartScripts();

                GameSvr.Scripting.TxtUsageTracker.Clear();
                GameSvr.Scripting.CSharpTextFileUsageTracker.Clear();
                M2Share.LocalDB = new LocalDB();
                M2Share.CommonDB = new CommonDB();

                if (!ValidateStartupDataLoad())
                {
                    return 1;
                }

                M2Share.LocalDB.LoadMerchant();
                M2Share.LocalDB.LoadNpcs();
                M2Share.LocalDB.LoadMakeItem();
                M2Share.LocalDB.LoadStartPoint();
                M2Share.UserEngine.Initialize();

                var diagnostics = GameSvr.Scripting.TxtUsageTracker.GetForbiddenDiagnostics();
                if (diagnostics.Count > 0)
                {
                    M2Share.ErrorMessage("[ScriptModeStartup] 检测到当前模式不允许的脚本 txt 读取/执行尝试: " + diagnostics.Count);
                    for (var i = 0; i < diagnostics.Count && i < 30; i++)
                    {
                        var item = diagnostics[i];
                        M2Share.ErrorMessage("[ScriptModeStartup] "
                            + item.Operation
                            + " key="
                            + item.Key
                            + " source="
                            + item.Source);
                    }

                    if (diagnostics.Count > 30)
                    {
                        M2Share.ErrorMessage("[ScriptModeStartup] 其余违规项已省略。");
                    }

                    return 2;
                }

                var textFileUsages = GameSvr.Scripting.CSharpTextFileUsageTracker.GetSnapshots();
                if (textFileUsages.Count > 0)
                {
                    M2Share.MainOutMessage("[ScriptModeStartup] 检测到 C# TextFileDefinition 过渡源被旧解释器使用: " + textFileUsages.Count);
                    var detailLimit = Math.Max(0, maxCSharpTextFileDetails);
                    for (var i = 0; i < textFileUsages.Count && i < detailLimit; i++)
                    {
                        var item = textFileUsages[i];
                        M2Share.MainOutMessage("[ScriptModeStartup] TextFileDefinition key="
                            + item.Key
                            + " source="
                            + item.Source
                            + " count="
                            + item.Count
                            + " lines="
                            + item.LineCount);
                    }

                    if (textFileUsages.Count > detailLimit)
                    {
                        M2Share.MainOutMessage("[ScriptModeStartup] 其余 C# TextFileDefinition 过渡源使用项已省略。");
                    }

                    if (failOnCSharpTextFileUsage)
                    {
                        M2Share.ErrorMessage("[ScriptModeStartup] 当前仍依赖 C# TextFileDefinition 过渡源，不能视为旧 ScriptSystem 完整拆除。");
                        return 3;
                    }
                }

                M2Share.MainOutMessage("[ScriptModeStartup] 未检测到当前模式不允许的脚本型 txt 读取/执行记录。"
                    + " Merchants=" + M2Share.UserEngine.m_MerchantList.Count
                    + " Npcs=" + M2Share.UserEngine.QuestNPCList.Count
                    + " Quests=" + M2Share.QuestDiaryList.Count
                    + " Drops=" + (M2Share.CSharpScriptManager?.CurrentRegistry?.Drops.Count ?? 0)
                    + " TextFileUsage=" + textFileUsages.Count);
                return 0;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 自检异常: " + ex);
                return 1;
            }
            finally
            {
                StopCSharpScripts();
            }
        }

        private bool ValidateStartupDataLoad()
        {
            M2Share.LoadGameLogItemNameList();
            M2Share.LoadDenyIPAddrList();
            M2Share.LoadDenyAccountList();
            M2Share.LoadDenyChrNameList();
            M2Share.LoadNoClearMonList();
            M2Share.LoadNoHptoexpMonList();

            var itemResult = M2Share.CommonDB.LoadItemsDB();
            if (itemResult < 0 || M2Share.UserEngine.StdItemList.Count == 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 物品基础表读取失败，Code=" + itemResult);
                return false;
            }

            var miniMapResult = Maps.LoadMinMap();
            if (miniMapResult < 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 小地图数据加载失败，Code=" + miniMapResult);
                return false;
            }

            var mapInfoResult = Maps.LoadMapInfo();
            if (mapInfoResult < 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 地图数据加载失败，Code=" + mapInfoResult);
                return false;
            }

            var monsterResult = M2Share.CommonDB.LoadMonsterDB();
            if (monsterResult <= 0 || M2Share.UserEngine.MonsterList.Count == 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 怪物基础表读取失败，Code=" + monsterResult);
                return false;
            }

            var magicResult = M2Share.CommonDB.LoadMagicDB();
            if (magicResult < 0 || M2Share.UserEngine.m_MagicList.Count == 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 技能基础表读取失败，Code=" + magicResult);
                return false;
            }

            var monGenResult = M2Share.LocalDB.LoadMonGen();
            if (monGenResult < 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 怪物刷新配置加载失败，Code=" + monGenResult);
                return false;
            }

            M2Share.LoadMonSayMsg();
            M2Share.LoadDisableTakeOffList();
            M2Share.LoadMonDropLimitList();
            LoadEnvirRuntimeData();
            M2Share.LoadDisableMakeItem();
            M2Share.LoadEnableMakeItem();
            M2Share.LoadAllowSellOffItem();
            M2Share.LoadDisableMoveMap();
            M2Share.ItemUnit.LoadCustomItemName();
            M2Share.LoadDisableSendMsgList();
            M2Share.LoadItemBindIPaddr();
            M2Share.LoadItemBindAccount();
            M2Share.LoadItemBindCharName();
            M2Share.LoadItemStateList();
            M2Share.LoadUnMasterList();
            M2Share.LoadUnForceMasterList();

            var unbindResult = M2Share.LocalDB.LoadUnbindList();
            if (unbindResult < 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 捆装物品信息加载失败，Code=" + unbindResult);
                return false;
            }

            M2Share.CommonDB.LoadSellOffItemList();
            var gameShopLoad = GameShopService.LoadFromEnvir(requireShopData: true);
            if (!gameShopLoad.Success)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 客户端商城配置加载失败: " + gameShopLoad.GetSummary());
                return false;
            }

            var mapQuestResult = M2Share.LocalDB.LoadMapQuest();
            if (mapQuestResult < 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 任务地图信息加载失败，Code=" + mapQuestResult);
                return false;
            }

            var questDiaryResult = M2Share.LocalDB.LoadQuestDiary();
            if (questDiaryResult < 0)
            {
                M2Share.ErrorMessage("[ScriptModeStartup] 任务说明信息加载失败，Code=" + questDiaryResult);
                return false;
            }

            M2Share.LocalDB.LoadAdminList();
            M2Share.GuildManager.LoadGuildInfo();
            M2Share.CastleManager.LoadCastleList();
            M2Share.CastleManager.Initialize();
            return true;
        }

        public void StartEngine()
        {
            try
            {
                IdSrvClient.Instance.Initialize();
                M2Share.MainOutMessage("登录服务器连接初始化完成...");
                M2Share.MapManager.LoadMapDoor();
                M2Share.MainOutMessage("地图环境加载成功...");
                MakeStoneMines();
                M2Share.MainOutMessage("矿物数据初始成功...");
            M2Share.LocalDB.LoadMerchant();
            M2Share.MainOutMessage("交易NPC列表加载成功...");
            if (!M2Share.g_Config.boVentureServer)
            {
                M2Share.LocalDB.LoadGuardList();
                    M2Share.MainOutMessage("守卫列表加载成功...");
                }
                M2Share.LocalDB.LoadNpcs();
                M2Share.MainOutMessage("管理NPC列表加载成功...");
                M2Share.LocalDB.LoadMakeItem();
                M2Share.MainOutMessage("炼制物品信息加载成功...");
                M2Share.LocalDB.LoadStartPoint();
                M2Share.MainOutMessage("回城点配置加载成功...");
                M2Share.MainOutMessage("正在初始安全区光圈...");
                M2Share.MapManager.MakeSafePkZone();
                M2Share.MainOutMessage("安全区光圈初始化成功...");
                EnsureDataServerConnectedForStartup();
                M2Share.FrontEngine.Start();
                M2Share.MainOutMessage("人物数据引擎启动成功...");
                M2Share.UserEngine.Initialize();
                M2Share.MainOutMessage("游戏处理引擎初始化成功...");
                M2Share.MainOutMessage(M2Share.g_sVersion);
                M2Share.MainOutMessage(M2Share.g_sUpDateTime);
                M2Share.boStartReady = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                throw new Exception(ex.Message);
            }
        }

        private static void EnsureDataServerConnectedForStartup()
        {
            if (M2Share.DataServer == null)
            {
                return;
            }

            if (!M2Share.DataServer.StartAndWaitConnected(TimeSpan.FromSeconds(5)))
            {
                M2Share.ErrorMessage("数据库服务器[" + M2Share.g_Config.sDBAddr + ":" + M2Share.g_Config.nDBPort + "]启动连接等待超时...");
            }
        }

        private void MakeStoneMines()
        {
            Envirnoment Envir;
            var stoneList = new List<StoneMineEvent>();
            var mineMapList = M2Share.MapManager.GetMineMaps();
            for (var i = 0; i < mineMapList.Count; i++)
            {
                Envir = mineMapList[i];
                for (var nW = 0; nW < Envir.wWidth; nW++)
                {
                    for (var nH = 0; nH < Envir.wHeight; nH++)
                    {
                        var mine = new StoneMineEvent(Envir, nW, nH, Grobal2.ET_MINE);
                        if (!mine.AddToMap)
                        {
                            mine.Dispose();
                        }
                        else
                        {
                            stoneList.Add(mine);
                        }
                    }
                }
            }
        }

        public void InitializeServer()
        {
            InitializeServer(null);
        }

        public void InitializeServer(GameDatabaseStartupOptions databaseOptions)
        {
            M2Share.g_nSockCountMax = 0;
            M2Share.g_nHumCountMax = 0;
            M2Share.dwUsrRotCountMin = 0;
            M2Share.dwUsrRotCountMax = 0;
            M2Share.g_nProcessHumanLoopTime = 0;
            M2Share.g_dwHumLimit = 30;
            M2Share.g_dwMonLimit = 30;
            M2Share.g_dwZenLimit = 5;
            M2Share.g_dwNpcLimit = 5;
            M2Share.g_dwSocLimit = 10;
            M2Share.nDecLimit = 20;
            M2Share.g_Config.nLoadDBErrorCount = 0;
            M2Share.g_Config.nLoadDBCount = 0;
            M2Share.g_Config.nSaveDBCount = 0;
            M2Share.g_Config.nDBQueryID = 0;
            M2Share.g_Config.nItemNumber = 0;
            M2Share.g_Config.nItemNumberEx = int.MaxValue / 2;
            M2Share.boStartReady = false;
            M2Share.boFilterWord = true;
            M2Share.g_Config.nWinLotteryCount = 0;
            M2Share.g_Config.nNoWinLotteryCount = 0;
            M2Share.g_Config.nWinLotteryLevel1 = 0;
            M2Share.g_Config.nWinLotteryLevel2 = 0;
            M2Share.g_Config.nWinLotteryLevel3 = 0;
            M2Share.g_Config.nWinLotteryLevel4 = 0;
            M2Share.g_Config.nWinLotteryLevel5 = 0;
            M2Share.g_Config.nWinLotteryLevel6 = 0;
            M2Share.LoadConfig();
            GameSvr.Scripting.TxtScriptFileReadGuard.Install();
            ApplyDatabaseStartupOptions(databaseOptions);
            DatabaseProviderStartupGuard.EnsureGameAndDbServerProvidersMatch(
                M2Share.g_Config.sDBType,
                M2Share.sConfigPath,
                databaseOptions?.ExpectedDbServerProvider);
            var databaseConnectionString = DatabaseConfig.ParseProvider(M2Share.g_Config.sDBType) == DatabaseProviderKind.Sqlite
                ? M2Share.g_Config.sSqliteConnctionString
                : M2Share.g_Config.sConnctionString;
            M2Share.MainOutMessage("[数据库] " + DatabaseConfig.DescribeProvider(M2Share.g_Config.sDBType, databaseConnectionString));
            M2Share.DataServer = new DBService();
            M2Share.ObjectManager = new ObjectManager();
            M2Share.ScriptSystem = new ScriptSystem();
            M2Share.CSharpScriptManager = new GameSvr.Scripting.ScriptManager();
            M2Share.GateManager = GateManager.Instance;
            M2Share.g_FindPath = new TFindPath();
            M2Share.CommandSystem = new CommandManager();
            M2Share.LogStringList = new List<string>();
            M2Share.LogonCostLogList = new List<string>();
            M2Share.MapManager = new MapManager();
            _runtimeServices.InitializePersistentState();
            M2Share.ItemUnit = new ItemUnit();
            M2Share.MagicManager = new MagicManager();
            M2Share.NoticeManager = new NoticeManager();
            M2Share.GuildManager = new AssociationManager();
            M2Share.EventManager = new EventManager();
            M2Share.CastleManager = new CastleManager();
            M2Share.FrontEngine = new TFrontEngine();
            M2Share.UserEngine = new UserEngine();
            M2Share.RobotManage = new RobotManage();
            M2Share.g_MakeItemList = new Dictionary<string, IList<TMakeItem>>();
            M2Share.StartPointList = new List<TStartPoint>();
            M2Share.ServerTableList = new TRouteInfo[20];
            M2Share.g_DenySayMsgList = new ConcurrentDictionary<string, long>();
            M2Share.MiniMapList = new Dictionary<string, int>();
            M2Share.g_UnbindList = new Dictionary<int, string>();
            M2Share.LineNoticeList = new List<string>();
            M2Share.QuestDiaryList = new List<IList<TQDDinfo>>();
            M2Share.AbuseTextList = new StringList();
            M2Share.g_MonSayMsgList = new Dictionary<string, IList<TMonSayMsg>>();
            M2Share.g_ChatLoggingList = new List<string>();
            M2Share.g_DisableMakeItemList = new List<string>();
            M2Share.g_EnableMakeItemList = new List<string>();
            M2Share.g_DisableSellOffList = new List<string>();
            M2Share.g_DisableMoveMapList = new List<string>();
            M2Share.g_DisableSendMsgList = new List<string>();
            M2Share.g_MonDropLimitLIst = new Dictionary<string, TMonDrop>(StringComparer.OrdinalIgnoreCase);
            M2Share.g_MonDropLimitLoadWarnings = new List<string>();
            M2Share.g_DisableTakeOffList = new List<string>();
            M2Share.g_UnMasterList = new List<string>();
            M2Share.g_UnForceMasterList = new List<string>();
            M2Share.g_GameLogItemNameList = new List<string>();
            M2Share.g_DenyIPAddrList = new List<string>();
            M2Share.g_DenyChrNameList = new List<string>();
            M2Share.g_DisabledCharNameList = new List<string>();
            M2Share.g_DenyAccountList = new List<string>();
            M2Share.g_NoClearMonLIst = new List<string>();
            M2Share.g_NoHptoexpMonLIst = new List<string>();
            M2Share.g_ItemBindIPaddr = new List<TItemBind>();
            M2Share.g_ItemBindAccount = new List<TItemBind>();
            M2Share.g_ItemBindCharName = new List<TItemBind>();
            M2Share.LogMsgCriticalSection = new object();
            M2Share.ProcessMsgCriticalSection = new object();
            M2Share.ProcessHumanCriticalSection = new object();
            M2Share.g_Config.UserIDSection = new object();
            M2Share.UserDBSection = new object();
            M2Share.g_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
            M2Share.SellOffMarket.Clear();
            M2Share.g_GameShopItemList = new List<GameShopItemDefinition>();
            M2Share.g_GameShopSaleItemList = new List<GameShopSaleItemDefinition>();
            M2Share.g_AutoLoginList = new List<AutoLoginEntry>();
            M2Share.g_BotNoAttackList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            M2Share.g_BotAutoWearEquipmentRules = new List<BotAutoWearEquipmentRule>();
            M2Share.g_CheckItemList = new Dictionary<string, CheckItemRule>(StringComparer.OrdinalIgnoreCase);
            M2Share.g_PickItemRuleList = new Dictionary<string, PickItemRuntimeRule>(StringComparer.OrdinalIgnoreCase);
            M2Share.g_PetPickItemList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            M2Share.g_DummyPickItemList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            M2Share.g_DummyPickItemAllowListOnly = false;
            M2Share.g_GuildRankNameFilterList = new List<string>();
            M2Share.g_ShopNameFilterList = new List<string>();
            M2Share.g_HintItemList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            M2Share.g_OprateOnDiskCmdList = new HashSet<int>();
            LoadServerTable();
            M2Share.dwRunDBTimeMax = HUtil32.GetTickCount();
            M2Share.CommandSystem.RegisterCommand();
        }

        private static bool LoadEnvirRuntimeData()
        {
            var result = EnvirRuntimeDataService.LoadFromEnvir();
            foreach (var warning in result.Warnings)
            {
                M2Share.MainOutMessage("[EnvirRuntimeData] WARN " + warning);
            }

            if (!result.Success)
            {
                foreach (var error in result.Errors)
                {
                    M2Share.MainOutMessage("[EnvirRuntimeData] ERROR " + error);
                }

                return false;
            }

            M2Share.MainOutMessage("[EnvirRuntimeData] " + result.GetSummary());
            return true;
        }

        public void StartAutoLoginRobots()
        {
            RobotHostSelection hostSelection = RobotHostingPolicy.FromEnvironment();
            if (!hostSelection.IsValid)
            {
                M2Share.MainOutMessage(
                    $"[RobotHost] WARN {RobotHostingPolicy.EnvironmentVariableName}={hostSelection.ConfiguredValue} 无效，已安全回退为进程内适配器。");
            }

            if (hostSelection.UsesProtocolAdapter)
            {
                M2Share.MainOutMessage(
                    $"[RobotHost] 已显式选择外部协议宿主；GameSvr 不恢复或创建进程内假人。若要使用生产默认值，请移除 {RobotHostingPolicy.EnvironmentVariableName} 或设为 inprocess。");
                return;
            }

            var restoreResult = M2Share.UserEngine.RobotLifecycle.RestoreRuntimeState(options: new RobotPlayerRuntimeStateOptions
            {
                StartAiThread = false
            });
            foreach (var warning in restoreResult.Warnings)
            {
                M2Share.MainOutMessage("[RobotState] WARN " + warning);
            }

            if (!restoreResult.Success)
            {
                foreach (var error in restoreResult.Errors)
                {
                    M2Share.MainOutMessage("[RobotState] ERROR " + error);
                }
            }

            if (restoreResult.StateFileExists)
            {
                M2Share.MainOutMessage("[RobotState] " + restoreResult.GetSummary());
            }

            var result = M2Share.UserEngine.RobotLifecycle.QueueConfiguredRobots(new AutoLoginRobotQueueOptions
            {
                StartAiThread = false,
                SuppressExistingRobotWarnings = true
            });
            foreach (var warning in result.Warnings)
            {
                M2Share.MainOutMessage("[AutoLogin] WARN " + warning);
            }

            if (!result.Success)
            {
                foreach (var error in result.Errors)
                {
                    M2Share.MainOutMessage("[AutoLogin] ERROR " + error);
                }

                return;
            }

            if (result.ConfiguredCount > 0)
            {
                M2Share.MainOutMessage("[AutoLogin] " + result.GetSummary());
            }

            if (restoreResult.QueuedCount + result.QueuedCount > 0)
            {
                M2Share.UserEngine?.StartAI();
            }
        }

        private static void ApplyDatabaseStartupOptions(GameDatabaseStartupOptions databaseOptions)
        {
            if (databaseOptions == null)
            {
                return;
            }

            var provider = string.IsNullOrWhiteSpace(databaseOptions.Provider)
                ? M2Share.g_Config.sDBType
                : databaseOptions.Provider;
            var mySqlConnectionString = string.IsNullOrWhiteSpace(databaseOptions.MySqlConnectionString)
                ? M2Share.g_Config.sConnctionString
                : databaseOptions.MySqlConnectionString;
            var sqliteConnectionString = string.IsNullOrWhiteSpace(databaseOptions.SqliteConnectionString)
                ? M2Share.g_Config.sSqliteConnctionString
                : databaseOptions.SqliteConnectionString;

            if (!string.IsNullOrWhiteSpace(databaseOptions.ActiveConnectionString))
            {
                if (DatabaseConfig.ParseProvider(provider) == DatabaseProviderKind.Sqlite)
                {
                    sqliteConnectionString = databaseOptions.ActiveConnectionString;
                }
                else
                {
                    mySqlConnectionString = databaseOptions.ActiveConnectionString;
                }
            }

            var databaseSettings = DatabaseConfig.CreateSettings(
                provider,
                mySqlConnectionString,
                sqliteConnectionString,
                M2Share.sConfigPath,
                M2Share.g_Config.MySqlConnectionOptions);
            M2Share.g_Config.sDBType = databaseSettings.ProviderName;
            M2Share.g_Config.sConnctionString = databaseSettings.MySqlConnectionString;
            M2Share.g_Config.sSqliteConnctionString = databaseSettings.SqliteConnectionString;

            if (!string.IsNullOrWhiteSpace(databaseOptions.DbAddress))
            {
                M2Share.g_Config.sDBAddr = databaseOptions.DbAddress;
            }

            if (databaseOptions.DbPort.HasValue)
            {
                M2Share.g_Config.nDBPort = databaseOptions.DbPort.Value;
            }

            if (!string.IsNullOrWhiteSpace(databaseOptions.IdServerAddress))
            {
                M2Share.g_Config.sIDSAddr = databaseOptions.IdServerAddress;
            }

            if (databaseOptions.IdServerPort.HasValue)
            {
                M2Share.g_Config.nIDSPort = databaseOptions.IdServerPort.Value;
            }

            if (!string.IsNullOrWhiteSpace(databaseOptions.GateAddress))
            {
                M2Share.g_Config.sGateAddr = databaseOptions.GateAddress;
            }

            if (databaseOptions.GatePort.HasValue)
            {
                M2Share.g_Config.nGatePort = databaseOptions.GatePort.Value;
            }

            if (!string.IsNullOrWhiteSpace(databaseOptions.MsgServerAddress))
            {
                M2Share.g_Config.sMsgSrvAddr = databaseOptions.MsgServerAddress;
            }

            if (databaseOptions.MsgServerPort.HasValue)
            {
                M2Share.g_Config.nMsgSrvPort = databaseOptions.MsgServerPort.Value;
            }

            M2Share.MainOutMessage("[数据库验证] 已应用命令行数据库覆盖。 Provider=" + databaseSettings.ProviderName);
        }

        public void StartScripts()
        {
            var mode = GameSvr.Scripting.ScriptModePolicy.CurrentMode;
            M2Share.MainOutMessage("[Scripts] 当前脚本模式=" + GameSvr.Scripting.ScriptModePolicy.GetDisplayName(mode));
            if (mode != GameSvr.Scripting.ScriptRuntimeMode.CSharp)
            {
                M2Share.CSharpScriptManager?.Stop();
                return;
            }

            var scriptsRoot = GameSvr.Scripting.CSharpScriptPathResolver.Resolve(M2Share.g_Config.CSharpScriptsPath);
            M2Share.MainOutMessage("[CSharpScripts] 脚本根目录=" + scriptsRoot);
            M2Share.CSharpScriptManager.RuntimeStateFilePath = GameSvr.Scripting.RuntimeScriptStateStore.ResolveDefaultFilePath(scriptsRoot);
            M2Share.MainOutMessage("[CSharpScripts] 运行期状态文件=" + M2Share.CSharpScriptManager.RuntimeStateFilePath);
            M2Share.MainOutMessage("[CSharpScripts] 热更新=" + M2Share.g_Config.CSharpScriptsHotReloadEnabled
                + ", debounce=" + M2Share.g_Config.CSharpScriptsDebounceMs + "ms"
                + ", TxtUsageTrace=" + M2Share.g_Config.TxtScriptsUsageTraceEnabled
                + ", ScriptMetrics=" + M2Share.g_Config.ScriptsRuntimeMetricsEnabled
                + ", CompileCache=" + M2Share.g_Config.CSharpScriptsCacheEnabled
                + ", LookupCache=" + M2Share.g_Config.TxtScriptsLookupCacheEnabled);
            M2Share.CSharpScriptManager.LogDiagnostics = M2Share.g_Config.CSharpScriptsLogDiagnostics;
            M2Share.CSharpScriptManager.Start(
                scriptsRoot,
                M2Share.g_Config.CSharpScriptsHotReloadEnabled,
                M2Share.g_Config.CSharpScriptsDebounceMs);
        }

        public void StartCSharpScripts()
        {
            StartScripts();
        }

        public void StopCSharpScripts()
        {
            M2Share.CSharpScriptManager?.Stop();
            GameSvr.Scripting.TxtScriptFileReadGuard.Uninstall();
        }

        private void LoadServerTable()
        {
            StringList LoadList;
            var nRouteIdx = 0;
            var sLineText = string.Empty;
            var sIdx = string.Empty;
            var sSelGateIPaddr = string.Empty;
            var sGameGateIPaddr = string.Empty;
            var sGameGate = string.Empty;
            var sGameGatePort = string.Empty;
            var sMapName = string.Empty;
            var sMapInfo = string.Empty;
            var sServerIndex = string.Empty;
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sBaseDir, "servertable.txt");
            if (File.Exists(sFileName))
            {
                LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sLineText = LoadList[i];
                    if (sLineText != "" && sLineText[0] != ';')
                    {
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sIdx, new[] { " ", "\09" });
                        sGameGate = HUtil32.GetValidStr3(sLineText, ref sSelGateIPaddr, new[] { " ", "\09" });
                        if (sIdx == "" || sGameGate == "" || sSelGateIPaddr == "")
                        {
                            continue;
                        }
                        if (M2Share.ServerTableList[nRouteIdx] == null)
                        {
                            M2Share.ServerTableList[nRouteIdx] = new TRouteInfo();
                        }
                        M2Share.ServerTableList[nRouteIdx].nGateCount = 0;
                        M2Share.ServerTableList[nRouteIdx].nServerIdx = HUtil32.Str_ToInt(sIdx, 0);
                        M2Share.ServerTableList[nRouteIdx].sSelGateIP = sSelGateIPaddr.Trim();
                        var nGateIdx = 0;
                        while (sGameGate != "")
                        {
                            sGameGate = HUtil32.GetValidStr3(sGameGate, ref sGameGateIPaddr, new[] { " ", "\09" });
                            sGameGate = HUtil32.GetValidStr3(sGameGate, ref sGameGatePort, new[] { " ", "\09" });
                            M2Share.ServerTableList[nRouteIdx].sGameGateIP[nGateIdx] = sGameGateIPaddr.Trim();
                            M2Share.ServerTableList[nRouteIdx].nGameGatePort[nGateIdx] = HUtil32.Str_ToInt(sGameGatePort, 0);
                            nGateIdx++;
                        }
                        M2Share.ServerTableList[nRouteIdx].nGateCount = nGateIdx;
                        nRouteIdx++;
                        if (nRouteIdx > M2Share.ServerTableList.GetUpperBound(0))
                        {
                            break;
                        }
                    }
                }
            }
        }

        private void StatisticTime()
        {
            var sc = new System.Text.StringBuilder();
            //sc.AppendLine($"({M2Share.UserEngine.MonsterCount}) {M2Share.UserEngine.OnlinePlayObject} / {M2Share.UserEngine.PlayObjectCount}  [{M2Share.UserEngine.LoadPlayCount}/{M2Share.UserEngine.m_PlayObjectFreeList.Count}]");
            //sc.AppendLine("Run:{0}/{1} Soc:{2}/{3} Usr:{4}/{5}",M2Share.nRunTimeMin, M2Share.nRunTimeMax, M2Share.g_nSockCountMin, M2Share.g_nSockCountMax,M2Share. g_nUsrTimeMin, M2Share.g_nUsrTimeMax);
            sc.AppendLine(
                $"Hum:{M2Share.g_nHumCountMin}/{M2Share.g_nHumCountMax} UsrRot:{M2Share.dwUsrRotCountMin}/{M2Share.dwUsrRotCountMax} Merch:{M2Share.UserEngine.dwProcessMerchantTimeMin}/{M2Share.UserEngine.dwProcessMerchantTimeMax} Npc:{M2Share.UserEngine.dwProcessNpcTimeMin}/{M2Share.UserEngine.dwProcessNpcTimeMax} ({M2Share.g_nProcessHumanLoopTime})");
            //sc.AppendLine("MonG:{0}/{1}/{2} MonP:{3}/{4}/{5} ObjRun:{6}/{7}", M2Share.g_nMonGenTime, M2Share.g_nMonGenTimeMin, M2Share.g_nMonGenTimeMax, M2Share.g_nMonProcTime, M2Share.g_nMonProcTimeMin, M2Share.g_nMonProcTimeMax, M2Share.g_nBaseObjTimeMin, M2Share.g_nBaseObjTimeMax);
        }
    }
}
