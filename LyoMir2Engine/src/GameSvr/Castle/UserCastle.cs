using SystemModule;
using SystemModule.Common;
using GameSvr.Runtime;

namespace GameSvr
{
    public class TUserCastle
    {
        private readonly CastleDefenseUnitSlot[] _archers;
        /// <summary>
        /// 攻城行会列表
        /// </summary>
        private readonly List<Association> _activeAttackGuilds;
        /// <summary>
        /// 攻城列表
        /// </summary>
        private readonly List<CastleAttackApplicationSnapshot> _attackApplications;
        /// <summary>
        /// 是否显示攻城战役结束消息
        /// </summary>
        private bool _showOverMessage;
        /// <summary>
        /// 是否开始攻城
        /// </summary>
        private bool _warStartChecked;
        private bool _underWar;
        private CastleDefenseUnitSlot _centerWall;
        private DateTime _changeDate;
        /// <summary>
        /// 城门状态
        /// </summary>
        private TDoorStatus _palaceDoorStatus;
        /// <summary>
        /// 是否已显示攻城结束信息
        /// </summary>
        private int m_dwSaveTick;
        private int _startCastleWarTick;
        public IList<string> m_EnvirList;
        private readonly CastleDefenseUnitSlot[] _guards;
        public DateTime m_IncomeToday;
        private CastleDefenseUnitSlot _leftWall;
        private CastleDefenseUnitSlot _mainDoor;
        /// <summary>
        /// 城堡所在地图
        /// </summary>
        public Envirnoment m_MapCastle;
        /// <summary>
        /// 皇宫所在地图
        /// </summary>
        public Envirnoment m_MapPalace;
        private Envirnoment m_MapSecret;
        /// <summary>
        /// 所属行会名称
        /// </summary>
        private Association _masterGuild;
        /// <summary>
        /// 行会回城点X
        /// </summary>
        public int m_nHomeX;
        /// <summary>
        /// 行会回城点Y
        /// </summary>
        public int m_nHomeY;
        public int m_nPalaceDoorX;
        /// <summary>
        /// 科技等级
        /// </summary>
        public int m_nPalaceDoorY;
        private int m_nPower;
        private int m_nTechLevel;
        /// <summary>
        /// 今日收入
        /// </summary>
        private int _todayIncome;
        /// <summary>
        /// 收入多少金币
        /// </summary>
        private int _totalGold;
        public int m_nWarRangeX;
        public int m_nWarRangeY;
        /// <summary>
        /// 皇宫右城墙
        /// </summary>
        private CastleDefenseUnitSlot _rightWall;
        /// <summary>
        /// 皇宫门状态
        /// </summary>
        public string m_sConfigDir = string.Empty;
        /// <summary>
        /// 行会回城点地图
        /// </summary>
        public string m_sHomeMap = string.Empty;
        /// <summary>
        /// 城堡所在地图名
        /// </summary>
        public string m_sMapName = string.Empty;
        /// <summary>
        /// 城堡名称
        /// </summary>
        public string m_sName = string.Empty;
        private string _ownerGuildName = string.Empty;
        /// <summary>
        /// 皇宫所在地图
        /// </summary>
        public string m_sPalaceMap = string.Empty;
        public string m_sSecretMap = string.Empty;
        private DateTime _warDate;
        private readonly CastleConfManager castleConf;
        private readonly GlobalDomainRuntimeService _runtime;
        private CastleTreasurySnapshot _treasurySnapshot = CastleTreasurySnapshot.Empty;
        private CastleOwnershipSnapshot _ownershipSnapshot = CastleOwnershipSnapshot.Empty;
        private CastleWarSnapshot _warSnapshot = CastleWarSnapshot.Empty;
        private CastleDefenseLayoutSnapshot _defenseLayoutSnapshot = CastleDefenseLayoutSnapshot.Empty;
        private CastleDefenseRuntimeSnapshot _defenseRuntimeSnapshot = CastleDefenseRuntimeSnapshot.Empty;
        private int m_nCastleOwnershipScriptTriggerDepth;
        /// <summary>
        /// 沙巴克战役列表
        /// </summary>
        const string AttackSabukWallList = "AttackSabukWall.txt";
        /// <summary>
        /// 沙巴克配置文件
        /// </summary>
        private const string SabukWFileName = "SabukW.txt";

        public TUserCastle(string sCastleDir)
            : this(sCastleDir, M2Share.RuntimeServices.GlobalDomains, createConfig: true)
        {
        }

        internal TUserCastle(string sCastleDir, GlobalDomainRuntimeService runtime)
            : this(sCastleDir, runtime, createConfig: false)
        {
        }

        private TUserCastle(string sCastleDir, GlobalDomainRuntimeService runtime, bool createConfig)
        {
            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            _masterGuild = null;
            m_sHomeMap = createConfig ? M2Share.g_Config.sCastleHomeMap : string.Empty;
            m_nHomeX = createConfig ? M2Share.g_Config.nCastleHomeX : 0;
            m_nHomeY = createConfig ? M2Share.g_Config.nCastleHomeY : 0;
            m_sName = createConfig ? M2Share.g_Config.sCastleName : "validation";
            m_sConfigDir = sCastleDir;
            m_sPalaceMap = "0150";
            m_sSecretMap = "D701";
            m_MapCastle = null;
            _palaceDoorStatus = null;
            _mainDoor = new CastleDefenseUnitSlot();
            _leftWall = new CastleDefenseUnitSlot();
            _centerWall = new CastleDefenseUnitSlot();
            _rightWall = new CastleDefenseUnitSlot();
            _archers = CreateDefenseUnits(Castle.MAXCASTLEARCHER);
            _guards = CreateDefenseUnits(Castle.MAXCALSTEGUARD);
            _warStartChecked = false;
            _underWar = false;
            _showOverMessage = false;
            _attackApplications = new List<CastleAttackApplicationSnapshot>();
            _activeAttackGuilds = new List<Association>();
            m_dwSaveTick = 0;
            m_nWarRangeX = createConfig ? M2Share.g_Config.nCastleWarRangeX : 0;
            m_nWarRangeY = createConfig ? M2Share.g_Config.nCastleWarRangeY : 0;
            m_EnvirList = new List<string>();
            _treasurySnapshot = CastleTreasurySnapshot.Empty;
            _ownershipSnapshot = CastleOwnershipSnapshot.Empty;
            _warSnapshot = CastleWarSnapshot.Empty;
            _defenseLayoutSnapshot = CastleDefenseLayoutSnapshot.Empty;
            _defenseRuntimeSnapshot = CastleDefenseRuntimeSnapshot.Empty;
            if (createConfig)
            {
                var filePath = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sCastleDir, m_sConfigDir);
                if (!Directory.Exists(filePath))
                {
                    Directory.CreateDirectory(filePath);
                }
                castleConf = new CastleConfManager(Path.Combine(filePath, SabukWFileName));
            }
        }

        public int TotalGold => GetTreasurySnapshot().TotalGold;

        public int TodayIncome => GetTreasurySnapshot().TodayIncome;

        public Association MasterGuild => GetOwnershipSnapshot().OwnerGuild;

        public string OwnerGuildName => GetOwnershipSnapshot().OwnerGuildName;

        public DateTime ChangeDate => GetOwnershipSnapshot().ChangeDate;

        public bool IsUnderWar => GetWarSnapshot().IsUnderWar;

        public DateTime WarDate => GetWarSnapshot().WarDate;

        public int ArcherSlotCount => _archers.Length;

        public int GuardSlotCount => _guards.Length;

        public CastleDefenseLayoutSnapshot GetDefenseLayoutSnapshot()
        {
            return Volatile.Read(ref _defenseLayoutSnapshot) ?? CastleDefenseLayoutSnapshot.Empty;
        }

        public CastleDefenseRuntimeSnapshot GetDefenseRuntimeSnapshot()
        {
            return Volatile.Read(ref _defenseRuntimeSnapshot) ?? CastleDefenseRuntimeSnapshot.Empty;
        }

        public CastleDoorRuntimeState GetMainDoorRuntimeState()
        {
            CastleDefenseUnitRuntimeSnapshot door = GetDefenseRuntimeSnapshot().MainDoor;
            if (!door.Exists || door.IsGhost)
            {
                return CastleDoorRuntimeState.Unavailable;
            }
            if (door.IsDead)
            {
                return CastleDoorRuntimeState.Destroyed;
            }
            return door.IsOpened ? CastleDoorRuntimeState.Opened : CastleDoorRuntimeState.Closed;
        }

        public bool HasUsableMainDoor()
        {
            CastleDefenseUnitRuntimeSnapshot door = GetDefenseRuntimeSnapshot().MainDoor;
            return door.Exists && !door.IsGhost;
        }

        public bool IsPalaceDoorStatus(TDoorStatus status)
        {
            return status != null && ReferenceEquals(Volatile.Read(ref _palaceDoorStatus), status);
        }

        public CastleDefenseHireStatus GetGuardHireStatus(int index)
        {
            return GetDefenseHireStatus(_guards, index);
        }

        public CastleDefenseHireStatus GetArcherHireStatus(int index)
        {
            return GetDefenseHireStatus(_archers, index);
        }

        public bool TryHireGuard(int index, UserEngine userEngine)
        {
            return TryHireDefenseUnit(_guards, index, userEngine);
        }

        public bool TryHireArcher(int index, UserEngine userEngine)
        {
            return TryHireDefenseUnit(_archers, index, userEngine);
        }

        internal void ApplyDefenseLayout(CastleDefenseLayoutSnapshot layout)
        {
            ArgumentNullException.ThrowIfNull(layout);
            if (layout.Archers.Count != Castle.MAXCASTLEARCHER)
            {
                throw new ArgumentException("Castle archer layout count mismatch.", nameof(layout));
            }
            if (layout.Guards.Count != Castle.MAXCALSTEGUARD)
            {
                throw new ArgumentException("Castle guard layout count mismatch.", nameof(layout));
            }

            ApplyDefenseUnitLayout(_mainDoor, layout.MainDoor);
            ApplyDefenseUnitLayout(_leftWall, layout.LeftWall);
            ApplyDefenseUnitLayout(_centerWall, layout.CenterWall);
            ApplyDefenseUnitLayout(_rightWall, layout.RightWall);
            for (int index = 0; index < _archers.Length; index++)
            {
                ApplyDefenseUnitLayout(_archers[index], layout.Archers[index]);
            }
            for (int index = 0; index < _guards.Length; index++)
            {
                ApplyDefenseUnitLayout(_guards[index], layout.Guards[index]);
            }

            Volatile.Write(
                ref _defenseLayoutSnapshot,
                new CastleDefenseLayoutSnapshot(
                    layout.MainDoor,
                    layout.LeftWall,
                    layout.CenterWall,
                    layout.RightWall,
                    layout.Archers,
                    layout.Guards));
            PublishDefenseRuntimeSnapshot();
        }

        internal void SetMainDoorForValidation(CastleDoor door)
        {
            _mainDoor.BaseObject = door;
            PublishDefenseRuntimeSnapshot();
        }

        internal void PublishDefenseRuntimeSnapshot()
        {
            var archers = new CastleDefenseUnitRuntimeSnapshot[_archers.Length];
            for (int index = 0; index < _archers.Length; index++)
            {
                archers[index] = CreateDefenseUnitRuntimeSnapshot(_archers[index]);
            }
            var guards = new CastleDefenseUnitRuntimeSnapshot[_guards.Length];
            for (int index = 0; index < _guards.Length; index++)
            {
                guards[index] = CreateDefenseUnitRuntimeSnapshot(_guards[index]);
            }

            Volatile.Write(
                ref _defenseRuntimeSnapshot,
                new CastleDefenseRuntimeSnapshot(
                    CreateDefenseUnitRuntimeSnapshot(_mainDoor),
                    CreateDefenseUnitRuntimeSnapshot(_leftWall),
                    CreateDefenseUnitRuntimeSnapshot(_centerWall),
                    CreateDefenseUnitRuntimeSnapshot(_rightWall),
                    archers,
                    guards));
        }

        public int nTechLevel
        {
            get { return m_nTechLevel; }
            set { SetTechLevel(value); }
        }

        public int nPower
        {
            get { return m_nPower; }
            set { SetPower(value); }
        }

        public void Initialize()
        {
            CastleDefenseUnitSlot ObjUnit;
            TDoorInfo Door;
            LoadConfig();
            LoadAttackSabukWall();
            if (M2Share.MapManager.GetMapOfServerIndex(m_sMapName) == M2Share.nServerIndex)
            {
                m_MapPalace = M2Share.MapManager.FindMap(m_sPalaceMap);
                if (m_MapPalace == null) M2Share.MainOutMessage($"皇宫地图{m_sPalaceMap}没找到!!!");
                m_MapSecret = M2Share.MapManager.FindMap(m_sSecretMap);
                if (m_MapSecret == null) M2Share.MainOutMessage($"密道地图{m_sSecretMap}没找到!!!");
                m_MapCastle = M2Share.MapManager.FindMap(m_sMapName);
                if (m_MapCastle != null)
                {
                    _mainDoor.BaseObject = M2Share.UserEngine.RegenMonsterByName(m_sMapName, _mainDoor.nX, _mainDoor.nY, _mainDoor.sName);
                    if (_mainDoor.BaseObject != null)
                    {
                        _mainDoor.BaseObject.m_WAbil.HP = _mainDoor.nHP;
                        _mainDoor.BaseObject.m_Castle = this;
                        if (_mainDoor.nStatus)
                        {
                            ((CastleDoor)_mainDoor.BaseObject).Open();
                        }
                    }
                    else
                    {
                        M2Share.ErrorMessage("[Error] UserCastle.Initialize MainDoor.UnitObj = nil");
                    }
                    _leftWall.BaseObject = M2Share.UserEngine.RegenMonsterByName(m_sMapName, _leftWall.nX, _leftWall.nY, _leftWall.sName);
                    if (_leftWall.BaseObject != null)
                    {
                        _leftWall.BaseObject.m_WAbil.HP = _leftWall.nHP;
                        _leftWall.BaseObject.m_Castle = this;
                    }
                    else
                    {
                        M2Share.ErrorMessage("[错误信息] 城堡初始化城门失败，检查怪物数据库里有没城门的设置: " + _mainDoor.sName);
                    }
                    _centerWall.BaseObject = M2Share.UserEngine.RegenMonsterByName(m_sMapName, _centerWall.nX, _centerWall.nY, _centerWall.sName);
                    if (_centerWall.BaseObject != null)
                    {
                        _centerWall.BaseObject.m_WAbil.HP = _centerWall.nHP;
                        _centerWall.BaseObject.m_Castle = this;
                    }
                    else
                    {
                        M2Share.ErrorMessage("[错误信息] 城堡初始化左城墙失败，检查怪物数据库里有没左城墙的设置: " + _leftWall.sName);
                    }
                    _rightWall.BaseObject = M2Share.UserEngine.RegenMonsterByName(m_sMapName, _rightWall.nX, _rightWall.nY, _rightWall.sName);
                    if (_rightWall.BaseObject != null)
                    {
                        _rightWall.BaseObject.m_WAbil.HP = _rightWall.nHP;
                        _rightWall.BaseObject.m_Castle = this;
                    }
                    else
                    {
                        M2Share.ErrorMessage("[错误信息] 城堡初始化中城墙失败，检查怪物数据库里有没中城墙的设置: " + _centerWall.sName);
                    }
                    for (var i = _archers.GetLowerBound(0); i <= _archers.GetUpperBound(0); i++)
                    {
                        ObjUnit = _archers[i];
                        if (ObjUnit.nHP <= 0) continue;
                        ObjUnit.BaseObject = M2Share.UserEngine.RegenMonsterByName(m_sMapName, ObjUnit.nX, ObjUnit.nY, ObjUnit.sName);
                        if (ObjUnit.BaseObject != null)
                        {
                            ObjUnit.BaseObject.m_WAbil.HP = _archers[i].nHP;
                            ObjUnit.BaseObject.m_Castle = this;
                            ((GuardUnit)ObjUnit.BaseObject).m_nX550 = ObjUnit.nX;
                            ((GuardUnit)ObjUnit.BaseObject).m_nY554 = ObjUnit.nY;
                            ((GuardUnit)ObjUnit.BaseObject).m_nDirection = 3;
                        }
                        else
                        {
                            M2Share.ErrorMessage("[错误信息] 城堡初始化弓箭手失败，检查怪物数据库里有没弓箭手的设置: " + ObjUnit.sName);
                        }
                    }

                    for (var i = _guards.GetLowerBound(0); i <= _guards.GetUpperBound(0); i++)
                    {
                        ObjUnit = _guards[i];
                        if (ObjUnit.nHP <= 0) continue;
                        ObjUnit.BaseObject = M2Share.UserEngine.RegenMonsterByName(m_sMapName, ObjUnit.nX, ObjUnit.nY, ObjUnit.sName);
                        if (ObjUnit.BaseObject != null)
                            ObjUnit.BaseObject.m_WAbil.HP = _guards[i].nHP;
                        else
                            M2Share.ErrorMessage("[错误信息] 城堡初始化守卫失败(检查怪物数据库里有没守卫怪物)");
                    }
                    for (var i = 0; i < m_MapCastle.m_DoorList.Count; i++)
                    {
                        Door = m_MapCastle.m_DoorList[i];
                        if (Math.Abs(Door.nX - m_nPalaceDoorX) <= 3 && Math.Abs(Door.nY - m_nPalaceDoorY) <= 3)
                        {
                            _palaceDoorStatus = Door.Status;
                        }
                    }
                }
                else
                {
                    M2Share.ErrorMessage($"[错误信息] 城堡所在地图不存在(检查地图配置文件里是否有地图{m_sMapName}的设置)");
                }
            }
            PublishDefenseRuntimeSnapshot();
        }

        private void LoadConfig()
        {
            castleConf.LoadConfig(this);
        }

        private void SaveConfigFile()
        {
            castleConf.SaveConfig(this);
        }

        /// <summary>
        /// 读取沙巴克战役列表
        /// </summary>
        private void LoadAttackSabukWall()
        {
            var sabukwallPath = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sCastleDir, m_sConfigDir);
            var guildName = string.Empty;
            var applications = new List<CastleAttackApplicationSnapshot>();
            if (!Directory.Exists(sabukwallPath))
                Directory.CreateDirectory(sabukwallPath);
            var sFileName = Path.Combine(sabukwallPath, AttackSabukWallList);
            if (!File.Exists(sFileName))
            {
                ApplyAttackApplicationsLoad(applications);
                return;
            }
            var loadList = new StringList();
            loadList.LoadFromFile(sFileName);
            for (var i = 0; i < loadList.Count; i++)
            {
                var sData = loadList[i];
                var s20 = HUtil32.GetValidStr3(sData, ref guildName, new[] { " ", "\t" });
                var guild = M2Share.GuildManager.FindGuild(guildName);
                if (guild == null) continue;
                HUtil32.ArrestStringEx(s20, '\"', '\"', ref s20);
                var time = DateTime.Now;
                if (!DateTime.TryParse(s20, out time))
                {
                    time = DateTime.Now;
                }
                applications.Add(new CastleAttackApplicationSnapshot(guild, guildName, time));
            }
            ApplyAttackApplicationsLoad(applications);
        }

        /// <summary>
        /// 保存沙巴克战役列表
        /// </summary>
        private void SaveAttackSabukWall()
        {
            var sabukwallPath = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sCastleDir, m_sConfigDir);
            if (!Directory.Exists(sabukwallPath))
                Directory.CreateDirectory(sabukwallPath);
            var sFileName = Path.Combine(sabukwallPath, AttackSabukWallList);
            using var loadLis = new StringList();
            IReadOnlyList<CastleAttackApplicationSnapshot> applications =
                GetWarSnapshot().PendingApplications;
            for (var i = 0; i < applications.Count; i++)
            {
                CastleAttackApplicationSnapshot application = applications[i];
                loadLis.Add(application.GuildName + "       \"" + application.AttackDate + '\"');
            }
            loadLis.SaveToFile(sFileName);
        }

        public void Run()
        {
            const string sExceptionMsg = "[Exception] TUserCastle::Run";
            try
            {
                if (M2Share.nServerIndex != M2Share.MapManager.GetMapOfServerIndex(m_sMapName)) return;
                DateTime now = DateTime.Now;
                CastleWarMaintenanceResult result = ExecuteCastleStateWrite(
                    "war-maintenance",
                    () => EvaluateWarMaintenanceCore(
                        now,
                        HUtil32.GetTickCount(),
                        M2Share.g_Config.nStartCastlewarTime,
                        M2Share.g_Config.dwCastleWarTime,
                        M2Share.g_Config.dwShowCastleWarEndMsgTime));
                EnqueueCastlePostCommit(
                    "war-maintenance",
                    () => ApplyWarMaintenanceSideEffects(result));
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
        }

        public void Save()
        {
            SaveConfigFile();
            SaveAttackSabukWall();
        }

        public bool InCastleWarArea(Envirnoment envir, int nX, int nY)
        {
            if (envir == null)
            {
                return false;
            }
            if (envir == m_MapCastle && Math.Abs(m_nHomeX - nX) < m_nWarRangeX &&
                Math.Abs(m_nHomeY - nY) < m_nWarRangeY) return true;
            if (envir == m_MapPalace || envir == m_MapSecret) return true;
            for (var i = 0; i < m_EnvirList.Count; i++) // 增加取得城堡所有地图列表
                if (m_EnvirList[i] == envir.sMapName)
                    return true;
            return false;
        }

        public bool IsMember(TBaseObject cert)
        {
            return IsMasterGuild(cert.m_MyGuild);
        }

        // 检查是否为攻城方行会的联盟行会
        public bool IsAttackAllyGuild(Association Guild)
        {
            CastleWarSnapshot war = GetWarSnapshot();
            Association ownerGuild = MasterGuild;
            for (var i = 0; i < war.ActiveGuilds.Count; i++)
            {
                Association AttackGuild = war.ActiveGuilds[i];
                if (AttackGuild != ownerGuild && AttackGuild.IsAllyGuild(Guild))
                {
                    return true;
                }
            }
            return false;
        }

        // 检查是否为攻城方行会
        public bool IsAttackGuild(Association Guild)
        {
            CastleWarSnapshot war = GetWarSnapshot();
            Association ownerGuild = MasterGuild;
            for (var i = 0; i < war.ActiveGuilds.Count; i++)
            {
                Association AttackGuild = war.ActiveGuilds[i];
                if (AttackGuild != ownerGuild && AttackGuild == Guild)
                {
                    return true;
                }
            }
            return false;
        }

        public bool CanGetCastle(Association guild)
        {
            if ((HUtil32.GetTickCount() - GetWarSnapshot().StartTick) <= M2Share.g_Config.dwGetCastleTime)
            {
                return false;
            }
            var playPbjectList = new List<TBaseObject>();
            M2Share.UserEngine.GetMapRageHuman(m_MapPalace, 0, 0, 1000, playPbjectList);
            var result = true;
            for (var i = 0; i < playPbjectList.Count; i++)
            {
                var playObject = (TPlayObject)playPbjectList[i];
                if (!playObject.m_boDeath && playObject.m_MyGuild != guild)
                {
                    result = false;
                    break;
                }
            }
            playPbjectList = null;
            return result;
        }

        public void GetCastle(Association Guild)
        {
            if (Guild == null)
            {
                return;
            }

            CastleOwnershipCommitResult commit = ExecuteCastleStateWrite(
                "change-owner",
                () => CommitOwnershipCore(Guild, Guild.sGuildName, DateTime.Now));
            EnqueueCastlePostCommit(
                "change-owner",
                () => ApplyCastleOwnershipSideEffects(commit, broadcastChange: true));
        }

        public void ClearCastleOwner()
        {
            CastleOwnershipCommitResult commit = ExecuteCastleStateWrite(
                "clear-owner",
                () => CommitOwnershipCore(null, string.Empty, DateTime.Now));
            EnqueueCastlePostCommit(
                "clear-owner",
                () => ApplyCastleOwnershipSideEffects(commit, broadcastChange: false));
        }

        private void ApplyCastleOwnershipSideEffects(
            CastleOwnershipCommitResult commit,
            bool broadcastChange)
        {
            SaveConfigFile();
            commit.Before.OwnerGuild?.RefMemberName();
            commit.After.OwnerGuild?.RefMemberName();
            if (broadcastChange)
            {
                const string getCastleMessage = "[{0} 已被 {1} 占领]";
                string message = string.Format(
                    getCastleMessage,
                    m_sName,
                    commit.After.OwnerGuildName);
                M2Share.UserEngine.SendBroadCastMsgExt(message, MsgType.System);
                M2Share.UserEngine.SendServerGroupMsg(
                    Grobal2.SS_204,
                    M2Share.nServerIndex,
                    message);
                M2Share.MainOutMessage(message);
            }

            if (commit.Changed)
            {
                TriggerCastleOwnershipChangedScripts(
                    commit.Before.OwnerGuild,
                    commit.After.OwnerGuild);
            }
        }

        private void TriggerCastleOwnershipChangedScripts(Association lostGuild, Association getGuild)
        {
            if (m_nCastleOwnershipScriptTriggerDepth > 0 || M2Share.g_FunctionNPC == null)
            {
                return;
            }

            var castleIndex = GetScriptCastleIndex();
            try
            {
                m_nCastleOwnershipScriptTriggerDepth++;
                if (lostGuild != null && lostGuild != getGuild)
                {
                    TriggerCastleOwnershipScripts(lostGuild, "@LostCastle", "@LostCastleEx", "@LostCastle" + castleIndex);
                }

                if (getGuild != null)
                {
                    TriggerCastleOwnershipScripts(getGuild, "@GetCastle", "@GetCastleEx", "@GetCastle" + castleIndex);
                }
            }
            finally
            {
                m_nCastleOwnershipScriptTriggerDepth = Math.Max(0, m_nCastleOwnershipScriptTriggerDepth - 1);
            }
        }

        private void TriggerCastleOwnershipScripts(Association guild, params string[] labels)
        {
            var functionNpc = M2Share.g_FunctionNPC;
            var userEngine = M2Share.UserEngine;
            if (guild == null || functionNpc == null || userEngine == null || labels == null || labels.Length == 0)
            {
                return;
            }

            var onlineMembers = userEngine.PlayObjects
                .Where(playObject => playObject != null && playObject.m_MyGuild == guild)
                .ToArray();
            foreach (var playObject in onlineMembers)
            {
                foreach (var label in labels)
                {
                    functionNpc.GotoLableIfExists(playObject, label, false);
                }
            }
        }

        private int GetScriptCastleIndex()
        {
            if (int.TryParse(m_sConfigDir, out var castleIndex) && castleIndex >= 0)
            {
                return castleIndex;
            }

            var castleManager = M2Share.CastleManager;
            if (castleManager != null)
            {
                for (var i = 0; ; i++)
                {
                    var castle = castleManager.GetCastle(i);
                    if (castle == null)
                    {
                        break;
                    }

                    if (ReferenceEquals(castle, this))
                    {
                        return i;
                    }
                }
            }

            return 0;
        }

        private void StartWallconquestWar(UserEngine userEngine)
        {
            TPlayObject PlayObject;
            var ListC = new List<TBaseObject>();
            userEngine.GetMapRageHuman(m_MapPalace, m_nHomeX, m_nHomeY, 100, ListC);
            for (var i = 0; i < ListC.Count; i++)
            {
                PlayObject = (TPlayObject)ListC[i];
                PlayObject.RefShowName();
            }
        }

        /// <summary>
        /// 停止沙巴克攻城战役
        /// </summary>
        public void StopWallconquestWar()
        {
            bool stopped = ExecuteCastleStateWrite("stop-war", StopWarCore);
            if (stopped)
            {
                EnqueueCastlePostCommit("stop-war", ApplyStopWarSideEffects);
            }
        }

        public bool ToggleForcedWallconquestWar()
        {
            CastleWarMaintenanceResult result = ExecuteCastleStateWrite(
                "toggle-forced-war",
                () => ToggleForcedWarCore(DateTime.Now, HUtil32.GetTickCount()));
            EnqueueCastlePostCommit(
                "toggle-forced-war",
                () => ApplyForcedWarSideEffects(result));
            return result.After.IsUnderWar;
        }

        private void ApplyStopWarSideEffects()
        {
            Association ownerGuild = GetOwnershipSnapshot().OwnerGuild;
            EnqueueCastleWorldCommand(
                "stop-war",
                userEngine => ApplyStopWarWorldSideEffects(userEngine, ownerGuild));
            BroadcastWarStopped();
        }

        private void ApplyStopWarWorldSideEffects(UserEngine userEngine, Association ownerGuild)
        {
            var players = new List<TBaseObject>();
            userEngine.GetMapRageHuman(m_MapCastle, m_nHomeX, m_nHomeY, 100, players);
            for (var i = 0; i < players.Count; i++)
            {
                var playObject = (TPlayObject)players[i];
                playObject.ChangePKStatus(false);
                if (playObject.m_MyGuild != ownerGuild)
                {
                    playObject.MapRandomMove(playObject.m_sHomeMap, 0);
                }
            }
        }

        private void BroadcastWarStopped()
        {
            const string wallWarStop = "[{0} 攻城战已经结束]";
            var s14 = string.Format(wallWarStop, m_sName);
            M2Share.UserEngine.SendBroadCastMsgExt(s14, MsgType.System);
            M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_204, M2Share.nServerIndex, s14);
            M2Share.MainOutMessage(s14);
        }

        private void ApplyWarMaintenanceSideEffects(CastleWarMaintenanceResult result)
        {
            Association ownerGuild = GetOwnershipSnapshot().OwnerGuild;
            EnqueueCastleWorldCommand(
                "war-maintenance",
                userEngine => ApplyWarMaintenanceWorldSideEffects(userEngine, result, ownerGuild));

            if (result.Started)
            {
                const string warStartMessage = "[{0} 攻城战已经开始]";
                if (result.ApplicationsChanged)
                {
                    SaveAttackSabukWall();
                }
                M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_212, M2Share.nServerIndex, "");
                string message = string.Format(warStartMessage, m_sName);
                M2Share.UserEngine.SendBroadCastMsgExt(message, MsgType.System);
                M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_204, M2Share.nServerIndex, message);
                M2Share.MainOutMessage(message);
            }

            if (result.ShowEndingWarning)
            {
                const string warningMessage = "[{0} 攻城战离结束还有{1}分钟]";
                string message = string.Format(
                    warningMessage,
                    m_sName,
                    M2Share.g_Config.dwShowCastleWarEndMsgTime / (60 * 1000));
                M2Share.UserEngine.SendBroadCastMsgExt(message, MsgType.System);
                M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_204, M2Share.nServerIndex, message);
                M2Share.MainOutMessage(message);
            }

            if (result.Stopped)
            {
                BroadcastWarStopped();
            }
        }

        private void ApplyWarMaintenanceWorldSideEffects(
            UserEngine userEngine,
            CastleWarMaintenanceResult result,
            Association ownerGuild)
        {
            if (result.Started)
            {
                StartWallconquestWar(userEngine);
                MainDoorControl(true);
            }

            CleanupWarDefenseUnits();
            SetWarWallModes(result.After.IsUnderWar);

            if (result.Stopped)
            {
                ApplyStopWarWorldSideEffects(userEngine, ownerGuild);
            }
        }

        private void ApplyForcedWarSideEffects(CastleWarMaintenanceResult result)
        {
            Association ownerGuild = GetOwnershipSnapshot().OwnerGuild;
            EnqueueCastleWorldCommand(
                "toggle-forced-war",
                userEngine => ApplyForcedWarWorldSideEffects(userEngine, result, ownerGuild));

            if (result.Started)
            {
                M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_212, M2Share.nServerIndex, "");
                string message = "[" + m_sName + " 攻城战已经开始]";
                M2Share.UserEngine.SendBroadCastMsg(message, MsgType.System);
                M2Share.UserEngine.SendServerGroupMsg(Grobal2.SS_204, M2Share.nServerIndex, message);
            }
            else if (result.Stopped)
            {
                BroadcastWarStopped();
            }
        }

        private void ApplyForcedWarWorldSideEffects(
            UserEngine userEngine,
            CastleWarMaintenanceResult result,
            Association ownerGuild)
        {
            if (result.Started)
            {
                StartWallconquestWar(userEngine);
                MainDoorControl(true);
            }
            else if (result.Stopped)
            {
                ApplyStopWarWorldSideEffects(userEngine, ownerGuild);
            }
        }

        private void CleanupWarDefenseUnits()
        {
            for (var i = _guards.GetLowerBound(0); i <= _guards.GetUpperBound(0); i++)
            {
                if (_guards[i].BaseObject != null && _guards[i].BaseObject.m_boGhost)
                {
                    _guards[i].BaseObject = null;
                }
            }
            for (var i = _archers.GetLowerBound(0); i <= _archers.GetUpperBound(0); i++)
            {
                if (_archers[i].BaseObject != null && _archers[i].BaseObject.m_boGhost)
                {
                    _archers[i].BaseObject = null;
                }
            }
            PublishDefenseRuntimeSnapshot();
        }

        private void SetWarWallModes(bool underWar)
        {
            if (_leftWall.BaseObject != null) _leftWall.BaseObject.m_boStoneMode = !underWar;
            if (_centerWall.BaseObject != null) _centerWall.BaseObject.m_boStoneMode = !underWar;
            if (_rightWall.BaseObject != null) _rightWall.BaseObject.m_boStoneMode = !underWar;
        }

        public int InPalaceGuildCount()
        {
            return GetWarSnapshot().ActiveGuilds.Count;
        }

        public bool IsDefenseAllyGuild(Association guild)
        {
            if (!IsUnderWar) return false; // 如果未开始攻城，则无效
            Association ownerGuild = MasterGuild;
            return ownerGuild != null && ownerGuild.IsAllyGuild(guild);
        }

        // 检查是否为守城方行会
        public bool IsDefenseGuild(Association guild)
        {
            if (!IsUnderWar) return false;// 如果未开始攻城，则无效
            return guild == MasterGuild;
        }

        public bool IsMasterGuild(Association guild)
        {
            Association ownerGuild = MasterGuild;
            return ownerGuild != null && ownerGuild == guild;
        }

        public bool HasPendingAttackWar(Association guild)
        {
            if (guild == null)
            {
                return false;
            }

            IReadOnlyList<CastleAttackApplicationSnapshot> applications =
                GetWarSnapshot().PendingApplications;
            for (var i = 0; i < applications.Count; i++)
            {
                if (applications[i].Guild == guild)
                {
                    return true;
                }
            }

            return false;
        }

        public bool HasPendingAttackWar()
        {
            return GetWarSnapshot().PendingApplications.Count > 0;
        }

        public short GetHomeX()
        {
            return (short)(m_nHomeX - 4 + M2Share.RandomNumber.Random(9));
        }

        public short GetHomeY()
        {
            return (short)(m_nHomeY - 4 + M2Share.RandomNumber.Random(9));
        }

        public string GetMapName()
        {
            return m_sMapName;
        }

        public bool CheckInPalace(int nX, int nY, TBaseObject cert)
        {
            CastleDefenseUnitSlot ObjUnit;
            var result = IsMasterGuild(cert.m_MyGuild);
            if (result) return result;
            ObjUnit = _leftWall;
            if (ObjUnit.BaseObject != null && ObjUnit.BaseObject.m_boDeath && ObjUnit.BaseObject.m_nCurrX == nX &&
                ObjUnit.BaseObject.m_nCurrY == nY) result = true;
            ObjUnit = _centerWall;
            if (ObjUnit.BaseObject != null && ObjUnit.BaseObject.m_boDeath && ObjUnit.BaseObject.m_nCurrX == nX &&
                ObjUnit.BaseObject.m_nCurrY == nY) result = true;
            ObjUnit = _rightWall;
            if (ObjUnit.BaseObject != null && ObjUnit.BaseObject.m_boDeath && ObjUnit.BaseObject.m_nCurrX == nX &&
                ObjUnit.BaseObject.m_nCurrY == nY) result = true;
            return result;
        }

        public string GetWarDate()
        {
            const string sMsg = "{0}年{1}月{2}日";
            var result = string.Empty;
            IReadOnlyList<CastleAttackApplicationSnapshot> applications =
                GetWarSnapshot().PendingApplications;
            if (applications.Count <= 0) return result;
            CastleAttackApplicationSnapshot application = applications[0];
            var Year = application.AttackDate.Year;
            var Month = application.AttackDate.Month;
            var Day = application.AttackDate.Day;
            return string.Format(sMsg, Year, Month, Day);
        }

        public string GetAttackWarList()
        {
            IReadOnlyList<CastleAttackApplicationSnapshot> applications =
                GetWarSnapshot().PendingApplications;
            var result = string.Empty;
            short wYear = 0;
            short wMonth = 0;
            short wDay = 0;
            var n10 = 0;
            for (var i = 0; i < applications.Count; i++)
            {
                CastleAttackApplicationSnapshot application = applications[i];
                var Year = application.AttackDate.Year;
                var Month = application.AttackDate.Month;
                var Day = application.AttackDate.Day;
                if (Year != wYear || Month != wMonth || Day != wDay)
                {
                    wYear = (short)Year;
                    wMonth = (short)Month;
                    wDay = (short)Day;
                    if (result != "") result = result + '\\';
                    result = result + wYear + '年' + wMonth + '月' + wDay + "日\\";
                    n10 = 0;
                }
                if (n10 > 40)
                {
                    result = result + '\\';
                    n10 = 0;
                }
                var s20 = '\"' + application.GuildName + '\"';
                n10 += s20.Length;
                result = result + s20;
            }
            return result;
        }

        public CastleTreasurySnapshot GetTreasurySnapshot()
        {
            return Volatile.Read(ref _treasurySnapshot) ?? CastleTreasurySnapshot.Empty;
        }

        public CastleWarSnapshot GetWarSnapshot()
        {
            return Volatile.Read(ref _warSnapshot) ?? CastleWarSnapshot.Empty;
        }

        internal void ApplyWarMetadataLoad(DateTime warDate)
        {
            ExecuteCastleStateWrite("load-war-metadata", () =>
            {
                _warDate = warDate;
                PublishWarSnapshotCore();
            });
        }

        internal void ApplyAttackApplicationsLoad(
            IReadOnlyList<CastleAttackApplicationSnapshot> applications)
        {
            CastleAttackApplicationSnapshot[] detached = applications?.ToArray()
                ?? Array.Empty<CastleAttackApplicationSnapshot>();
            ExecuteCastleStateWrite("load-war-applications", () =>
            {
                _attackApplications.Clear();
                _attackApplications.AddRange(detached);
                PublishWarSnapshotCore();
            });
        }

        internal void SetWarStateForValidation(
            bool startChecked,
            bool underWar,
            bool showOverMessage,
            DateTime warDate,
            int startTick,
            IReadOnlyList<CastleAttackApplicationSnapshot> applications,
            IReadOnlyList<Association> activeGuilds)
        {
            CastleAttackApplicationSnapshot[] detachedApplications = applications?.ToArray()
                ?? Array.Empty<CastleAttackApplicationSnapshot>();
            Association[] detachedGuilds = activeGuilds?.ToArray() ?? Array.Empty<Association>();
            ExecuteCastleStateWrite("validation-set-war", () =>
            {
                _warStartChecked = startChecked;
                _underWar = underWar;
                _showOverMessage = showOverMessage;
                _warDate = warDate;
                _startCastleWarTick = startTick;
                _attackApplications.Clear();
                _attackApplications.AddRange(detachedApplications);
                _activeAttackGuilds.Clear();
                _activeAttackGuilds.AddRange(detachedGuilds);
                PublishWarSnapshotCore();
            });
        }

        internal bool TryAddAttackApplicationForValidation(
            Association guild,
            string guildName,
            DateTime attackDate)
        {
            var application = new CastleAttackApplicationSnapshot(
                guild,
                guildName,
                attackDate);
            return ExecuteCastleStateWrite(
                "validation-add-war-application",
                () => AddAttackApplicationCore(application));
        }

        internal CastleWarMaintenanceResult EvaluateWarMaintenanceForValidation(
            DateTime now,
            int currentTick,
            int startHour,
            int warDuration,
            int endingWarningDuration)
        {
            return ExecuteCastleStateWrite(
                "validation-war-maintenance",
                () => EvaluateWarMaintenanceCore(
                    now,
                    currentTick,
                    startHour,
                    warDuration,
                    endingWarningDuration));
        }

        public CastleOwnershipSnapshot GetOwnershipSnapshot()
        {
            return Volatile.Read(ref _ownershipSnapshot) ?? CastleOwnershipSnapshot.Empty;
        }

        internal void ApplyOwnershipLoad(
            string ownerGuildName,
            DateTime changeDate,
            Association ownerGuild)
        {
            ExecuteCastleStateWrite(
                "load-owner",
                () => CommitOwnershipCore(ownerGuild, ownerGuildName, changeDate));
        }

        internal CastleOwnershipCommitResult SetOwnershipForValidation(
            Association ownerGuild,
            string ownerGuildName,
            DateTime changeDate)
        {
            return ExecuteCastleStateWrite(
                "validation-set-owner",
                () => CommitOwnershipCore(ownerGuild, ownerGuildName, changeDate));
        }

        public int AdjustTotalGold(char operation, int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            return ExecuteCastleStateWrite(
                "adjust-treasury",
                () => AdjustTotalGoldCore(operation, amount));
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0)
            {
                return false;
            }

            return ExecuteCastleStateWrite(
                "spend-treasury",
                () => TrySpendGoldCore(amount));
        }

        public CastleTreasurySpendResult TrySpendGoldForSideEffect(
            int amount,
            Func<bool> sideEffect)
        {
            ArgumentNullException.ThrowIfNull(sideEffect);
            if (!TrySpendGold(amount))
            {
                return CastleTreasurySpendResult.InsufficientFunds;
            }

            bool committed = false;
            try
            {
                committed = sideEffect();
                return committed
                    ? CastleTreasurySpendResult.Committed
                    : CastleTreasurySpendResult.SideEffectRejected;
            }
            finally
            {
                if (!committed)
                {
                    AdjustTotalGold('+', amount);
                }
            }
        }

        public void TakeGoldUpTo(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            ExecuteCastleStateWrite("take-treasury-up-to", () =>
            {
                _totalGold = (int)Math.Max(0L, (long)_totalGold - amount);
                PublishTreasurySnapshotCore();
            });
        }

        internal void ApplyTreasuryLoad(int totalGold, int todayIncome)
        {
            ExecuteCastleStateWrite(
                "load-treasury",
                () => SetTreasuryCore(totalGold, todayIncome));
        }

        internal void SetTreasuryForValidation(int totalGold, int todayIncome)
        {
            ExecuteCastleStateWrite(
                "validation-set-treasury",
                () => SetTreasuryCore(totalGold, todayIncome));
        }

        /// <summary>
        /// 增加每日收入
        /// </summary>
        /// <param name="nGold"></param>
        public void IncRateGold(int nGold)
        {
            (bool shouldLog, int totalGold) = ExecuteCastleStateWrite(
                "add-tax-income",
                () => IncRateGoldCore(nGold));
            if (shouldLog && M2Share.g_boGameLogGold)
            {
                M2Share.AddGameDataLog("23" + "\t" + '0' + "\t" + '0' + "\t" + '0' + "\t" + "autosave" + "\t" +
                                       Grobal2.sSTRING_GOLDNAME + "\t" + totalGold + "\t" + '1' + "\t" + '0');
            }
        }

        /// <summary>
        /// 提取每日收入
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="nGold"></param>
        /// <returns></returns>
        public int WithDrawalGolds(TPlayObject PlayObject, int nGold)
        {
            if (nGold <= 0)
            {
                return -4;
            }

            int result = ExecuteCastleStateWrite(
                "withdraw-treasury",
                () => WithdrawTreasuryCore(
                    PlayObject.m_MyGuild,
                    PlayObject.m_nGuildRankNo,
                    PlayObject.m_nGold,
                    PlayObject.m_nGoldMax,
                    nGold));
            if (result != 1)
            {
                return result;
            }

            if (!PlayObject.IncGold(nGold))
            {
                ExecuteCastleStateWrite("compensate-withdraw-treasury", () => RefundGoldCore(nGold));
                return -3;
            }

            if (M2Share.g_boGameLogGold)
            {
                M2Share.AddGameDataLog("22" + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX +
                                       "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" +
                                       Grobal2.sSTRING_GOLDNAME + "\t" + nGold + "\t" + '1' + "\t" + '0');
            }
            PlayObject.GoldChanged();
            Save();
            return 1;
        }

        public int ReceiptGolds(TPlayObject PlayObject, int nGold)
        {
            if (nGold <= 0)
            {
                return -4;
            }

            if (!IsMasterGuild(PlayObject.m_MyGuild) || PlayObject.m_nGuildRankNo != 1)
            {
                return -1;
            }
            if (!PlayObject.DecGold(nGold))
            {
                return -2;
            }

            int result;
            try
            {
                result = ExecuteCastleStateWrite(
                    "deposit-treasury",
                    () => DepositTreasuryCore(
                        PlayObject.m_MyGuild,
                        PlayObject.m_nGuildRankNo,
                        nGold));
            }
            catch
            {
                PlayObject.IncGold(nGold);
                throw;
            }

            if (result != 1)
            {
                PlayObject.IncGold(nGold);
                return result;
            }

            if (M2Share.g_boGameLogGold)
            {
                M2Share.AddGameDataLog("23" + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX +
                                       "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" +
                                       Grobal2.sSTRING_GOLDNAME + "\t" + nGold + "\t" + '1' + "\t" + '0');
            }
            PlayObject.GoldChanged();
            Save();
            return 1;
        }

        private int AdjustTotalGoldCore(char operation, int amount)
        {
            switch (operation)
            {
                case '=':
                    _totalGold = amount;
                    break;
                case '-':
                    _totalGold = (int)Math.Max(0L, (long)_totalGold - amount);
                    break;
                case '+':
                    _totalGold = (int)Math.Min(int.MaxValue, (long)_totalGold + amount);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation));
            }

            PublishTreasurySnapshotCore();
            return _totalGold;
        }

        private bool TrySpendGoldCore(int amount)
        {
            if (amount > _totalGold)
            {
                return false;
            }

            _totalGold -= amount;
            PublishTreasurySnapshotCore();
            return true;
        }

        private (bool ShouldLog, int TotalGold) IncRateGoldCore(int nGold)
        {
            var income = HUtil32.Round(nGold * (M2Share.g_Config.nCastleTaxRate / 100));
            if ((long)_todayIncome + income <= M2Share.g_Config.nCastleOneDayGold)
            {
                _todayIncome += income;
            }
            else if (_todayIncome >= M2Share.g_Config.nCastleOneDayGold)
            {
                income = 0;
            }
            else
            {
                income = M2Share.g_Config.nCastleOneDayGold - _todayIncome;
                _todayIncome = M2Share.g_Config.nCastleOneDayGold;
            }

            if (income > 0)
            {
                _totalGold = (int)Math.Min(
                    M2Share.g_Config.nCastleGoldMax,
                    (long)_totalGold + income);
            }

            bool shouldLog = (HUtil32.GetTickCount() - m_dwSaveTick) > 10 * 60 * 1000;
            if (shouldLog)
            {
                m_dwSaveTick = HUtil32.GetTickCount();
            }
            PublishTreasurySnapshotCore();
            return (shouldLog, _totalGold);
        }

        private int WithdrawTreasuryCore(
            Association guild,
            int rankNo,
            int playerGold,
            int playerGoldMax,
            int amount)
        {
            if (_masterGuild != guild || rankNo != 1)
            {
                return -1;
            }
            if (amount > _totalGold)
            {
                return -2;
            }
            if ((long)playerGold + amount > playerGoldMax)
            {
                return -3;
            }

            _totalGold -= amount;
            PublishTreasurySnapshotCore();
            return 1;
        }

        private int DepositTreasuryCore(Association guild, int rankNo, int amount)
        {
            if (_masterGuild != guild || rankNo != 1)
            {
                return -1;
            }
            if ((long)_totalGold + amount > M2Share.g_Config.nCastleGoldMax)
            {
                return -3;
            }

            _totalGold += amount;
            PublishTreasurySnapshotCore();
            return 1;
        }

        private void RefundGoldCore(int amount)
        {
            _totalGold = (int)Math.Min(int.MaxValue, (long)_totalGold + amount);
            PublishTreasurySnapshotCore();
        }

        private void ResetDailyIncomeCore()
        {
            _todayIncome = 0;
            PublishTreasurySnapshotCore();
        }

        private void SetTreasuryCore(int totalGold, int todayIncome)
        {
            _totalGold = Math.Max(0, totalGold);
            _todayIncome = Math.Max(0, todayIncome);
            PublishTreasurySnapshotCore();
        }

        private void PublishTreasurySnapshotCore()
        {
            Volatile.Write(
                ref _treasurySnapshot,
                new CastleTreasurySnapshot(_totalGold, _todayIncome));
        }

        private CastleOwnershipCommitResult CommitOwnershipCore(
            Association ownerGuild,
            string ownerGuildName,
            DateTime changeDate)
        {
            CastleOwnershipSnapshot before = _ownershipSnapshot ?? CastleOwnershipSnapshot.Empty;
            string normalizedName = ownerGuildName ?? string.Empty;
            bool changed = before.OwnerGuild != ownerGuild ||
                           !string.Equals(
                               before.OwnerGuildName,
                               normalizedName,
                               StringComparison.OrdinalIgnoreCase);
            _masterGuild = ownerGuild;
            _ownerGuildName = normalizedName;
            _changeDate = changeDate;
            PublishOwnershipSnapshotCore();
            return new CastleOwnershipCommitResult(before, _ownershipSnapshot, changed);
        }

        private void PublishOwnershipSnapshotCore()
        {
            Volatile.Write(
                ref _ownershipSnapshot,
                new CastleOwnershipSnapshot(
                    _masterGuild,
                    _ownerGuildName,
                    _changeDate));
        }

        private CastleWarMaintenanceResult EvaluateWarMaintenanceCore(
            DateTime now,
            int currentTick,
            int startHour,
            int warDuration,
            int endingWarningDuration)
        {
            CastleWarSnapshot before = _warSnapshot ?? CastleWarSnapshot.Empty;
            bool started = false;
            bool showEndingWarning = false;
            bool stopped = false;
            bool applicationsChanged = false;

            if (now.Date != m_IncomeToday.Date)
            {
                ResetDailyIncomeCore();
                m_IncomeToday = now;
                _warStartChecked = false;
            }

            if (!_warStartChecked && !_underWar && now.Hour == startHour)
            {
                _warStartChecked = true;
                _activeAttackGuilds.Clear();
                for (int index = _attackApplications.Count - 1; index >= 0; index--)
                {
                    CastleAttackApplicationSnapshot application = _attackApplications[index];
                    if (application.AttackDate.Date != now.Date)
                    {
                        continue;
                    }

                    _activeAttackGuilds.Add(application.Guild);
                    _attackApplications.RemoveAt(index);
                    applicationsChanged = true;
                }

                if (_activeAttackGuilds.Count > 0)
                {
                    _underWar = true;
                    _showOverMessage = false;
                    _warDate = now;
                    _startCastleWarTick = currentTick;
                    if (_masterGuild != null)
                    {
                        _activeAttackGuilds.Add(_masterGuild);
                    }
                    started = true;
                }
            }

            if (_underWar)
            {
                int elapsed = unchecked(currentTick - _startCastleWarTick);
                if (!_showOverMessage && elapsed > warDuration - endingWarningDuration)
                {
                    _showOverMessage = true;
                    showEndingWarning = true;
                }
                if (elapsed > warDuration)
                {
                    stopped = StopWarCore();
                }
            }

            PublishWarSnapshotCore();
            return new CastleWarMaintenanceResult(
                before,
                _warSnapshot,
                started,
                showEndingWarning,
                stopped,
                applicationsChanged);
        }

        private CastleWarMaintenanceResult ToggleForcedWarCore(DateTime now, int currentTick)
        {
            CastleWarSnapshot before = _warSnapshot ?? CastleWarSnapshot.Empty;
            if (_underWar)
            {
                bool stopped = StopWarCore();
                return new CastleWarMaintenanceResult(
                    before,
                    _warSnapshot,
                    false,
                    false,
                    stopped,
                    false);
            }

            _underWar = true;
            _showOverMessage = false;
            _warDate = now;
            _startCastleWarTick = currentTick;
            PublishWarSnapshotCore();
            return new CastleWarMaintenanceResult(
                before,
                _warSnapshot,
                true,
                false,
                false,
                false);
        }

        private bool StopWarCore()
        {
            if (!_underWar)
            {
                return false;
            }

            _underWar = false;
            _activeAttackGuilds.Clear();
            PublishWarSnapshotCore();
            return true;
        }

        private bool AddAttackApplicationCore(CastleAttackApplicationSnapshot application)
        {
            for (var i = 0; i < _attackApplications.Count; i++)
            {
                if (_attackApplications[i].Guild == application.Guild)
                {
                    return false;
                }
            }

            _attackApplications.Add(application);
            PublishWarSnapshotCore();
            return true;
        }

        private void PublishWarSnapshotCore()
        {
            Volatile.Write(
                ref _warSnapshot,
                new CastleWarSnapshot(
                    _warStartChecked,
                    _underWar,
                    _showOverMessage,
                    _warDate,
                    _startCastleWarTick,
                    _attackApplications,
                    _activeAttackGuilds));
        }

        private void EnqueueCastlePostCommit(string reason, Action action)
        {
            (_runtime ?? M2Share.RuntimeServices.GlobalDomains)
                .EnqueuePostCommit("castle", reason, action);
        }

        private void EnqueueCastleWorldCommand(string reason, Action<UserEngine> action)
        {
            ArgumentNullException.ThrowIfNull(action);
            UserEngine userEngine = M2Share.UserEngine
                ?? throw new InvalidOperationException("UserEngine is unavailable for castle world command handoff.");
            if (!userEngine.EnqueueWorldDomainCommand(
                    "castle",
                    reason,
                    () => action(userEngine)))
            {
                throw new InvalidOperationException(
                    "Castle world command handoff was rejected: " + reason);
            }
        }

        private void ExecuteCastleStateWrite(string reason, Action action)
        {
            (_runtime ?? M2Share.RuntimeServices.GlobalDomains).ExecuteStateWrite("castle", reason, action);
        }

        private TResult ExecuteCastleStateWrite<TResult>(string reason, Func<TResult> action)
        {
            return (_runtime ?? M2Share.RuntimeServices.GlobalDomains).ExecuteStateWrite("castle", reason, action);
        }

        /// <summary>
        /// 城门控制
        /// </summary>
        /// <param name="boClose"></param>
        public void MainDoorControl(bool boClose)
        {
            if (_mainDoor.BaseObject != null && !_mainDoor.BaseObject.m_boGhost)
            {
                if (boClose)
                {
                    if (((CastleDoor)_mainDoor.BaseObject).m_boOpened)
                    {
                        ((CastleDoor)_mainDoor.BaseObject).Close();
                    }
                }
                else
                {
                    if (!((CastleDoor)_mainDoor.BaseObject).m_boOpened)
                    {
                        ((CastleDoor)_mainDoor.BaseObject).Open();
                    }
                }
                PublishDefenseRuntimeSnapshot();
            }
        }

        public bool MakeCastleDoor()
        {
            if (m_MapCastle == null || M2Share.UserEngine == null)
            {
                return false;
            }

            if (_mainDoor.BaseObject is CastleDoor castleDoor && !castleDoor.m_boGhost)
            {
                castleDoor.m_WAbil.HP = castleDoor.m_WAbil.MaxHP;
                castleDoor.m_boDeath = false;
                castleDoor.m_Castle = this;
                if (_mainDoor.nStatus)
                {
                    castleDoor.Open();
                }
                else
                {
                    castleDoor.Close();
                }
                castleDoor.RefStatus();
                PublishDefenseRuntimeSnapshot();
                return true;
            }

            _mainDoor.BaseObject = M2Share.UserEngine.RegenMonsterByName(m_sMapName, _mainDoor.nX, _mainDoor.nY, _mainDoor.sName);
            if (_mainDoor.BaseObject is not CastleDoor newCastleDoor)
            {
                return false;
            }

            newCastleDoor.m_WAbil.HP = _mainDoor.nHP > 0 ? _mainDoor.nHP : newCastleDoor.m_WAbil.MaxHP;
            newCastleDoor.m_Castle = this;
            if (_mainDoor.nStatus)
            {
                newCastleDoor.Open();
            }
            else
            {
                newCastleDoor.Close();
            }
            PublishDefenseRuntimeSnapshot();
            return true;
        }

        /// <summary>
        /// 修复城门
        /// </summary>
        /// <returns></returns>
        public bool RepairDoor()
        {
            var result = false;
            var CastleDoor = _mainDoor;
            if (CastleDoor.BaseObject == null || IsUnderWar || CastleDoor.BaseObject.m_WAbil.HP >= CastleDoor.BaseObject.m_WAbil.MaxHP)
            {
                return result;
            }
            if (!CastleDoor.BaseObject.m_boDeath)
            {
                if ((HUtil32.GetTickCount() - CastleDoor.BaseObject.m_dwStruckTick) > 60 * 1000)
                {
                    CastleDoor.BaseObject.m_WAbil.HP = CastleDoor.BaseObject.m_WAbil.MaxHP;
                    ((CastleDoor)CastleDoor.BaseObject).RefStatus();
                    result = true;
                }
            }
            else
            {
                if ((HUtil32.GetTickCount() - CastleDoor.BaseObject.m_dwStruckTick) > 60 * 1000)
                {
                    CastleDoor.BaseObject.m_WAbil.HP = CastleDoor.BaseObject.m_WAbil.MaxHP;
                    CastleDoor.BaseObject.m_boDeath = false;
                    ((CastleDoor)CastleDoor.BaseObject).m_boOpened = false;
                    ((CastleDoor)CastleDoor.BaseObject).RefStatus();
                    result = true;
                }
            }
            if (result)
            {
                PublishDefenseRuntimeSnapshot();
            }
            return result;
        }

        /// <summary>
        /// 修复城墙
        /// </summary>
        /// <param name="nWallIndex"></param>
        /// <returns></returns>
        public bool RepairWall(int nWallIndex)
        {
            var result = false;
            TBaseObject Wall = null;
            switch (nWallIndex)
            {
                case 1:
                    Wall = _leftWall.BaseObject;
                    break;
                case 2:
                    Wall = _centerWall.BaseObject;
                    break;
                case 3:
                    Wall = _rightWall.BaseObject;
                    break;
            }
            if (Wall == null || IsUnderWar || Wall.m_WAbil.HP >= Wall.m_WAbil.MaxHP)
            {
                return result;
            }
            if (!Wall.m_boDeath)
            {
                if ((HUtil32.GetTickCount() - Wall.m_dwStruckTick) > 60 * 1000)
                {
                    Wall.m_WAbil.HP = Wall.m_WAbil.MaxHP;
                    ((WallStructure)Wall).RefStatus();
                    result = true;
                }
            }
            else
            {
                if ((HUtil32.GetTickCount() - Wall.m_dwStruckTick) > 60 * 1000)
                {
                    Wall.m_WAbil.HP = Wall.m_WAbil.MaxHP;
                    Wall.m_boDeath = false;
                    ((WallStructure)Wall).RefStatus();
                    result = true;
                }
            }
            if (result)
            {
                PublishDefenseRuntimeSnapshot();
            }
            return result;
        }

        public bool AddAttackerInfo(Association Guild)
        {
            return AddAttackerInfo(Guild, M2Share.g_Config.nStartCastleWarDays);
        }

        public bool AddAttackerInfo(Association Guild, int startDays)
        {
            if (Guild == null)
            {
                return false;
            }
            var application = new CastleAttackApplicationSnapshot(
                Guild,
                Guild.sGuildName,
                M2Share.AddDateTimeOfDay(DateTime.Now, Math.Max(0, startDays)));
            bool added = ExecuteCastleStateWrite(
                "add-war-application",
                () => AddAttackApplicationCore(application));
            if (added)
            {
                EnqueueCastlePostCommit("add-war-application", () =>
                {
                    SaveAttackSabukWall();
                    M2Share.UserEngine.SendServerGroupMsg(
                        Grobal2.SS_212,
                        M2Share.nServerIndex,
                        "");
                });
            }
            return added;
        }

        private CastleDefenseHireStatus GetDefenseHireStatus(CastleDefenseUnitSlot[] units, int index)
        {
            if ((uint)index >= (uint)units.Length)
            {
                return CastleDefenseHireStatus.InvalidIndex;
            }
            if (units[index].BaseObject != null)
            {
                return CastleDefenseHireStatus.AlreadyHired;
            }
            return IsUnderWar
                ? CastleDefenseHireStatus.UnderWar
                : CastleDefenseHireStatus.Available;
        }

        private bool TryHireDefenseUnit(CastleDefenseUnitSlot[] units, int index, UserEngine userEngine)
        {
            ArgumentNullException.ThrowIfNull(userEngine);
            if (GetDefenseHireStatus(units, index) != CastleDefenseHireStatus.Available)
            {
                return false;
            }

            CastleDefenseUnitSlot unit = units[index];
            TBaseObject baseObject = userEngine.RegenMonsterByName(
                m_sMapName,
                unit.nX,
                unit.nY,
                unit.sName);
            if (baseObject == null)
            {
                return false;
            }

            unit.BaseObject = baseObject;
            baseObject.m_Castle = this;
            if (baseObject is GuardUnit guard)
            {
                guard.m_nX550 = unit.nX;
                guard.m_nY554 = unit.nY;
                guard.m_nDirection = 3;
            }
            PublishDefenseRuntimeSnapshot();
            return true;
        }

        private static CastleDefenseUnitSlot[] CreateDefenseUnits(int count)
        {
            var units = new CastleDefenseUnitSlot[count];
            for (int index = 0; index < units.Length; index++)
            {
                units[index] = new CastleDefenseUnitSlot();
            }
            return units;
        }

        private static void ApplyDefenseUnitLayout(
            CastleDefenseUnitSlot unit,
            CastleDefenseUnitLayout layout)
        {
            CastleDefenseUnitLayout resolved = layout ?? CastleDefenseUnitLayout.Empty;
            unit.nX = resolved.X;
            unit.nY = resolved.Y;
            unit.sName = resolved.Name ?? string.Empty;
            unit.nStatus = resolved.InitiallyOpen;
            unit.nHP = resolved.InitialHp;
            unit.BaseObject = null;
        }

        private static CastleDefenseUnitRuntimeSnapshot CreateDefenseUnitRuntimeSnapshot(CastleDefenseUnitSlot unit)
        {
            TBaseObject baseObject = unit?.BaseObject;
            if (baseObject == null)
            {
                return CastleDefenseUnitRuntimeSnapshot.Empty;
            }

            return new CastleDefenseUnitRuntimeSnapshot(
                true,
                baseObject.m_boGhost,
                baseObject.m_boDeath,
                baseObject is CastleDoor castleDoor && castleDoor.m_boOpened,
                baseObject.m_WAbil.HP,
                baseObject.m_WAbil.MaxHP,
                baseObject.m_nCurrX,
                baseObject.m_nCurrY);
        }

        private void SetPower(int nPower)
        {
            m_nPower = nPower;
        }

        private void SetTechLevel(int nLevel)
        {
            m_nTechLevel = nLevel;
        }

        private sealed class CastleDefenseUnitSlot
        {
            public short nX;
            public short nY;
            public string sName = string.Empty;
            public bool nStatus;
            public ushort nHP;
            public TBaseObject BaseObject;
        }
    }
}
