using System.Collections.Concurrent;
using AdminContracts;
using GameSvr.Runtime;
using GameSvr.Scripting;
using GameSvr.Simulation;
using Robot.Core;
using SystemModule;
using ThreadState = System.Threading.ThreadState;

namespace GameSvr
{
    public partial class UserEngine
    {
        private const int PersistenceWorldHandoffCapacity = 1024;
        private const int PersistenceHandoffRejectLogSampleMask = 1023;
        private readonly struct GateSocketPair
        {
            public GateSocketPair(
                int gateIndex,
                int socket,
                ushort socketIndex = 0,
                bool sendOutConnectMessage = false)
            {
                GateIndex = gateIndex;
                Socket = socket;
                SocketIndex = socketIndex;
                SendOutConnectMessage = sendOutConnectMessage;
            }

            public int GateIndex { get; }
            public int Socket { get; }
            public ushort SocketIndex { get; }
            public bool SendOutConnectMessage { get; }
        }

        internal static Action<int, int, string> ServerGroupMessageObserverForValidation { get; set; }
        internal static Action<RobotPlayObject> RobotWorldTickObserverForValidation { get; set; }
        internal static bool SuppressServerGroupMessageTransportForValidation { get; set; }

        private int dwProcessMapDoorTick;
        public int dwProcessMerchantTimeMax;
        public int dwProcessMerchantTimeMin;
        private int dwProcessMissionsTime;
        public int dwProcessNpcTimeMax;
        public int dwProcessNpcTimeMin;
        private int dwRegenMonstersTick;
        private int dwSendOnlineHumTime;
        private int dwShowOnlineTick;
        private bool m_boStartupScriptExecuted;
        public IList<TAdminInfo> m_AdminList;
        private readonly IList<TGoldChangeInfo> m_ChangeHumanDBGoldList;
        private long _goldNotificationHandoffRejected;
        private readonly IList<TSwitchDataInfo> m_ChangeServerList;
        private int m_dwProcessLoadPlayTick;
        private readonly List<GateSocketPair> m_FullGateConnections;
        /// <summary>
        /// 从DB读取人物数据
        /// </summary>
        private readonly IList<TUserOpenInfo> m_LoadPlayList;
        private long _loadedCharacterHandoffRejected;
        private readonly object m_LoadPlaySection;
        public IList<MagicEvent> m_MagicEventList;
        public IList<TMagic> m_MagicList;
        private MagicMetadataCatalog _magicMetadataCatalog = MagicMetadataCatalog.Empty;
        private int _magicMetadataCatalogRebuildState;
        public IList<Merchant> m_MerchantList;
        private readonly SpatialMembershipList<Merchant> _merchantSpatialMembers;
        public IList<MonGenInfo> m_MonGenList;
        private int m_nCurrMonGen;
        private readonly IList<TPlayObject> m_NewHumanList;
        /// <summary>
        /// 当前怪物列表刷新位置索引
        /// </summary>
        private int m_nMonGenCertListPosition;
        private int m_nMonGenListPosition;
        private int m_nProcHumIDx;
        private int m_nRegMonScriptTriggerDepth;
        private readonly IList<TPlayObject> m_PlayObjectFreeList;
        private readonly Dictionary<string, ServerGruopInfo> m_OtherUserNameList;
        private readonly IList<TPlayObject> m_PlayObjectList;
        private readonly SpatialMembershipList<TPlayObject> _playerSpatialMembers;
        private readonly AIPlayObjectRegistry _aiPlayObjects;
        public IList<TMonInfo> MonsterList;
        private int nMerchantPosition;
        /// <summary>
        /// 怪物总数
        /// </summary>
        private int nMonsterCount;
        /// <summary>
        /// 处理怪物总数位置，用于计算怪物总数
        /// </summary>
        private int nMonsterProcessPostion;
        /// <summary>
        /// NPC处理数
        /// </summary>
        private int nNpcPosition;
        /// <summary>
        /// 处理人物开始索引（每次处理人物数限制）
        /// </summary>
        private int nProcessHumanLoopTime;
        private readonly List<IList<TMagic>> OldMagicList;
        public IList<NormNpc> QuestNPCList;
        private readonly SpatialMembershipList<NormNpc> _questNpcSpatialMembers;
        public IList<GoodItem> StdItemList;
        public long m_dwAILogonTick;//处理假人间隔
        public IList<TAILogon> m_UserLogonList;//假人列表
        private readonly WorldCommandBuffer _worldCommandBuffer;
        private readonly bool _broadcastOutputEnabled;
        private readonly TickBroadcastPayloadCache _broadcastPayloadCache;
        private readonly WorldOutputBatcher _worldOutputBatcher;
        private readonly bool _mapShardProductionEnabled;
        private readonly bool _mapShardPocEnabled;
        private readonly object _mapShardRuntimeLock = new();
        private MapShardWorkerPool _mapShardWorkerPool;
        private readonly bool _worldCommandBuffersEnabled;
        private readonly RobotDecisionBudgetScheduler _robotDecisionBudgetScheduler;
        private readonly WorldTickStageBudgetTracker _worldTickStageBudgetTracker;
        private readonly int _maxWorldInputsPerTick;
        private readonly int _maxWorldDomainCommandsPerTick;
        private readonly int _maxWorldOutputsPerTick;
        private readonly Action<PlayerInputCommand> _worldInputExecutor;
        private readonly Action<WorldDomainCommand> _worldDomainCommandExecutor;
        private readonly Action<WorldOutputCommand> _worldOutputExecutor;
        private long _currentWorldTick;
        private int _currentWorldBusinessTick;
        private readonly Thread _userEngineThread;
        private int _worldDomainHandoffStopped;
        private Thread _processAiThread;
        private readonly object _aiThreadLock;
        private readonly object _aiLogonListLock;

        private readonly ConcurrentDictionary<RobotPlayObject, byte> _pendingAIWorldTicks = new();
        private volatile bool _aiStopRequested;
        private readonly RobotLifecycleService _robotLifecycleService;
        private readonly LegacyScriptReloadCoordinator _legacyScriptReloadCoordinator;
        private static readonly IReadOnlyDictionary<string, string[]> MonsterNameAliases =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["沙巴克城门"] = new[] { "MainDoor" },
                ["MainDoor"] = new[] { "沙巴克城门" },
                ["沙巴克左城墙"] = new[] { "LeftWall" },
                ["LeftWall"] = new[] { "沙巴克左城墙" },
                ["沙巴克中城墙"] = new[] { "CenterWall" },
                ["CenterWall"] = new[] { "沙巴克中城墙" },
                ["沙巴克右城墙"] = new[] { "RightWall" },
                ["RightWall"] = new[] { "沙巴克右城墙" }
            };

        public UserEngine()
            : this(M2Share.OverloadProtection)
        {
        }

        internal UserEngine(GameOverloadProtection overloadProtection)
        {
            m_LoadPlaySection = new object();
            m_LoadPlayList = new List<TUserOpenInfo>(PersistenceWorldHandoffCapacity);
            _playerSpatialMembers = new SpatialMembershipList<TPlayObject>();
            m_PlayObjectList = _playerSpatialMembers;
            m_PlayObjectFreeList = new List<TPlayObject>();
            m_ChangeHumanDBGoldList = new List<TGoldChangeInfo>(PersistenceWorldHandoffCapacity);
            dwShowOnlineTick = HUtil32.GetTickCount();
            dwSendOnlineHumTime = HUtil32.GetTickCount();
            dwProcessMapDoorTick = HUtil32.GetTickCount();
            dwProcessMissionsTime = HUtil32.GetTickCount();
            dwRegenMonstersTick = HUtil32.GetTickCount();
            m_dwProcessLoadPlayTick = HUtil32.GetTickCount();
            m_nCurrMonGen = 0;
            m_nMonGenListPosition = 0;
            m_nMonGenCertListPosition = 0;
            m_nProcHumIDx = 0;
            m_nRegMonScriptTriggerDepth = 0;
            nProcessHumanLoopTime = 0;
            nMerchantPosition = 0;
            nNpcPosition = 0;
            StdItemList = new List<GoodItem>();
            MonsterList = new List<TMonInfo>();
            m_MonGenList = new LegacySpatialOrderList<MonGenInfo>(LegacySpatialOrder.SetSpawn);
            m_MagicList = new MutationTrackedList<TMagic>();
            m_AdminList = new List<TAdminInfo>();
            _merchantSpatialMembers = new SpatialMembershipList<Merchant>();
            m_MerchantList = _merchantSpatialMembers;
            _questNpcSpatialMembers = new SpatialMembershipList<NormNpc>();
            QuestNPCList = _questNpcSpatialMembers;
            m_ChangeServerList = new List<TSwitchDataInfo>();
            m_MagicEventList = new List<MagicEvent>();
            dwProcessMerchantTimeMin = 0;
            dwProcessMerchantTimeMax = 0;
            dwProcessNpcTimeMin = 0;
            dwProcessNpcTimeMax = 0;
            m_NewHumanList = new List<TPlayObject>();
            m_FullGateConnections = new List<GateSocketPair>();
            OldMagicList = new List<IList<TMagic>>();
            m_OtherUserNameList = new Dictionary<string, ServerGruopInfo>(StringComparer.OrdinalIgnoreCase);
            m_UserLogonList = new List<TAILogon>();
            _aiThreadLock = new object();
            _aiLogonListLock = new object();
            _worldCommandBuffersEnabled = WorldCommandBufferFeature.IsEnabled;
            RobotDecisionBudgetOptions decisionBudgetOptions = RobotDecisionBudgetOptions.FromEnvironment();
            int broadcastMaxBatchBytes = WorldOutputBatcher.MaxBatchBytesFromEnvironment();
            int broadcastMaxBatchMessages = WorldOutputBatcher.MaxBatchMessagesFromEnvironment();
            int maxMonsterSpawnsPerTick = GameRuntimeTuningCoordinator.MonsterSpawnLimitFromEnvironment();
            _robotDecisionBudgetScheduler = new RobotDecisionBudgetScheduler(decisionBudgetOptions);
            _worldTickStageBudgetTracker = new WorldTickStageBudgetTracker(
                WorldTickStageBudgetOptions.FromEnvironment(),
                OnWorldTickStageBudgetEvent);
            _worldCommandBuffer = WorldCommandBuffer.CreateFromEnvironment();
            _broadcastOutputEnabled = BroadcastOutputFeature.IsEnabled;
            _broadcastPayloadCache = new TickBroadcastPayloadCache(TickBroadcastPayloadCache.CapacityFromEnvironment());
            _worldOutputBatcher = new WorldOutputBatcher(
                broadcastMaxBatchBytes,
                broadcastMaxBatchMessages);
            _runtimeTuningCoordinator = new GameRuntimeTuningCoordinator(new GameRuntimeTuningValues(
                decisionBudgetOptions.MaxDecisionsPerTick,
                broadcastMaxBatchBytes,
                broadcastMaxBatchMessages,
                maxMonsterSpawnsPerTick));
            _manualRuntimeTuningValues = new GameRuntimeTuningValues(
                decisionBudgetOptions.MaxDecisionsPerTick,
                broadcastMaxBatchBytes,
                broadcastMaxBatchMessages,
                maxMonsterSpawnsPerTick);
            _overloadProtection = overloadProtection ?? throw new ArgumentNullException(nameof(overloadProtection));
            _overloadRuntimeProfile = _overloadProtection.CurrentAppliedProfile;
            ApplyEffectiveRuntimeTuningValues();
            _maxWorldInputsPerTick = WorldCommandBuffer.MaxInputsPerTickFromEnvironment();
            _maxWorldDomainCommandsPerTick = WorldCommandBuffer.MaxDomainCommandsPerTickFromEnvironment();
            _maxWorldOutputsPerTick = WorldCommandBuffer.MaxOutputsPerTickFromEnvironment();
            _worldInputExecutor = ExecuteWorldInput;
            _worldDomainCommandExecutor = ExecuteWorldDomainCommand;
            _worldOutputExecutor = ExecuteWorldOutput;
            _mapShardProductionEnabled = MapShardProductionFeature.Mode == MapShardProductionMode.Authority;
            _mapShardPocEnabled = MapShardPocFeature.IsEnabled;
            _crossMapTransactionsEnabled = _mapShardProductionEnabled || CrossMapTransactionFeature.IsEnabled;
            _userEngineThread = new Thread(PrcocessData) { IsBackground = true };
            _processAiThread = CreateAIThread();
            _aiPlayObjects = AIPlayObjectRegistry.CreateFromEnvironment();
            _aiStopRequested = false;
            _robotLifecycleService = new RobotLifecycleService(this);
            _legacyScriptReloadCoordinator = new LegacyScriptReloadCoordinator(
                M2Share.g_Config?.TxtScriptsReloadRequestCapacity ?? 512,
                M2Share.g_Config?.TxtScriptsReloadCompletionCapacity ?? 512);
            InitializeWorldObjectEcsShadow();
            InitializePlayerEcsProjection();
            InitializeVisibilityGrid();
            InitializeMonsterAiScheduler();
            InitializeBuffScheduler();
        }

        public int MonsterCount => nMonsterCount;
        public int OnlinePlayObject => GetOnlineHumCount();
        public int PlayObjectCount => GetUserCount();
        public int LoadPlayCount => GetLoadPlayCount();
        public int AILogonQueueCount
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiLogonListLock, 73, "GameSvr/UsrSystem/UsrEngn.cs :: _aiLogonListLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return m_UserLogonList.Count;
                    }
                }
            }
        }

        public int AIPlayObjectCount => _aiPlayObjects.Count;

        public int AIPlayObjectShardCount => _aiPlayObjects.ShardCount;

        internal bool MapShardMetricsEnabled => _mapShardProductionEnabled || _mapShardPocEnabled;

        internal bool MapShardProductionEnabled => _mapShardProductionEnabled;

        internal int MapShardWorkerCount => _mapShardWorkerPool?.WorkerCount ?? 0;

        internal int MapShardAssignedCount => _mapShardWorkerPool?.AssignedShardCount ?? 0;

        internal int MapShardQueueCapacityPerWorker => _mapShardWorkerPool?.QueueCapacity ?? 0;

        public bool IsAIThreadAlive
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiThreadLock, 74, "GameSvr/UsrSystem/UsrEngn.cs :: _aiThreadLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _processAiThread?.IsAlive == true;
                    }
                }
            }
        }

        public IEnumerable<TPlayObject> PlayObjects => m_PlayObjectList;

        public void Start()
        {
            EnsureMapShardRuntime();
            _userEngineThread.Start();
        }

        public void Stop()
        {
            Volatile.Write(ref _worldDomainHandoffStopped, 1);
            StopAIThread(TimeSpan.FromSeconds(2));
            StopThreadIfAlive(_userEngineThread, TimeSpan.FromSeconds(2), "UserEngine");
            _worldCommandBuffer.Stop();
            _pendingAIWorldTicks.Clear();
            _robotLifecycleService.Dispose();
            _legacyScriptReloadCoordinator.Dispose();
            _worldOutputBatcher.Dispose();
            DisposeMapShardRuntime();
            DisposeMonsterEcsShadow();
            DisposeWorldObjectEcsShadow();
            DisposePlayerEcsProjection();
            DisposeVisibilityGrid();
            DisposeBuffScheduler();
        }

        private static bool StopThreadIfAlive(Thread thread, TimeSpan timeout, string threadName)
        {
            if (thread?.IsAlive != true)
            {
                return true;
            }

            try
            {
                thread.Interrupt();
            }
            catch (ThreadStateException)
            {
            }

            var waitTimeout = timeout <= TimeSpan.Zero ? TimeSpan.FromSeconds(2) : timeout;
            if (thread.Join(waitTimeout))
            {
                return true;
            }

            M2Share.MainOutMessage("[" + threadName + "] 线程停止等待超时。");
            return false;
        }

        private Thread CreateAIThread()
        {
            return new Thread(ProcessAiPlayObjectData)
            {
                IsBackground = true,
                Name = "RobotPlayerAI"
            };
        }

        internal void MarkAIRuntimeStateDirty()
        {
            _robotLifecycleService.MarkRuntimeStateDirty();
        }

        internal RobotPlayerRuntimeStateResult FlushAIRuntimeStateSnapshot(bool force = false)
        {
            var result = _robotLifecycleService.FlushRuntimeStateSnapshot(force);
            if (result == null)
            {
                return null;
            }

            foreach (var warning in result.Warnings)
            {
                M2Share.MainOutMessage("[RobotState] WARN " + warning);
            }

            if (!result.Success)
            {
                foreach (var error in result.Errors)
                {
                    M2Share.MainOutMessage("[RobotState] ERROR " + error);
                }
            }

            return result;
        }

        internal RobotLifecycleService RobotLifecycle => _robotLifecycleService;
        public void Initialize()
        {
            M2Share.MainOutMessage("正在初始化NPC脚本...");
            MerchantInitialize();
            NpCinitialize();
            PreloadMarketScriptTemplates();
            RunStartupScriptOnce();
            M2Share.MainOutMessage("初始化NPC脚本完成...");
            for (var i = 0; i < m_MonGenList.Count; i++)
            {
                if (m_MonGenList[i] != null)
                    m_MonGenList[i].nRace = GetMonRace(m_MonGenList[i].sMonName);
            }
        }

        public bool RunStartupScriptOnce()
        {
            if (m_boStartupScriptExecuted)
            {
                return false;
            }

            m_boStartupScriptExecuted = true;
            var functionNpc = M2Share.g_FunctionNPC;
            if (functionNpc == null)
            {
                return false;
            }

            return functionNpc.RunStartupScriptPage();
        }

        private int GetMonRace(string sMonName)
        {
            return TryFindMonsterInfo(sMonName, out var monster) ? monster.btRace : -1;
        }

        private bool TryFindMonsterInfo(string requestedName, out TMonInfo monster)
        {
            if (TryFindMonsterInfoByExactName(requestedName, out monster))
            {
                return true;
            }

            foreach (var alias in GetMonsterNameAliases(requestedName))
            {
                if (TryFindMonsterInfoByExactName(alias, out monster))
                {
                    return true;
                }
            }

            monster = default;
            return false;
        }

        private bool TryFindMonsterInfoByExactName(string monsterName, out TMonInfo monster)
        {
            for (var i = 0; i < MonsterList.Count; i++)
            {
                monster = MonsterList[i];
                if (string.Equals(monster.sName, monsterName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            monster = default;
            return false;
        }

        internal static IEnumerable<string> GetMonsterNameCandidates(string monsterName)
        {
            if (string.IsNullOrWhiteSpace(monsterName))
            {
                yield break;
            }

            yield return monsterName;
            foreach (var alias in GetMonsterNameAliases(monsterName))
            {
                yield return alias;
            }
        }

        private static IEnumerable<string> GetMonsterNameAliases(string monsterName)
        {
            return !string.IsNullOrWhiteSpace(monsterName) && MonsterNameAliases.TryGetValue(monsterName, out var aliases)
                ? aliases
                : Array.Empty<string>();
        }

        private void MerchantInitialize()
        {
            Merchant Merchant;
            for (var i = m_MerchantList.Count - 1; i >= 0; i--)
            {
                Merchant = m_MerchantList[i];
                Merchant.m_PEnvir = M2Share.MapManager.FindMap(Merchant.m_sMapName);
                if (Merchant.m_PEnvir != null)
                {
                    Merchant.OnEnvirnomentChanged();
                    Merchant.Initialize();
                    if (Merchant.m_boAddtoMapSuccess && !Merchant.m_boIsHide)
                    {
                        M2Share.MainOutMessage("Merchant Initalize fail..." + Merchant.m_sCharName + ' ' +
                                               Merchant.m_sMapName + '(' +
                                               Merchant.m_nCurrX + ':' + Merchant.m_nCurrY + ')');
                        Merchant.ResetBuffSchedulerTracking();
                        m_MerchantList.RemoveAt(i);
                    }
                    else
                    {
                        Merchant.LoadMerchantScript();
                        Merchant.LoadNPCData();
                    }
                }
                else
                {
                    M2Share.MainOutMessage(Merchant.m_sCharName + " - Merchant Initalize fail... (m.PEnvir=nil)");
                    Merchant.ResetBuffSchedulerTracking();
                    m_MerchantList.RemoveAt(i);
                }
            }
        }

        private void NpCinitialize()
        {
            NormNpc NormNpc;
            for (var i = QuestNPCList.Count - 1; i >= 0; i--)
            {
                NormNpc = QuestNPCList[i];
                NormNpc.m_PEnvir = M2Share.MapManager.FindMap(NormNpc.m_sMapName);
                if (NormNpc.m_PEnvir != null)
                {
                    NormNpc.OnEnvirnomentChanged();
                    NormNpc.Initialize();
                    if (NormNpc.m_boAddtoMapSuccess && !NormNpc.m_boIsHide)
                    {
                        M2Share.MainOutMessage(NormNpc.m_sCharName + " Npc Initalize fail... ");
                        NormNpc.ResetBuffSchedulerTracking();
                        QuestNPCList.RemoveAt(i);
                    }
                    else
                    {
                        NormNpc.LoadNPCScript();
                    }
                }
                else
                {
                    M2Share.MainOutMessage(NormNpc.m_sCharName + " Npc Initalize fail... (npc.PEnvir=nil) ");
                    NormNpc.ResetBuffSchedulerTracking();
                    QuestNPCList.RemoveAt(i);
                }
            }
        }

        internal int PreloadMarketScriptTemplates()
        {
            if (!ScriptMainTickIsolation.IsEnabled)
            {
                return 0;
            }

            var probePath = LegacyScriptKey.BuildFilePath(M2Share.sMarket_Def, "__preload_probe__");
            var marketRoot = Path.GetDirectoryName(probePath);
            if (string.IsNullOrWhiteSpace(marketRoot) || !Directory.Exists(marketRoot))
            {
                return 0;
            }

            var loaded = 0;
            foreach (var filePath in Directory.EnumerateFiles(marketRoot, "*.txt", SearchOption.AllDirectories))
            {
                var relativePath = Path.GetRelativePath(marketRoot, filePath);
                var scriptName = Path.ChangeExtension(relativePath, null)
                    .Replace('\\', '/');
                if (LegacyScriptTemplateCache.Contains(M2Share.sMarket_Def, scriptName, merchantScript: true))
                {
                    loaded++;
                    continue;
                }

                try
                {
                    var detached = new Merchant();
                    if (M2Share.ScriptSystem.LoadScriptFile(
                            detached,
                            M2Share.sMarket_Def,
                            scriptName,
                            true) > 0
                        && LegacyScriptTemplateCache.Contains(
                            M2Share.sMarket_Def,
                            scriptName,
                            merchantScript: true))
                    {
                        loaded++;
                    }
                }
                catch (Exception exception)
                {
                    M2Share.MainOutMessage("[Scripts] 预载 Market_Def 脚本失败: "
                        + scriptName
                        + " - "
                        + exception.Message);
                }
            }

            M2Share.MainOutMessage("[Scripts] Market_Def 预解析模板完成: " + loaded);
            return loaded;
        }

        private int GetLoadPlayCount()
        {
            HUtil32.EnterCriticalSection(m_LoadPlaySection);
            try
            {
                return m_LoadPlayList.Count;
            }
            finally
            {
                HUtil32.LeaveCriticalSection(m_LoadPlaySection);
            }
        }

        private int GetOnlineHumCount()
        {
            return m_PlayObjectList.Count + AIPlayObjectCount;
        }

        private int GetUserCount()
        {
            return m_PlayObjectList.Count + AIPlayObjectCount;
        }

        private bool ProcessHumans_IsLogined(string sChrName, out string reason)
        {
            var result = false;
            reason = string.Empty;
            if (M2Share.FrontEngine.InSaveRcdList(sChrName))
            {
                result = true;
                reason = "角色记录仍在保存";
            }
            else
            {
                for (var i = 0; i < m_PlayObjectList.Count; i++)
                {
                    var playObject = m_PlayObjectList[i];
                    if (playObject != null && string.Compare(playObject.m_sCharName, sChrName, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        result = true;
                        reason = playObject.m_boGhost || playObject.m_boSoftClose || playObject.m_boEmergencyClose || playObject.m_boKickFlag
                            ? "旧角色正在退出"
                            : "旧角色仍在线";
                        break;
                    }
                }
            }
            return result;
        }

        private TPlayObject ProcessHumans_MakeNewHuman(TUserOpenInfo UserOpenInfo)
        {
            TPlayObject result = null;
            TPlayObject PlayObject = null;
            TSwitchDataInfo SwitchDataInfo = null;
            const string sExceptionMsg = "[Exception] TUserEngine::MakeNewHuman";
            const string sChangeServerFail1 = "chg-server-fail-1 [{0}] -> [{1}] [{2}]";
            const string sChangeServerFail2 = "chg-server-fail-2 [{0}] -> [{1}] [{2}]";
            const string sChangeServerFail3 = "chg-server-fail-3 [{0}] -> [{1}] [{2}]";
            const string sChangeServerFail4 = "chg-server-fail-4 [{0}] -> [{1}] [{2}]";
            const string sErrorEnvirIsNil = "[Error] PlayObject.PEnvir = nil";
        ReGetMap:
            try
            {
                PlayObject = new TPlayObject();
                if (!M2Share.g_Config.boVentureServer)
                {
                    UserOpenInfo.sChrName = string.Empty;
                    UserOpenInfo.LoadUser.nSessionID = 0;
                    SwitchDataInfo = GetSwitchData(UserOpenInfo.sChrName, UserOpenInfo.LoadUser.nSessionID);
                }
                else
                {
                    SwitchDataInfo = null;
                }
                Envirnoment Envir = null;
                if (SwitchDataInfo == null)
                {
                    GetHumData(PlayObject, ref UserOpenInfo.HumanRcd);
                    PlayObject.m_btRaceServer = Grobal2.RC_PLAYOBJECT;
                    if (string.IsNullOrEmpty(PlayObject.m_sHomeMap))
                    {
                        PlayObject.m_sHomeMap = GetHomeInfo(PlayObject.m_btJob, ref PlayObject.m_nHomeX, ref PlayObject.m_nHomeY);
                        PlayObject.m_sMapName = PlayObject.m_sHomeMap;
                        PlayObject.m_nCurrX = GetRandHomeX(PlayObject);
                        PlayObject.m_nCurrY = GetRandHomeY(PlayObject);
                        if (PlayObject.m_Abil.Level == 0)
                        {
                            var Abil = PlayObject.m_Abil;
                            Abil.Level = 1;
                            Abil.AC = 0;
                            Abil.MAC = 0;
                            Abil.DC = HUtil32.MakeLong(1, 2);
                            Abil.MC = HUtil32.MakeLong(1, 2);
                            Abil.SC = HUtil32.MakeLong(1, 2);
                            Abil.MP = 15;
                            Abil.HP = 15;
                            Abil.MaxHP = 15;
                            Abil.MaxMP = 15;
                            Abil.Exp = 0;
                            Abil.MaxExp = 100;
                            Abil.Weight = 0;
                            Abil.MaxWeight = 30;
                            PlayObject.m_boNewHuman = true;
                        }
                    }
                    Envir = M2Share.MapManager.GetMapInfo(M2Share.nServerIndex, PlayObject.m_sMapName);
                    if (Envir != null)
                    {
                        PlayObject.m_sMapFileName = Envir.m_sMapFileName;
                        if (Envir.Flag.boFight3Zone) // 是否在行会战争地图死亡
                        {
                            if (PlayObject.m_Abil.HP <= 0 && PlayObject.m_nFightZoneDieCount < 3)
                            {
                                PlayObject.m_Abil.HP = PlayObject.m_Abil.MaxHP;
                                PlayObject.m_Abil.MP = PlayObject.m_Abil.MaxMP;
                                PlayObject.m_boDieInFight3Zone = true;
                            }
                            else
                            {
                                PlayObject.m_nFightZoneDieCount = 0;
                            }
                        }
                    }
                    PlayObject.m_MyGuild = M2Share.GuildManager.MemberOfGuild(PlayObject.m_sCharName);
                    var userCastle = M2Share.CastleManager.InCastleWarArea(Envir, PlayObject.m_nCurrX, PlayObject.m_nCurrY);
                    if (Envir != null && userCastle != null && (userCastle.m_MapPalace == Envir || userCastle.IsUnderWar))
                    {
                        userCastle = M2Share.CastleManager.IsCastleMember(PlayObject);
                        if (userCastle == null)
                        {
                            PlayObject.m_sMapName = PlayObject.m_sHomeMap;
                            PlayObject.m_nCurrX = (short)(PlayObject.m_nHomeX - 2 + M2Share.RandomNumber.Random(5));
                            PlayObject.m_nCurrY = (short)(PlayObject.m_nHomeY - 2 + M2Share.RandomNumber.Random(5));
                        }
                        else
                        {
                            if (userCastle.m_MapPalace == Envir)
                            {
                                PlayObject.m_sMapName = userCastle.GetMapName();
                                PlayObject.m_nCurrX = userCastle.GetHomeX();
                                PlayObject.m_nCurrY = userCastle.GetHomeY();
                            }
                        }
                    }
                    if (PlayObject.nC4 <= 1 && PlayObject.m_Abil.Level >= 1) PlayObject.nC4 = 2;
                    if (M2Share.MapManager.FindMap(PlayObject.m_sMapName) == null) PlayObject.m_Abil.HP = 0;
                    if (PlayObject.m_Abil.HP <= 0)
                    {
                        PlayObject.ClearStatusTime();
                        if (PlayObject.PKLevel() < 2)
                        {
                            userCastle = M2Share.CastleManager.IsCastleMember(PlayObject);
                            if (userCastle != null && userCastle.IsUnderWar)
                            {
                                PlayObject.m_sMapName = userCastle.m_sHomeMap;
                                PlayObject.m_nCurrX = userCastle.GetHomeX();
                                PlayObject.m_nCurrY = userCastle.GetHomeY();
                            }
                            else
                            {
                                PlayObject.m_sMapName = PlayObject.m_sHomeMap;
                                PlayObject.m_nCurrX = (short)(PlayObject.m_nHomeX - 2 + M2Share.RandomNumber.Random(5));
                                PlayObject.m_nCurrY = (short)(PlayObject.m_nHomeY - 2 + M2Share.RandomNumber.Random(5));
                            }
                        }
                        else
                        {
                            PlayObject.m_sMapName = M2Share.g_Config.sRedDieHomeMap;// '3'
                            PlayObject.m_nCurrX = (short)(M2Share.RandomNumber.Random(13) + M2Share.g_Config.nRedDieHomeX);// 839
                            PlayObject.m_nCurrY = (short)(M2Share.RandomNumber.Random(13) + M2Share.g_Config.nRedDieHomeY);// 668
                        }
                        PlayObject.m_Abil.HP = 14;
                    }
                    PlayObject.AbilCopyToWAbil();
                    Envir = M2Share.MapManager.GetMapInfo(M2Share.nServerIndex, PlayObject.m_sMapName);//切换其他服务器
                    if (Envir == null)
                    {
                        PlayObject.m_nSessionID = UserOpenInfo.LoadUser.nSessionID;
                        PlayObject.m_nSocket = UserOpenInfo.LoadUser.nSocket;
                        PlayObject.m_nGateIdx = UserOpenInfo.LoadUser.nGateIdx;
                        PlayObject.m_nGSocketIdx = UserOpenInfo.LoadUser.nGSocketIdx;
                        PlayObject.m_WAbil = PlayObject.m_Abil;
                        PlayObject.m_nServerIndex = M2Share.MapManager.GetMapOfServerIndex(PlayObject.m_sMapName);
                        if (PlayObject.m_Abil.HP != 14)
                        {
                            M2Share.MainOutMessage(string.Format(sChangeServerFail1, new object[] { M2Share.nServerIndex, PlayObject.m_nServerIndex, PlayObject.m_sMapName }));
                        }
                        SendSwitchData(PlayObject, PlayObject.m_nServerIndex);
                        SendChangeServer(PlayObject, (byte)PlayObject.m_nServerIndex);
                        PlayObject = null;
                        return result;
                    }
                    PlayObject.m_sMapFileName = Envir.m_sMapFileName;
                    var nC = 0;
                    while (true)
                    {
                        if (Envir.CanWalk(PlayObject.m_nCurrX, PlayObject.m_nCurrY, true)) break;
                        PlayObject.m_nCurrX = (short)(PlayObject.m_nCurrX - 3 + M2Share.RandomNumber.Random(6));
                        PlayObject.m_nCurrY = (short)(PlayObject.m_nCurrY - 3 + M2Share.RandomNumber.Random(6));
                        nC++;
                        if (nC >= 5) break;
                    }
                    if (!Envir.CanWalk(PlayObject.m_nCurrX, PlayObject.m_nCurrY, true))
                    {
                        M2Share.MainOutMessage(string.Format(sChangeServerFail2,
                            new object[] { M2Share.nServerIndex, PlayObject.m_nServerIndex, PlayObject.m_sMapName }));
                        PlayObject.m_sMapName = M2Share.g_Config.sHomeMap;
                        Envir = M2Share.MapManager.FindMap(M2Share.g_Config.sHomeMap);
                        PlayObject.m_nCurrX = M2Share.g_Config.nHomeX;
                        PlayObject.m_nCurrY = M2Share.g_Config.nHomeY;
                    }
                    PlayObject.m_PEnvir = Envir;
                    PlayObject.OnEnvirnomentChanged();
                    if (PlayObject.m_PEnvir == null)
                    {
                        M2Share.MainOutMessage(sErrorEnvirIsNil);
                        goto ReGetMap;
                    }
                    else
                        PlayObject.m_boReadyRun = false;
                    PlayObject.m_sMapFileName = Envir.m_sMapFileName;
                }
                else
                {
                    GetHumData(PlayObject, ref UserOpenInfo.HumanRcd);
                    PlayObject.m_sMapName = SwitchDataInfo.sMap;
                    PlayObject.m_nCurrX = SwitchDataInfo.wX;
                    PlayObject.m_nCurrY = SwitchDataInfo.wY;
                    PlayObject.m_Abil = SwitchDataInfo.Abil;
                    PlayObject.m_WAbil = SwitchDataInfo.Abil;
                    LoadSwitchData(SwitchDataInfo, ref PlayObject);
                    DelSwitchData(SwitchDataInfo);
                    Envir = M2Share.MapManager.GetMapInfo(M2Share.nServerIndex, PlayObject.m_sMapName);
                    if (Envir != null)
                    {
                        M2Share.MainOutMessage(string.Format(sChangeServerFail3,
                            new object[] { M2Share.nServerIndex, PlayObject.m_nServerIndex, PlayObject.m_sMapName }));
                        PlayObject.m_sMapName = M2Share.g_Config.sHomeMap;
                        Envir = M2Share.MapManager.FindMap(M2Share.g_Config.sHomeMap);
                        PlayObject.m_nCurrX = M2Share.g_Config.nHomeX;
                        PlayObject.m_nCurrY = M2Share.g_Config.nHomeY;
                    }
                    else
                    {
                        if (!Envir.CanWalk(PlayObject.m_nCurrX, PlayObject.m_nCurrY, true))
                        {
                            M2Share.MainOutMessage(string.Format(sChangeServerFail4,
                                new object[] { M2Share.nServerIndex, PlayObject.m_nServerIndex, PlayObject.m_sMapName }));
                            PlayObject.m_sMapName = M2Share.g_Config.sHomeMap;
                            Envir = M2Share.MapManager.FindMap(M2Share.g_Config.sHomeMap);
                            PlayObject.m_nCurrX = M2Share.g_Config.nHomeX;
                            PlayObject.m_nCurrY = M2Share.g_Config.nHomeY;
                        }
                        PlayObject.AbilCopyToWAbil();
                        PlayObject.m_PEnvir = Envir;
                        PlayObject.OnEnvirnomentChanged();
                        if (PlayObject.m_PEnvir == null)
                        {
                            M2Share.MainOutMessage(sErrorEnvirIsNil);
                            goto ReGetMap;
                        }
                        else
                        {
                            PlayObject.m_boReadyRun = false;
                            PlayObject.m_boLoginNoticeOK = true;
                            PlayObject.bo6AB = true;
                        }
                    }
                }
                PlayObject.m_sUserID = UserOpenInfo.LoadUser.sAccount;
                ScriptAccountProfileService.TryQueueRefresh(PlayObject.m_sUserID);
                PlayObject.m_sIPaddr = UserOpenInfo.LoadUser.sIPaddr;
                PlayObject.m_sIPLocal = M2Share.GetIPLocal(PlayObject.m_sIPaddr);
                PlayObject.m_nSocket = UserOpenInfo.LoadUser.nSocket;
                PlayObject.m_nGSocketIdx = UserOpenInfo.LoadUser.nGSocketIdx;
                PlayObject.m_nGateIdx = UserOpenInfo.LoadUser.nGateIdx;
                PlayObject.m_nSessionID = UserOpenInfo.LoadUser.nSessionID;
                PlayObject.m_nPayMent = UserOpenInfo.LoadUser.nPayMent;
                PlayObject.m_nPayMode = UserOpenInfo.LoadUser.nPayMode;
                PlayObject.m_dwLoadTick = UserOpenInfo.LoadUser.dwNewUserTick;
                PlayObject.m_nSoftVersionDateEx = M2Share.GetExVersionNO(UserOpenInfo.LoadUser.nSoftVersionDate, ref PlayObject.m_nSoftVersionDate);
                result = PlayObject;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(ex.StackTrace);
            }
            return result;
        }

        private void ProcessHumans()
        {
            const string sExceptionMsg1 = "[Exception] TUserEngine::ProcessHumans -> Ready, Save, Load...";
            const string sExceptionMsg3 = "[Exception] TUserEngine::ProcessHumans ClosePlayer.Delete";
            WorldTickSnapshot tickSnapshot = WorldTickSnapshotContext.Current;
            int currentTick = tickSnapshot.TickCount;
            var dwCheckTime = HUtil32.GetTickCount();
            TPlayObject PlayObject;
            if ((currentTick - m_dwProcessLoadPlayTick) > 200)
            {
                m_dwProcessLoadPlayTick = currentTick;
                bool rejectNewHumanLogins = _overloadProtection.RejectNewHumanLogins;
                int overloadRejectedLogins = 0;
                try
                {
                    HUtil32.EnterCriticalSection(m_LoadPlaySection);
                    try
                    {
                        for (var i = 0; i < m_LoadPlayList.Count; i++)
                        {
                            TUserOpenInfo UserOpenInfo;
                            UserOpenInfo = m_LoadPlayList[i];
                            if (UserOpenInfo == null)
                            {
                                continue;
                            }

                            if (rejectNewHumanLogins)
                            {
                                overloadRejectedLogins++;
                                m_FullGateConnections.Add(new GateSocketPair(
                                    UserOpenInfo.LoadUser.nGateIdx,
                                    UserOpenInfo.LoadUser.nSocket,
                                    UserOpenInfo.LoadUser.nGSocketIdx,
                                    sendOutConnectMessage: true));
                            }
                            else if (M2Share.FrontEngine.IsFull())
                            {
                                m_FullGateConnections.Add(new GateSocketPair(
                                    UserOpenInfo.LoadUser.nGateIdx,
                                    UserOpenInfo.LoadUser.nSocket));
                            }
                            else if (ProcessHumans_IsLogined(UserOpenInfo.sChrName, out var loginWaitReason))
                            {
                                KickOnlineUser(UserOpenInfo.sChrName);
                                M2Share.FrontEngine.RetryLoadRcd(UserOpenInfo.LoadUser, loginWaitReason);
                            }
                            else
                            {
                                PlayObject = ProcessHumans_MakeNewHuman(UserOpenInfo);
                                if (PlayObject != null)
                                {
                                    if (PlayObject.m_boAI)
                                    {
                                        _aiPlayObjects.TryAdd(PlayObject);
                                    }
                                    else
                                    {
                                        m_PlayObjectList.Add(PlayObject);
                                    }
                                    m_NewHumanList.Add(PlayObject);
                                    SendServerGroupMsg(Grobal2.ISM_USERLOGON, M2Share.nServerIndex, PlayObject.m_sCharName);
                                }
                            }
                            m_LoadPlayList[i] = null;
                        }
                        m_LoadPlayList.Clear();
                        for (var i = 0; i < m_ChangeHumanDBGoldList.Count; i++)
                        {
                            var GoldChangeInfo = m_ChangeHumanDBGoldList[i];
                            PlayObject = GetPlayObject(GoldChangeInfo.sGameMasterName);
                            if (PlayObject != null)
                                PlayObject.GoldChange(GoldChangeInfo.sGetGoldUser, GoldChangeInfo.nGold);
                            GoldChangeInfo = null;
                        }
                        m_ChangeHumanDBGoldList.Clear();
                    }
                    finally
                    {
                        HUtil32.LeaveCriticalSection(m_LoadPlaySection);
                    }
                    _overloadProtection.RecordPendingHumanLoginsRejected(overloadRejectedLogins);
                    for (var i = 0; i < m_NewHumanList.Count; i++)
                    {
                        PlayObject = m_NewHumanList[i];
                        M2Share.GateManager.SetGateUserList(PlayObject.m_nGateIdx, PlayObject.m_nSocket, PlayObject);
                    }
                    m_NewHumanList.Clear();
                    for (var i = 0; i < m_FullGateConnections.Count; i++)
                    {
                        var connection = m_FullGateConnections[i];
                        if (connection.SendOutConnectMessage)
                        {
                            M2Share.GateManager.SendOutConnectMsg(
                                connection.GateIndex,
                                connection.Socket,
                                connection.SocketIndex);
                        }
                        M2Share.GateManager.CloseUser(connection.GateIndex, connection.Socket);
                    }
                    m_FullGateConnections.Clear();
                }
                catch (Exception e)
                {
                    M2Share.ErrorMessage(sExceptionMsg1);
                    M2Share.ErrorMessage(e.Message);
                }
            }

            //人工智障开始登陆
            if (AILogonQueueCount > 0)
            {
                if (currentTick - m_dwAILogonTick > 1000)
                {
                    m_dwAILogonTick = currentTick;
                    if (!_overloadProtection.AllowRobotLogin)
                    {
                        _overloadProtection.RecordRobotLoginDeferred();
                    }
                    else if (TryDequeueAILogon(out var AI))
                    {
                        RegenAIObject(AI);
                    }
                }
            }

            try
            {
                for (var i = 0; i < m_PlayObjectFreeList.Count; i++)
                {
                    PlayObject = m_PlayObjectFreeList[i];
                    if ((currentTick - PlayObject.m_dwGhostTick) > tickSnapshot.HumanFreeDelayTime)// 5 * 60 * 1000
                    {
                        m_PlayObjectFreeList[i] = null;
                        m_PlayObjectFreeList.RemoveAt(i);
                        break;
                    }
                    if (PlayObject.m_boSwitchData && PlayObject.m_boRcdSaved)
                    {
                        if (SendSwitchData(PlayObject, PlayObject.m_nServerIndex) || PlayObject.m_nWriteChgDataErrCount > 20)
                        {
                            PlayObject.m_boSwitchData = false;
                            PlayObject.m_boSwitchDataOK = true;
                            PlayObject.m_boSwitchDataSended = true;
                            PlayObject.m_dwChgDataWritedTick = currentTick;
                        }
                        else
                        {
                            PlayObject.m_nWriteChgDataErrCount++;
                        }
                    }
                    if (PlayObject.m_boSwitchDataSended && currentTick - PlayObject.m_dwChgDataWritedTick > 100)
                    {
                        PlayObject.m_boSwitchDataSended = false;
                        SendChangeServer(PlayObject, (byte)PlayObject.m_nServerIndex);
                    }
                }
            }
            catch
            {
                M2Share.MainOutMessage(sExceptionMsg3);
            }

            ProcessPlayerStageForValidation();

            nProcessHumanLoopTime++;
            M2Share.g_nProcessHumanLoopTime = nProcessHumanLoopTime;
            if (m_nProcHumIDx == 0)
            {
                nProcessHumanLoopTime = 0;
                M2Share.g_nProcessHumanLoopTime = nProcessHumanLoopTime;
                var dwUsrRotTime = HUtil32.GetTickCount() - M2Share.g_dwUsrRotCountTick;
                M2Share.dwUsrRotCountMin = dwUsrRotTime;
                M2Share.g_dwUsrRotCountTick = HUtil32.GetTickCount();
                if (M2Share.dwUsrRotCountMax < dwUsrRotTime) M2Share.dwUsrRotCountMax = dwUsrRotTime;
            }
            M2Share.g_nHumCountMin = HUtil32.GetTickCount() - dwCheckTime;
            if (M2Share.g_nHumCountMax < M2Share.g_nHumCountMin) M2Share.g_nHumCountMax = M2Share.g_nHumCountMin;
        }

        private void ProcessAiPlayObjectData()
        {
            const string sExceptionMsg8 = "[Exception] TUserEngine::ProcessHumans";
            try
            {
                ScheduleAIPlayObjectWorldInputs();
            }
            catch (ThreadInterruptedException)
            {
                M2Share.MainOutMessage("[AutoLogin] AI线程已请求停止。");
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage(sExceptionMsg8);
                M2Share.MainOutMessage(ex.StackTrace);
            }
            finally
            {
                StopAIConfigHotReloadWatcher();
            }
        }

        private void ScheduleAIPlayObjectWorldInputs()
        {
            while (!_aiStopRequested && M2Share.boStartReady)
            {
                var snapshot = SnapshotAIPlayObjectsForScheduling();
                if (snapshot.Count == 0)
                {
                    Thread.Sleep(30);
                    continue;
                }

                _robotDecisionBudgetScheduler.Schedule(
                    Volatile.Read(ref _currentWorldTick),
                    HUtil32.GetTickCount(),
                    snapshot,
                    TryScheduleAIWorldTick);
                Thread.Sleep(30);
            }
        }

        private bool ProcessAIPlayObjectLifecycleTick(TPlayObject playObject, int currentTick)
        {
            if (currentTick - playObject.m_dwRunTick <= playObject.m_nRunTime)
            {
                return false;
            }

            playObject.m_dwRunTick = currentTick;
            if (playObject.m_boGhost)
            {
                ReclaimAIPlayObject(playObject, closeGate: true, notifyServerGroup: true);
                return true;
            }

            if (!playObject.m_boLoginNoticeOK)
            {
                playObject.RunNotice();
                return false;
            }

            if (!playObject.m_boReadyRun)
            {
                playObject.m_boReadyRun = true;
                playObject.UserLogon();
                return false;
            }

            if ((currentTick - playObject.m_dwSearchTick) > playObject.m_dwSearchTime)
            {
                playObject.m_dwSearchTick = currentTick;
                playObject.SearchViewRange();
                playObject.GameTimeChanged();
            }
            playObject.Run();
            return false;
        }

        private void ProcessPlayObjectData()
        {
            try
            {
                WorldTickSnapshot tickSnapshot = WorldTickSnapshotContext.Current;
                int dwCurTick = tickSnapshot.TickCount;
                var nIdx = m_nProcHumIDx;
                var boCheckTimeLimit = false;
                var dwCheckTime = HUtil32.GetTickCount();
                while (true)
                {
                    if (m_PlayObjectList.Count <= nIdx) break;
                    var PlayObject = m_PlayObjectList[nIdx];
                    if (PlayObject == null)
                    {
                        continue;
                    }
                    if ((dwCurTick - PlayObject.m_dwRunTick) > PlayObject.m_nRunTime)
                    {
                        PlayObject.m_dwRunTick = dwCurTick;
                        if (!PlayObject.m_boGhost)
                        {
                            if (!PlayObject.m_boLoginNoticeOK)
                            {
                                PlayObject.RunNotice();
                            }
                            else
                            {
                                if (!PlayObject.m_boReadyRun)
                                {
                                    PlayObject.m_boReadyRun = true;
                                    PlayObject.UserLogon();
                                }
                                else
                                {
                                    if ((dwCurTick - PlayObject.m_dwSearchTick) > PlayObject.m_dwSearchTime)
                                    {
                                        PlayObject.m_dwSearchTick = dwCurTick;
                                        PlayObject.SearchViewRange();//搜索对像
                                        PlayObject.GameTimeChanged();//游戏时间改变
                                    }
                                    if ((dwCurTick - PlayObject.m_dwShowLineNoticeTick) > tickSnapshot.ShowLineNoticeTime)
                                    {
                                        PlayObject.m_dwShowLineNoticeTick = dwCurTick;
                                        if (M2Share.LineNoticeList.Count > PlayObject.m_nShowLineNoticeIdx)
                                        {
                                            var lineNoticeMsg = M2Share.g_ManageNPC.GetLineVariableText(PlayObject, M2Share.LineNoticeList[PlayObject.m_nShowLineNoticeIdx]);
                                            switch (lineNoticeMsg[0])
                                            {
                                                case 'R':
                                                    PlayObject.SysMsg(lineNoticeMsg.Substring(1, lineNoticeMsg.Length - 1), MsgColor.Red, MsgType.Notice);
                                                    break;
                                                case 'G':
                                                    PlayObject.SysMsg(lineNoticeMsg.Substring(1, lineNoticeMsg.Length - 1), MsgColor.Green, MsgType.Notice);
                                                    break;
                                                case 'B':
                                                    PlayObject.SysMsg(lineNoticeMsg.Substring(1, lineNoticeMsg.Length - 1), MsgColor.Blue, MsgType.Notice);
                                                    break;
                                                default:
                                                    PlayObject.SysMsg(lineNoticeMsg, (MsgColor)tickSnapshot.LineNoticeColor, MsgType.Notice);
                                                    break;
                                            }
                                        }
                                        PlayObject.m_nShowLineNoticeIdx++;
                                        if (M2Share.LineNoticeList.Count <= PlayObject.m_nShowLineNoticeIdx)
                                        {
                                            PlayObject.m_nShowLineNoticeIdx = 0;
                                        }
                                    }
                                    PlayObject.Run();
                                    if (!M2Share.FrontEngine.IsFull() && (dwCurTick - PlayObject.m_dwSaveRcdTick) > tickSnapshot.SaveHumanRecordTime)
                                    {
                                        PlayObject.m_dwSaveRcdTick = dwCurTick;
                                        PlayObject.DealCancelA();
                                        SaveHumanRcd(PlayObject);
                                    }
                                }
                            }
                        }
                        else
                        {
                            m_PlayObjectList.Remove(PlayObject);
                            PlayObject.Disappear();
                            AddToHumanFreeList(PlayObject);
                            PlayObject.DealCancelA();
                            SaveHumanRcd(PlayObject);
                            M2Share.GateManager.CloseUser(PlayObject.m_nGateIdx, PlayObject.m_nSocket);
                            SendServerGroupMsg(Grobal2.ISM_USERLOGOUT, M2Share.nServerIndex, PlayObject.m_sCharName);
                            continue;
                        }
                    }
                    nIdx++;
                    if ((HUtil32.GetTickCount() - dwCheckTime) > M2Share.g_dwHumLimit)
                    {
                        boCheckTimeLimit = true;
                        m_nProcHumIDx = nIdx;
                        break;
                    }
                }
                if (!boCheckTimeLimit) m_nProcHumIDx = 0;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[Exception] TUserEngine::ProcessHumans");
                M2Share.MainOutMessage(ex.StackTrace);
            }
        }

        private void ProcessMerchants()
        {
            if (_mapShardProductionEnabled)
            {
                ProcessMerchantsByMapShards();
                return;
            }

            var boProcessLimit = false;
            const string sExceptionMsg = "[Exception] TUserEngine::ProcessMerchants";
            var dwRunTick = HUtil32.GetTickCount();
            try
            {
                int dwCurrTick = WorldTickSnapshotContext.Current.TickCount;
                for (var i = nMerchantPosition; i < m_MerchantList.Count; i++)
                {
                    var merchantNpc = m_MerchantList[i];
                    if (!merchantNpc.m_boGhost)
                    {
                        if ((dwCurrTick - merchantNpc.m_dwRunTick) > merchantNpc.m_nRunTime)
                        {
                            if ((dwCurrTick - merchantNpc.m_dwSearchTick) > merchantNpc.m_dwSearchTime)
                            {
                                merchantNpc.m_dwSearchTick = dwCurrTick;
                                merchantNpc.SearchViewRange();
                            }
                            if ((dwCurrTick - merchantNpc.m_dwRunTick) > merchantNpc.m_nRunTime)
                            {
                                merchantNpc.m_dwRunTick = dwCurrTick;
                                merchantNpc.Run();
                            }
                        }
                    }
                    else
                    {
                        if ((dwCurrTick - merchantNpc.m_dwGhostTick) > 60 * 1000)
                        {
                            merchantNpc.ResetBuffSchedulerTracking();
                            merchantNpc = null;
                            m_MerchantList.RemoveAt(i);
                            break;
                        }
                    }
                    if ((HUtil32.GetTickCount() - dwRunTick) > M2Share.g_dwNpcLimit)
                    {
                        nMerchantPosition = i;
                        boProcessLimit = true;
                        break;
                    }
                }
                if (!boProcessLimit)
                {
                    nMerchantPosition = 0;
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
            dwProcessMerchantTimeMin = HUtil32.GetTickCount() - dwRunTick;
            if (dwProcessMerchantTimeMin > dwProcessMerchantTimeMax)
            {
                dwProcessMerchantTimeMax = dwProcessMerchantTimeMin;
            }
            if (dwProcessNpcTimeMin > dwProcessNpcTimeMax)
            {
                dwProcessNpcTimeMax = dwProcessNpcTimeMin;
            }
        }

        private void ProcessMissions()
        {

        }

        public int ProcessMonsters_GetZenTime(int dwTime)
        {
            int result;
            if (dwTime < 30 * 60 * 1000)
            {
                var d10 = (PlayObjectCount - M2Share.g_Config.nUserFull) / HUtil32._MAX(1, M2Share.g_Config.nZenFastStep);
                if (d10 > 0)
                {
                    if (d10 > 6) d10 = 6;
                    result = (int)(dwTime - Math.Round(dwTime / 10 * (double)d10));
                }
                else
                {
                    result = dwTime;
                }
            }
            else
            {
                result = dwTime;
            }
            return result;
        }

        private void ProcessMonsters()
        {
            if (_mapShardProductionEnabled)
            {
                ProcessMonstersByMapShards();
                return;
            }

            bool boCanCreate;
            var dwRunTick = HUtil32.GetTickCount();
            AnimalObject Monster = null;
            try
            {
                var boProcessLimit = false;
                WorldTickSnapshot tickSnapshot = WorldTickSnapshotContext.Current;
                int dwCurrentTick = tickSnapshot.TickCount;
                MonGenInfo MonGen = null;
                // 刷新怪物开始
                if (!M2Share.g_boStopM2MakeMon && (dwCurrentTick - dwRegenMonstersTick) > tickSnapshot.RegenMonstersTime)
                {
                    dwRegenMonstersTick = dwCurrentTick;
                    if (m_nCurrMonGen < m_MonGenList.Count)
                    {
                        MonGen = m_MonGenList[m_nCurrMonGen];
                    }
                    else if (m_MonGenList.Count > 0)
                    {
                        MonGen = m_MonGenList[0];
                    }
                    if (m_nCurrMonGen < m_MonGenList.Count - 1)
                    {
                        m_nCurrMonGen++;
                    }
                    else
                    {
                        m_nCurrMonGen = 0;
                    }
                    if (MonGen != null && !string.IsNullOrEmpty(MonGen.sMonName) && !tickSnapshot.VentureServer)
                    {
                        var nTemp = dwCurrentTick - MonGen.dwStartTick;
                        if (MonGen.dwStartTick == 0 || nTemp > ProcessMonsters_GetZenTime(MonGen.dwZenTime))
                        {
                            var nGenCount = MonGen.nActiveCount; //取已刷出来的怪数量
                            var boRegened = true;
                            var nGenModCount = (MonGen.nCount / tickSnapshot.MonsterGenerationRate) * 10;
                            var map = M2Share.MapManager.FindMap(MonGen.sMapName);
                            if (map == null || map.Flag.boNOHUMNOMON && map.HumCount <= 0)
                                boCanCreate = false;
                            else
                                boCanCreate = true;
                            if (nGenModCount > nGenCount && boCanCreate)// 增加 控制刷怪数量比例
                            {
                                boRegened = ProcessMonsterRespawn(MonGen, map, nGenCount, nGenModCount, nGenModCount - nGenCount);
                            }
                            if (boRegened)
                            {
                                MonGen.dwStartTick = dwCurrentTick;
                            }
                        }
                    }
                }
                // 刷新怪物结束
                var dwMonProcTick = HUtil32.GetTickCount();
                if (TryProcessScheduledMonsters(dwCurrentTick, dwCurrentTick, dwMonProcTick)) return;

                var i = 0;
                for (i = m_nMonGenListPosition; i < m_MonGenList.Count; i++)
                {
                    MonGen = m_MonGenList[i];
                    int nProcessPosition;
                    if (m_nMonGenCertListPosition < MonGen.CertList.Count)
                        nProcessPosition = m_nMonGenCertListPosition;
                    else
                        nProcessPosition = 0;
                    m_nMonGenCertListPosition = 0;
                    while (true)
                    {
                        if (nProcessPosition >= MonGen.CertList.Count)
                        {
                            break;
                        }
                        Monster = (AnimalObject)MonGen.CertList[nProcessPosition];
                        if (Monster != null)
                        {
                            if (!Monster.m_boGhost)
                            {
                                if ((dwCurrentTick - Monster.m_dwRunTick) > Monster.m_nRunTime)
                                {
                                    if (Monster.m_boDeath && Monster.m_boCanReAlive && Monster.m_boInvisible && (Monster.m_pMonGen != null))
                                    {
                                        if ((dwCurrentTick - Monster.m_dwReAliveTick) > M2Share.UserEngine.ProcessMonsters_GetZenTime(Monster.m_pMonGen.dwZenTime))
                                        {
                                            if (Monster.ReAliveEx(Monster.m_pMonGen))
                                            {
                                                Monster.m_dwReAliveTick = dwCurrentTick;
                                            }
                                        }
                                    }
                                    if (ShouldRunMonsterForMapActivity(Monster, dwCurrentTick))
                                    {
                                        Monster.m_dwRunTick = dwCurrentTick;
                                        if (!Monster.m_boIsVisibleActive && (Monster.m_nProcessRunCount < tickSnapshot.ProcessMonsterInterval))
                                        {
                                            Monster.m_nProcessRunCount++;
                                        }
                                        else
                                        {
                                            if ((dwCurrentTick - Monster.m_dwSearchTick) > Monster.m_dwSearchTime)
                                            {
                                                Monster.m_dwSearchTick = dwCurrentTick;
                                                if (!Monster.m_boDeath)
                                                {
                                                    Monster.SearchViewRange();
                                                }
                                                else
                                                {
                                                    Monster.SearchViewRange_Death();
                                                }
                                            }
                                            Monster.m_nProcessRunCount = 0;
                                            Monster.Run();
                                        }
                                    }
                                }
                                nMonsterProcessPostion++;
                            }
                            else
                            {
                                if ((dwCurrentTick - Monster.m_dwGhostTick) > 5 * 60 * 1000)
                                {
                                    Monster.ResetBuffSchedulerTracking();
                                    MonGen.CertList.RemoveAt(nProcessPosition);
                                    MonGen.CertCount--;
                                    Monster = null;
                                    continue;
                                }
                            }
                        }
                        nProcessPosition++;
                        if ((HUtil32.GetTickCount() - dwMonProcTick) > M2Share.g_dwMonLimit)
                        {
                            boProcessLimit = true;
                            m_nMonGenCertListPosition = nProcessPosition;
                            break;
                        }
                    }
                    if (boProcessLimit) break;
                }
                if (m_MonGenList.Count <= i)
                {
                    m_nMonGenListPosition = 0;
                    nMonsterCount = nMonsterProcessPostion;
                    nMonsterProcessPostion = 0;
                }
                if (!boProcessLimit)
                    m_nMonGenListPosition = 0;
                else
                    m_nMonGenListPosition = i;
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(e.StackTrace);
            }
        }

        /// <summary>
        /// 获取刷怪数量
        /// </summary>
        /// <param name="MonGen"></param>
        /// <returns></returns>
        private int GetGenMonCount(MonGenInfo MonGen)
        {
            var nCount = 0;
            TBaseObject BaseObject;
            for (var i = 0; i < MonGen.CertList.Count; i++)
            {
                BaseObject = MonGen.CertList[i];
                if (!BaseObject.m_boDeath && !BaseObject.m_boGhost)
                {
                    nCount++;
                }
            }
            return nCount;
        }

        private void ProcessNpcs()
        {
            if (_mapShardProductionEnabled)
            {
                ProcessNpcsByMapShards();
                return;
            }

            NormNpc NPC;
            var dwRunTick = HUtil32.GetTickCount();
            var boProcessLimit = false;
            try
            {
                int dwCurrTick = WorldTickSnapshotContext.Current.TickCount;
                for (var i = nNpcPosition; i < QuestNPCList.Count; i++)
                {
                    NPC = QuestNPCList[i];
                    if (!NPC.m_boGhost)
                    {
                        if ((dwCurrTick - NPC.m_dwRunTick) > NPC.m_nRunTime)
                        {
                            if ((dwCurrTick - NPC.m_dwSearchTick) > NPC.m_dwSearchTime)
                            {
                                NPC.m_dwSearchTick = dwCurrTick;
                                NPC.SearchViewRange();
                            }
                            if ((dwCurrTick - NPC.m_dwRunTick) > NPC.m_nRunTime)
                            {
                                NPC.m_dwRunTick = dwCurrTick;
                                NPC.Run();
                            }
                        }
                    }
                    else
                    {
                        if ((dwCurrTick - NPC.m_dwGhostTick) > 60 * 1000)
                        {
                            NPC.ResetBuffSchedulerTracking();
                            QuestNPCList.RemoveAt(i);
                            break;
                        }
                    }
                    if ((HUtil32.GetTickCount() - dwRunTick) > M2Share.g_dwNpcLimit)
                    {
                        nNpcPosition = i;
                        boProcessLimit = true;
                        break;
                    }
                }
                if (!boProcessLimit) nNpcPosition = 0;
            }
            catch
            {
                M2Share.MainOutMessage("[Exceptioin] TUserEngine.ProcessNpcs");
            }
            dwProcessNpcTimeMin = HUtil32.GetTickCount() - dwRunTick;
            if (dwProcessNpcTimeMin > dwProcessNpcTimeMax) dwProcessNpcTimeMax = dwProcessNpcTimeMin;
        }

        public TBaseObject RegenMonsterByName(string sMap, short nX, short nY, string sMonName)
        {
            Envirnoment targetMap = M2Share.MapManager.FindMap(sMap);
            Envirnoment currentShard = MapShardExecutionContext.CurrentMap;
            if (_mapShardProductionEnabled && currentShard != null && targetMap != null
                && !ReferenceEquals(currentShard, targetMap))
            {
                long sourceTick = Volatile.Read(ref _currentWorldTick);
                TryEnqueueMapShardDomainCommand(
                    sourceTick,
                    "map-shard-monster-spawn",
                    (currentShard.sMapName ?? string.Empty) + "->" + (sMap ?? string.Empty),
                    () => RegenMonsterByName(sMap, nX, nY, sMonName));
                return null;
            }

            TBaseObject result;
            var nRace = GetMonRace(sMonName);
            var BaseObject = AddBaseObject(sMap, nX, nY, nRace, sMonName);
            if (BaseObject != null)
            {
                var n18 = -1;
                for (int index = m_MonGenList.Count - 1; index >= 0; index--)
                {
                    MonGenInfo candidate = m_MonGenList[index];
                    if (ReferenceEquals(candidate?.Envir, targetMap)
                        || string.Equals(candidate?.sMapName, targetMap?.sMapName, StringComparison.OrdinalIgnoreCase))
                    {
                        n18 = index;
                        break;
                    }
                }
                if (n18 < 0) n18 = m_MonGenList.Count - 1;
                if (n18 < 0) n18 = 0;
                if (m_MonGenList.Count > n18)
                {
                    var MonGen = m_MonGenList[n18];
                    MonGen.CertList.Add(BaseObject);
                    MonGen.CertCount++;
                    RegisterMonsterAi(BaseObject, MonGen);
                    M2Share.CSharpScriptManager?.TryHandleMonsterSpawn(BaseObject, MonGen);
                }
                else
                {
                    M2Share.CSharpScriptManager?.TryHandleMonsterSpawn(BaseObject, null);
                }
                BaseObject.m_PEnvir.AddObject(BaseObject);
                BaseObject.m_boAddToMaped = true;
            }
            result = BaseObject;
            return result;
        }

        public void Run()
        {
            const string sExceptionMsg = "[Exception] TUserEngine::Run";
            try
            {
                if ((HUtil32.GetTickCount() - dwShowOnlineTick) > M2Share.g_Config.dwConsoleShowUserCountTime)
                {
                    dwShowOnlineTick = HUtil32.GetTickCount();
                    M2Share.NoticeManager.LoadingNotice();
                    M2Share.MainOutMessage("在线数: " + PlayObjectCount);
                }
                if ((HUtil32.GetTickCount() - dwSendOnlineHumTime) > 10000)
                {
                    dwSendOnlineHumTime = HUtil32.GetTickCount();
                    IdSrvClient.Instance.SendOnlineHumCountMsg(OnlinePlayObject);
                }

                M2Share.RuntimeServices.Ectypes?.Run();
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(e.Message);
            }
        }

        public GoodItem GetStdItem(int nItemIdx)
        {
            GoodItem result = null;
            nItemIdx -= 1;
            if (nItemIdx >= 0 && StdItemList.Count > nItemIdx)
            {
                result = StdItemList[nItemIdx];
                if (result.Name == "") result = null;
            }
            return result;
        }

        public GoodItem GetStdItem(string sItemName)
        {
            return TryFindStdItemByNameOrAlias(sItemName, out _, out var stdItem) ? stdItem : null;
        }

        private bool TryFindStdItemByNameOrAlias(string itemName, out int foundIndex, out GoodItem foundStdItem)
        {
            foundIndex = -1;
            foundStdItem = null;

            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            if (TryFindStdItemByExactName(itemName, out foundIndex, out foundStdItem))
            {
                return true;
            }

            return LegacyStandardItemAliases.TryGetCanonicalName(itemName, out var canonicalName)
                && TryFindStdItemByExactName(canonicalName, out foundIndex, out foundStdItem);
        }

        private bool TryFindStdItemByExactName(string itemName, out int foundIndex, out GoodItem foundStdItem)
        {
            foundIndex = -1;
            foundStdItem = null;
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            for (var i = 0; i < StdItemList.Count; i++)
            {
                var stdItem = StdItemList[i];
                if (stdItem == null || string.IsNullOrWhiteSpace(stdItem.Name))
                {
                    continue;
                }

                if (!stdItem.Name.Equals(itemName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                foundIndex = i;
                foundStdItem = stdItem;
                return true;
            }

            return false;
        }

        public int GetStdItemWeight(int nItemIdx)
        {
            int result = 0;
            nItemIdx -= 1;
            if (nItemIdx >= 0 && StdItemList.Count > nItemIdx)
            {
                result = StdItemList[nItemIdx].Weight;
            }
            return result;
        }

        public string GetStdItemName(int nItemIdx)
        {
            var result = "";
            nItemIdx -= 1;
            if (nItemIdx >= 0 && StdItemList.Count > nItemIdx)
            {
                result = StdItemList[nItemIdx].Name;
            }
            return result;
        }

        public bool FindOtherServerUser(string sName, ref int nServerIndex)
        {
            if (m_OtherUserNameList.TryGetValue(sName, out var groupServer))
            {
                nServerIndex = groupServer.nServerIdx;
                Console.WriteLine($"玩家在[{nServerIndex}]服务器上.");
                return true;
            }
            return false;
        }

        public void CryCry(short wIdent, Envirnoment pMap, int nX, int nY, int nWide, byte btFColor, byte btBColor, string sMsg)
        {
            if (TryProcessCryCrySpatial(wIdent, pMap, nX, nY, nWide, btFColor, btBColor, sMsg))
            {
                return;
            }

            TPlayObject PlayObject;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (!PlayObject.m_boGhost && PlayObject.m_PEnvir == pMap && PlayObject.m_boBanShout &&
                    Math.Abs(PlayObject.m_nCurrX - nX) < nWide && Math.Abs(PlayObject.m_nCurrY - nY) < nWide)
                    PlayObject.SendMsg(null, wIdent, 0, btFColor, btBColor, 0, sMsg);
            }
        }

        /// <summary>
        /// 计算怪物掉落物品
        /// 即创建怪物对象的时候已经算好要掉落的物品和属性
        /// </summary>
        /// <returns></returns>
        private void MonGetRandomItems(TBaseObject mon)
        {
            IList<TMonItem> ItemList = null;
            if (TryFindMonsterInfo(mon.m_sCharName, out var monster))
            {
                ItemList = monster.ItemList;
            }

            if (ItemList != null)
            {
                for (var i = 0; i < ItemList.Count; i++)
                {
                    ProcessMonDropEntry(mon, ItemList[i]);
                }
            }
        }

        private void ProcessMonDropEntry(TBaseObject mon, TMonItem monItem)
        {
            if (monItem == null)
            {
                return;
            }

            if (monItem is GameSvr.Scripting.CSharpDropGroupRuntimeItem groupItem)
            {
                ProcessCSharpDropGroup(mon, groupItem);
                return;
            }

            if (TryRollMonDropItem(mon, monItem))
            {
                ApplyMonDropItem(mon, monItem);
            }
        }

        private void ProcessCSharpDropGroup(TBaseObject mon, GameSvr.Scripting.CSharpDropGroupRuntimeItem groupItem)
        {
            var itemCandidates = new List<CSharpDropCandidate>();
            var goldCandidates = new List<GameSvr.Scripting.CSharpDropRuntimeItem>();
            CollectCSharpDropGroupCandidates(mon, groupItem, itemCandidates, goldCandidates);

            for (var i = 0; i < goldCandidates.Count; i++)
            {
                ApplyMonDropItem(mon, goldCandidates[i]);
            }

            for (var i = 0; i < itemCandidates.Count; i++)
            {
                ApplyMonDropItem(mon, itemCandidates[i].Item, itemCountOverride: 1);
            }
        }

        private bool CollectCSharpDropGroupCandidates(
            TBaseObject mon,
            GameSvr.Scripting.CSharpDropGroupRuntimeItem groupItem,
            IList<CSharpDropCandidate> itemCandidates,
            IList<GameSvr.Scripting.CSharpDropRuntimeItem> goldCandidates)
        {
            if (!TryRollMonDropItem(mon, groupItem))
            {
                return false;
            }

            var localItems = new List<CSharpDropCandidate>();
            var producedAny = false;

            for (var i = 0; i < groupItem.Children.Count; i++)
            {
                var child = groupItem.Children[i];
                if (child == null)
                {
                    continue;
                }

                var beforeItems = localItems.Count;
                var beforeGold = goldCandidates.Count;

                if (child is GameSvr.Scripting.CSharpDropGroupRuntimeItem childGroup)
                {
                    var childItems = new List<CSharpDropCandidate>();
                    if (CollectCSharpDropGroupCandidates(mon, childGroup, childItems, goldCandidates))
                    {
                        for (var childIndex = 0; childIndex < childItems.Count; childIndex++)
                        {
                            var candidate = childItems[childIndex];
                            localItems.Add(groupItem.Random
                                ? new CSharpDropCandidate(candidate.Item, childGroup.RuntimeWeight)
                                : candidate);
                        }
                    }
                }
                else if (TryRollMonDropItem(mon, child))
                {
                    if (IsGoldDrop(child))
                    {
                        goldCandidates.Add(child);
                    }
                    else
                    {
                        var count = Math.Max(1, child.RuntimeItemCount);
                        for (var repeat = 0; repeat < count; repeat++)
                        {
                            localItems.Add(new CSharpDropCandidate(child, child.RuntimeWeight));
                        }
                    }
                }

                producedAny = producedAny || localItems.Count > beforeItems || goldCandidates.Count > beforeGold;
                if (producedAny && groupItem.First)
                {
                    break;
                }
            }

            if (groupItem.Random)
            {
                var selected = SelectWeightedDropCandidate(localItems);
                if (selected != null)
                {
                    itemCandidates.Add(selected);
                }
            }
            else
            {
                for (var i = 0; i < localItems.Count; i++)
                {
                    itemCandidates.Add(localItems[i]);
                }
            }

            return producedAny;
        }

        private bool TryRollMonDropItem(TBaseObject mon, TMonItem monItem)
        {
            if (monItem == null || monItem.MaxPoint <= 0)
            {
                return false;
            }

            if (monItem is GameSvr.Scripting.CSharpDropRuntimeItem csharpDropItem &&
                !csharpDropItem.ShouldAttempt(mon))
            {
                return false;
            }

            var dropRate = GameSvr.Scripting.EconomyRateHooks.ResolveDropRate(
                null,
                monItem.SelPoint,
                monItem.MaxPoint,
                "monster:" + (mon?.m_sCharName ?? string.Empty) + "/" + (monItem.ItemName ?? string.Empty));
            if (dropRate.Decision != GameSvr.Scripting.ScriptHookResult.Continue && dropRate.FinalAmount <= 0)
            {
                return false;
            }

            return M2Share.RandomNumber.Random(monItem.MaxPoint) <= dropRate.FinalAmount;
        }

        private void ApplyMonDropItem(TBaseObject mon, TMonItem monItem, int itemCountOverride = -1)
        {
            if (mon == null || monItem == null)
            {
                return;
            }

            if (IsGoldDrop(monItem))
            {
                mon.m_nGold = mon.m_nGold + monItem.Count / 2 + M2Share.RandomNumber.Random(monItem.Count);
                return;
            }

            var itemCount = itemCountOverride >= 0
                ? Math.Max(1, itemCountOverride)
                : monItem is GameSvr.Scripting.CSharpDropRuntimeItem runtimeItem
                    ? runtimeItem.RuntimeItemCount
                    : 1;

            for (var i = 0; i < itemCount; i++)
            {
                TUserItem UserItem = null;
                if (!CopyToUserItemFromName(monItem.ItemName, ref UserItem))
                {
                    continue;
                }

                UserItem.Dura = (ushort)HUtil32.Round(UserItem.DuraMax / 100 * (20 + M2Share.RandomNumber.Random(80)));
                var StdItem = GetStdItem(UserItem.wIndex);
                if (StdItem == null) continue;
                if (!StdItem.HandleReferenceRandomStats(UserItem)
                    && M2Share.RandomNumber.Random(M2Share.g_Config.nMonRandomAddValue) == 0)
                {
                    StdItem.RandomUpgradeItem(UserItem);
                }
                if (HotPathValueSets.IsEquipmentValueMode(StdItem.StdMode))
                {
                    if (StdItem.Shape == 130 || StdItem.Shape == 131 || StdItem.Shape == 132)
                    {
                        StdItem.RandomUpgradeUnknownItem(UserItem);
                    }
                }
                mon.m_ItemList.Add(UserItem);
            }
        }

        private static bool IsGoldDrop(TMonItem monItem)
        {
            return string.Compare(monItem?.ItemName, Grobal2.sSTRING_GOLDNAME, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private static CSharpDropCandidate SelectWeightedDropCandidate(IList<CSharpDropCandidate> candidates)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return null;
            }

            var totalWeight = 0;
            for (var i = 0; i < candidates.Count; i++)
            {
                totalWeight += candidates[i]?.Weight ?? 1;
            }

            if (totalWeight <= 0)
            {
                return candidates[0];
            }

            var roll = M2Share.RandomNumber.Random(totalWeight);
            for (var i = 0; i < candidates.Count; i++)
            {
                roll -= candidates[i]?.Weight ?? 1;
                if (roll >= 0)
                {
                    continue;
                }

                return candidates[i];
            }

            return candidates[candidates.Count - 1];
        }

        private sealed class CSharpDropCandidate
        {
            public CSharpDropCandidate(GameSvr.Scripting.CSharpDropRuntimeItem item, int weight)
            {
                Item = item;
                Weight = Math.Max(1, weight);
            }

            public GameSvr.Scripting.CSharpDropRuntimeItem Item { get; }
            public int Weight { get; }
        }

        public bool CopyToUserItemFromName(string sItemName, ref TUserItem Item)
        {
            if (string.IsNullOrEmpty(sItemName)) return false;

            // Fast path: exact match, then explicit legacy alias match.
            TryFindStdItemByNameOrAlias(sItemName, out var foundIndex, out var foundStd);

            // Fallback: normalized match (useful for GM commands like "@制造 攻杀剑术" when the std item name is "攻杀剑术(书)"/"攻杀剑术技能书"...).
            if (foundIndex < 0)
            {
                string needle = NormalizeMakeItemName(sItemName);
                if (!string.IsNullOrEmpty(needle))
                {
                    List<int> matches = null;
                    for (var i = 0; i < StdItemList.Count; i++)
                    {
                        var StdItem = StdItemList[i];
                        if (StdItem == null || string.IsNullOrEmpty(StdItem.Name))
                            continue;

                        if (!NormalizeMakeItemName(StdItem.Name).Equals(needle, StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (foundIndex < 0)
                        {
                            foundIndex = i;
                            foundStd = StdItem;
                        }
                        else
                        {
                            matches ??= new List<int>(4) { foundIndex };
                            matches.Add(i);
                        }
                    }

                    // If normalization produced multiple matches, only resolve when it looks like a skill book request.
                    if (matches is { Count: > 1 })
                    {
                        TMagic magic = FindMagic(sItemName) ?? FindMagicByNormalizedName(needle);
                        if (magic == null)
                            return false; // still ambiguous (non-skill) -> keep previous behaviour

                        int bestIndex = -1;
                        for (int mi = 0; mi < matches.Count; mi++)
                        {
                            int idx = matches[mi];
                            if ((uint)idx >= (uint)StdItemList.Count)
                                continue;

                            GoodItem cand = StdItemList[idx];
                            if (cand == null)
                                continue;

                            // Prefer actual book items (StdMode=4).
                            if (cand.StdMode != 4)
                                continue;

                            if (bestIndex < 0)
                                bestIndex = idx;

                            // Prefer the exact magic name if present.
                            if (!string.IsNullOrEmpty(cand.Name) &&
                                cand.Name.Equals(magic.sMagicName, StringComparison.OrdinalIgnoreCase))
                            {
                                bestIndex = idx;
                                break;
                            }
                        }

                        if (bestIndex < 0)
                            return false;

                        foundIndex = bestIndex;
                        foundStd = StdItemList[bestIndex];
                    }
                }
            }

            // Extra fallback for skill books: if the GM provided a magic name but the std item uses a different naming style,
            // try to locate a book item that contains the magic name.
            if (foundIndex < 0)
            {
                TMagic magic = FindMagic(sItemName) ?? FindMagicByNormalizedName(sItemName);
                if (magic != null && !string.IsNullOrWhiteSpace(magic.sMagicName))
                {
                    string magicNeedle = NormalizeMakeItemName(magic.sMagicName);
                    int bestIndex = -1;
                    int bestNameLen = int.MaxValue;

                    for (var i = 0; i < StdItemList.Count; i++)
                    {
                        var StdItem = StdItemList[i];
                        if (StdItem == null || string.IsNullOrWhiteSpace(StdItem.Name))
                            continue;

                        // Prefer actual books, but allow other "book-like" items as fallback.
                        bool bookLike = StdItem.StdMode == 4 ||
                                        StdItem.Name.Contains('书') ||
                                        StdItem.Name.Contains("技能") ||
                                        StdItem.Name.Contains("秘籍");
                        if (!bookLike)
                            continue;

                        bool match = StdItem.Name.IndexOf(magic.sMagicName, StringComparison.OrdinalIgnoreCase) >= 0;
                        if (!match && !string.IsNullOrEmpty(magicNeedle))
                        {
                            string cand = NormalizeMakeItemName(StdItem.Name);
                            match = cand.Equals(magicNeedle, StringComparison.OrdinalIgnoreCase) ||
                                    cand.IndexOf(magicNeedle, StringComparison.OrdinalIgnoreCase) >= 0;
                        }

                        if (!match)
                            continue;

                        int nameLen = StdItem.Name.Length;
                        if (StdItem.StdMode == 4)
                        {
                            // Prefer book stdmode and shortest name to reduce ambiguity.
                            if (bestIndex < 0 || bestNameLen > nameLen || StdItem.Name.Equals(magic.sMagicName, StringComparison.OrdinalIgnoreCase))
                            {
                                bestIndex = i;
                                bestNameLen = nameLen;
                            }
                        }
                        else if (bestIndex < 0)
                        {
                            bestIndex = i;
                            bestNameLen = nameLen;
                        }
                    }

                    if (bestIndex >= 0)
                    {
                        foundIndex = bestIndex;
                        foundStd = StdItemList[bestIndex];
                    }
                }
            }

            // Final fallback for missing skill-book std items:
            // If the requested name matches a magic name, create a "dynamic" book item by reusing any StdMode=4 template
            // and embedding MagicID into btValue[0..1] (btValue[13]==2). Name rendering & book-reading will resolve it via MagicID.
            bool dynamicSkillBook = false;
            ushort dynamicMagicId = 0;
            if (foundIndex < 0)
            {
                TMagic magic = FindMagic(sItemName) ?? FindMagicByNormalizedName(sItemName);
                if (magic != null && magic.wMagicID != 0)
                {
                    for (var i = 0; i < StdItemList.Count; i++)
                    {
                        var StdItem = StdItemList[i];
                        if (StdItem == null)
                            continue;
                        if (StdItem.StdMode != 4)
                            continue;

                        foundIndex = i;
                        foundStd = StdItem;
                        dynamicSkillBook = true;
                        dynamicMagicId = magic.wMagicID;
                        break;
                    }
                }
            }

            if (!CopyToUserItemFromIndex(foundIndex + 1, ref Item))
                return false;

            if (dynamicSkillBook)
            {
                Item.btValue[13] = 2;
                Item.btValue[0] = (byte)(dynamicMagicId & 0xFF);
                Item.btValue[1] = (byte)((dynamicMagicId >> 8) & 0xFF);
            }
            return true;
        }

        public bool CopyToUserItemFromIndex(int itemIndex, ref TUserItem item)
        {
            if (itemIndex <= 0 || itemIndex > ushort.MaxValue)
            {
                return false;
            }

            var stdItem = GetStdItem(itemIndex);
            if (stdItem == null || string.IsNullOrEmpty(stdItem.Name))
            {
                return false;
            }

            if (item == null)
            {
                item = new TUserItem();
            }

            if (item.btValue == null || item.btValue.Length != 14)
            {
                item.btValue = new byte[14];
            }
            else
            {
                Array.Clear(item.btValue, 0, item.btValue.Length);
            }

            item.wIndex = (ushort)itemIndex;
            item.MakeIndex = M2Share.GetItemNumber();
            item.Dura = stdItem.DuraMax;
            item.DuraMax = stdItem.DuraMax;
            return true;
        }

        public int GiveReferenceStartItems(TPlayObject player)
        {
            if (player == null || player.m_ItemList == null)
            {
                return 0;
            }

            var given = 0;
            var givenIndexes = new HashSet<int>();
            for (var i = 0; i < StdItemList.Count; i++)
            {
                var origin = StdItemList[i];
                if (origin == null || string.IsNullOrEmpty(origin.Name) || !origin.StartItem)
                {
                    continue;
                }

                if (!origin.IsClassAllowed(player.m_btJob) || !origin.IsGenderAllowed(player.m_btGender))
                {
                    continue;
                }

                var itemIndex = ResolveReferenceStartItemIndex(origin, i, player.m_btJob, player.m_btGender, player.m_Abil?.Level ?? 0);
                if (!givenIndexes.Add(itemIndex))
                {
                    continue;
                }

                TUserItem userItem = null;
                if (!CopyToUserItemFromIndex(itemIndex, ref userItem) || userItem == null)
                {
                    givenIndexes.Remove(itemIndex);
                    continue;
                }

                player.m_ItemList.Add(userItem);
                given++;
            }

            return given;
        }

        public bool HasReferenceStartItems()
        {
            for (var i = 0; i < StdItemList.Count; i++)
            {
                var item = StdItemList[i];
                if (item != null && item.StartItem)
                {
                    return true;
                }
            }

            return false;
        }

        public int ResolveReferenceStartItemIndex(GoodItem origin, int originIndex, byte job, PlayGender gender, int level)
        {
            if (origin == null)
            {
                return 0;
            }

            var resolvedIndex = originIndex + 1;
            if (!origin.ClassBased && !origin.LevelBased)
            {
                return resolvedIndex;
            }

            var requiredClassFlag = GoodItem.GetRequiredClassFlag(job);
            var bestRequiredAmount = GetReferenceLevelRequirement(origin);
            var bestIndex = resolvedIndex;

            for (var i = 0; i < StdItemList.Count; i++)
            {
                var candidate = StdItemList[i];
                if (candidate == null || string.IsNullOrEmpty(candidate.Name))
                {
                    continue;
                }

                if (!candidate.Name.StartsWith(origin.Name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (candidate.RequiredGender != origin.RequiredGender)
                {
                    continue;
                }

                if (origin.ClassBased && !MatchesReferenceClassBranch(candidate, requiredClassFlag))
                {
                    continue;
                }

                var candidateHasLevelRequirement = TryGetReferenceLevelRequirement(candidate, out var candidateRequiredAmount);
                if (origin.LevelBased
                    && (!candidateHasLevelRequirement
                        || candidateRequiredAmount > level
                        || (origin.ClassBased
                            ? bestRequiredAmount > candidateRequiredAmount
                            : bestRequiredAmount >= candidateRequiredAmount)))
                {
                    continue;
                }

                bestRequiredAmount = candidateRequiredAmount;
                bestIndex = i + 1;
                if (origin.ClassBased && !origin.LevelBased)
                {
                    break;
                }
            }

            return bestIndex;
        }

        private static bool MatchesReferenceClassBranch(GoodItem candidate, int requiredClassFlag)
        {
            return requiredClassFlag != 0 && candidate.RequiredClass == requiredClassFlag;
        }

        private static int GetReferenceLevelRequirement(GoodItem item)
        {
            return TryGetReferenceLevelRequirement(item, out var requiredAmount)
                ? requiredAmount
                : 0;
        }

        private static bool TryGetReferenceLevelRequirement(GoodItem item, out int requiredAmount)
        {
            requiredAmount = 0;
            if (item == null)
            {
                return false;
            }

            if (item.ReferenceRequiredType != GoodItem.ReferenceRequiredTypeUnavailable)
            {
                if (item.ReferenceRequiredType != GoodItem.ReferenceRequiredTypeLevel)
                {
                    return false;
                }

                requiredAmount = Math.Max(0, item.ReferenceRequiredAmount);
                return true;
            }

            if (item.Need != 0)
            {
                return false;
            }

            requiredAmount = item.NeedLevel;
            return true;
        }

        private static string NormalizeMakeItemName(string name)
        {
            return ItemNameNormalizer.NormalizeForLookup(name);
        }

        private TMagic FindMagicByNormalizedName(string name)
        {
            MagicMetadataCatalog catalog = GetCurrentMagicMetadataCatalog();
            return catalog.TryGetByNormalizedName(name, out TMagic magic) ? magic : null;
        }

        internal bool EnqueueUserMessage(TPlayObject playObject, ClientPacket packet, string payload)
        {
            return _worldCommandBuffer.TryEnqueueInput(
                Volatile.Read(ref _currentWorldTick),
                playObject,
                packet,
                payload);
        }

        internal long CurrentWorldTick => Volatile.Read(ref _currentWorldTick);

        internal int PendingWorldInputCountForValidation => _worldCommandBuffer.InputCount;

        internal bool EnqueueRobotCommand(RobotPlayObject robot, in RobotCommand command)
        {
            if (robot == null)
            {
                return false;
            }

            return _worldCommandBuffer.TryEnqueueRobotInput(
                Volatile.Read(ref _currentWorldTick),
                robot,
                command);
        }

        private bool TryScheduleAIWorldTick(RobotPlayObject robot)
        {
            if (robot == null || !IsAIPlayObjectRegistered(robot))
            {
                return false;
            }

            if (!_pendingAIWorldTicks.TryAdd(robot, 0))
            {
                return false;
            }

            if (_worldCommandBuffer.TryEnqueueRobotLifecycleTick(
                Volatile.Read(ref _currentWorldTick),
                robot))
            {
                return true;
            }

            _pendingAIWorldTicks.TryRemove(robot, out _);
            return false;
        }

        private bool IsAIPlayObjectRegistered(RobotPlayObject robot)
        {
            return _aiPlayObjects.Contains(robot);
        }

        internal bool ScheduleAIPlayObjectWorldTickForValidation(RobotPlayObject robot)
        {
            return TryScheduleAIWorldTick(robot);
        }

        internal int DrainWorldInputsForValidation(int maxCount)
        {
            return _worldCommandBuffer.DrainInputs(maxCount, _worldInputExecutor);
        }

        internal int DrainWorldDomainCommandsForValidation(int maxCount)
        {
            return _worldCommandBuffer.DrainDomainCommands(maxCount, _worldDomainCommandExecutor);
        }

        internal int PendingWorldDomainCommandCountForValidation => _worldCommandBuffer.DomainCommandCount;

        internal void ProcessPlayerStageForValidation()
        {
            if (_mapShardProductionEnabled)
            {
                ProcessPlayObjectDataByMapShards();
                return;
            }
            ProcessPlayObjectData();
        }

        internal bool IsWorldThreadRunningForValidation => _userEngineThread.IsAlive;

        internal bool EnqueueWorldDomainCommand(string domain, string reason, Action action)
        {
            if (string.IsNullOrWhiteSpace(domain))
            {
                throw new ArgumentException("World domain cannot be empty.", nameof(domain));
            }
            ArgumentNullException.ThrowIfNull(action);

            if (Volatile.Read(ref _worldDomainHandoffStopped) != 0 || _worldCommandBuffer.IsStopped)
            {
                GameServerMetrics.WorldInputRejected();
                return false;
            }

            long worldTick = Volatile.Read(ref _currentWorldTick);
            var command = new WorldDomainCommand(
                0,
                worldTick,
                domain,
                reason ?? string.Empty,
                action);
            if (Environment.CurrentManagedThreadId == _userEngineThread.ManagedThreadId
                || HasThreadState(_userEngineThread, ThreadState.Unstarted))
            {
                ExecuteWorldDomainCommand(command);
                return true;
            }

            if (!_userEngineThread.IsAlive)
            {
                GameServerMetrics.WorldInputRejected();
                return false;
            }

            return _worldCommandBuffer.TryEnqueueDomainCommand(
                worldTick,
                domain,
                reason,
                action);
        }

        internal int PendingAIWorldTickCountForValidation => _pendingAIWorldTicks.Count;

        internal RobotDecisionBudgetSnapshot RobotDecisionBudgetSnapshotForValidation => _robotDecisionBudgetScheduler.Snapshot();

        internal bool EnqueueWorldOutput(int gateIndex, byte[] buffer)
        {
            if (!_worldCommandBuffersEnabled)
            {
                return M2Share.GateManager.AddGateBuffer(gateIndex, buffer);
            }

            if (_worldCommandBuffer.TryEnqueueOutput(
                Volatile.Read(ref _currentWorldTick),
                gateIndex,
                buffer))
            {
                return true;
            }

            GameServerMetrics.WorldOutputFallback();
            return M2Share.GateManager.AddGateBuffer(gateIndex, buffer);
        }

        internal bool TryEnqueueWorldClientOutput(
            int gateIndex,
            int socket,
            ushort socketIndex,
            ClientPacket packet,
            string payload)
        {
            if (!_broadcastOutputEnabled || packet == null)
            {
                return false;
            }

            long worldTick = Volatile.Read(ref _currentWorldTick);
            SharedWorldOutputPayload sharedPayload = _broadcastPayloadCache.GetOrCreate(
                worldTick,
                packet,
                payload ?? string.Empty,
                out _);
            var output = new WorldClientOutput(socket, socketIndex, sharedPayload);
            if (!_worldCommandBuffersEnabled)
            {
                _worldOutputBatcher.ExecuteSingle(gateIndex, output, ExecuteSharedWorldOutputBatch);
                return true;
            }

            if (_worldCommandBuffer.TryEnqueueClientOutput(worldTick, gateIndex, output))
            {
                return true;
            }

            GameServerMetrics.WorldOutputFallback();
            _worldOutputBatcher.ExecuteSingle(gateIndex, output, ExecuteSharedWorldOutputBatch);
            return true;
        }

        public void ProcessUserMessage(TPlayObject PlayObject, ClientPacket DefMsg, string Buff)
        {
            var sMsg = string.Empty;
            if (PlayObject.m_boOffLineFlag) return;
            if (!string.IsNullOrEmpty(Buff)) sMsg = Buff;
            switch (DefMsg.Ident)
            {
                case Grobal2.CM_SPELL:
                    if (M2Share.g_Config.boSpellSendUpdateMsg) // 使用UpdateMsg 可以防止消息队列里有多个操作
                    {
                        PlayObject.SendUpdateMsg(PlayObject, DefMsg.Ident, DefMsg.Tag, HUtil32.LoWord(DefMsg.Recog),
                            HUtil32.HiWord(DefMsg.Recog), HUtil32.MakeLong(DefMsg.Param, DefMsg.Series), "");
                    }
                    else
                    {
                        PlayObject.SendMsg(PlayObject, DefMsg.Ident, DefMsg.Tag, HUtil32.LoWord(DefMsg.Recog),
                            HUtil32.HiWord(DefMsg.Recog), HUtil32.MakeLong(DefMsg.Param, DefMsg.Series), "");
                    }
                    break;
                case Grobal2.CM_QUERYUSERNAME:
                    PlayObject.SendMsg(PlayObject, DefMsg.Ident, 0, DefMsg.Recog, DefMsg.Param, DefMsg.Tag, "");
                    break;
                case Grobal2.CM_DROPITEM:
                case Grobal2.CM_TAKEONITEM:
                case Grobal2.CM_TAKEOFFITEM:
                case Grobal2.CM_1005:
                case Grobal2.CM_MERCHANTDLGSELECT:
                case Grobal2.CM_QUERYVAL:
                case Grobal2.CM_ITEMDLGSELECT:
                case Grobal2.CM_MERCHANTQUERYSELLPRICE:
                case Grobal2.CM_USERSELLITEM:
                case Grobal2.CM_USERBUYITEM:
                case Grobal2.CM_USERGETDETAILITEM:
                case Grobal2.CM_CREATEGROUP:
                case Grobal2.CM_ADDGROUPMEMBER:
                case Grobal2.CM_DELGROUPMEMBER:
                case Grobal2.CM_USERREPAIRITEM:
                case Grobal2.CM_MERCHANTQUERYREPAIRCOST:
                case Grobal2.CM_DEALTRY:
                case Grobal2.CM_DEALADDITEM:
                case Grobal2.CM_DEALDELITEM:
                case Grobal2.CM_USERSTORAGEITEM:
                case Grobal2.CM_USERTAKEBACKSTORAGEITEM:
                case Grobal2.CM_USERMAKEDRUGITEM:
                case Grobal2.CM_GUILDADDMEMBER:
                case Grobal2.CM_GUILDDELMEMBER:
                case Grobal2.CM_GUILDUPDATENOTICE:
                case Grobal2.CM_GUILDUPDATERANKINFO:
                    PlayObject.SendMsg(PlayObject, DefMsg.Ident, DefMsg.Series, DefMsg.Recog, DefMsg.Param, DefMsg.Tag,
                        sMsg);
                    break;
                case Grobal2.CM_PASSWORD:
                case Grobal2.CM_CHGPASSWORD:
                case Grobal2.CM_SETPASSWORD:
                    PlayObject.SendMsg(PlayObject, DefMsg.Ident, DefMsg.Param, DefMsg.Recog, DefMsg.Series, DefMsg.Tag,
                        sMsg);
                    break;
                case Grobal2.CM_ADJUST_BONUS:
                    PlayObject.SendMsg(PlayObject, DefMsg.Ident, DefMsg.Series, DefMsg.Recog, DefMsg.Param, DefMsg.Tag,
                        sMsg);
                    break;
                case Grobal2.CM_HORSERUN:
                case Grobal2.CM_TURN:
                case Grobal2.CM_WALK:
                case Grobal2.CM_SITDOWN:
                case Grobal2.CM_RUN:
                case Grobal2.CM_HIT:
                case Grobal2.CM_HEAVYHIT:
                case Grobal2.CM_BIGHIT:
                case Grobal2.CM_POWERHIT:
                case Grobal2.CM_LONGHIT:
                case Grobal2.CM_CRSHIT:
                case Grobal2.CM_TWINHIT:
                case Grobal2.CM_WIDEHIT:
                case Grobal2.CM_FIREHIT:
                    if (M2Share.g_Config.boActionSendActionMsg) // 使用UpdateMsg 可以防止消息队列里有多个操作
                    {
                        PlayObject.SendActionMsg(PlayObject, DefMsg.Ident, DefMsg.Tag, HUtil32.LoWord(DefMsg.Recog),
                            HUtil32.HiWord(DefMsg.Recog), 0, "");
                    }
                    else
                    {
                        PlayObject.SendMsg(PlayObject, DefMsg.Ident, DefMsg.Tag, HUtil32.LoWord(DefMsg.Recog),
                            HUtil32.HiWord(DefMsg.Recog), 0, "");
                    }
                    break;
                case Grobal2.CM_SAY:
                    PlayObject.SendMsg(PlayObject, Grobal2.CM_SAY, 0, 0, 0, 0, sMsg);
                    break;
                default:
                    PlayObject.SendMsg(PlayObject, DefMsg.Ident, DefMsg.Series, DefMsg.Recog, DefMsg.Param, DefMsg.Tag,
                        sMsg);
                    break;
            }
            if (!PlayObject.m_boReadyRun) return;
            switch (DefMsg.Ident)
            {
                case Grobal2.CM_TURN:
                case Grobal2.CM_WALK:
                case Grobal2.CM_SITDOWN:
                case Grobal2.CM_RUN:
                case Grobal2.CM_HIT:
                case Grobal2.CM_HEAVYHIT:
                case Grobal2.CM_BIGHIT:
                case Grobal2.CM_POWERHIT:
                case Grobal2.CM_LONGHIT:
                case Grobal2.CM_WIDEHIT:
                case Grobal2.CM_FIREHIT:
                case Grobal2.CM_CRSHIT:
                case Grobal2.CM_TWINHIT:
                    PlayObject.m_dwRunTick -= 100;
                    break;
            }
        }

        public void SendServerGroupMsg(int nCode, int nServerIdx, string sMsg)
        {
            ServerGroupMessageObserverForValidation?.Invoke(nCode, nServerIdx, sMsg);
            if (SuppressServerGroupMessageTransportForValidation)
            {
                return;
            }

            if (M2Share.nServerIndex == 0)
            {
                SnapsmService.Instance.SendServerSocket(nCode + "/" + nServerIdx + "/" + sMsg);
            }
            else
            {
                SnapsmClient.Instance.SendSocket(nCode + "/" + nServerIdx + "/" + sMsg);
            }
        }

        public void GetISMChangeServerReceive(string flName)
        {
            TPlayObject hum;
            for (var i = 0; i < m_PlayObjectFreeList.Count; i++)
            {
                hum = m_PlayObjectFreeList[i];
                if (hum.m_sSwitchDataTempFile == flName)
                {
                    hum.m_boSwitchDataOK = true;
                    break;
                }
            }
        }

        public void OtherServerUserLogon(int sNum, string uname)
        {
            var Name = string.Empty;
            var apmode = HUtil32.GetValidStr3(uname, ref Name, ":");
            m_OtherUserNameList.Remove(Name);
            m_OtherUserNameList.Add(Name, new ServerGruopInfo()
            {
                nServerIdx = sNum,
                sCharName = uname
            });
        }

        public void OtherServerUserLogout(int sNum, string uname)
        {
            var Name = string.Empty;
            var apmode = HUtil32.GetValidStr3(uname, ref Name, ":");
            m_OtherUserNameList.Remove(Name);
            // for (var i = m_OtherUserNameList.Count - 1; i >= 0; i--)
            // {
            //     if (string.Compare(m_OtherUserNameList[i].sCharName, Name, StringComparison.OrdinalIgnoreCase) == 0 && m_OtherUserNameList[i].nServerIdx == sNum)
            //     {
            //         m_OtherUserNameList.RemoveAt(i);
            //         break;
            //     }
            // }
        }

        /// <summary>
        /// 创建对象
        /// </summary>
        /// <returns></returns>
        private TBaseObject AddBaseObject(string sMapName, short nX, short nY, int nMonRace, string sMonName)
        {
            TBaseObject result = null;
            TBaseObject Cert = null;
            int n1C;
            int n20;
            int n24;
            object p28;
            var map = M2Share.MapManager.FindMap(sMapName);
            if (map == null) return result;
            switch (nMonRace)
            {
                case M2Share.SUPREGUARD:
                    Cert = new SuperGuard();
                    break;
                case M2Share.PETSUPREGUARD:
                    Cert = new PetSuperGuard();
                    break;
                case M2Share.ARCHER_POLICE:
                    Cert = new ArcherPolice();
                    break;
                case M2Share.ANIMAL_CHICKEN:
                    Cert = new Monster
                    {
                        m_boAnimal = true,
                        m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(3500) + 3000),
                        m_nBodyLeathery = 50
                    };
                    break;
                case M2Share.ANIMAL_DEER:
                    if (M2Share.RandomNumber.Random(30) == 0)
                        Cert = new ChickenDeer
                        {
                            m_boAnimal = true,
                            m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(20000) + 10000),
                            m_nBodyLeathery = 150
                        };
                    else
                        Cert = new Monster
                        {
                            m_boAnimal = true,
                            m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(8000) + 8000),
                            m_nBodyLeathery = 150
                        };
                    break;
                case M2Share.ANIMAL_WOLF:
                    Cert = new AtMonster
                    {
                        m_boAnimal = true,
                        m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(8000) + 8000),
                        m_nBodyLeathery = 150
                    };
                    break;
                case M2Share.TRAINER:
                    Cert = new Trainer();
                    break;
                case M2Share.MONSTER_OMA:
                    Cert = new Monster();
                    break;
                case M2Share.MONSTER_OMAKNIGHT:
                    Cert = new AtMonster();
                    break;
                case M2Share.MONSTER_SPITSPIDER:
                    Cert = new SpitSpider();
                    break;
                case 83:
                    Cert = new SlowAtMonster();
                    break;
                case 84:
                    Cert = new Scorpion();
                    break;
                case M2Share.MONSTER_STICK:
                    Cert = new StickMonster();
                    break;
                case 86:
                    Cert = new AtMonster();
                    break;
                case M2Share.MONSTER_DUALAXE:
                    Cert = new DualAxeMonster();
                    break;
                case 88:
                    Cert = new AtMonster();
                    break;
                case 89:
                    Cert = new AtMonster();
                    break;
                case 90:
                    Cert = new GasAttackMonster();
                    break;
                case 91:
                    Cert = new MagCowMonster();
                    break;
                case 92:
                    Cert = new CowKingMonster();
                    break;
                case M2Share.MONSTER_THONEDARK:
                    Cert = new ThornDarkMonster();
                    break;
                case M2Share.MONSTER_LIGHTZOMBI:
                    Cert = new LightingZombi();
                    break;
                case M2Share.MONSTER_DIGOUTZOMBI:
                    Cert = new DigOutZombi();
                    if (M2Share.RandomNumber.Random(2) == 0) Cert.bo2BA = true;
                    break;
                case M2Share.MONSTER_ZILKINZOMBI:
                    Cert = new ZilKinZombi();
                    if (M2Share.RandomNumber.Random(4) == 0) Cert.bo2BA = true;
                    break;
                case 97:
                    Cert = new TCowMonster();
                    if (M2Share.RandomNumber.Random(2) == 0) Cert.bo2BA = true;
                    break;
                case M2Share.MONSTER_WHITESKELETON:
                    Cert = new WhiteSkeleton();
                    break;
                case M2Share.MONSTER_SCULTURE:
                    Cert = new ScultureMonster
                    {
                        bo2BA = true
                    };
                    break;
                case M2Share.MONSTER_SCULTUREKING:
                    Cert = new ScultureKingMonster();
                    break;
                case M2Share.MONSTER_BEEQUEEN:
                    Cert = new BeeQueen();
                    break;
                case 104:
                    Cert = new ArcherMonster();
                    break;
                case 105:
                    Cert = new GasMothMonster();
                    break;
                case 106: // 楔蛾
                    Cert = new GasDungMonster();
                    break;
                case 107:
                    Cert = new CentipedeKingMonster();
                    break;
                case 110:
                    Cert = new CastleDoor();
                    break;
                case 111:
                    Cert = new WallStructure();
                    break;
                case M2Share.MONSTER_ARCHERGUARD:
                    Cert = new ArcherGuard();
                    break;
                case M2Share.MONSTER_ELFMONSTER:
                    Cert = new ElfMonster();
                    break;
                case M2Share.MONSTER_ELFWARRIOR:
                    Cert = new ElfWarriorMonster();
                    break;
                case 115:
                    Cert = new BigHeartMonster();
                    break;
                case 116:
                    Cert = new SpiderHouseMonster();
                    break;
                case 117:
                    Cert = new ExplosionSpider();
                    break;
                case 118:
                    Cert = new HighRiskSpider();
                    break;
                case 119:
                    Cert = new BigPoisionSpider();
                    break;
                case 120:
                    Cert = new SoccerBall();
                    break;
                case 130:
                    Cert = new DoubleCriticalMonster();
                    break;
                case 131:
                    Cert = new RonObject();
                    break;
                case 132:
                    Cert = new SandMobObject();
                    break;
                case 133:
                    Cert = new MagicMonObject();
                    break;
                case 134:
                    Cert = new BoneKingMonster();
                    break;
                case 200:
                    Cert = new ElectronicScolpionMon();
                    break;
                case 201:
                    Cert = new CloneMonster();
                    break;
                case 203:
                    Cert = new TeleMonster();
                    break;
                case 206:
                    Cert = new Khazard();
                    break;
                case 208:
                    Cert = new GreenMonster();
                    break;
                case 209:
                    Cert = new RedMonster();
                    break;
                case 210:
                    Cert = new FrostTiger();
                    break;
                case 214:
                    Cert = new FireMonster();
                    break;
                case 215:
                    Cert = new FireballMonster();
                    break;
            }

            if (Cert != null)
            {
                MonInitialize(Cert, sMonName);
                Cert.m_PEnvir = map;
                Cert.m_sMapName = sMapName;
                Cert.m_nCurrX = nX;
                Cert.m_nCurrY = nY;
                Cert.m_btDirection = (byte)M2Share.RandomNumber.Random(8);
                Cert.m_sCharName = sMonName;
                Cert.m_WAbil = Cert.m_Abil;
                Cert.OnEnvirnomentChanged();
                if (M2Share.RandomNumber.Random(100) < Cert.m_btCoolEye) Cert.m_boCoolEye = true;
                MonGetRandomItems(Cert);
                Cert.Initialize();
                if (Cert.m_boAddtoMapSuccess)
                {
                    p28 = null;
                    if (Cert.m_PEnvir.wWidth < 50)
                        n20 = 2;
                    else
                        n20 = 3;
                    if (Cert.m_PEnvir.wHeight < 250)
                    {
                        if (Cert.m_PEnvir.wHeight < 30)
                            n24 = 2;
                        else
                            n24 = 20;
                    }
                    else
                    {
                        n24 = 50;
                    }

                    n1C = 0;
                    while (true)
                    {
                        if (!Cert.m_PEnvir.CanWalk(Cert.m_nCurrX, Cert.m_nCurrY, false))
                        {
                            if (Cert.m_PEnvir.wWidth - n24 - 1 > Cert.m_nCurrX)
                            {
                                Cert.m_nCurrX += (short)n20;
                            }
                            else
                            {
                                Cert.m_nCurrX = (short)(M2Share.RandomNumber.Random(Cert.m_PEnvir.wWidth / 2) + n24);
                                if (Cert.m_PEnvir.wHeight - n24 - 1 > Cert.m_nCurrY)
                                    Cert.m_nCurrY += (short)n20;
                                else
                                    Cert.m_nCurrY =
                                        (short)(M2Share.RandomNumber.Random(Cert.m_PEnvir.wHeight / 2) + n24);
                            }
                        }
                        else
                        {
                            p28 = Cert.m_PEnvir.AddToMap(Cert.m_nCurrX, Cert.m_nCurrY, CellType.OS_MOVINGOBJECT, Cert);
                            break;
                        }

                        n1C++;
                        if (n1C >= 31) break;
                    }

                    if (p28 == null)
                        //Cert.Free;
                        Cert = null;
                }
            }

            result = Cert;
            return result;
        }

        /// <summary>
        /// 创建怪物对象
        /// 在指定时间内创建完对象，则返加TRUE，如果超过指定时间则返回FALSE
        /// </summary>
        /// <returns></returns>
        private bool ProcessMonsterRespawn(
            MonGenInfo monGen,
            Envirnoment map,
            int countBefore,
            int desiredCount,
            int spawnCount)
        {
            int currentTick = WorldTickSnapshotContext.Current.TickCount;
            var request = new GameSvr.Scripting.MonsterRespawnRequest(
                map,
                monGen,
                currentTick,
                desiredCount,
                spawnCount,
                monGen.dwZenTime);
            var decision = M2Share.CSharpScriptManager?.TryHandleMonsterRespawnBefore(request)
                ?? GameSvr.Scripting.ScriptHookResult.Continue;
            if (decision == GameSvr.Scripting.ScriptHookResult.Continue)
            {
                decision = request.Decision;
            }

            var executedLegacy = decision == GameSvr.Scripting.ScriptHookResult.Continue;
            var uncappedRequestedCount = spawnCount;
            var success = true;

            if (decision == GameSvr.Scripting.ScriptHookResult.Cancel)
            {
                uncappedRequestedCount = 0;
            }
            else if (decision == GameSvr.Scripting.ScriptHookResult.Handled)
            {
                uncappedRequestedCount = Math.Max(0, request.SpawnCount);
                monGen.dwZenTime = Math.Max(0, request.DelayMilliseconds);
            }
            else
            {
                uncappedRequestedCount = Math.Max(0, spawnCount);
            }

            int requestedCount = LimitMonsterSpawnRequest(uncappedRequestedCount);
            success = requestedCount <= 0 || RegenMonsters(monGen, requestedCount);

            var countAfter = monGen.nActiveCount;
            int actualCount = Math.Max(0, countAfter - countBefore);
            ConsumeMonsterSpawnBudget(actualCount);
            if (requestedCount < uncappedRequestedCount)
            {
                success = false;
            }
            var result = new GameSvr.Scripting.MonsterRespawnResult(
                map,
                monGen,
                currentTick,
                decision == GameSvr.Scripting.ScriptHookResult.Handled ? request.DesiredCount : desiredCount,
                requestedCount,
                actualCount,
                decision == GameSvr.Scripting.ScriptHookResult.Handled || decision == GameSvr.Scripting.ScriptHookResult.Cancel
                    ? request.DelayMilliseconds
                    : monGen.dwZenTime,
                success ? currentTick : monGen.dwStartTick,
                countBefore,
                countAfter,
                success,
                executedLegacy,
                decision);
            M2Share.CSharpScriptManager?.TryHandleMonsterRespawnAfter(result);
            return success;
        }

        private void TriggerMonGenScript(TBaseObject monster, MonGenInfo monGen)
        {
            var triggerLabel = NormalizeMonGenScriptTriggerLabel(monGen?.sScriptTriggerLabel);
            if (monster == null || monGen == null || string.IsNullOrEmpty(triggerLabel) || M2Share.g_FunctionNPC == null)
            {
                return;
            }

            if (m_nRegMonScriptTriggerDepth > 0)
            {
                return;
            }

            m_nRegMonScriptTriggerDepth++;
            try
            {
                var scriptContext = CreateRegMonScriptContext(monster, monGen);
                M2Share.g_FunctionNPC.GotoLable(scriptContext, triggerLabel, false);
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage("[Exception] TUserEngine::TriggerMonGenScript");
                M2Share.ErrorMessage(e.Message);
            }
            finally
            {
                m_nRegMonScriptTriggerDepth--;
            }
        }

        private static string NormalizeMonGenScriptTriggerLabel(string triggerLabel)
        {
            triggerLabel = triggerLabel?.Trim() ?? string.Empty;
            return triggerLabel.Length > 1 && triggerLabel[0] == '@'
                ? triggerLabel
                : string.Empty;
        }

        private static TPlayObject CreateRegMonScriptContext(TBaseObject monster, MonGenInfo monGen)
        {
            var envir = monster.m_PEnvir ?? monGen.Envir as Envirnoment;
            var mapName = envir?.sMapName ?? monGen.sMapName ?? string.Empty;
            var mapDesc = envir?.sMapDesc ?? string.Empty;
            var x = monster.m_nCurrX;
            var y = monster.m_nCurrY;
            var scriptContext = new TPlayObject
            {
                m_sUserID = "RegMonScriptContext",
                m_sCharName = "RegMonScriptContext",
                m_btRaceServer = Grobal2.RC_PLAYOBJECT,
                m_boOffLineFlag = true,
                m_boReadyRun = false,
                m_boGhost = false,
                m_boDeath = false,
                m_PEnvir = envir,
                m_sMapName = mapName,
                m_sMapFileName = envir?.m_sMapFileName ?? string.Empty,
                m_nCurrX = x,
                m_nCurrY = y,
                m_boRegMonScriptContext = true,
                m_sRegMonMapName = mapName,
                m_sRegMonMapDesc = mapDesc,
                m_sRegMonName = monster.m_sCharName ?? monGen.sMonName ?? string.Empty,
                m_nRegMonX = x,
                m_nRegMonY = y
            };
            return scriptContext;
        }

        private bool RegenMonsters(MonGenInfo MonGen, int nCount)
        {
            TBaseObject Cert;
            const string sExceptionMsg = "[Exception] TUserEngine::RegenMonsters";
            var result = true;
            var dwStartTick = HUtil32.GetTickCount();
            try
            {
                if (MonGen.nRace > 0)
                {
                    short nX;
                    short nY;
                    if (M2Share.RandomNumber.Random(100) < MonGen.nMissionGenRate)
                    {
                        nX = (short)(MonGen.nX - MonGen.nRange + M2Share.RandomNumber.Random(MonGen.nRange * 2 + 1));
                        nY = (short)(MonGen.nY - MonGen.nRange + M2Share.RandomNumber.Random(MonGen.nRange * 2 + 1));
                        for (var i = 0; i < nCount; i++)
                        {
                            Cert = AddBaseObject(MonGen.sMapName, (short)(nX - 10 + M2Share.RandomNumber.Random(20)),
                                (short)(nY - 10 + M2Share.RandomNumber.Random(20)), MonGen.nRace, MonGen.sMonName);
                            if (Cert != null)
                            {
                                Cert.m_boCanReAlive = true;
                                Cert.m_dwReAliveTick = WorldTickSnapshotContext.BusinessTickCount;
                                Cert.m_pMonGen = MonGen;
                                MonGen.nActiveCount++;
                                MonGen.CertList.Add(Cert);
                                RegisterMonsterAi(Cert, MonGen);
                                M2Share.CSharpScriptManager?.TryHandleMonsterSpawn(Cert, MonGen);
                                TriggerMonGenScript(Cert, MonGen);
                            }
                            if ((HUtil32.GetTickCount() - dwStartTick) > M2Share.g_dwZenLimit)
                            {
                                result = false;
                                break;
                            }
                        }
                    }
                    else
                    {
                        for (var i = 0; i < nCount; i++)
                        {
                            nX = (short)(MonGen.nX - MonGen.nRange + M2Share.RandomNumber.Random(MonGen.nRange * 2 + 1));
                            nY = (short)(MonGen.nY - MonGen.nRange + M2Share.RandomNumber.Random(MonGen.nRange * 2 + 1));
                            Cert = AddBaseObject(MonGen.sMapName, nX, nY, MonGen.nRace, MonGen.sMonName);
                            if (Cert != null)
                            {
                                Cert.m_boCanReAlive = true;
                                Cert.m_dwReAliveTick = WorldTickSnapshotContext.BusinessTickCount;
                                Cert.m_pMonGen = MonGen;
                                MonGen.nActiveCount++;
                                MonGen.CertList.Add(Cert);
                                RegisterMonsterAi(Cert, MonGen);
                                M2Share.CSharpScriptManager?.TryHandleMonsterSpawn(Cert, MonGen);
                                TriggerMonGenScript(Cert, MonGen);
                            }
                            if (HUtil32.GetTickCount() - dwStartTick > M2Share.g_dwZenLimit)
                            {
                                result = false;
                                break;
                            }
                        }
                    }
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
            return result;
        }

        public TPlayObject GetPlayObject(string sName)
        {
            TPlayObject result = null;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                if (string.Compare(m_PlayObjectList[i].m_sCharName, sName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    TPlayObject PlayObject = m_PlayObjectList[i];
                    if (!PlayObject.m_boGhost)
                    {
                        if (!(PlayObject.m_boPasswordLocked && PlayObject.m_boObMode && PlayObject.m_boAdminMode))
                        {
                            result = PlayObject;
                        }
                    }
                    break;
                }
            }
            return result;
        }

        public void ReloadMonsterDropLists()
        {
            for (var i = 0; i < MonsterList.Count; i++)
            {
                var monster = MonsterList[i];
                monster.ItemList = null;
                foreach (var monsterName in GetMonsterNameCandidates(monster.sName))
                {
                    M2Share.LocalDB.LoadMonitems(monsterName, ref monster.ItemList);
                    if (monster.ItemList != null && monster.ItemList.Count > 0)
                    {
                        break;
                    }
                }

                MonsterList[i] = monster;
            }
        }

        public void KickPlayObjectEx(string sName)
        {
            TPlayObject PlayObject;
            HUtil32.EnterCriticalSection(M2Share.ProcessHumanCriticalSection);
            try
            {
                for (var i = 0; i < m_PlayObjectList.Count; i++)
                {
                    if (string.Compare(m_PlayObjectList[i].m_sCharName, sName, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        PlayObject = m_PlayObjectList[i];
                        PlayObject.m_boEmergencyClose = true;
                        break;
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessHumanCriticalSection);
            }
        }

        public TPlayObject GetPlayObjectEx(string sName)
        {
            TPlayObject result = null;
            HUtil32.EnterCriticalSection(M2Share.ProcessHumanCriticalSection);
            try
            {
                for (var i = 0; i < m_PlayObjectList.Count; i++)
                {
                    if (string.Compare(m_PlayObjectList[i].m_sCharName, sName, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        result = m_PlayObjectList[i];
                        break;
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessHumanCriticalSection);
            }
            return result;
        }

        public object FindMerchant(int merchantId)
        {
            return M2Share.ObjectManager.Get(merchantId) as NormNpc;
        }

        public object FindNPC(int npcId)
        {
            return M2Share.ObjectManager.Get(npcId); ;
        }

        /// <summary>
        /// 获取指定地图范围对象数
        /// </summary>
        /// <returns></returns>
        public int GetMapOfRangeHumanCount(Envirnoment Envir, int nX, int nY, int nRange)
        {
            SpatialActorQueryFilter filters =
                SpatialActorQueryFilter.ExcludeGhost | SpatialActorQueryFilter.StrictRange;
            if (VisibilityGridBridge.TryCollectActors(
                    SpatialActorQueryKind.Player,
                    Envir,
                    nX,
                    nY,
                    nRange,
                    null,
                    out int spatialResult,
                    filters,
                    _playerSpatialMembers))
            {
                return spatialResult;
            }

            var result = 0;
            TPlayObject PlayObject;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (!PlayObject.m_boGhost && PlayObject.m_PEnvir == Envir)
                {
                    if (Math.Abs(PlayObject.m_nCurrX - nX) < nRange && Math.Abs(PlayObject.m_nCurrY - nY) < nRange)
                    {
                        result++;
                    }
                }
            }
            VisibilityGridBridge.ObserveActors(
                SpatialActorQueryKind.Player,
                Envir,
                nX,
                nY,
                nRange,
                null,
                0,
                result,
                filters,
                _playerSpatialMembers);
            return result;
        }

        public bool GetHumPermission(string sUserName, ref string sIPaddr, ref byte btPermission)
        {
            var result = false;
            TAdminInfo AdminInfo;
            btPermission = (byte)M2Share.g_Config.nStartPermission;
            for (var i = 0; i < m_AdminList.Count; i++)
            {
                AdminInfo = m_AdminList[i];
                if (string.Compare(AdminInfo.sChrName, sUserName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    btPermission = (byte)AdminInfo.nLv;
                    sIPaddr = AdminInfo.sIPaddr;
                    result = true;
                    break;
                }
            }
            return result;
        }

        public bool AddUserOpenInfo(TUserOpenInfo UserOpenInfo)
        {
            var accepted = false;
            long rejected = 0;
            HUtil32.EnterCriticalSection(m_LoadPlaySection);
            try
            {
                if (m_LoadPlayList.Count < PersistenceWorldHandoffCapacity)
                {
                    m_LoadPlayList.Add(UserOpenInfo);
                    accepted = true;
                }
                else
                {
                    rejected = Interlocked.Increment(ref _loadedCharacterHandoffRejected);
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(m_LoadPlaySection);
            }

            if (!accepted && (rejected & PersistenceHandoffRejectLogSampleMask) == 1)
            {
                M2Share.ErrorMessage($"[DB-HANDOFF-BACKPRESSURE] kind=LoadedCharacter rejected={rejected} capacity={PersistenceWorldHandoffCapacity}");
            }

            return accepted;
        }

        internal PersistenceWorldHandoffMetrics PersistenceWorldHandoffMetricsForValidation()
        {
            HUtil32.EnterCriticalSection(m_LoadPlaySection);
            try
            {
                return new PersistenceWorldHandoffMetrics(
                    PersistenceWorldHandoffCapacity,
                    m_LoadPlayList.Count,
                    m_ChangeHumanDBGoldList.Count,
                    Interlocked.Read(ref _loadedCharacterHandoffRejected),
                    Interlocked.Read(ref _goldNotificationHandoffRejected));
            }
            finally
            {
                HUtil32.LeaveCriticalSection(m_LoadPlaySection);
            }
        }

        internal void ProcessWorldTickForValidation()
        {
            ProcessWorldTick();
        }

        public void DeleteUserOpenInfo(int nGateIdx, int nSocket, ushort? nGSocketIdx = null)
        {
            HUtil32.EnterCriticalSection(m_LoadPlaySection);
            try
            {
                for (var i = m_LoadPlayList.Count - 1; i >= 0; i--)
                {
                    var userOpenInfo = m_LoadPlayList[i];
                    if (userOpenInfo?.LoadUser != null
                        && userOpenInfo.LoadUser.nGateIdx == nGateIdx
                        && userOpenInfo.LoadUser.nSocket == nSocket
                        && (!nGSocketIdx.HasValue || userOpenInfo.LoadUser.nGSocketIdx == nGSocketIdx.Value))
                    {
                        m_LoadPlayList.RemoveAt(i);
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(m_LoadPlaySection);
            }
        }

        private void KickOnlineUser(string sChrName)
        {
            TPlayObject PlayObject;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (string.Compare(PlayObject.m_sCharName, sChrName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    PlayObject.m_boKickFlag = true;
                    break;
                }
            }
        }

        private void SendChangeServer(TPlayObject PlayObject, byte nServerIndex)
        {
            var sIPaddr = string.Empty;
            var nPort = 0;
            const string sMsg = "{0}/{1}";
            if (M2Share.GetMultiServerAddrPort(nServerIndex, ref sIPaddr, ref nPort))
            {
                PlayObject.m_boReconnection = true;
                PlayObject.SendDefMessage(Grobal2.SM_RECONNECT, 0, 0, 0, 0, string.Format(sMsg, sIPaddr, nPort));
            }
        }

        public void SaveHumanRcd(TPlayObject PlayObject)
        {
            if (PlayObject.m_boAI)
            {
                TryQueueAIHumanRcd(PlayObject);
                return;
            }
            var SaveRcd = BuildHumanSaveRecord(PlayObject);
            M2Share.FrontEngine.AddToSaveRcdList(SaveRcd);
        }

        internal int SubmitActiveAIHumanRcdSavesForShutdown()
        {
            var count = 0;
            foreach (var robot in SnapshotActiveAIPlayObjects())
            {
                if (TryQueueAIHumanRcd(robot))
                {
                    count++;
                }
            }

            return count;
        }

        internal bool TryQueueAIHumanRcd(TPlayObject PlayObject)
        {
            if (PlayObject == null || !PlayObject.m_boAI || M2Share.FrontEngine == null)
            {
                return false;
            }

            var SaveRcd = BuildHumanSaveRecord(PlayObject);
            M2Share.FrontEngine.AddToSaveRcdList(SaveRcd);
            return true;
        }

        private static TSaveRcd BuildHumanSaveRecord(TPlayObject PlayObject)
        {
            return CharacterSaveSnapshotFactory.Capture(PlayObject);
        }

        private void AddToHumanFreeList(TPlayObject PlayObject)
        {
            PlayObject.ResetBuffSchedulerTracking();
            PlayObject.m_dwGhostTick = WorldTickSnapshotContext.BusinessTickCount;
            m_PlayObjectFreeList.Add(PlayObject);
        }

        private void GetHumData(TPlayObject PlayObject, ref THumDataInfo HumanRcd)
        {
            THumInfoData HumData;
            TUserItem[] HumItems;
            TUserItem[] BagItems;
            TMagicRcd[] HumMagic;
            TMagic MagicInfo;
            TUserMagic UserMagic;
            TUserItem[] StorageItems;
            TUserItem UserItem;
            HumData = HumanRcd.Data;
            PlayObject.m_sCharName = HumData.sCharName;
            PlayObject.m_sMapName = HumData.sCurMap;
            PlayObject.m_nCurrX = HumData.wCurX;
            PlayObject.m_nCurrY = HumData.wCurY;
            PlayObject.m_btDirection = HumData.btDir;
            PlayObject.m_btHair = HumData.btHair;
            if (HumData.boHairRgbColorActive)
            {
                PlayObject.SetHairRgbColor(
                    HumData.btHairColorRed,
                    HumData.btHairColorGreen,
                    HumData.btHairColorBlue);
            }
            else
            {
                PlayObject.SetHairPaletteColor(HumData.btHairColor);
            }
            PlayObject.m_btWearColor = HumData.btWearColor;
            PlayObject.m_btGender = Enum.Parse<PlayGender>(HumData.btSex.ToString());
            PlayObject.m_btJob = HumData.btJob;
            PlayObject.m_nGold = HumData.nGold;
            PlayObject.m_Abil.Level = HumData.Abil.Level;
            PlayObject.m_Abil.HP = HumData.Abil.HP;
            PlayObject.m_Abil.MP = HumData.Abil.MP;
            PlayObject.m_Abil.MaxHP = HumData.Abil.MaxHP;
            PlayObject.m_Abil.MaxMP = HumData.Abil.MaxMP;
            PlayObject.m_Abil.Exp = HumData.Abil.Exp;
            PlayObject.m_Abil.MaxExp = HumData.Abil.MaxExp;
            PlayObject.m_Abil.Weight = HumData.Abil.Weight;
            PlayObject.m_Abil.MaxWeight = HumData.Abil.MaxWeight;
            PlayObject.m_Abil.WearWeight = HumData.Abil.WearWeight;
            PlayObject.m_Abil.MaxWearWeight = HumData.Abil.MaxWearWeight;
            PlayObject.m_Abil.HandWeight = HumData.Abil.HandWeight;
            PlayObject.m_Abil.MaxHandWeight = HumData.Abil.MaxHandWeight;
            PlayObject.m_nAddMaxBagWeight = HumData.nAddMaxBagWeight;
            PlayObject.m_wStatusTimeArr = HumData.wStatusTimeArr;
            PlayObject.ResetBuffSchedulerTracking();
            PlayObject.m_sHomeMap = HumData.sHomeMap;
            PlayObject.m_nHomeX = HumData.wHomeX;
            PlayObject.m_nHomeY = HumData.wHomeY;
            PlayObject.m_BonusAbil = HumData.BonusAbil;
            PlayObject.m_nBonusPoint = HumData.nBonusPoint;
            PlayObject.m_btCreditPoint = HumData.btCreditPoint;
            PlayObject.m_btReLevel = HumData.btReLevel;
            PlayObject.m_sMasterName = HumData.sMasterName;
            PlayObject.m_boMaster = HumData.boMaster;
            PlayObject.m_sDearName = HumData.sDearName;
            PlayObject.m_sStoragePwd = HumData.sStoragePwd;
            if (PlayObject.m_sStoragePwd != "")
            {
                PlayObject.m_boPasswordLocked = true;
            }
            PlayObject.m_nGameGold = HumData.nGameGold;
            PlayObject.m_nGamePoint = HumData.nGamePoint;
            PlayObject.SyncScriptGoldChangeSnapshot();
            PlayObject.m_nPayMentPoint = HumData.nPayMentPoint;
            PlayObject.m_nPkPoint = HumData.nPKPoint;
            if (HumData.btAllowGroup > 0)
            {
                PlayObject.m_boAllowGroup = true;
            }
            else
            {
                PlayObject.m_boAllowGroup = false;
            }
            PlayObject.btB2 = HumData.btF9;
            PlayObject.m_btAttatckMode = HumData.btAttatckMode;
            PlayObject.m_nIncHealth = HumData.btIncHealth;
            PlayObject.m_nIncSpell = HumData.btIncSpell;
            PlayObject.m_nIncHealing = HumData.btIncHealing;
            PlayObject.m_nFightZoneDieCount = HumData.btFightZoneDieCount;
            PlayObject.m_sUserID = HumData.sAccount;
            ScriptAccountProfileService.TryQueueRefresh(PlayObject.m_sUserID);
            PlayObject.nC4 = HumData.btEE;
            PlayObject.m_boLockLogon = HumData.boLockLogon;
            PlayObject.m_wContribution = HumData.wContribution;
            PlayObject.btC8 = HumData.btEF;
            PlayObject.m_nHungerStatus = HumData.nHungerStatus;
            PlayObject.m_boAllowGuildReCall = HumData.boAllowGuildReCall;
            PlayObject.m_wGroupRcallTime = HumData.wGroupRcallTime;
            PlayObject.m_dBodyLuck = HumData.dBodyLuck;
            PlayObject.m_boAllowGroupReCall = HumData.boAllowGroupReCall;
            PlayObject.m_QuestUnitOpen = HumData.QuestUnitOpen;
            PlayObject.m_QuestUnit = HumData.QuestUnit;
            PlayObject.m_QuestFlag = HumData.QuestFlag;
            PlayObject.m_DailyQuestState = DailyQuestStateCodec.Decode(HumData.sDailyQuestState);
            PlayObject.m_ScriptCommandState = ScriptCommandStateCodec.Decode(HumData.sScriptCommandState);
            PlayObject.LoadScriptGodBlessItems(false, HumData.GodBlessItems);
            PlayObject.LoadScriptGodBlessItems(true, HumData.FashionGodBlessItems);
            PlayObject.LoadScriptJewelryCasketItems(false, HumData.JewelryCasketItems);
            PlayObject.LoadScriptJewelryCasketItems(true, HumData.FashionJewelryCasketItems);
            PlayObject.LoadScriptExtendedEquipItems(HumData.ExtendedEquipItems);
            PlayObject.SyncScriptNationIdFromState();
            PlayObject.RestoreSavedKillMonExpRateState();
            PlayObject.RestoreSavedHighLevelKillMonFixExpState();
            PlayObject.RestoreSavedPowerRateState();
            HumItems = HumanRcd.Data.HumItems;
            PlayObject.m_UseItems[Grobal2.U_DRESS] = HumItems[Grobal2.U_DRESS];
            PlayObject.m_UseItems[Grobal2.U_WEAPON] = HumItems[Grobal2.U_WEAPON];
            PlayObject.m_UseItems[Grobal2.U_RIGHTHAND] = HumItems[Grobal2.U_RIGHTHAND];
            PlayObject.m_UseItems[Grobal2.U_NECKLACE] = HumItems[Grobal2.U_NECKLACE];
            PlayObject.m_UseItems[Grobal2.U_HELMET] = HumItems[Grobal2.U_HELMET];
            PlayObject.m_UseItems[Grobal2.U_ARMRINGL] = HumItems[Grobal2.U_ARMRINGL];
            PlayObject.m_UseItems[Grobal2.U_ARMRINGR] = HumItems[Grobal2.U_ARMRINGR];
            PlayObject.m_UseItems[Grobal2.U_RINGL] = HumItems[Grobal2.U_RINGL];
            PlayObject.m_UseItems[Grobal2.U_RINGR] = HumItems[Grobal2.U_RINGR];
            PlayObject.m_UseItems[Grobal2.U_BUJUK] = HumItems[Grobal2.U_BUJUK];
            PlayObject.m_UseItems[Grobal2.U_BELT] = HumItems[Grobal2.U_BELT];
            PlayObject.m_UseItems[Grobal2.U_BOOTS] = HumItems[Grobal2.U_BOOTS];
            PlayObject.m_UseItems[Grobal2.U_CHARM] = HumItems[Grobal2.U_CHARM];
            BagItems = HumanRcd.Data.BagItems;
            if (BagItems != null)
            {
                for (var i = BagItems.GetLowerBound(0); i <= BagItems.GetUpperBound(0); i++)
                {
                    if (BagItems[i] == null)
                    {
                        continue;
                    }
                    if (BagItems[i].wIndex > 0)
                    {
                        UserItem = BagItems[i];
                        PlayObject.m_ItemList.Add(UserItem);
                    }
                }
            }
            HumMagic = HumanRcd.Data.Magic;
            if (HumMagic != null)
            {
                for (var i = HumMagic.GetLowerBound(0); i <= HumMagic.GetUpperBound(0); i++)
                {
                    if (HumMagic[i] == null)
                    {
                        continue;
                    }
                    MagicInfo = M2Share.UserEngine.FindMagic(HumMagic[i].wMagIdx);
                    if (MagicInfo != null)
                    {
                        UserMagic = new TUserMagic();
                        UserMagic.MagicInfo = MagicInfo;
                        UserMagic.wMagIdx = HumMagic[i].wMagIdx;
                        UserMagic.btLevel = HumMagic[i].btLevel;
                        UserMagic.btStrengthenLevel = HumMagic[i].btStrengthenLevel;
                        UserMagic.btKey = HumMagic[i].btKey;
                        UserMagic.nTranPoint = HumMagic[i].nTranPoint;
                        PlayObject.m_MagicList.Add(UserMagic);
                    }
                }
            }
            StorageItems = HumanRcd.Data.StorageItems;
            if (StorageItems != null)
            {
                for (var i = StorageItems.GetLowerBound(0); i <= StorageItems.GetUpperBound(0); i++)
                {
                    if (StorageItems[i] == null)
                    {
                        continue;
                    }
                    if (StorageItems[i].wIndex > 0)
                    {
                        UserItem = StorageItems[i];
                        PlayObject.m_StorageItemList.Add(UserItem);
                    }
                }
            }
            StorageItems = HumanRcd.Data.UnlimitedStorageItems;
            if (StorageItems != null)
            {
                for (var i = StorageItems.GetLowerBound(0); i <= StorageItems.GetUpperBound(0); i++)
                {
                    if (StorageItems[i] == null)
                    {
                        continue;
                    }
                    if (StorageItems[i].wIndex > 0)
                    {
                        UserItem = StorageItems[i];
                        PlayObject.m_UnlimitedStorageItemList.Add(UserItem);
                    }
                }
            }
            LimitedHeroSnapshots.LoadToPlayer(PlayObject, HumanRcd.Data.LimitedHeroes);
        }

        private string GetHomeInfo(int nJob, ref short nX, ref short nY)
        {
            string result;
            int I;
            if (M2Share.StartPointList.Count > 0)
            {
                if (M2Share.StartPointList.Count > M2Share.g_Config.nStartPointSize)
                    I = M2Share.RandomNumber.Random(M2Share.g_Config.nStartPointSize);
                else
                    I = 0;
                result = M2Share.GetStartPointInfo(I, ref nX, ref nY);
            }
            else
            {
                result = M2Share.g_Config.sHomeMap;
                nX = M2Share.g_Config.nHomeX;
                nY = M2Share.g_Config.nHomeY;
            }
            return result;
        }

        private short GetRandHomeX(TPlayObject PlayObject)
        {
            return (short)(M2Share.RandomNumber.Random(3) + (PlayObject.m_nHomeX - 2));
        }

        private short GetRandHomeY(TPlayObject PlayObject)
        {
            return (short)(M2Share.RandomNumber.Random(3) + (PlayObject.m_nHomeY - 2));
        }

        public TMagic FindMagic(int nMagIdx)
        {
            MagicMetadataCatalog catalog = GetCurrentMagicMetadataCatalog();
            return catalog.TryGetById(nMagIdx, out TMagic magic) ? magic : null;
        }

        private void MonInitialize(TBaseObject BaseObject, string sMonName)
        {
            if (TryFindMonsterInfo(sMonName, out var Monster))
            {
                BaseObject.m_btRaceServer = Monster.btRace;
                BaseObject.m_btRaceImg = Monster.btRaceImg;
                BaseObject.m_wAppr = Monster.wAppr;
                BaseObject.m_Abil.Level = Monster.wLevel;
                BaseObject.m_btLifeAttrib = Monster.btLifeAttrib;
                BaseObject.m_btCoolEye = (byte)Monster.wCoolEye;
                BaseObject.m_dwFightExp = Monster.dwExp;
                BaseObject.m_Abil.HP = Monster.wHP;
                BaseObject.m_Abil.MaxHP = Monster.wHP;
                BaseObject.m_btMonsterWeapon = HUtil32.LoByte(Monster.wMP);
                BaseObject.m_Abil.MP = 0;
                BaseObject.m_Abil.MaxMP = Monster.wMP;
                BaseObject.m_Abil.AC = HUtil32.MakeLong(Monster.wAC, Monster.wAC);
                BaseObject.m_Abil.MAC = HUtil32.MakeLong(Monster.wMAC, Monster.wMAC);
                BaseObject.m_Abil.DC = HUtil32.MakeLong(Monster.wDC, Monster.wMaxDC);
                BaseObject.m_Abil.MC = HUtil32.MakeLong(Monster.wMC, Monster.wMC);
                BaseObject.m_Abil.SC = HUtil32.MakeLong(Monster.wSC, Monster.wSC);
                BaseObject.m_btSpeedPoint = (byte)Monster.wSpeed;
                BaseObject.m_btHitPoint = (byte)Monster.wHitPoint;
                BaseObject.m_nWalkSpeed = Monster.wWalkSpeed;
                BaseObject.m_nWalkStep = Monster.wWalkStep;
                BaseObject.m_dwWalkWait = Monster.wWalkWait;
                BaseObject.m_nNextHitTime = Monster.wAttackSpeed;
                BaseObject.m_boNastyMode = Monster.boAggro;
                BaseObject.m_boNoTame = Monster.boTame;
            }
        }

        public bool OpenDoor(Envirnoment Envir, int nX, int nY)
        {
            Envir.AssertMapShardWriteAccess();
            var result = false;
            var door = Envir.GetDoor(nX, nY);
            if (door != null && !door.Status.boOpened && !door.Status.bo01)
            {
                door.Status.boOpened = true;
                door.Status.dwOpenTick = WorldTickSnapshotContext.BusinessTickCount;
                Envir.RefreshDoorSpatialState(door.Status);
                SendDoorStatus(Envir, nX, nY, Grobal2.RM_DOOROPEN, 0, nX, nY, 0, "");
                result = true;
            }
            return result;
        }

        private bool CloseDoor(Envirnoment Envir, TDoorInfo Door)
        {
            Envir.AssertMapShardWriteAccess();
            var result = false;
            if (Door != null && Door.Status.boOpened)
            {
                Door.Status.boOpened = false;
                Envir.RefreshDoorSpatialState(Door.Status);
                SendDoorStatus(Envir, Door.nX, Door.nY, Grobal2.RM_DOORCLOSE, 0, Door.nX, Door.nY, 0, "");
                result = true;
            }
            return result;
        }

        private void SendDoorStatus(Envirnoment Envir, int nX, int nY, short wIdent, short wX, int nDoorX, int nDoorY,
            int nA, string sStr)
        {
            MapCellinfo MapCellInfo;
            CellObject OSObject;
            TBaseObject BaseObject;
            int n1C = nX - 12;
            int n24 = nX + 12;
            int n20 = nY - 12;
            int n28 = nY + 12;
            for (var n10 = n1C; n10 <= n24; n10++)
            {
                for (var n14 = n20; n14 <= n28; n14++)
                {
                    var mapCell = false;
                    MapCellInfo = Envir.GetMapCellInfo(n10, n14, ref mapCell);
                    if (mapCell && MapCellInfo.ObjList != null)
                    {
                        for (var i = 0; i < MapCellInfo.Count; i++)
                        {
                            OSObject = MapCellInfo.ObjList[i];
                            if (OSObject != null && OSObject.CellType == CellType.OS_MOVINGOBJECT)
                            {
                                BaseObject = (TBaseObject)OSObject.CellObj;
                                if (BaseObject != null && !BaseObject.m_boGhost && BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                {
                                    BaseObject.SendMsg(BaseObject, wIdent, wX, nDoorX, nDoorY, nA, sStr);
                                }
                            }
                        }
                    }
                }
            }
        }

        private void ProcessMapDoor()
        {
            var doorMaps = M2Share.MapManager.GetDoorMapList();
            if ((!_mapShardProductionEnabled && !_mapShardPocEnabled) || doorMaps.Count < 2)
            {
                for (var i = 0; i < doorMaps.Count; i++)
                {
                    ProcessMapDoorsForMap(doorMaps[i]);
                }
                return;
            }

            var workItems = new MapShardWorkItem[doorMaps.Count];
            for (var i = 0; i < doorMaps.Count; i++)
            {
                workItems[i] = MapShardWorkItem.ForMap(doorMaps[i], ProcessMapDoorsForMap);
            }

            EnsureMapShardRuntime();
            _mapShardWorkerPool.ExecuteTick(Volatile.Read(ref _currentWorldTick), workItems);
        }

        private void ProcessMapDoorsForMap(Envirnoment envir)
        {
            int currentTick = Volatile.Read(ref _currentWorldBusinessTick);
            for (var index = 0; index < envir.m_DoorList.Count; index++)
            {
                var door = envir.m_DoorList[index];
                if (door.Status.boOpened && currentTick - door.Status.dwOpenTick > 5 * 1000)
                {
                    CloseDoor(envir, door);
                }
            }
        }

        private void ProcessEvents()
        {
            int count;
            int currentTick = WorldTickSnapshotContext.Current.TickCount;
            MagicEvent MagicEvent;
            TBaseObject BaseObject;
            for (var i = m_MagicEventList.Count - 1; i >= 0; i--)
            {
                MagicEvent = m_MagicEventList[i];
                if (MagicEvent != null)
                {
                    for (var j = MagicEvent.BaseObjectList.Count - 1; j >= 0; j--)
                    {
                        BaseObject = MagicEvent.BaseObjectList[j];
                        if (BaseObject.m_boDeath || BaseObject.m_boGhost || !BaseObject.m_boHolySeize)
                            MagicEvent.BaseObjectList.RemoveAt(j);
                    }
                    if (MagicEvent.BaseObjectList.Count <= 0 || (currentTick - MagicEvent.dwStartTick) > MagicEvent.dwTime ||
                        (currentTick - MagicEvent.dwStartTick) > 180000)
                    {
                        count = 0;
                        while (true)
                        {
                            if (MagicEvent.Events[count] != null) MagicEvent.Events[count].Close();
                            count++;
                            if (count >= 8) break;
                        }
                        MagicEvent = null;
                        m_MagicEventList.RemoveAt(i);
                    }
                }
            }
        }

        public TMagic FindMagic(string sMagicName)
        {
            MagicMetadataCatalog catalog = GetCurrentMagicMetadataCatalog();
            return catalog.TryGetByName(sMagicName, out TMagic magic) ? magic : null;
        }

        internal void PublishMagicMetadataCache()
        {
            SpinWait spinWait = default;
            while (Interlocked.CompareExchange(ref _magicMetadataCatalogRebuildState, 1, 0) != 0)
            {
                spinWait.SpinOnce();
            }

            try
            {
                IList<TMagic> source = Volatile.Read(ref m_MagicList);
                Volatile.Write(ref _magicMetadataCatalog, MagicMetadataCatalog.Build(source));
            }
            finally
            {
                Volatile.Write(ref _magicMetadataCatalogRebuildState, 0);
            }
        }

        internal int MagicMetadataCacheCount => GetCurrentMagicMetadataCatalog().Count;

        private MagicMetadataCatalog GetCurrentMagicMetadataCatalog()
        {
            IList<TMagic> source = Volatile.Read(ref m_MagicList);
            MagicMetadataCatalog catalog = Volatile.Read(ref _magicMetadataCatalog);
            if (catalog.IsCurrent(source))
            {
                return catalog;
            }

            SpinWait spinWait = default;
            while (Interlocked.CompareExchange(ref _magicMetadataCatalogRebuildState, 1, 0) != 0)
            {
                spinWait.SpinOnce();
                source = Volatile.Read(ref m_MagicList);
                catalog = Volatile.Read(ref _magicMetadataCatalog);
                if (catalog.IsCurrent(source))
                {
                    return catalog;
                }
            }

            try
            {
                source = Volatile.Read(ref m_MagicList);
                catalog = Volatile.Read(ref _magicMetadataCatalog);
                if (catalog.IsCurrent(source))
                {
                    return catalog;
                }

                catalog = MagicMetadataCatalog.Build(source);
                Volatile.Write(ref _magicMetadataCatalog, catalog);
                return catalog;
            }
            finally
            {
                Volatile.Write(ref _magicMetadataCatalogRebuildState, 0);
            }
        }

        public TMagic FindMagicFromBookName(string magicOrBookName)
        {
            if (string.IsNullOrWhiteSpace(magicOrBookName))
                return null;

            TMagic magic = FindMagic(magicOrBookName.Trim());
            if (magic != null)
                return magic;

            return FindMagicByNormalizedName(magicOrBookName);
        }

        public int GetMapRangeMonster(Envirnoment Envir, int nX, int nY, int nRange, IList<TBaseObject> List)
        {
            if (Envir == null) return 0;
            if (VisibilityGridBridge.TryCollectActors(
                    SpatialActorQueryKind.SpawnedMonster,
                    Envir,
                    nX,
                    nY,
                    nRange,
                    List,
                    out int spatialResult))
            {
                return spatialResult;
            }

            int start = List?.Count ?? 0;
            var result = 0;
            for (var i = 0; i < m_MonGenList.Count; i++)
            {
                var MonGen = m_MonGenList[i];
                if (MonGen == null) continue;
                if (MonGen.Envir != null && MonGen.Envir != Envir) continue;
                for (var j = 0; j < MonGen.CertList.Count; j++)
                {
                    var BaseObject = MonGen.CertList[j];
                    if (!BaseObject.m_boDeath && !BaseObject.m_boGhost && BaseObject.m_PEnvir == Envir &&
                        Math.Abs(BaseObject.m_nCurrX - nX) <= nRange && Math.Abs(BaseObject.m_nCurrY - nY) <= nRange)
                    {
                        if (List != null) List.Add(BaseObject);
                        result++;
                    }
                }
            }
            VisibilityGridBridge.ObserveActors(
                SpatialActorQueryKind.SpawnedMonster,
                Envir,
                nX,
                nY,
                nRange,
                List,
                start,
                result);
            return result;
        }

        public void AddMerchant(Merchant Merchant)
        {
            if (_mapShardProductionEnabled && MapShardExecutionContext.CurrentMap != null)
            {
                long sourceTick = Volatile.Read(ref _currentWorldTick);
                TryEnqueueMapShardDomainCommand(
                    sourceTick,
                    "map-shard-merchant-registry",
                    Merchant?.m_sCharName ?? string.Empty,
                    () =>
                    {
                        if (Merchant != null && !m_MerchantList.Contains(Merchant))
                        {
                            m_MerchantList.Add(Merchant);
                        }
                    });
                return;
            }
            M2Share.UserEngine.m_MerchantList.Add(Merchant);
        }

        public int GetMerchantList(Envirnoment Envir, int nX, int nY, int nRange, IList<TBaseObject> TmpList)
        {
            if (Envir == null) return TmpList?.Count ?? 0;
            if (ReferenceEquals(m_MerchantList, _merchantSpatialMembers) &&
                VisibilityGridBridge.TryCollectActors(
                    SpatialActorQueryKind.Merchant,
                    Envir,
                    nX,
                    nY,
                    nRange,
                    TmpList,
                    out int spatialResult,
                    SpatialActorQueryFilter.None,
                    _merchantSpatialMembers))
            {
                return TmpList?.Count ?? spatialResult;
            }

            int start = TmpList?.Count ?? 0;
            int result = 0;
            Merchant Merchant;
            for (var i = 0; i < m_MerchantList.Count; i++)
            {
                Merchant = m_MerchantList[i];
                if (Merchant.m_PEnvir == Envir && Math.Abs(Merchant.m_nCurrX - nX) <= nRange &&
                    Math.Abs(Merchant.m_nCurrY - nY) <= nRange)
                {
                    TmpList?.Add(Merchant);
                    result++;
                }
            }
            VisibilityGridBridge.ObserveActors(
                SpatialActorQueryKind.Merchant,
                Envir,
                nX,
                nY,
                nRange,
                TmpList,
                start,
                result,
                SpatialActorQueryFilter.None,
                ReferenceEquals(m_MerchantList, _merchantSpatialMembers) ? _merchantSpatialMembers : null);
            return TmpList?.Count ?? result;
        }

        public int GetNpcList(Envirnoment Envir, int nX, int nY, int nRange, IList<TBaseObject> TmpList)
        {
            if (Envir == null) return TmpList?.Count ?? 0;
            if (ReferenceEquals(QuestNPCList, _questNpcSpatialMembers) &&
                VisibilityGridBridge.TryCollectActors(
                    SpatialActorQueryKind.QuestNpc,
                    Envir,
                    nX,
                    nY,
                    nRange,
                    TmpList,
                    out int spatialResult,
                    SpatialActorQueryFilter.None,
                    _questNpcSpatialMembers))
            {
                return TmpList?.Count ?? spatialResult;
            }

            int start = TmpList?.Count ?? 0;
            int result = 0;
            NormNpc Npc;
            for (var i = 0; i < QuestNPCList.Count; i++)
            {
                Npc = QuestNPCList[i];
                if (Npc.m_PEnvir == Envir && Math.Abs(Npc.m_nCurrX - nX) <= nRange &&
                    Math.Abs(Npc.m_nCurrY - nY) <= nRange)
                {
                    TmpList?.Add(Npc);
                    result++;
                }
            }
            VisibilityGridBridge.ObserveActors(
                SpatialActorQueryKind.QuestNpc,
                Envir,
                nX,
                nY,
                nRange,
                TmpList,
                start,
                result,
                SpatialActorQueryFilter.None,
                ReferenceEquals(QuestNPCList, _questNpcSpatialMembers) ? _questNpcSpatialMembers : null);
            return TmpList?.Count ?? result;
        }

        public int ReloadMerchantList(TPlayObject requester = null)
        {
            var accepted = 0;
            for (var i = 0; i < m_MerchantList.Count; i++)
            {
                var merchant = m_MerchantList[i];
                if (!merchant.m_boGhost
                    && QueueLegacyScriptReload(merchant, requester, merchant.m_sCharName))
                {
                    accepted++;
                }
            }

            return accepted;
        }

        public int ReloadNpcList(TPlayObject requester = null)
        {
            var accepted = 0;
            for (var i = 0; i < QuestNPCList.Count; i++)
            {
                var npc = QuestNPCList[i];
                if (QueueLegacyScriptReload(npc, requester, npc.m_sCharName))
                {
                    accepted++;
                }
            }

            return accepted;
        }

        public bool QueueLegacyScriptReload(NormNpc npc, TPlayObject requester = null, string displayName = null)
        {
            ArgumentNullException.ThrowIfNull(npc);
            if (ScriptMainTickIsolation.IsEnabled)
            {
                return _legacyScriptReloadCoordinator.TryQueue(npc, requester, displayName);
            }

            npc.ClearScript();
            return npc is Merchant merchant
                ? merchant.LoadMerchantScript()
                : npc.LoadNPCScript();
        }

        public int GetMapMonster(Envirnoment Envir, IList<TBaseObject> List)
        {
            MonGenInfo MonGen;
            TBaseObject BaseObject;
            var result = 0;
            if (Envir == null) return result;
            for (var i = 0; i < m_MonGenList.Count; i++)
            {
                MonGen = m_MonGenList[i];
                if (MonGen == null) continue;
                for (var j = 0; j < MonGen.CertList.Count; j++)
                {
                    BaseObject = MonGen.CertList[j];
                    if (!BaseObject.m_boDeath && !BaseObject.m_boGhost && BaseObject.m_PEnvir == Envir)
                    {
                        if (List != null)
                            List.Add(BaseObject);
                        result++;
                    }
                }
            }
            return result;
        }

        public void HumanExpire(string sAccount)
        {
            TPlayObject PlayObject;
            if (!M2Share.g_Config.boKickExpireHuman) return;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (string.Compare(PlayObject.m_sUserID, sAccount, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    PlayObject.m_boExpire = true;
                    break;
                }
            }
        }

        public int GetMapHuman(string sMapName)
        {
            TPlayObject PlayObject;
            var result = 0;
            var Envir = M2Share.MapManager.FindMap(sMapName);
            if (Envir == null) return result;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (!PlayObject.m_boDeath && !PlayObject.m_boGhost && PlayObject.m_PEnvir == Envir) result++;
            }
            return result;
        }

        public int GetMapRageHuman(Envirnoment Envir, int nRageX, int nRageY, int nRage, IList<TBaseObject> List)
        {
            if (Envir == null) return 0;
            if (VisibilityGridBridge.TryCollectActors(
                    SpatialActorQueryKind.Player,
                    Envir,
                    nRageX,
                    nRageY,
                    nRage,
                    List,
                    out int spatialResult,
                    SpatialActorQueryFilter.Default,
                    _playerSpatialMembers))
            {
                return spatialResult;
            }

            int start = List?.Count ?? 0;
            var result = 0;
            TPlayObject PlayObject;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (!PlayObject.m_boDeath && !PlayObject.m_boGhost && PlayObject.m_PEnvir == Envir &&
                    Math.Abs(PlayObject.m_nCurrX - nRageX) <= nRage && Math.Abs(PlayObject.m_nCurrY - nRageY) <= nRage)
                {
                    List?.Add(PlayObject);
                    result++;
                }
            }
            VisibilityGridBridge.ObserveActors(
                SpatialActorQueryKind.Player,
                Envir,
                nRageX,
                nRageY,
                nRage,
                List,
                start,
                result,
                SpatialActorQueryFilter.Default,
                _playerSpatialMembers);
            return result;
        }

        public int GetStdItemIdx(string sItemName)
        {
            return TryFindStdItemByNameOrAlias(sItemName, out var foundIndex, out _)
                ? foundIndex + 1
                : -1;
        }

        /// <summary>
        /// 向每个人物发送消息
        /// </summary>
        public void SendBroadCastMsgExt(string sMsg, MsgType MsgType)
        {
            TPlayObject PlayObject;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (!PlayObject.m_boGhost && !PlayObject.IsGlobalMessageFiltered(MsgType))
                    PlayObject.SysMsg(sMsg, MsgColor.Red, MsgType);
            }
        }

        public void SendBroadCastMsg(string sMsg, MsgType MsgType)
        {
            TPlayObject PlayObject;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (!PlayObject.m_boGhost && !PlayObject.IsGlobalMessageFiltered(MsgType))
                {
                    PlayObject.SysMsg(sMsg, MsgColor.Red, MsgType);
                }
            }
        }

        public void sub_4AE514(TGoldChangeInfo GoldChangeInfo)
        {
            var accepted = false;
            long rejected = 0;
            HUtil32.EnterCriticalSection(m_LoadPlaySection);
            try
            {
                if (m_ChangeHumanDBGoldList.Count < PersistenceWorldHandoffCapacity)
                {
                    m_ChangeHumanDBGoldList.Add(GoldChangeInfo);
                    accepted = true;
                }
                else
                {
                    rejected = Interlocked.Increment(ref _goldNotificationHandoffRejected);
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(m_LoadPlaySection);
            }

            if (!accepted && (rejected & PersistenceHandoffRejectLogSampleMask) == 1)
            {
                M2Share.ErrorMessage($"[DB-HANDOFF-BACKPRESSURE] kind=GoldNotification rejected={rejected} capacity={PersistenceWorldHandoffCapacity}");
            }
        }

        public void ClearMonSayMsg()
        {
            MonGenInfo MonGen;
            TBaseObject MonBaseObject;
            for (var i = 0; i < m_MonGenList.Count; i++)
            {
                MonGen = m_MonGenList[i];
                for (var j = 0; j < MonGen.CertList.Count; j++)
                {
                    MonBaseObject = MonGen.CertList[j];
                    MonBaseObject.m_SayMsgList = null;
                }
            }
        }

        private void PrcocessData()
        {
            try
            {
                if (FixedTickSchedulerFeature.IsEnabled)
                {
                    var scheduler = new FixedTickScheduler(
                        FixedTickSchedulerOptions.FromEnvironment(),
                        eventObserver: OnFixedTickSchedulerEvent,
                        telemetry: GameServerFixedTickSchedulerTelemetry.Instance);
                    scheduler.Run(() => M2Share.boStartReady, _ => ProcessWorldTick());
                }
                else
                {
                    RunLegacyWorldLoop();
                }
            }
            catch (ThreadInterruptedException)
            {
                M2Share.MainOutMessage("[UserEngine] 主处理线程已请求停止。");
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        private void RunLegacyWorldLoop()
        {
            while (M2Share.boStartReady)
            {
                ProcessWorldTick();
                Thread.Sleep(20);
            }
        }

        private void ProcessWorldTick()
        {
            if (_mapShardProductionEnabled)
            {
                EnsureMapShardRuntime();
            }
            using var scriptTickIsolation = ScriptMainTickIsolation.EnterWorldTick();
            using var scriptExecutionBudget = ScriptExecutionBudget.EnterWorldTick();
            _mapShardScriptBudgetState = ScriptExecutionBudget.CaptureCurrentWorldTickState();
            long worldTick = Interlocked.Increment(ref _currentWorldTick);
            ApplyPendingRuntimeTuning(worldTick);
            ApplyPendingOverloadProtection(worldTick);
            WorldTickSnapshot worldTickSnapshot = WorldTickSnapshot.Capture(worldTick, M2Share.g_Config);
            Volatile.Write(ref _currentWorldBusinessTick, worldTickSnapshot.TickCount);
            using WorldTickSnapshotContext.Scope worldTickSnapshotScope =
                WorldTickSnapshotContext.Enter(worldTickSnapshot);
            using var tickMetrics = GameServerMetrics.MeasureTick();
            using WorldTickStageBudgetTracker.TickScope stageBudgetTick =
                _worldTickStageBudgetTracker.BeginTick(worldTick);
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.StructuralChanges, _worldTickStageBudgetTracker))
            {
                ResetMonsterSpawnBudget();
                BeginWorldObjectEcsAuthority();
                BeginMonsterEcsAuthority();
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Buff, _worldTickStageBudgetTracker))
            {
                AdvanceBuffScheduler();
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Inputs, _worldTickStageBudgetTracker))
            {
                using (GameServerMetrics.MeasureStage(WorldStage.Inputs))
                {
                    using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.Network);
                    _legacyScriptReloadCoordinator.Drain(
                        worldTickSnapshot.TxtScriptsReloadMaxApplyPerTick);
                    DrainWorldDomainCommands();
                    DrainWorldInputs();
                    FlushAIRuntimeStateSnapshot();
                }
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Movement, _worldTickStageBudgetTracker))
            {
                using (GameServerMetrics.MeasureStage(WorldStage.Humans))
                {
                    using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.World);
                    AdvanceProjectileAuthority(ProjectileExecutionPhase.Human);
                    ProcessHumans();
                    ProcessPlayerEcsProjection();
                }
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Combat, _worldTickStageBudgetTracker))
            {
                DrainCombatPipeline();
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Ai, _worldTickStageBudgetTracker))
            {
                using (GameServerMetrics.MeasureStage(WorldStage.Monsters))
                {
                    using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.Ai);
                    AdvanceProjectileAuthority(ProjectileExecutionPhase.Monster);
                    ProcessMonsters();
                    ProcessMonsterAiSchedulerShadow();
                    ProcessMonsterEcsShadow();
                }
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Combat, _worldTickStageBudgetTracker))
            {
                DrainCombatPipeline();
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Scripts, _worldTickStageBudgetTracker))
            {
                using (GameServerMetrics.MeasureStage(WorldStage.Merchants))
                {
                    using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.World);
                    ProcessMerchants();
                }
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Combat, _worldTickStageBudgetTracker))
            {
                DrainCombatPipeline();
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Scripts, _worldTickStageBudgetTracker))
            {
                using (GameServerMetrics.MeasureStage(WorldStage.Npcs))
                {
                    using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.Script);
                    ProcessNpcs();
                }
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Combat, _worldTickStageBudgetTracker))
            {
                DrainCombatPipeline();
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Scripts, _worldTickStageBudgetTracker))
            {
                using (GameServerMetrics.MeasureStage(WorldStage.Events))
                {
                    using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.Script);
                    M2Share.RobotManage?.Run();
                }
                if ((worldTickSnapshot.TickCount - dwProcessMissionsTime) > 1000)
                {
                    dwProcessMissionsTime = worldTickSnapshot.TickCount;
                    using (GameServerMetrics.MeasureStage(WorldStage.Missions))
                    {
                        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.Script);
                        ProcessMissions();
                    }
                    using (GameServerMetrics.MeasureStage(WorldStage.Events))
                    {
                        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.World);
                        ProcessEvents();
                    }
                }
                using (GameServerMetrics.MeasureStage(WorldStage.Events))
                {
                    using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.World);
                    M2Share.CSharpScriptManager?.DrainDeferredScriptEvents(
                        worldTickSnapshot.ScriptsDeferredEventsMaxPerWorldTick);
                }
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.StructuralChanges, _worldTickStageBudgetTracker))
            {
                using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.World);
                ProcessWorldObjectEcsShadow();
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.InterestManagement, _worldTickStageBudgetTracker))
            {
                using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.World);
                ProcessVisibilityMapMaintenance();
                if ((worldTickSnapshot.TickCount - dwProcessMapDoorTick) > 500)
                {
                    dwProcessMapDoorTick = worldTickSnapshot.TickCount;
                    using (GameServerMetrics.MeasureStage(WorldStage.MapDoors))
                    {
                        ProcessMapDoor();
                    }
                }
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Outputs, _worldTickStageBudgetTracker))
            {
                using (GameServerMetrics.MeasureStage(WorldStage.Outputs))
                {
                    using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterGlobal(RandomStreamSystem.Network);
                    DrainWorldOutputs();
                }
            }
            using (GameServerMetrics.MeasureTickStage(WorldTickStage.Snapshots, _worldTickStageBudgetTracker))
            {
                M2Share.CastleManager?.PublishDefenseRuntimeSnapshots();
                PublishGlobalRankingSnapshot(worldTickSnapshot.TickCount);
                CompleteBuffSchedulerAuthority();
                CompleteWorldObjectEcsAuthority();
                CompleteMonsterEcsAuthority();
            }
        }

        private void DrainWorldInputs()
        {
            _worldCommandBuffer.DrainInputs(_maxWorldInputsPerTick, _worldInputExecutor);
        }

        private void DrainWorldDomainCommands()
        {
            _worldCommandBuffer.DrainDomainCommands(
                _maxWorldDomainCommandsPerTick,
                _worldDomainCommandExecutor);
        }

        private void DrainWorldOutputs()
        {
            if (!_worldCommandBuffersEnabled)
            {
                return;
            }

            if (_broadcastOutputEnabled)
            {
                _worldOutputBatcher.Drain(
                    _worldCommandBuffer,
                    _maxWorldOutputsPerTick,
                    ExecuteWorldOutputBatch,
                    ExecuteSharedWorldOutputBatch);
                return;
            }

            _worldCommandBuffer.DrainOutputs(_maxWorldOutputsPerTick, _worldOutputExecutor);
        }

        private void ExecuteWorldInput(PlayerInputCommand command)
        {
            if (command.Kind == PlayerInputKind.RobotLifecycleTick)
            {
                if (command.Player is RobotPlayObject lifecycleRobot)
                {
                    try
                    {
                        ProcessAIPlayObjectWorldTick(lifecycleRobot);
                    }
                    finally
                    {
                        _pendingAIWorldTicks.TryRemove(lifecycleRobot, out _);
                    }
                }

                return;
            }

            if (command.Player.m_boOffLineFlag || command.Player.m_nSessionID != command.SessionId)
            {
                return;
            }

            if (command.Kind == PlayerInputKind.RobotCommand)
            {
                if (command.Player is RobotPlayObject robot)
                {
                    robot.ApplySharedRobotCoreCommand(command.RobotCommand);
                }

                return;
            }

            ProcessUserMessage(command.Player, command.Packet, command.Payload);
        }

        private void ProcessAIPlayObjectWorldTick(RobotPlayObject playObject)
        {
            if (!IsAIPlayObjectRegistered(playObject))
            {
                return;
            }

            var observer = RobotWorldTickObserverForValidation;
            if (observer != null)
            {
                observer(playObject);
                return;
            }

            ProcessAIPlayObjectLifecycleTick(playObject, WorldTickSnapshotContext.Current.TickCount);
        }

        private static void ExecuteWorldOutput(WorldOutputCommand command)
        {
            M2Share.GateManager.AddGateBuffer(command.GateIndex, command.Buffer);
        }

        private static void ExecuteWorldOutputBatch(int gateIndex, ReadOnlyMemory<byte> buffer)
        {
            M2Share.GateManager.AddGateBuffer(gateIndex, buffer.Span);
        }

        private static bool ExecuteSharedWorldOutputBatch(
            int gateIndex,
            SharedGateSendBatch batch)
        {
            return M2Share.GateManager.AddSharedGateBatch(gateIndex, batch);
        }

        private static void OnWorldTickStageBudgetEvent(WorldTickStageBudgetEvent budgetEvent)
        {
            M2Share.MainOutMessage(
                $"[UserEngine] 世界阶段持续超预算: 阶段={budgetEvent.Stage}, " +
                $"Tick={budgetEvent.TickIndex}, 耗时={budgetEvent.Duration.TotalMilliseconds:F3}ms, " +
                $"预算={budgetEvent.Budget.TotalMilliseconds:F3}ms, 连续={budgetEvent.ConsecutiveBreaches}。" );
        }
        private static void OnFixedTickSchedulerEvent(FixedTickSchedulerEvent schedulerEvent)
        {
            M2Share.MainOutMessage(
                $"[UserEngine] 固定 Tick 调度告警: 类型={schedulerEvent.Kind}, " +
                $"Tick={schedulerEvent.TickIndex}, 耗时={schedulerEvent.Duration.TotalMilliseconds:F2}ms, " +
                $"滞后={schedulerEvent.SchedulingLag.TotalMilliseconds:F2}ms, 跳过={schedulerEvent.SkippedTicks}。");
        }

        private static void ExecuteWorldDomainCommand(WorldDomainCommand command)
        {
            try
            {
                command.Action();
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage(
                    "[WORLD-DOMAIN-ACTION-FAILED] domain=" + command.Domain
                    + " type=" + ex.GetType().Name);
            }
        }

        public string GetHomeInfo(ref short nX, ref short nY)
        {
            string result;
            if (M2Share.StartPointList.Count > 0)
            {
                int I;
                if (M2Share.StartPointList.Count > M2Share.g_Config.nStartPointSize)
                    I = M2Share.RandomNumber.Random(M2Share.g_Config.nStartPointSize);
                else
                    I = 0;
                result = M2Share.GetStartPointInfo(I, ref nX, ref nY);
            }
            else
            {
                result = M2Share.g_Config.sHomeMap;
                nX = M2Share.g_Config.nHomeX;
                nY = M2Share.g_Config.nHomeY;
            }
            return result;
        }

        public void StartAI()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiThreadLock, 74, "GameSvr/UsrSystem/UsrEngn.cs :: _aiThreadLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_processAiThread == null || HasThreadState(_processAiThread, ThreadState.Stopped))
                    {
                        _processAiThread = CreateAIThread();
                    }

                    _aiStopRequested = false;
                    StartAIConfigHotReloadWatcher();
                    if (HasThreadState(_processAiThread, ThreadState.Unstarted))
                    {
                        _processAiThread.Start();
                    }
                }
            }
        }

        internal bool StopAIThreadForValidation(TimeSpan timeout)
        {
            return StopAIThread(timeout);
        }

        private bool StopAIThread(TimeSpan timeout)
        {
            Thread thread;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiThreadLock, 74, "GameSvr/UsrSystem/UsrEngn.cs :: _aiThreadLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _aiStopRequested = true;
                    StopAIConfigHotReloadWatcher();
                    thread = _processAiThread;
                }
            }

            var stopped = StopThreadIfAlive(thread, timeout, "AutoLogin AI");
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiThreadLock, 74, "GameSvr/UsrSystem/UsrEngn.cs :: _aiThreadLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (ReferenceEquals(_processAiThread, thread)
                        && (thread == null || HasThreadState(thread, ThreadState.Stopped)))
                    {
                        _processAiThread = CreateAIThread();
                    }
                }
            }

            return stopped;
        }

        private static bool HasThreadState(Thread thread, ThreadState state)
        {
            return thread != null && (thread.ThreadState & state) == state;
        }

        internal void StartAIConfigHotReloadWatcher()
        {
            _robotLifecycleService.StartOrRefreshHotReload();
        }

        internal void RefreshAIConfigHotReloadWatcher()
        {
            _robotLifecycleService.RefreshHotReload();
        }

        internal void StopAIConfigHotReloadWatcher()
        {
            _robotLifecycleService.StopHotReload();
        }

        internal RobotPlayerConfigHotReloadStatus GetAIConfigHotReloadStatusForValidation()
        {
            return _robotLifecycleService.GetHotReloadStatus();
        }

        internal bool IsAIConfigHotReloadWatchedPathForValidation(string path)
        {
            return _robotLifecycleService.IsWatchedPathForValidation(path);
        }

        internal RobotAIConfigBatchReloadResult TriggerAIConfigHotReloadForValidation(string changedPath)
        {
            return _robotLifecycleService.TriggerReloadForValidation(changedPath);
        }

        internal bool NotifyAIConfigHotReloadChangedForValidation(string changedPath)
        {
            return _robotLifecycleService.NotifyChangedForValidation(changedPath);
        }

        public void AddAILogon(TAILogon AI)
        {
            if (AI == null)
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiLogonListLock, 73, "GameSvr/UsrSystem/UsrEngn.cs :: _aiLogonListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    m_UserLogonList.Add(AI);
                }
            }

            MarkAIRuntimeStateDirty();
        }

        private static TAILogon CloneAILogon(TAILogon source)
        {
            if (source == null)
            {
                return null;
            }

            return new TAILogon
            {
                sCharName = source.sCharName ?? string.Empty,
                sMapName = source.sMapName ?? string.Empty,
                sConfigFileName = source.sConfigFileName ?? string.Empty,
                sHeroConfigFileName = source.sHeroConfigFileName ?? string.Empty,
                sFilePath = source.sFilePath ?? string.Empty,
                sConfigListFileName = source.sConfigListFileName ?? string.Empty,
                sHeroConfigListFileName = source.sHeroConfigListFileName ?? string.Empty,
                nX = source.nX,
                nY = source.nY,
                boHasRuntimeState = source.boHasRuntimeState,
                sHomeMap = source.sHomeMap ?? string.Empty,
                nHomeX = source.nHomeX,
                nHomeY = source.nHomeY,
                boProtectStatus = source.boProtectStatus,
                sManagedMapName = source.sManagedMapName ?? string.Empty,
                nProtectTargetX = source.nProtectTargetX,
                nProtectTargetY = source.nProtectTargetY,
                boProtectOK = source.boProtectOK,
                nGotoProtectXYCount = source.nGotoProtectXYCount,
                nAutoReviveCount = source.nAutoReviveCount
            };
        }

        public int RemoveQueuedAILogon(string sName)
        {
            if (string.IsNullOrWhiteSpace(sName))
            {
                return 0;
            }

            var name = sName.Trim();
            var removed = 0;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiLogonListLock, 73, "GameSvr/UsrSystem/UsrEngn.cs :: _aiLogonListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = m_UserLogonList.Count - 1; i >= 0; i--)
                    {
                        var item = m_UserLogonList[i];
                        if (item != null
                            && string.Equals((item.sCharName ?? string.Empty).Trim(), name, StringComparison.OrdinalIgnoreCase))
                        {
                            m_UserLogonList.RemoveAt(i);
                            removed++;
                        }
                    }
                }
            }

            if (removed > 0)
            {
                MarkAIRuntimeStateDirty();
                FlushAIRuntimeStateSnapshot(force: true);
            }

            return removed;
        }

        public int ClearQueuedAILogons()
        {
            int count;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiLogonListLock, 73, "GameSvr/UsrSystem/UsrEngn.cs :: _aiLogonListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    count = m_UserLogonList.Count;
                    m_UserLogonList.Clear();
                }
            }

            if (count > 0)
            {
                MarkAIRuntimeStateDirty();
                FlushAIRuntimeStateSnapshot(force: true);
            }

            return count;
        }

        private bool TryDequeueAILogon(out TAILogon AI)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiLogonListLock, 73, "GameSvr/UsrSystem/UsrEngn.cs :: _aiLogonListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (m_UserLogonList.Count > 0)
                    {
                        AI = m_UserLogonList[0];
                        m_UserLogonList.RemoveAt(0);
                        MarkAIRuntimeStateDirty();
                        return true;
                    }
                }
            }

            AI = null;
            return false;
        }

        public IReadOnlyList<string> SnapshotQueuedAICharacterNames()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiLogonListLock, 73, "GameSvr/UsrSystem/UsrEngn.cs :: _aiLogonListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var result = new List<string>(m_UserLogonList.Count);
                    for (var i = 0; i < m_UserLogonList.Count; i++)
                    {
                        var item = m_UserLogonList[i];
                        if (!string.IsNullOrWhiteSpace(item?.sCharName))
                        {
                            result.Add(item.sCharName.Trim());
                        }
                    }

                    return result;
                }
            }
        }

        internal IReadOnlyList<TAILogon> SnapshotQueuedAILogons()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_aiLogonListLock, 73, "GameSvr/UsrSystem/UsrEngn.cs :: _aiLogonListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var result = new List<TAILogon>(m_UserLogonList.Count);
                    for (var i = 0; i < m_UserLogonList.Count; i++)
                    {
                        var clone = CloneAILogon(m_UserLogonList[i]);
                        if (clone != null)
                        {
                            result.Add(clone);
                        }
                    }

                    return result;
                }
            }
        }

        public IReadOnlyList<string> SnapshotActiveAICharacterNames()
        {
            IReadOnlyList<TPlayObject> snapshot = _aiPlayObjects.Snapshot();
            var result = new List<string>(snapshot.Count);
            for (var i = 0; i < snapshot.Count; i++)
            {
                var item = snapshot[i];
                if (item != null && !item.m_boGhost && !string.IsNullOrWhiteSpace(item.m_sCharName))
                {
                    result.Add(item.m_sCharName.Trim());
                }
            }

            return result;
        }

        internal IReadOnlyList<RobotPlayObject> SnapshotActiveAIPlayObjects()
        {
            IReadOnlyList<TPlayObject> snapshot = _aiPlayObjects.Snapshot();
            var result = new List<RobotPlayObject>(snapshot.Count);
            for (var i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i] is RobotPlayObject item
                    && !item.m_boGhost
                    && !string.IsNullOrWhiteSpace(item.m_sCharName))
                {
                    result.Add(item);
                }
            }

            return result;
        }

        private IReadOnlyList<RobotPlayObject> SnapshotAIPlayObjectsForScheduling()
        {
            IReadOnlyList<TPlayObject> snapshot = _aiPlayObjects.Snapshot();
            var result = new List<RobotPlayObject>(snapshot.Count);
            for (var i = 0; i < snapshot.Count; i++)
            {
                if (snapshot[i] is RobotPlayObject item)
                {
                    result.Add(item);
                }
            }

            return result;
        }
        public RobotAIConfigBatchReloadResult ReloadActiveAIObjectConfigs(string sName = null)
        {
            var result = new RobotAIConfigBatchReloadResult
            {
                TargetName = (sName ?? string.Empty).Trim()
            };
            IReadOnlyList<TPlayObject> activeSnapshot = _aiPlayObjects.Snapshot();
            var snapshot = new List<RobotPlayObject>(activeSnapshot.Count);
            for (var i = 0; i < activeSnapshot.Count; i++)
            {
                if (activeSnapshot[i] is RobotPlayObject item)
                {
                    snapshot.Add(item);
                }
            }

            foreach (var robot in snapshot)
            {
                if (!string.IsNullOrWhiteSpace(result.TargetName)
                    && !string.Equals(robot.m_sCharName, result.TargetName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (robot.m_boGhost)
                {
                    result.SkippedGhost++;
                    result.Items.Add(new GameServerAdminRobotOperationItemResultDto
                    {
                        CharacterName = string.IsNullOrWhiteSpace(robot.m_sCharName) ? "-" : robot.m_sCharName.Trim(),
                        Source = "Active",
                        Result = "SkippedGhost",
                        Detail = "活动假人对象已标记 Ghost，跳过配置重载。",
                        MapName = robot.m_PEnvir?.sMapName ?? robot.m_sMapName ?? string.Empty,
                        ConfigFileName = robot.m_sConfigFileName ?? string.Empty
                    });
                    GameAdminRobotEventBuffer.Record(
                        "服务端配置重载日志",
                        "活动假人配置",
                        "SkippedGhost",
                        robot.m_sCharName,
                        "活动假人对象已标记 Ghost，跳过配置重载。",
                        "目标: " + result.TargetName,
                        source: "GameSvr",
                        severity: "警告",
                        account: robot.m_sUserID ?? string.Empty,
                        mapName: robot.m_PEnvir?.sMapName ?? robot.m_sMapName ?? string.Empty,
                        x: robot.m_nCurrX,
                        y: robot.m_nCurrY,
                        configFileName: robot.m_sConfigFileName ?? string.Empty);
                    continue;
                }

                result.Total++;
                var reload = robot.ReloadAIObjectConfig();
                if (reload.Success)
                {
                    result.Succeeded++;
                }
                else
                {
                    result.Failed++;
                }

                if (reload.KeptPrevious)
                {
                    result.KeptPrevious++;
                }

                result.Messages.Add(reload.CharacterName
                    + ": "
                    + (reload.Success ? "OK" : "FAIL")
                    + " "
                    + reload.Message);
                result.Items.Add(new GameServerAdminRobotOperationItemResultDto
                {
                    CharacterName = string.IsNullOrWhiteSpace(reload.CharacterName)
                        ? (robot.m_sCharName ?? "-")
                        : reload.CharacterName.Trim(),
                    Source = "Active",
                    Result = reload.Success ? "ReloadSucceeded" : "ReloadFailed",
                    Detail = reload.KeptPrevious
                        ? reload.Message + "；已保留旧配置。"
                        : reload.Message,
                    MapName = robot.m_PEnvir?.sMapName ?? robot.m_sMapName ?? string.Empty,
                    ConfigFileName = string.IsNullOrWhiteSpace(reload.ResolvedFileName)
                        ? robot.m_sConfigFileName ?? string.Empty
                        : reload.ResolvedFileName
                });
                GameAdminRobotEventBuffer.Record(
                    "服务端配置重载日志",
                    "活动假人配置",
                    reload.Success ? "ReloadSucceeded" : "ReloadFailed",
                    string.IsNullOrWhiteSpace(reload.CharacterName) ? robot.m_sCharName : reload.CharacterName,
                    reload.Message,
                    reload.KeptPrevious ? reload.Message + "；已保留旧配置。" : reload.Message,
                    source: "GameSvr",
                    severity: reload.Success ? (reload.KeptPrevious ? "警告" : "正常") : "错误",
                    account: robot.m_sUserID ?? string.Empty,
                    mapName: robot.m_PEnvir?.sMapName ?? robot.m_sMapName ?? string.Empty,
                    x: robot.m_nCurrX,
                    y: robot.m_nCurrY,
                    configFileName: string.IsNullOrWhiteSpace(reload.ResolvedFileName)
                        ? robot.m_sConfigFileName ?? string.Empty
                        : reload.ResolvedFileName);
            }

            RefreshAIConfigHotReloadWatcher();
            return result;
        }

        public bool HasActiveAIPlayObject(string sName)
        {
            if (string.IsNullOrWhiteSpace(sName))
            {
                return false;
            }

            var normalizedName = sName.Trim();
            IReadOnlyList<TPlayObject> snapshot = _aiPlayObjects.Snapshot();
            for (var i = 0; i < snapshot.Count; i++)
            {
                var item = snapshot[i];
                if (item != null
                    && !item.m_boGhost
                    && string.Equals(item.m_sCharName, normalizedName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        public bool HasOnlineOrActiveAIPlayObject(string sName)
        {
            if (string.IsNullOrWhiteSpace(sName))
            {
                return false;
            }

            return GetPlayObject(sName.Trim()) != null || HasActiveAIPlayObject(sName);
        }

        public bool RequestKickAIPlayObject(string sName)
        {
            if (string.IsNullOrWhiteSpace(sName))
            {
                return false;
            }

            var normalizedName = sName.Trim();
            TPlayObject playObject = null;
            IReadOnlyList<TPlayObject> snapshot = _aiPlayObjects.Snapshot();
            for (var i = 0; i < snapshot.Count; i++)
            {
                var candidate = snapshot[i];
                if (candidate != null
                    && !candidate.m_boGhost
                    && string.Equals(candidate.m_sCharName, normalizedName, StringComparison.OrdinalIgnoreCase))
                {
                    playObject = candidate;
                    break;
                }
            }

            if (playObject == null)
            {
                return false;
            }

            playObject.m_boKickFlag = true;
            playObject.m_boEmergencyClose = true;
            playObject.m_boGhost = true;
            GameAdminRobotEventBuffer.Record(
                "服务端回收日志",
                "后台踢出",
                "GhostMarked",
                playObject.m_sCharName,
                "后台已请求停止活动假人并标记 Ghost。",
                "单个停止请求，等待后续回收。",
                source: "GameSvr",
                severity: "警告",
                account: playObject.m_sUserID ?? string.Empty,
                mapName: playObject.m_PEnvir?.sMapName ?? playObject.m_sMapName ?? string.Empty,
                x: playObject.m_nCurrX,
                y: playObject.m_nCurrY,
                configFileName: ResolveRobotConfigFileName(playObject));

            MarkAIRuntimeStateDirty();
            FlushAIRuntimeStateSnapshot(force: true);
            RefreshAIConfigHotReloadWatcher();
            return true;
        }
        public int RequestKickAllAIPlayObjects()
        {
            var count = 0;
            IReadOnlyList<TPlayObject> snapshot = _aiPlayObjects.Snapshot();
            for (var i = 0; i < snapshot.Count; i++)
            {
                var playObject = snapshot[i];
                if (playObject == null || playObject.m_boGhost)
                {
                    continue;
                }

                playObject.m_boKickFlag = true;
                playObject.m_boEmergencyClose = true;
                playObject.m_boGhost = true;
                GameAdminRobotEventBuffer.Record(
                    "服务端回收日志",
                    "后台踢出",
                    "GhostMarked",
                    playObject.m_sCharName,
                    "后台已请求停止活动假人并标记 Ghost。",
                    "停止全部请求，等待后续回收。",
                    source: "GameSvr",
                    severity: "警告",
                    account: playObject.m_sUserID ?? string.Empty,
                    mapName: playObject.m_PEnvir?.sMapName ?? playObject.m_sMapName ?? string.Empty,
                    x: playObject.m_nCurrX,
                    y: playObject.m_nCurrY,
                    configFileName: ResolveRobotConfigFileName(playObject));
                count++;
            }

            if (count > 0)
            {
                MarkAIRuntimeStateDirty();
                FlushAIRuntimeStateSnapshot(force: true);
                RefreshAIConfigHotReloadWatcher();
            }

            return count;
        }
        internal void AddAIPlayObjectForValidation(TPlayObject playObject)
        {
            if (playObject == null)
            {
                return;
            }

            if (playObject is RobotPlayObject robot)
            {
                RobotPlayerIdentityService.ApplyTo(robot);
            }

            if (_aiPlayObjects.TryAdd(playObject))
            {
                MarkAIRuntimeStateDirty();
            }

            RefreshAIConfigHotReloadWatcher();
        }
        internal int PlayObjectFreeCountForValidation => m_PlayObjectFreeList.Count;

        internal int ReclaimGhostAIPlayObjectsForValidation()
        {
            return ReclaimGhostAIPlayObjects(closeGate: false, notifyServerGroup: false);
        }

        internal int ReclaimGhostAIPlayObjectsWithExternalNotificationsForValidation()
        {
            return ReclaimGhostAIPlayObjects(closeGate: true, notifyServerGroup: true);
        }

        internal bool RestoreAICharacterStateForValidation(RobotPlayObject playObject, string filePath)
        {
            return TryRestoreAICharacterState(playObject, filePath);
        }

        internal bool RestoreAICharacterStateFromDatabaseForValidation(RobotPlayObject playObject)
        {
            return TryRestoreAICharacterStateFromDatabase(playObject);
        }

        internal bool RegenAIObjectForValidation(TAILogon ai)
        {
            return RegenAIObject(ai);
        }

        private int ReclaimGhostAIPlayObjects(bool closeGate, bool notifyServerGroup)
        {
            var count = 0;
            var scanWatch = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                TPlayObject playObject = null;
                IReadOnlyList<TPlayObject> snapshot = _aiPlayObjects.Snapshot();
                int activeCount = snapshot.Count;
                int ghostCount = 0;
                for (var i = 0; i < snapshot.Count; i++)
                {
                    var candidate = snapshot[i];
                    if (candidate == null || !candidate.m_boGhost)
                    {
                        continue;
                    }

                    ghostCount++;
                    playObject ??= candidate;
                }

                if (playObject == null)
                {
                    if (count > 0)
                    {
                        RecordRobotReclaimEvent(
                            "ScanCompleted",
                            null,
                            "Ghost 假人扫描已完成。",
                            "本轮异常回收扫描共完成 " + count + " 个 Ghost 对象。",
                            "正常",
                            Math.Max(1, count),
                            Math.Max(1, count),
                            scanWatch.ElapsedMilliseconds,
                            "UserEngine.ReclaimGhostAIPlayObjects",
                            "activeCount=" + activeCount + ", ghostCount=" + ghostCount,
                            "reclaimedCount=" + count + ", closeGate=" + FormatRobotReclaimBool(closeGate) + ", notifyServerGroup=" + FormatRobotReclaimBool(notifyServerGroup),
                            "RobotReclaimScan");
                    }

                    return count;
                }

                var attemptNumber = count + 1;
                var attemptCount = Math.Max(attemptNumber, ghostCount);
                RecordRobotReclaimEvent(
                    "CandidateFound",
                    playObject,
                    "发现 Ghost 假人待回收。",
                    "扫描到 Ghost 对象，准备进入逐步回收。",
                    "警告",
                    attemptNumber,
                    attemptCount,
                    scanWatch.ElapsedMilliseconds,
                    "UserEngine.ReclaimGhostAIPlayObjects",
                    BuildRobotReclaimRuntimeValue(playObject, "扫描命中", closeGate, notifyServerGroup, activeCount, ghostCount),
                    "等待 ReclaimAIPlayObject 逐步回收。",
                    "RobotReclaim:" + (playObject.m_sCharName ?? string.Empty));

                if (ReclaimAIPlayObject(playObject, closeGate, notifyServerGroup, attemptNumber, attemptCount))
                {
                    count++;
                }
            }
        }

        private bool ReclaimAIPlayObject(TPlayObject playObject, bool closeGate, bool notifyServerGroup, int attemptNumber = 1, int attemptCount = 1)
        {
            if (playObject == null)
            {
                return false;
            }

            var operationWatch = System.Diagnostics.Stopwatch.StartNew();
            attemptNumber = Math.Max(1, attemptNumber);
            attemptCount = Math.Max(attemptNumber, attemptCount);
            string SnapshotValue(string label)
            {
                var counts = SnapshotAIPlayObjectCounts();
                return BuildRobotReclaimRuntimeValue(playObject, label, closeGate, notifyServerGroup, counts.ActiveCount, counts.GhostCount);
            }

            void RunReclaimStep(string category, string summary, string detail, Action action)
            {
                var beforeValue = SnapshotValue(category + " 前");
                var stepWatch = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    action();
                    stepWatch.Stop();
                    RecordRobotReclaimEvent(
                        category,
                        playObject,
                        summary,
                        detail,
                        "正常",
                        attemptNumber,
                        attemptCount,
                        stepWatch.ElapsedMilliseconds,
                        "UserEngine.ReclaimAIPlayObject." + category,
                        beforeValue,
                        SnapshotValue(category + " 后"));
                }
                catch (Exception ex)
                {
                    stepWatch.Stop();
                    RecordRobotReclaimEvent(
                        category + "Failed",
                        playObject,
                        summary + "失败。",
                        detail + "；异常: " + ex.Message,
                        "错误",
                        attemptNumber,
                        attemptCount,
                        stepWatch.ElapsedMilliseconds,
                        "UserEngine.ReclaimAIPlayObject." + category,
                        beforeValue,
                        "失败: " + ex.Message);
                    throw;
                }
            }

            var removeBeforeValue = SnapshotValue("移除前");
            if (!_aiPlayObjects.TryRemove(playObject))
            {
                RecordRobotReclaimEvent(
                    "RemoveFromActiveListSkipped",
                    playObject,
                    "Ghost 假人未在活动列表中，跳过回收。",
                    "回收前对象已不在活动假人列表，可能已被其他线程处理。",
                    "警告",
                    attemptNumber,
                    attemptCount,
                    operationWatch.ElapsedMilliseconds,
                    "UserEngine.ReclaimAIPlayObject.RemoveFromActiveList",
                    removeBeforeValue,
                    SnapshotValue("移除跳过后"));
                return false;
            }

            int activeCountAfterRemove = _aiPlayObjects.Count;

            RecordRobotReclaimEvent(
                "RemoveFromActiveList",
                playObject,
                "Ghost 假人已从活动列表移除。",
                "活动假人列表移除完成，后续会执行消失、释放、交易取消、保存和外部通知边界。",
                "正常",
                attemptNumber,
                attemptCount,
                operationWatch.ElapsedMilliseconds,
                "UserEngine.ReclaimAIPlayObject.RemoveFromActiveList",
                removeBeforeValue,
                BuildRobotReclaimRuntimeValue(playObject, "移除后", closeGate, notifyServerGroup, activeCountAfterRemove, SnapshotAIPlayObjectCounts().GhostCount));

            RunReclaimStep(
                "StateDirtyMarked",
                "已标记假人运行态需要刷新。",
                "活动列表已变化，需要刷新运行态快照。",
                () => MarkAIRuntimeStateDirty());
            RunReclaimStep(
                "Disappear",
                "Ghost 假人已执行消失处理。",
                "调用 Disappear 清理地图可见状态。",
                () => playObject.Disappear());
            RunReclaimStep(
                "AddToFreeList",
                "Ghost 假人已进入空闲对象池。",
                "调用 AddToHumanFreeList 释放对象并刷新 GhostTick。",
                () => AddToHumanFreeList(playObject));
            RunReclaimStep(
                "CancelDeal",
                "Ghost 假人交易状态已取消。",
                "调用 DealCancelA 清理交易边界。",
                () => playObject.DealCancelA());
            RunReclaimStep(
                "SaveHumanRcd",
                "Ghost 假人角色记录已提交保存路径。",
                "调用 SaveHumanRcd，AI 对象会进入 FrontEngine 保存队列或 pending journal。",
                () => SaveHumanRcd(playObject));
            if (closeGate)
            {
                RunReclaimStep(
                    "CloseGateUser",
                    "Ghost 假人网关连接已关闭。",
                    "调用 GateManager.CloseUser，关闭 GateIdx/Socket 对应连接。",
                    () => M2Share.GateManager?.CloseUser(playObject.m_nGateIdx, playObject.m_nSocket));
            }
            else
            {
                RecordRobotReclaimEvent(
                    "CloseGateUserSkipped",
                    playObject,
                    "本次 Ghost 回收未请求关闭网关连接。",
                    "closeGate=false，验证或内部路径仅执行本地回收。",
                    "正常",
                    attemptNumber,
                    attemptCount,
                    operationWatch.ElapsedMilliseconds,
                    "UserEngine.ReclaimAIPlayObject.CloseGateUser",
                    SnapshotValue("关闭网关跳过前"),
                    "closeGate=false");
            }

            if (notifyServerGroup)
            {
                RunReclaimStep(
                    "ServerGroupLogout",
                    "Ghost 假人跨服下线通知已发送。",
                    "调用 SendServerGroupMsg(ISM_USERLOGOUT) 广播下线边界。",
                    () => SendServerGroupMsg(Grobal2.ISM_USERLOGOUT, M2Share.nServerIndex, playObject.m_sCharName));
            }
            else
            {
                RecordRobotReclaimEvent(
                    "ServerGroupLogoutSkipped",
                    playObject,
                    "本次 Ghost 回收未发送跨服下线通知。",
                    "notifyServerGroup=false，验证或内部路径仅执行本地回收。",
                    "正常",
                    attemptNumber,
                    attemptCount,
                    operationWatch.ElapsedMilliseconds,
                    "UserEngine.ReclaimAIPlayObject.ServerGroupLogout",
                    SnapshotValue("跨服通知跳过前"),
                    "notifyServerGroup=false");
            }

            RunReclaimStep(
                "SnapshotFlush",
                "Ghost 假人运行态快照已刷新。",
                "调用 FlushAIRuntimeStateSnapshot(force: true) 立即写入回收后的运行态。",
                () => FlushAIRuntimeStateSnapshot(force: true));
            RunReclaimStep(
                "HotReloadWatcherRefresh",
                "假人配置热重载监视已刷新。",
                "调用 RefreshAIConfigHotReloadWatcher 同步活动假人引用。",
                () => RefreshAIConfigHotReloadWatcher());
            operationWatch.Stop();
            RecordRobotReclaimEvent(
                "Reclaimed",
                playObject,
                "Ghost 假人已完成回收。",
                "已从活动假人列表移除，并执行保存、取消交易、网关关闭和跨服通知边界。",
                "正常",
                attemptNumber,
                attemptCount,
                operationWatch.ElapsedMilliseconds,
                "UserEngine.ReclaimAIPlayObject",
                removeBeforeValue,
                SnapshotValue("回收完成后"));
            return true;
        }

        private (int ActiveCount, int GhostCount) SnapshotAIPlayObjectCounts()
        {
            return _aiPlayObjects.SnapshotCounts();
        }

        private void RecordRobotReclaimEvent(
            string category,
            TPlayObject playObject,
            string summary,
            string detail,
            string severity,
            int attemptNumber,
            int attemptCount,
            long elapsedMilliseconds,
            string fieldSource,
            string beforeValue,
            string afterValue,
            string target = "")
        {
            GameAdminRobotEventBuffer.Record(
                "服务端回收日志",
                "异常回收",
                category,
                playObject?.m_sCharName ?? string.Empty,
                summary,
                detail,
                source: "GameSvr",
                severity: severity,
                account: playObject?.m_sUserID ?? string.Empty,
                mapName: playObject?.m_PEnvir?.sMapName ?? playObject?.m_sMapName ?? string.Empty,
                x: playObject?.m_nCurrX ?? 0,
                y: playObject?.m_nCurrY ?? 0,
                target: string.IsNullOrWhiteSpace(target)
                    ? "RobotReclaim:" + (playObject?.m_sCharName ?? string.Empty)
                    : target,
                configFileName: ResolveRobotConfigFileName(playObject),
                sessionId: playObject?.m_nSessionID ?? 0,
                attemptNumber: attemptNumber,
                attemptCount: attemptCount,
                elapsedMilliseconds: elapsedMilliseconds,
                fieldSource: fieldSource,
                beforeValue: beforeValue,
                afterValue: afterValue);
        }

        private string BuildRobotReclaimRuntimeValue(TPlayObject playObject, string label, bool closeGate, bool notifyServerGroup, int activeCount, int ghostCount)
        {
            if (playObject == null)
            {
                return label + ": activeCount=" + activeCount + ", ghostCount=" + ghostCount;
            }

            return label
                + " char=" + (playObject.m_sCharName ?? string.Empty)
                + ", account=" + (playObject.m_sUserID ?? string.Empty)
                + ", session=" + playObject.m_nSessionID
                + ", map=" + (playObject.m_PEnvir?.sMapName ?? playObject.m_sMapName ?? string.Empty) + "(" + playObject.m_nCurrX + "," + playObject.m_nCurrY + ")"
                + ", ghost=" + FormatRobotReclaimBool(playObject.m_boGhost)
                + ", kick=" + FormatRobotReclaimBool(playObject.m_boKickFlag)
                + ", emergencyClose=" + FormatRobotReclaimBool(playObject.m_boEmergencyClose)
                + ", gate=" + playObject.m_nGateIdx + "/" + playObject.m_nSocket
                + ", closeGate=" + FormatRobotReclaimBool(closeGate)
                + ", notifyServerGroup=" + FormatRobotReclaimBool(notifyServerGroup)
                + ", activeCount=" + activeCount
                + ", ghostCount=" + ghostCount
                + ", freeCount=" + m_PlayObjectFreeList.Count;
        }

        private static string FormatRobotReclaimBool(bool value)
        {
            return value ? "true" : "false";
        }

        private bool RegenAIObject(TAILogon AI)
        {
            var PlayObject = AddAIPlayObject(AI);
            if (PlayObject != null)
            {
                if (AI != null
                    && AI.boHasRuntimeState
                    && !string.IsNullOrWhiteSpace(AI.sHomeMap))
                {
                    PlayObject.m_sHomeMap = AI.sHomeMap.Trim();
                    PlayObject.m_nHomeX = AI.nHomeX;
                    PlayObject.m_nHomeY = AI.nHomeY;
                }
                else
                {
                    PlayObject.m_sHomeMap = GetHomeInfo(ref PlayObject.m_nHomeX, ref PlayObject.m_nHomeY);
                }

                RobotPlayerIdentityService.ApplyTo(PlayObject, AI, preserveExistingAccount: true);
                PlayObject.Start(TPathType.t_Dynamic);
                ApplyAILogonRuntimeState(PlayObject, AI);
                _aiPlayObjects.TryAdd(PlayObject);
                MarkAIRuntimeStateDirty();
                RefreshAIConfigHotReloadWatcher();
                GameAdminRobotEventBuffer.Record(
                    "服务端上线日志",
                    "活动假人上线",
                    "ActiveCreated",
                    PlayObject.m_sCharName,
                    "假人已从待上线队列创建为活动对象。",
                    "地图: " + (PlayObject.m_sMapName ?? string.Empty) + "(" + PlayObject.m_nCurrX + "," + PlayObject.m_nCurrY + ")。",
                    source: "GameSvr",
                    severity: "正常",
                    account: PlayObject.m_sUserID ?? string.Empty,
                    mapName: PlayObject.m_sMapName ?? string.Empty,
                    x: PlayObject.m_nCurrX,
                    y: PlayObject.m_nCurrY,
                    configFileName: PlayObject.m_sConfigFileName ?? string.Empty);
                return true;
            }
            return false;
        }

        private static void ApplyAILogonRuntimeState(RobotPlayObject playObject, TAILogon ai)
        {
            if (playObject == null || ai == null || !ai.boHasRuntimeState)
            {
                return;
            }

            playObject.m_boProtectStatus = ai.boProtectStatus;
            playObject.m_nProtectTargetX = ai.nProtectTargetX;
            playObject.m_nProtectTargetY = ai.nProtectTargetY;
            playObject.m_boProtectOK = ai.boProtectOK;
            playObject.m_nGotoProtectXYCount = Math.Max(0, ai.nGotoProtectXYCount);
            playObject.m_nAIAutoReviveCount = Math.Max(0, ai.nAutoReviveCount);
            if (!string.IsNullOrWhiteSpace(ai.sManagedMapName))
            {
                var managed = M2Share.MapManager?.FindMap(ai.sManagedMapName.Trim());
                if (managed != null)
                {
                    playObject.m_ManagedEnvir = managed;
                }
            }
        }

        private bool TryRestoreAICharacterState(RobotPlayObject playObject, string filePath = null)
        {
            if (playObject == null || string.IsNullOrWhiteSpace(playObject.m_sCharName))
            {
                return false;
            }

            var load = _robotLifecycleService.TryLoadCharacterState(playObject.m_sCharName, out var humanData, filePath);
            foreach (var warning in load.Warnings)
            {
                M2Share.MainOutMessage("[RobotCharacterState] WARN " + warning);
            }

            if (!load.Success)
            {
                foreach (var error in load.Errors)
                {
                    M2Share.MainOutMessage("[RobotCharacterState] ERROR " + error);
                }

                return false;
            }

            if (!load.Found || humanData == null)
            {
                return false;
            }

            return ApplyAICharacterState(playObject, humanData, "[RobotCharacterState]", load.GetSummary());
        }

        private bool TryRestoreAICharacterStateFromDatabase(RobotPlayObject playObject)
        {
            if (playObject == null
                || string.IsNullOrWhiteSpace(playObject.m_sCharName)
                || (M2Share.DataServer?.IsConnectedForValidation != true
                    && !HumDataService.HasRobotLoadOverrideForValidation))
            {
                return false;
            }

            var beforeValue = BuildRobotDbSessionRuntimeValue(playObject, "恢复前运行态");
            RobotPlayerIdentityService.ApplyTo(playObject);
            var account = RobotPlayerIdentityService.ResolveAccountName(playObject.m_sCharName, playObject.m_sUserID);
            var sessionId = RobotPlayerIdentityService.ResolveSessionId(playObject.m_sCharName, playObject.m_nSessionID);
            var requestIp = string.IsNullOrWhiteSpace(playObject.m_sIPaddr) ? "127.0.0.1" : playObject.m_sIPaddr;
            const int maxAttempts = 2;
            var totalWatch = System.Diagnostics.Stopwatch.StartNew();
            var humanData = new THumDataInfo();
            var loaded = false;
            var attemptsMade = 0;
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                attemptsMade = attempt;
                var attemptWatch = System.Diagnostics.Stopwatch.StartNew();
                var attemptHumanData = new THumDataInfo();
                loaded = HumDataService.LoadRobotHumRcdFromDB(
                    account,
                    playObject.m_sCharName,
                    requestIp,
                    ref attemptHumanData,
                    sessionId,
                    out RobotHumDataLoadStatus loadStatus);
                attemptWatch.Stop();

                if (loaded)
                {
                    humanData = attemptHumanData;
                }

                var willRetry = !loaded
                    && attempt < maxAttempts
                    && loadStatus.IsTransient();

                GameAdminRobotEventBuffer.Record(
                    "服务端DB会话日志",
                    "DB会话加载",
                    loaded ? "LoadAttemptSucceeded" : "LoadAttemptFailed",
                    playObject.m_sCharName,
                    loaded ? "假人 DB 会话加载尝试成功。" : "假人 DB 会话加载尝试失败。",
                    "attempt=" + attempt + "/" + maxAttempts
                    + "；requestIp=" + requestIp
                    + "；status=" + loadStatus
                    + "；elapsedMs=" + attemptWatch.ElapsedMilliseconds,
                    source: "GameSvr",
                    severity: loaded ? "正常" : willRetry ? "警告" : "错误",
                    account: account,
                    mapName: playObject.m_sMapName ?? string.Empty,
                    x: playObject.m_nCurrX,
                    y: playObject.m_nCurrY,
                    target: "RobotDB:" + playObject.m_sCharName,
                    configFileName: playObject.m_sConfigFileName ?? string.Empty,
                    sessionId: sessionId,
                    attemptNumber: attempt,
                    attemptCount: maxAttempts,
                    elapsedMilliseconds: attemptWatch.ElapsedMilliseconds,
                    fieldSource: "HumDataService.LoadRobotHumRcdFromDB",
                    beforeValue: beforeValue,
                    afterValue: loaded ? BuildRobotDbSessionHumanDataValue(attemptHumanData) : "DBSvr 未返回可应用角色数据。");

                if (loaded)
                {
                    break;
                }

                if (!loadStatus.IsTransient())
                {
                    break;
                }
            }

            totalWatch.Stop();
            if (!loaded)
            {
                return false;
            }

            playObject.m_sUserID = account;
            playObject.m_nSessionID = sessionId;
            return ApplyAICharacterState(
                playObject,
                humanData,
                "[RobotDB]",
                "char=" + playObject.m_sCharName + ", account=" + account + ", session=" + sessionId,
                new RobotDbSessionLoadEvidence(
                    "HumDataService.LoadRobotHumRcdFromDB",
                    beforeValue,
                    sessionId,
                    attemptsMade,
                    totalWatch.ElapsedMilliseconds));
        }

        private bool ApplyAICharacterState(
            RobotPlayObject playObject,
            THumDataInfo humanData,
            string logPrefix,
            string summary,
            RobotDbSessionLoadEvidence dbSessionLoadEvidence = null)
        {
            if (playObject == null || humanData?.Data == null)
            {
                return false;
            }

            var fallbackMap = playObject.m_PEnvir;
            var fallbackMapName = playObject.m_sMapName;
            var fallbackX = playObject.m_nCurrX;
            var fallbackY = playObject.m_nCurrY;
            ResetAICharacterRuntimeData(playObject);
            GetHumData(playObject, ref humanData);
            var restoredMapName = playObject.m_sMapName;
            var restoredMap = string.IsNullOrWhiteSpace(restoredMapName)
                ? null
                : M2Share.MapManager?.FindMap(restoredMapName);
            if (restoredMap != null)
            {
                playObject.m_PEnvir = restoredMap;
                playObject.m_sMapFileName = restoredMap.m_sMapFileName;
            }
            else if (fallbackMap != null)
            {
                M2Share.MainOutMessage(logPrefix + " WARN 假人完整角色快照地图不存在，已回退出生点: "
                    + playObject.m_sCharName
                    + " map="
                    + (restoredMapName ?? string.Empty));
                playObject.m_PEnvir = fallbackMap;
                playObject.m_sMapName = fallbackMapName;
                playObject.m_nCurrX = fallbackX;
                playObject.m_nCurrY = fallbackY;
                playObject.m_sMapFileName = fallbackMap.m_sMapFileName;
            }

            playObject.AbilCopyToWAbil();
            playObject.m_boAICharacterStateRestored = true;
            M2Share.MainOutMessage(logPrefix + " restored " + summary);
            if (dbSessionLoadEvidence != null)
            {
                GameAdminRobotEventBuffer.Record(
                    "服务端DB会话日志",
                    "DB会话加载",
                    "TransactionApplied",
                    playObject.m_sCharName,
                    "假人 DB 会话加载已应用到运行对象。",
                    summary + "；elapsedMs=" + dbSessionLoadEvidence.ElapsedMilliseconds,
                    source: "GameSvr",
                    severity: "正常",
                    account: playObject.m_sUserID ?? string.Empty,
                    mapName: playObject.m_PEnvir?.sMapName ?? playObject.m_sMapName ?? string.Empty,
                    x: playObject.m_nCurrX,
                    y: playObject.m_nCurrY,
                    target: "RobotDB:" + playObject.m_sCharName,
                    configFileName: playObject.m_sConfigFileName ?? string.Empty,
                    sessionId: dbSessionLoadEvidence.SessionId,
                    attemptNumber: dbSessionLoadEvidence.AttemptCount,
                    attemptCount: dbSessionLoadEvidence.AttemptCount,
                    elapsedMilliseconds: dbSessionLoadEvidence.ElapsedMilliseconds,
                    fieldSource: dbSessionLoadEvidence.FieldSource,
                    beforeValue: dbSessionLoadEvidence.BeforeValue,
                    afterValue: BuildRobotDbSessionRuntimeValue(playObject, "应用后运行态"));
            }

            GameAdminRobotEventBuffer.Record(
                "服务端恢复日志",
                logPrefix.Contains("RobotDB", StringComparison.OrdinalIgnoreCase) ? "DB会话加载" : "运行态恢复",
                "Restored",
                playObject.m_sCharName,
                "假人角色数据已恢复。",
                summary,
                source: "GameSvr",
                severity: "正常",
                account: playObject.m_sUserID ?? string.Empty,
                mapName: playObject.m_PEnvir?.sMapName ?? playObject.m_sMapName ?? string.Empty,
                x: playObject.m_nCurrX,
                y: playObject.m_nCurrY,
                configFileName: playObject.m_sConfigFileName ?? string.Empty,
                sessionId: playObject.m_nSessionID);
            return true;
        }

        private sealed record RobotDbSessionLoadEvidence(
            string FieldSource,
            string BeforeValue,
            int SessionId,
            int AttemptCount,
            long ElapsedMilliseconds);

        private static string BuildRobotDbSessionRuntimeValue(RobotPlayObject playObject, string label)
        {
            if (playObject == null)
            {
                return label + ": 空对象";
            }

            return label
                + " char=" + (playObject.m_sCharName ?? string.Empty)
                + ", account=" + (playObject.m_sUserID ?? string.Empty)
                + ", session=" + playObject.m_nSessionID
                + ", map=" + (playObject.m_sMapName ?? string.Empty) + "(" + playObject.m_nCurrX + "," + playObject.m_nCurrY + ")"
                + ", level=" + playObject.m_Abil.Level
                + ", gold=" + playObject.m_nGold
                + ", bag=" + CountUserItems(playObject.m_ItemList)
                + ", equip=" + CountUserItems(playObject.m_UseItems);
        }

        private static string BuildRobotDbSessionHumanDataValue(THumDataInfo humanData)
        {
            var data = humanData?.Data;
            if (data == null)
            {
                return "DBSvr 返回空角色数据。";
            }

            return "DBSvr角色数据"
                + " char=" + (data.sCharName ?? string.Empty)
                + ", account=" + (data.sAccount ?? string.Empty)
                + ", map=" + (data.sCurMap ?? string.Empty) + "(" + data.wCurX + "," + data.wCurY + ")"
                + ", level=" + (data.Abil?.Level ?? 0)
                + ", gold=" + data.nGold
                + ", bag=" + CountUserItems(data.BagItems)
                + ", equip=" + CountUserItems(data.HumItems);
        }

        private static int CountUserItems(IEnumerable<TUserItem> items)
        {
            if (items == null)
            {
                return 0;
            }

            var count = 0;
            foreach (var item in items)
            {
                if (item != null && item.wIndex > 0)
                {
                    count++;
                }
            }

            return count;
        }

        private static void ResetAICharacterRuntimeData(RobotPlayObject playObject)
        {
            if (playObject.m_UseItems != null)
            {
                for (var i = 0; i < playObject.m_UseItems.Length; i++)
                {
                    playObject.m_UseItems[i] = new TUserItem();
                }
            }

            playObject.m_ItemList?.Clear();
            playObject.m_StorageItemList?.Clear();
            playObject.m_UnlimitedStorageItemList?.Clear();
            playObject.m_MagicList?.Clear();
            if (playObject.m_MagicArr != null)
            {
                Array.Clear(playObject.m_MagicArr, 0, playObject.m_MagicArr.Length);
            }
        }

        private static string ResolveRobotConfigFileName(TPlayObject playObject)
        {
            return playObject is RobotPlayObject robot
                ? robot.m_sConfigFileName ?? string.Empty
                : string.Empty;
        }

        private RobotPlayObject AddAIPlayObject(TAILogon AI)
        {
            int n1C;
            int n20;
            int n24;
            object p28;
            RobotPlayObject result = null;
            var Map = M2Share.MapManager.FindMap(AI.sMapName);
            if (Map == null)
            {
                return result;
            }
            RobotPlayObject Cert = new RobotPlayObject();
            if (Cert != null)
            {
                Cert.m_PEnvir = Map;
                Cert.m_sMapName = AI.sMapName;
                Cert.m_sMapFileName = Map.m_sMapFileName;
                Cert.m_nCurrX = AI.nX;
                Cert.m_nCurrY = AI.nY;
                Cert.m_btDirection = (byte)(new System.Random(8)).Next();
                Cert.m_sCharName = AI.sCharName;
                Cert.m_WAbil = Cert.m_Abil;
                if ((new System.Random(100)).Next() < Cert.m_btCoolEye)
                {
                    Cert.m_boCoolEye = true;
                }
                //Cert.m_sIPaddr = GetIPAddr;// Mac问题
                //Cert.m_sIPLocal = GetIPLocal(Cert.m_sIPaddr);
                Cert.m_sConfigFileName = AI.sConfigFileName;
                Cert.m_sHeroConfigFileName = AI.sHeroConfigFileName;
                Cert.m_sFilePath = AI.sFilePath;
                Cert.m_sConfigListFileName = AI.sConfigListFileName;
                Cert.m_sHeroConfigListFileName = AI.sHeroConfigListFileName;
                RobotPlayerIdentityService.ApplyTo(Cert, AI, preserveExistingAccount: true);
                Cert.LoadAIObjectConfig();
                var restoredCharacterState = TryRestoreAICharacterStateFromDatabase(Cert)
                    || TryRestoreAICharacterState(Cert);
                RobotPlayerIdentityService.ApplyTo(Cert, AI, preserveExistingAccount: true);
                // 英雄配置列表目录
                Cert.Initialize();
                Cert.RecalcLevelAbilitys();
                Cert.RecalcAbilitys();
                if (!restoredCharacterState)
                {
                    Cert.m_WAbil.HP = Cert.m_WAbil.MaxHP;
                    Cert.m_WAbil.MP = Cert.m_WAbil.MaxMP;
                }
                if (Cert.m_boAddtoMapSuccess)
                {
                    p28 = null;
                    if (Cert.m_PEnvir.wWidth < 50)
                    {
                        n20 = 2;
                    }
                    else
                    {
                        n20 = 3;
                    }
                    if ((Cert.m_PEnvir.wHeight < 250))
                    {
                        if ((Cert.m_PEnvir.wHeight < 30))
                        {
                            n24 = 2;
                        }
                        else
                        {
                            n24 = 20;
                        }
                    }
                    else
                    {
                        n24 = 50;
                    }
                    n1C = 0;
                    while (true)
                    {
                        if (!Cert.m_PEnvir.CanWalk(Cert.m_nCurrX, Cert.m_nCurrY, false))
                        {
                            if ((Cert.m_PEnvir.wWidth - n24 - 1) > Cert.m_nCurrX)
                            {
                                Cert.m_nCurrX += (short)n20;
                            }
                            else
                            {
                                Cert.m_nCurrX = (byte)((new System.Random(Cert.m_PEnvir.wWidth / 2)).Next() + n24);
                                if (Cert.m_PEnvir.wHeight - n24 - 1 > Cert.m_nCurrY)
                                {
                                    Cert.m_nCurrY += (short)n20;
                                }
                                else
                                {
                                    Cert.m_nCurrY = (byte)((new System.Random(Cert.m_PEnvir.wHeight / 2)).Next() + n24);
                                }
                            }
                        }
                        else
                        {
                            p28 = Cert.m_PEnvir.AddToMap(Cert.m_nCurrX, Cert.m_nCurrY, CellType.OS_MOVINGOBJECT, Cert);
                            break;
                        }
                        n1C++;
                        if (n1C >= 31)
                        {
                            break;
                        }
                    }
                    if (p28 == null)
                    {
                        Cert = null;
                    }
                }
            }
            result = Cert;
            return result;
        }

        public void SendQuestMsg(string sQuestName)
        {
            TPlayObject PlayObject;
            for (var i = 0; i < m_PlayObjectList.Count; i++)
            {
                PlayObject = m_PlayObjectList[i];
                if (!PlayObject.m_boDeath && !PlayObject.m_boGhost)
                    M2Share.g_ManageNPC.GotoLable(PlayObject, sQuestName, false);
            }
        }

        public void ClearItemList()
        {
            StdItemList.Reverse();
            ClearMerchantData();
        }

        public void SwitchMagicList()
        {
            if (m_MagicList.Count > 0)
            {
                OldMagicList.Add(m_MagicList);
                m_MagicList = new MutationTrackedList<TMagic>();
            }
        }

        private void ClearMerchantData()
        {
            Merchant Merchant;
            for (var i = 0; i < m_MerchantList.Count; i++)
            {
                Merchant = m_MerchantList[i];
                Merchant.ClearData();
            }
        }

        public void GuildMemberReGetRankName(Association guild)
        {
            var nRankNo = 0;
            for (int i = 0; i < m_PlayObjectList.Count; i++)
            {
                if (m_PlayObjectList[i].m_MyGuild == guild)
                {
                    guild.GetRankName(m_PlayObjectList[i], ref nRankNo);
                }
            }
        }
    }
}
