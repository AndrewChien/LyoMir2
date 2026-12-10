using System.Collections;
using SystemModule;

namespace GameSvr
{
    public partial class TBaseObject
    {
        private const string ScriptSkillPowerMessagePrefix = "SKP:";

        private const byte ScriptSlaveDamageContextAttack = 1;
        private const byte ScriptSlaveDamageContextStruck = 2;

        protected void TriggerItemDamageFunctionNpc(TUserItem userItem, int itemPosition)
        {
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT && this is TPlayObject playObject)
            {
                playObject.TriggerItemDamageByFunctionNpc(userItem, itemPosition);
            }
        }

        private static TUserItem[] CreateEmptyScriptGodBlessItems()
        {
            var items = new TUserItem[TLimitedHeroData.GodBlessSlotCount];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = new TUserItem();
            }

            return items;
        }

        private static TUserItem[] CreateEmptyScriptJewelryCasketItems()
        {
            var items = new TUserItem[TLimitedHeroData.JewelryCasketSlotCount];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = new TUserItem();
            }

            return items;
        }

        public readonly int ObjectId;
        public string m_sMapName;
        public string m_sMapFileName;
        /// <summary>
        /// 名称
        /// </summary>
        public string m_sCharName;
        public string Name => m_sCharName ?? string.Empty;
        public int Level => m_Abil?.Level ?? 0;
        /// <summary>
        /// 所在座标X
        /// </summary>
        public short m_nCurrX = 0;
        /// <summary>
        /// 所在座标Y
        /// </summary>
        public short m_nCurrY = 0;
        /// <summary>
        /// 所在方向
        /// </summary>
        public byte m_btDirection = 0;
        /// <summary>
        /// 性别
        /// </summary>
        public PlayGender m_btGender = 0;
        /// <summary>
        /// 人物的头发
        /// </summary>
        public byte m_btHair = 0;
        /// <summary>
        /// 人物发色调色板索引
        /// </summary>
        public byte m_btHairColor = 0;
        public bool m_boHairRgbColorActive = false;
        public byte m_btHairColorRed = 0;
        public byte m_btHairColorGreen = 0;
        public byte m_btHairColorBlue = 0;
        /// <summary>
        /// 人物衣服颜色调色板索引
        /// </summary>
        public byte m_btWearColor = 0;
        /// <summary>
        /// 人物的职业 (0:战士 1：法师 2:道士)
        /// </summary>
        public byte m_btJob = 0;
        /// <summary>
        /// 人物金币数
        /// </summary>
        public int m_nGold = 0;
        public TAbility m_Abil = null;
        /// <summary>
        /// 状态值
        /// </summary>
        public int m_nCharStatus = 0;
        /// <summary>
        /// 回城地图
        /// </summary>
        public string m_sHomeMap;
        /// <summary>
        /// 回城座标X
        /// </summary>
        public short m_nHomeX = 0;
        /// <summary>
        /// 回城座标Y
        /// </summary>
        public short m_nHomeY = 0;
        public bool m_boOnHorse = false;
        public byte m_btHorseType = 0;
        public byte m_btDressEffType = 0;
        public bool m_boCanFastRun = false;
        /// <summary>
        /// 人物的PK值
        /// </summary>
        public int m_nPkPoint = 0;
        /// <summary>
        /// 允许组队
        /// </summary>
        public bool m_boAllowGroup = false;
        /// <summary>
        /// 允许加入行会
        /// </summary>        
        public bool m_boAllowGuild = false;
        public byte btB2 = 0;
        public int m_nIncHealth = 0;
        public int m_nIncSpell = 0;
        public int m_nIncHealing = 0;
        public int m_nIncHPStoneTime = 0;
        public int m_nIncMPStoneTime = 0;
        /// <summary>
        /// 在行会占争地图中死亡次数
        /// </summary>
        public int m_nFightZoneDieCount = 0;
        public int nC4 = 0;
        public byte btC8 = 0;
        public TNakedAbility m_BonusAbil = null;
        public TNakedAbility m_CurBonusAbil = null;
        public int m_nBonusPoint = 0;
        public int m_nHungerStatus = 0;
        public bool m_boAllowGuildReCall = false;
        public double m_dBodyLuck = 0;
        public int m_nBodyLuckLevel = 0;
        public short m_wGroupRcallTime = 0;
        public bool m_boAllowGroupReCall = false;
        public byte[] m_QuestUnitOpen;
        public byte[] m_QuestUnit;
        public byte[] m_QuestFlag;
        public PlayerDailyQuestState m_DailyQuestState;
        public long m_nCharStatusEx = 0;
        /// <summary>
        /// 怪物经验值
        /// </summary>
        public int m_dwFightExp = 0;
        public TAbility m_WAbil = null;
        public TAddAbility m_AddAbil = null;
        /// <summary>
        /// 可视范围大小
        /// </summary>
        public int m_nViewRange = 0;

        public ushort[] m_wStatusTimeArr = new ushort[12];
        public int[] m_dwStatusArrTick = new int[12];
        public ushort[] m_wStatusArrValue = null;
        public int[] m_dwStatusArrTimeOutTick = null;
        internal bool m_buffSchedulerHydrated;
        public ushort m_wAppr = 0;
        /// <summary>
        /// 角色类型
        /// </summary>
        private byte _visibilityRaceServer;
        public byte m_btRaceServer
        {
            get => _visibilityRaceServer;
            set
            {
                if (_visibilityRaceServer == value) return;
                _visibilityRaceServer = value;
                VisibilityGridBridge.NotifySemanticChanged(this);
            }
        }
        /// <summary>
        /// 角色外形
        /// </summary>
        public byte m_btRaceImg = 0;
        /// <summary>
        /// 人物攻击准确度
        /// </summary>
        public byte m_btHitPoint = 0;
        public ushort m_nHitPlus = 0;
        public ushort m_nHitDouble = 0;
        /// <summary>
        /// 记忆使用间隔
        /// </summary>
        public int m_dwGroupRcallTick = 0;
        /// <summary>
        /// 记忆全套
        /// </summary>
        public bool m_boRecallSuite = false;
        public bool m_boRaceImg = false;
        public ushort m_nHealthRecover = 0;
        public ushort m_nSpellRecover = 0;
        public byte m_btAntiPoison = 0;
        public ushort m_nPoisonRecover = 0;
        public ushort m_nAntiMagic = 0;
        public ushort m_nReflect = 0;
        public int m_nInnerDamageReduce = 0;
        public int m_nInnerDamageIncrease = 0;
        public int m_nInnerPowerValue = 0;
        public ushort m_nCriticalRate = 0;
        public ushort m_nCriticalDamage = 0;
        public ushort m_nFreezingRate = 0;
        public ushort m_nPoisonAttackRate = 0;
        public ushort m_nHpDrainRatePercent = 0;
        public ushort m_nExpRatePercent = 0;
        public ushort m_nItemDropRatePercent = 0;
        public ushort m_nGoldDropRatePercent = 0;
        public ushort m_nSkillGainRatePercent = 0;
        public ushort m_nAttackBonus = 0;
        public int m_nScriptReleaseMagicDamageHookSuppressDepth = 0;
        public bool m_boScriptNextDamageRateActive = false;
        public int m_nScriptNextDamageRate = 100;
        public bool m_boScriptBlastHitRateActive = false;
        public int m_nScriptBlastHitRate = 100;
        public int m_dwScriptBlastHitRateExpireTick = 0;
        public int m_nScriptIgnoreTargetDefenseType = 0;
        public int m_nScriptIgnoreTargetDefenseValue = 0;
        public int m_dwScriptIgnoreTargetDefenseExpireTick = 0;
        public int m_nScriptSuckDamage = 0;
        public int m_nScriptSuckDamageRate = 0;
        public int m_nScriptSuckDamageSuccessRate = 0;
        public string m_sScriptStruckDamageAbsorbMonsterName = string.Empty;
        public int m_nScriptStruckDamageAbsorbSuccessRate = 0;
        public int m_nScriptStruckDamageAbsorbRate = 0;
        public int m_dwScriptStruckDamageAbsorbExpireTick = 0;
        /// <summary>
        /// 人物的幸运值
        /// </summary>
        public int m_nLuck = 0;
        public int m_nPerHealth = 0;
        public int m_nPerHealing = 0;
        public int m_nPerSpell = 0;
        public int m_dwIncHealthSpellTick = 0;
        /// <summary>
        /// 中绿毒降HP点数
        /// </summary>
        private byte m_btGreenPoisoningPoint = 0;
        /// <summary>
        /// 人物身上最多可带金币数
        /// </summary>
        public int m_nGoldMax = 0;
        /// <summary>
        /// 敏捷度
        /// </summary>
        public byte m_btSpeedPoint = 0;
        /// <summary>
        /// 权限等级
        /// </summary>
        public byte m_btPermission = 0;
        /// <summary>
        /// 攻击速度
        /// </summary>
        protected ushort m_nHitSpeed = 0;
        public byte m_btLifeAttrib = 0;
        public byte m_btCoolEye = 0;
        public TBaseObject m_GroupOwner = null;
        /// <summary>
        /// 组成员
        /// </summary>
        public IList<TPlayObject> m_GroupMembers = null;
        /// <summary>
        /// 允许私聊
        /// </summary>
        public bool m_boHearWhisper = false;
        /// <summary>
        /// 允许群聊
        /// </summary>
        public bool m_boBanShout = false;
        /// <summary>
        /// 拒绝行会聊天
        /// </summary>
        public bool m_boBanGuildChat = false;
        /// <summary>
        /// 是不允许交易
        /// </summary>
        public bool m_boAllowDeal = false;
        /// <summary>
        /// 禁止私聊人员列表
        /// </summary>
        public IList<string> m_BlockWhisperList = null;
        public int m_dwShoutMsgTick = 0;
        /// <summary>
        /// 是否被召唤(主人)
        /// </summary>
        private TBaseObject _visibilityMaster;
        public TBaseObject m_Master
        {
            get => _visibilityMaster;
            set
            {
                if (ReferenceEquals(_visibilityMaster, value)) return;
                _visibilityMaster = value;
                VisibilityGridBridge.NotifySemanticChanged(this);
            }
        }
        /// <summary>
        /// 怪物叛变时间
        /// </summary>
        public int m_dwMasterRoyaltyTick = 0;
        public int m_dwMasterTick = 0;
        /// <summary>
        /// 杀怪计数
        /// </summary>
        public int m_nKillMonCount = 0;
        /// <summary>
        /// 宝宝等级(1-7)
        /// </summary>
        public byte m_btSlaveExpLevel = 0;
        /// <summary>
        /// 召唤等级
        /// </summary>
        public byte m_btSlaveMakeLevel = 0;
        public bool m_boHideMasterName = false;
        public bool m_boNoSlaveLevelUp = false;
        /// <summary>
        /// 下属列表
        /// </summary>
        public IList<TBaseObject> m_SlaveList = null;
        /// <summary>
        /// 宝宝攻击状态(休息/攻击)
        /// </summary>
        public bool m_boSlaveRelax = false;
        /// <summary>
        /// 下属攻击状态
        /// </summary>
        public byte m_btAttatckMode = 0;
        /// <summary>
        /// 人物名字的颜色
        /// </summary>
        public byte m_btNameColor = 0;
        public bool m_boScriptNameColor = false;
        public int m_nScriptNationId = 0;
        public bool m_boScriptNationCanAttackSameNationPlayer = true;
        public bool m_boScriptNationCanAttackSameNationMonster = true;
        public bool m_boScriptNationDifferentNationMonsterCanPk = true;
        public bool m_boScriptNationCanBeAttackedBySameNationPlayer = true;
        public bool m_boScriptInnerPowerMonster = false;
        public int m_nScriptMonsterBodySize = 100;
        private bool m_boTemporaryHearMsgColorEnabled;
        private int m_dwTemporaryHearMsgColorTick;
        private int m_nTemporaryHearMsgColorDuration;
        private byte m_btTemporaryHearMsgFColor;
        /// <summary>
        /// 亮度
        /// </summary>
        public int m_nLight = 0;
        /// <summary>
        /// 行会占争范围
        /// </summary>
        private bool m_boGuildWarArea = false;
        /// <summary>
        /// 所属城堡
        /// </summary>
        public TUserCastle m_Castle = null;
        public bool bo2B0 = false;
        public int m_dw2B4Tick = 0;
        /// <summary>
        /// 无敌模式
        /// </summary>
        public bool m_boSuperMan = false;
        public bool bo2B9 = false;
        public bool bo2BA = false;
        public bool m_boAnimal = false;
        public bool m_boNoItem = false;
        private bool _visibilityFixedHideMode;
        public bool m_boFixedHideMode
        {
            get => _visibilityFixedHideMode;
            set => SetVisibilitySemantic(ref _visibilityFixedHideMode, value);
        }
        public bool m_boStickMode = false;
        public bool bo2BF = false;
        public bool m_boNoAttackMode = false;
        public bool m_boNoTame = false;
        public bool m_boSkeleton = false;
        public ushort m_nMeatQuality = 0;
        public int m_nBodyLeathery = 0;
        public bool m_boHolySeize = false;
        public int m_dwHolySeizeTick = 0;
        public int m_dwHolySeizeInterval = 0;
        private bool _visibilityCrazyMode;
        public bool m_boCrazyMode
        {
            get => _visibilityCrazyMode;
            set => SetVisibilitySemantic(ref _visibilityCrazyMode, value);
        }
        public int m_dwCrazyModeTick = 0;
        public int m_dwCrazyModeInterval = 0;
        public bool m_boShowHP = false;
        /// <summary>
        /// 心灵启示检查时间
        /// </summary>
        public int m_dwShowHPTick = 0;
        /// <summary>
        /// 心灵启示有效时长
        /// </summary>
        public int m_dwShowHPInterval = 0;
        public bool bo2F0 = false;
        public int m_dwDupObjTick = 0;
        public Envirnoment m_PEnvir = null;
        private bool _visibilityGhost;
        public bool m_boGhost
        {
            get => _visibilityGhost;
            set => SetVisibilitySemantic(ref _visibilityGhost, value);
        }
        public int m_dwGhostTick = 0;
        private bool _visibilityDeath;
        public bool m_boDeath
        {
            get => _visibilityDeath;
            set => SetVisibilitySemantic(ref _visibilityDeath, value);
        }
        public int m_dwDeathTick = 0;
        private bool _visibilityInvisible;
        public bool m_boInvisible
        {
            get => _visibilityInvisible;
            set => SetVisibilitySemantic(ref _visibilityInvisible, value);
        }
        public bool m_boCanReAlive = false;
        /// <summary>
        /// 复活时间
        /// </summary>
        public int m_dwReAliveTick = 0;
        public MonGenInfo m_pMonGen = null;

        /// <summary>
        /// 怪物所拿的武器
        /// </summary>
        public byte m_btMonsterWeapon = 0;
        public int m_dwStruckTick = 0;
        private bool _visibilityWantRefMsg;
        public bool m_boWantRefMsg
        {
            get => _visibilityWantRefMsg;
            set => SetVisibilitySemantic(ref _visibilityWantRefMsg, value);
        }
        public bool m_boAddtoMapSuccess = false;
        public bool m_bo316 = false;
        public bool m_boDealing = false;
        /// <summary>
        /// 交易最后操作时间
        /// </summary>
        public int m_DealLastTick = 0;
        public TBaseObject m_DealCreat = null;
        public Association m_MyGuild = null;
        public int m_nGuildRankNo = 0;
        public string m_sGuildRankName = string.Empty;
        public string m_sScriptLable = string.Empty;
        public byte m_btAttackSkillCount = 0;
        public byte m_btAttackSkillPointCount = 0;
        public bool m_boMission = false;
        public short m_nMissionX = 0;
        public short m_nMissionY = 0;
        /// <summary>
        /// 隐身戒指
        /// </summary>
        public bool m_boHideMode = false;
        public bool m_boStoneMode = false;
        /// <summary>
        /// 是否可以看到隐身人物
        /// </summary>
        public bool m_boCoolEye = false;
        /// <summary>
        /// 是否用了神水
        /// </summary>
        public bool m_boUserUnLockDurg = false;
        /// <summary>
        /// 魔法隐身了
        /// </summary>
        public bool m_boTransparent = false;
        /// <summary>
        /// 管理模式
        /// </summary>
        public bool m_boAdminMode = false;
        /// <summary>
        /// 隐身模式
        /// </summary>
        private bool _visibilityObMode;
        public bool m_boObMode
        {
            get => _visibilityObMode;
            set => SetVisibilitySemantic(ref _visibilityObMode, value);
        }
        /// <summary>
        /// 传送戒指
        /// </summary>
        public bool m_boTeleport = false;
        /// <summary>
        /// 麻痹戒指
        /// </summary>
        public bool m_boParalysis = false;
        public bool m_boUnParalysis = false;
        /// <summary>
        /// 复活戒指
        /// </summary>
        public bool m_boRevival = false;
        /// <summary>
        /// 防复活
        /// </summary>
        public bool m_boUnRevival = false;
        /// <summary>
        /// 复活戒指使用间隔计数
        /// </summary>
        public int m_dwRevivalTick = 0;
        /// <summary>
        /// 火焰戒指
        /// </summary>
        public bool m_boFlameRing = false;
        /// <summary>
        /// 治愈戒指
        /// </summary>
        public bool m_boRecoveryRing = false;
        /// <summary>
        /// 未知戒指
        /// </summary>
        public bool m_boAngryRing = false;
        /// <summary>
        /// 护身戒指
        /// </summary>
        public bool m_boMagicShield = false;
        /// <summary>
        /// 防护身
        /// </summary>
        public bool m_boUnMagicShield = false;
        /// <summary>
        /// ChangeModeEx 模式 11：脚本护身吸收比例（1-100），到期后清零。
        /// </summary>
        public int m_nChangeModeExMagicShieldRate = 0;
        public int m_dwChangeModeExMagicShieldTick = 0;
        /// <summary>
        /// ChangeModeEx 模式 12：脚本防麻痹几率（1-100），到期后清零。
        /// </summary>
        public int m_nChangeModeExUnParalysisRate = 0;
        public int m_dwChangeModeExUnParalysisTick = 0;
        /// <summary>
        /// ChangeModeEx 模式 13：脚本破复活几率（1-100），到期后清零。
        /// </summary>
        public int m_nChangeModeExUnRevivalRate = 0;
        public int m_dwChangeModeExUnRevivalTick = 0;
        /// <summary>
        /// ChangeModeEx 模式 14：脚本临时传送戒指能力，到期后恢复。
        /// </summary>
        public int m_dwChangeModeExTeleportTick = 0;
        public bool m_boChangeModeExTeleportRestore = false;
        /// <summary>
        /// 活力戒指
        /// </summary>
        public bool m_boMuscleRing = false;
        /// <summary>
        /// 技巧项链
        /// </summary>
        public bool m_boFastTrain = false;
        /// <summary>
        /// 探测项链
        /// </summary>
        public bool m_boProbeNecklace = false;
        /// <summary>
        /// 行会传送
        /// </summary>
        public bool m_boGuildMove = false;
        public bool m_boSupermanItem = false;
        /// <summary>
        /// 祈祷
        /// </summary>
        public bool m_bopirit = false;
        public bool m_boNoDropItem = false;
        public bool m_boNoDropUseItem = false;
        internal GameSvr.Scripting.DeathPenaltyDropMode? m_DeathPenaltyDropModeOverride = null;
        public bool m_boExpItem = false;
        public bool m_boPowerItem = false;
        public int m_rExpItem = 0;
        public int m_rPowerItem = 0;
        /// <summary>
        /// PK 死亡掉经验，不够经验就掉等级
        /// </summary>
        public int m_dwPKDieLostExp = 0;
        /// <summary>
        /// PK 死亡掉等级
        /// </summary>
        public int m_nPKDieLostLevel = 0;
        /// <summary>
        /// 心灵启示
        /// </summary>
        public bool m_boAbilSeeHealGauge = false;
        /// <summary>
        /// 魔法盾
        /// </summary>
        public bool m_boAbilMagBubbleDefence = false;
        public byte m_btMagBubbleDefenceLevel = 0;
        public int m_dwSearchTime = 0;
        public int m_dwSearchTick = 0;
        /// <summary>
        /// 上次运行时间
        /// </summary>
        public int m_dwRunTick = 0;
        public int m_nRunTime = 0;
        public int m_nHealthTick = 0;
        public int m_nSpellTick = 0;
        public TBaseObject m_TargetCret = null;
        public int m_dwTargetFocusTick = 0;
        /// <summary>
        /// 人物被对方杀害时对方指针
        /// </summary>
        public TBaseObject m_LastHiter = null;
        public int m_LastHiterTick = 0;
        public TBaseObject m_ExpHitter = null;
        public int m_ExpHitterTick = 0;
        /// <summary>
        /// 传送戒指使用间隔
        /// </summary>
        public int m_dwTeleportTick = 0;
        /// <summary>
        /// 探测项链使用间隔
        /// </summary>
        public int m_dwProbeTick = 0;
        public int m_dwMapMoveTick = 0;
        /// <summary>
        /// 人物攻击变色标志
        /// </summary>
        public bool m_boPKFlag = false;
        /// <summary>
        /// 人物攻击变色时间长度
        /// </summary>
        public int m_dwPKTick = 0;
        /// <summary>
        /// 魔血一套
        /// </summary>
        public int m_nMoXieSuite = 0;
        /// <summary>
        /// 虹魔一套
        /// </summary>
        public int m_nHongMoSuite = 0;
        public double m_db3B0 = 0;
        public double m_dbHpDrain = 0;
        /// <summary>
        /// 中毒处理间隔时间
        /// </summary>
        public int m_dwPoisoningTick = 0;
        /// <summary>
        /// 减PK值时间
        /// </summary>
        public int m_dwDecPkPointTick = 0;
        public int m_DecLightItemDrugTick = 0;
        public int m_dwVerifyTick = 0;
        public int m_dwCheckRoyaltyTick = 0;
        public int m_dwDecHungerPointTick = 0;
        public int m_dwHPMPTick = 0;
        public IList<SendMessage> m_MsgList = null;
        public IList<TBaseObject> m_VisibleHumanList = null;
        public IList<VisibleMapItem> m_VisibleItems = null;
        public IList<Event> m_VisibleEvents = null;
        public int m_SendRefMsgTick = 0;
        /// <summary>
        /// 是否在开行会战
        /// </summary>
        public bool m_boInFreePKArea = false;
        public int m_dwHitTick = 0;
        public int m_dwWalkTick = 0;
        public int m_dwSearchEnemyTick = 0;
        public bool m_boNameColorChanged = false;
        /// <summary>
        /// 是否在可视范围内有人物,及宝宝
        /// </summary>
        public bool m_boIsVisibleActive = false;
        /// <summary>
        /// 当前处理数量
        /// </summary>
        public short m_nProcessRunCount = 0;
        internal int m_dwMapThrottleTick = int.MinValue;
        /// <summary>
        /// 可见玩家列表
        /// </summary>
        public IList<TVisibleBaseObject> m_VisibleActors = null;
        /// <summary>
        /// 人物背包
        /// </summary>
        public IList<TUserItem> m_ItemList = null;
        /// <summary>
        /// 交易列表
        /// </summary>
        public IList<TUserItem> m_DealItemList = null;
        /// <summary>
        /// 交易的金币数量
        /// </summary>
        public int m_nDealGolds = 0;
        /// <summary>
        /// 确认交易标志
        /// </summary>
        public bool m_boDealOK = false;
        /// <summary>
        /// 技能表
        /// </summary>
        public IList<TUserMagic> m_MagicList = null;
        public TUserItem[] m_UseItems;
        public TUserItem[] m_GodBlessItems;
        public TUserItem[] m_FashionGodBlessItems;
        public TUserItem[] m_JewelryCasketItems;
        public TUserItem[] m_FashionJewelryCasketItems;
        public TUserItem[] m_ExtendedEquipItems;
        public IList<TMonSayMsg> m_SayMsgList = null;
        public IList<TUserItem> m_StorageItemList = null;
        public IList<TUserItem> m_UnlimitedStorageItemList = null;
        /// <summary>
        /// 走路速度
        /// </summary>
        public int m_nWalkSpeed = 0;
        public int m_nWalkStep = 0;
        public int m_nWalkCount = 0;
        public int m_dwWalkWait = 0;
        public int m_dwWalkWaitTick = 0;
        public bool m_boWalkWaitLocked = false;
        public int m_nNextHitTime = 0;
        public TUserMagic[] m_MagicArr = null;
        public bool m_boPowerHit = false;
        public bool m_boUseThrusting = false;
        public bool m_boUseHalfMoon = false;
        public bool m_boRedUseHalfMoon = false;
        public bool m_boFireHitSkill = false;
        public bool m_boCrsHitkill = false;
        public bool m_bo41kill = false;
        public bool m_boTwinHitSkill = false;
        public bool m_bo43kill = false;
        public int m_dwLatestFireHitTick = 0;
        public int m_dwDoMotaeboTick = 0;
        public int m_dwLatestTwinHitTick = 0;
        public bool m_boDenyRefStatus = false;
        // 是否刷新在地图上信息；
        public bool m_boAddToMaped = false;
        // 是否增加地图计数
        public bool m_boDelFormMaped = false;
        // 是否从地图中删除计数
        public bool m_boAutoChangeColor = false;
        public int m_dwAutoChangeColorTick = 0;
        public int m_nAutoChangeIdx = 0;
        /// <summary>
        /// 固定颜色
        /// </summary>
        public bool m_boFixColor = false;
        public int m_nFixColorIdx = 0;
        public int m_nFixStatus = 0;
        /// <summary>
        /// 快速麻痹，受攻击后麻痹立即消失
        /// </summary>
        public bool m_boFastParalysis = false;
        public bool m_boSmashSet = false;
        public bool m_boHwanDevilSet = false;
        public bool m_boPuritySet = false;
        public bool m_boMundaneSet = false;
        public bool m_boNokChiSet = false;
        public bool m_boTaoBuSet = false;
        public bool m_boFiveStringSet = false;
        public bool m_boOffLineFlag = false;
        internal int m_nCrossMapTransferFrozen;
        // 挂机
        public string m_sOffLineLeaveword = string.Empty;
        // 挂机字符
        public int m_dwKickOffLineTick = 0;
        private bool _visibilityNastyMode;
        public bool m_boNastyMode
        {
            get => _visibilityNastyMode;
            set => SetVisibilitySemantic(ref _visibilityNastyMode, value);
        }
        /// <summary>
        /// 气血石
        /// </summary>
        public int m_nAutoAddHPMPMode = 0;
        public int m_dwCheckHPMPTick = 0;
        public long dwTick3F4 = 0;
        /// <summary>
        /// 是否机器人
        /// </summary>
        public bool m_boAI;

        public TBaseObject()
        {
            ObjectId = HUtil32.Sequence();
            m_boGhost = false;
            m_dwGhostTick = 0;
            m_boDeath = false;
            m_dwDeathTick = 0;
            m_SendRefMsgTick = HUtil32.GetTickCount();
            m_btDirection = 4;
            m_btRaceServer = Grobal2.RC_ANIMAL;
            m_btRaceImg = 0;
            m_btHair = 0;
            SetHairPaletteColor(0);
            m_btWearColor = 0;
            m_btJob = M2Share.jWarr;
            m_nGold = 0;
            m_wAppr = 0;
            bo2B9 = true;
            m_nViewRange = 5;
            m_sHomeMap = "0";
            m_btPermission = 0;
            m_nLight = 0;
            m_btNameColor = 255;
            m_boScriptNameColor = false;
            m_nScriptNationId = 0;
            m_boScriptNationCanAttackSameNationPlayer = true;
            m_boScriptNationCanAttackSameNationMonster = true;
            m_boScriptNationDifferentNationMonsterCanPk = true;
            m_boScriptNationCanBeAttackedBySameNationPlayer = true;
            m_boScriptInnerPowerMonster = false;
            m_nScriptMonsterBodySize = 100;
            m_boTemporaryHearMsgColorEnabled = false;
            m_dwTemporaryHearMsgColorTick = 0;
            m_nTemporaryHearMsgColorDuration = 0;
            m_btTemporaryHearMsgFColor = 0;
            m_nHitPlus = 0;
            m_nHitDouble = 0;
            m_dBodyLuck = 0;
            m_wGroupRcallTime = 0;
            m_dwGroupRcallTick = HUtil32.GetTickCount();
            m_boRecallSuite = false;
            m_boRaceImg = false;
            bo2BA = false;
            m_boAbilSeeHealGauge = false;
            m_boPowerHit = false;
            m_boUseThrusting = false;
            m_boUseHalfMoon = false;
            m_boRedUseHalfMoon = false;
            m_boFireHitSkill = false;
            m_boTwinHitSkill = false;
            m_btHitPoint = 5;
            m_btSpeedPoint = 15;
            m_nHitSpeed = 0;
            m_btLifeAttrib = 0;
            m_btAntiPoison = 0;
            m_nPoisonRecover = 0;
            m_nHealthRecover = 0;
            m_nSpellRecover = 0;
            m_nAntiMagic = 0;
            m_nReflect = 0;
            m_nInnerDamageReduce = 0;
            m_nInnerDamageIncrease = 0;
            m_nInnerPowerValue = 0;
            m_nCriticalRate = 0;
            m_nCriticalDamage = 0;
            m_nFreezingRate = 0;
            m_nPoisonAttackRate = 0;
            m_nHpDrainRatePercent = 0;
            m_nExpRatePercent = 0;
            m_nItemDropRatePercent = 0;
            m_nGoldDropRatePercent = 0;
            m_nSkillGainRatePercent = 0;
            m_nAttackBonus = 0;
            m_nScriptReleaseMagicDamageHookSuppressDepth = 0;
            m_boScriptNextDamageRateActive = false;
            m_nScriptNextDamageRate = 100;
            m_boScriptBlastHitRateActive = false;
            m_nScriptBlastHitRate = 100;
            m_dwScriptBlastHitRateExpireTick = 0;
            m_nScriptIgnoreTargetDefenseType = 0;
            m_nScriptIgnoreTargetDefenseValue = 0;
            m_dwScriptIgnoreTargetDefenseExpireTick = 0;
            m_nScriptSuckDamage = 0;
            m_nScriptSuckDamageRate = 0;
            m_nScriptSuckDamageSuccessRate = 0;
            m_sScriptStruckDamageAbsorbMonsterName = string.Empty;
            m_nScriptStruckDamageAbsorbSuccessRate = 0;
            m_nScriptStruckDamageAbsorbRate = 0;
            m_dwScriptStruckDamageAbsorbExpireTick = 0;
            m_nLuck = 0;
            m_nIncSpell = 0;
            m_nIncHealth = 0;
            m_nIncHealing = 0;
            m_nIncHPStoneTime = HUtil32.GetTickCount();
            m_nIncMPStoneTime = HUtil32.GetTickCount();
            m_nPerHealth = 5;
            m_nPerHealing = 5;
            m_nPerSpell = 5;
            m_dwIncHealthSpellTick = HUtil32.GetTickCount();
            m_btGreenPoisoningPoint = 0;
            m_nFightZoneDieCount = 0;
            m_nGoldMax = M2Share.g_Config.nHumanMaxGold;
            m_nCharStatus = 0;
            m_nCharStatusEx = 0;
            m_wStatusTimeArr = new ushort[12];// FillChar(m_wStatusTimeArr, sizeof(grobal2.short), '\0');
            m_BonusAbil = new TNakedAbility();// FillChar(m_BonusAbil, sizeof(TNakedAbility), '\0');
            m_CurBonusAbil = new TNakedAbility();// FillChar(m_CurBonusAbil, sizeof(TNakedAbility), '\0');
            m_wStatusArrValue = new ushort[6];// FillChar(m_wStatusArrValue, sizeof(m_wStatusArrValue), 0);
            m_dwStatusArrTimeOutTick = new int[6];// FillChar(m_dwStatusArrTimeOutTick, sizeof(m_dwStatusArrTimeOutTick), '\0');
            m_boAllowGroup = false;
            m_boAllowGuild = false;
            btB2 = 0;
            m_btAttatckMode = 0;
            m_boInFreePKArea = false;
            m_boGuildWarArea = false;
            bo2B0 = false;
            m_boSuperMan = false;
            m_boSkeleton = false;
            bo2BF = false;
            m_boHolySeize = false;
            m_boCrazyMode = false;
            m_boShowHP = false;
            bo2F0 = false;
            m_boAnimal = false;
            m_boNoItem = false;
            m_nBodyLeathery = 50;
            m_boFixedHideMode = false;
            m_boStickMode = false;
            m_boNoAttackMode = false;
            m_boNoTame = false;
            m_boPKFlag = false;
            m_nMoXieSuite = 0;
            m_nHongMoSuite = 0;
            m_db3B0 = 0;
            m_dbHpDrain = 0;
            m_AddAbil = new TAddAbility();//FillChar(m_AddAbil, sizeof(TAddAbility), '\0');
            m_MsgList = new List<SendMessage>();
            m_VisibleHumanList = new List<TBaseObject>();
            m_VisibleActors = new List<TVisibleBaseObject>();
            m_VisibleItems = new List<VisibleMapItem>();
            m_VisibleEvents = new List<Event>();
            m_ItemList = new List<TUserItem>();
            m_DealItemList = new List<TUserItem>();
            m_boIsVisibleActive = false;
            m_nProcessRunCount = 0;
            m_nDealGolds = 0;
            m_MagicList = new List<TUserMagic>();
            m_StorageItemList = new List<TUserItem>();
            m_UnlimitedStorageItemList = new List<TUserItem>();
            //FillChar(m_UseItems, sizeof(grobal2.TUserItem), 0);
            m_UseItems = new TUserItem[13];
            m_ExtendedEquipItems = TPlayObject.NormalizeScriptExtendedEquipItems(null);
            m_GroupOwner = null;
            m_Castle = null;
            m_Master = null;
            m_nKillMonCount = 0;
            m_btSlaveExpLevel = 0;
            m_boHideMasterName = false;
            m_boNoSlaveLevelUp = false;
            m_GroupMembers = new List<TPlayObject>();
            m_boHearWhisper = true;
            m_boBanShout = true;
            m_boBanGuildChat = true;
            m_boAllowDeal = true;
            m_boAllowGroupReCall = false;
            m_BlockWhisperList = new List<string>();
            m_SlaveList = new List<TBaseObject>();
            m_WAbil = new TAbility();// FillChar(m_WAbil, sizeof(TAbility), '\0');
            m_QuestUnitOpen = new byte[128];//FillChar(m_QuestUnitOpen, sizeof(grobal2.byte), '\0');
            m_QuestUnit = new byte[128];// FillChar(m_QuestUnit, sizeof(grobal2.byte), '\0');
            m_QuestFlag = new byte[128];
            m_DailyQuestState = new PlayerDailyQuestState();
            m_Abil = new TAbility
            {
                Level = 1,
                AC = 0,
                MAC = 0,
                DC = HUtil32.MakeLong(1, 4),
                MC = HUtil32.MakeLong(1, 2),
                SC = HUtil32.MakeLong(1, 2),
                HP = 15,
                MP = 15,
                MaxHP = 15,
                MaxMP = 15,
                Exp = 0,
                MaxExp = 50,
                Weight = 0,
                MaxWeight = 100
            };
            m_boWantRefMsg = false;
            m_boDealing = false;
            m_DealCreat = null;
            m_MyGuild = null;
            m_nGuildRankNo = 0;
            m_sGuildRankName = "";
            m_sScriptLable = "";
            m_boMission = false;
            m_boHideMode = false;
            m_boStoneMode = false;
            m_boCoolEye = false;
            m_boUserUnLockDurg = false;
            m_boTransparent = false;
            m_boAdminMode = false;
            m_boObMode = false;
            m_dwRunTick = HUtil32.GetTickCount() + M2Share.RandomNumber.Random(1500);
            m_nRunTime = 250;
            m_dwSearchTime = M2Share.RandomNumber.Random(2000) + 2000;
            m_dwSearchTick = HUtil32.GetTickCount();
            m_dwDecPkPointTick = HUtil32.GetTickCount();
            m_DecLightItemDrugTick = HUtil32.GetTickCount();
            m_dwPoisoningTick = HUtil32.GetTickCount();
            m_dwVerifyTick = HUtil32.GetTickCount();
            m_dwCheckRoyaltyTick = HUtil32.GetTickCount();
            m_dwDecHungerPointTick = HUtil32.GetTickCount();
            m_dwHPMPTick = HUtil32.GetTickCount();
            m_dwShoutMsgTick = 0;
            m_dwTeleportTick = 0;
            m_dwProbeTick = 0;
            m_dwMapMoveTick = HUtil32.GetTickCount();
            m_dwMasterTick = 0;
            m_nWalkSpeed = 1400;
            m_nNextHitTime = 2000;
            m_nWalkCount = 0;
            m_dwWalkWaitTick = HUtil32.GetTickCount();
            m_boWalkWaitLocked = false;
            m_nHealthTick = 0;
            m_nSpellTick = 0;
            m_TargetCret = null;
            m_LastHiter = null;
            m_ExpHitter = null;
            m_SayMsgList = null;
            m_boDenyRefStatus = false;
            m_btHorseType = 0;
            m_btDressEffType = 0;
            m_dwPKDieLostExp = 0;
            m_nPKDieLostLevel = 0;
            m_boAddToMaped = true;
            m_boAutoChangeColor = false;
            m_dwAutoChangeColorTick = HUtil32.GetTickCount();
            m_nAutoChangeIdx = 0;
            m_boFixColor = false;
            m_nFixColorIdx = 0;
            m_nFixStatus = -1;
            m_boFastParalysis = false;
            m_boNastyMode = false;
            m_MagicArr = new TUserMagic[100];
            M2Share.ObjectManager?.Add(ObjectId, this);
        }

        public void ChangePKStatus(bool boWarFlag)
        {
            if (m_boInFreePKArea != boWarFlag)
            {
                m_boInFreePKArea = boWarFlag;
                m_boNameColorChanged = true;
            }
        }

        public bool GetDropPosition(int nOrgX, int nOrgY, int nRange, ref int nDX, ref int nDY)
        {
            var result = false;
            var nItemCount = 0;
            var n24 = 999;
            var n28 = 0;
            var n2C = 0;
            for (var i = 0; i <= nRange; i++)
            {
                for (var ii = -i; ii <= i; ii++)
                {
                    for (var iii = -i; iii <= i; iii++)
                    {
                        nDX = nOrgX + iii;
                        nDY = nOrgY + ii;
                        if (m_PEnvir.GetItemEx(nDX, nDY, ref nItemCount) == null)
                        {
                            if (m_PEnvir.bo2C)
                            {
                                result = true;
                                break;
                            }
                        }
                        else
                        {
                            if (m_PEnvir.bo2C && n24 > nItemCount)
                            {
                                n24 = nItemCount;
                                n28 = nDX;
                                n2C = nDY;
                            }
                        }
                    }
                    if (result)
                    {
                        break;
                    }
                }
                if (result)
                {
                    break;
                }
            }
            if (!result)
            {
                if (n24 < 8)
                {
                    nDX = n28;
                    nDY = n2C;
                }
                else
                {
                    nDX = nOrgX;
                    nDY = nOrgY;
                }
            }
            return result;
        }

        public bool DropItemDown(TUserItem UserItem, int nScatterRange, bool boDieDrop, TBaseObject ItemOfCreat, TBaseObject DropCreat)
        {
            bool result = false;
            int dx = 0;
            int dy = 0;
            int idura;
            MapItem MapItem;
            MapItem pr;
            string logcap;
            if (UserItem == null)
            {
                return false;
            }
            if (!ShouldDropScriptKillMonBurstBaseItem(boDieDrop, ItemOfCreat, DropCreat))
            {
                return false;
            }
            if (DropCreat != null && DropCreat.m_btRaceServer != Grobal2.RC_PLAYOBJECT)
            {
                var dropHookResult = M2Share.CSharpScriptManager?.TryHandleMonsterDrop(DropCreat, ItemOfCreat) ?? GameSvr.Scripting.ScriptHookResult.Continue;
                if (dropHookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
                {
                    return false;
                }
            }
            GoodItem StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
            if (StdItem != null)
            {
                if (TryCancelDropItemByFunctionNpc(UserItem, StdItem, boDieDrop, ItemOfCreat, DropCreat))
                {
                    return false;
                }

                if (StdItem.StdMode == 40)
                {
                    idura = UserItem.Dura;
                    idura = idura - 2000;
                    if (idura < 0)
                    {
                        idura = 0;
                    }
                    UserItem.Dura = (ushort)idura;
                }
                MapItem = new MapItem
                {
                    UserItem = UserItem,
                    Name = ItmUnit.GetItemName(UserItem),// 取自定义物品名称
                    Looks = StdItem.GetItemLooks(UserItem)
                };
                if (StdItem.StdMode == 45 && UserItem.ScriptLooks < 0)
                {
                    MapItem.Looks = (ushort)M2Share.GetRandomLook(MapItem.Looks, StdItem.GetItemShape(UserItem));
                }
                MapItem.AniCount = StdItem.AniCount;
                MapItem.Reserved = 0;
                MapItem.Count = 1;
                MapItem.CopyScriptItemSourceFromUserItem();
                MapItem.OfBaseObject = ItemOfCreat;
                MapItem.CanPickUpTick = HUtil32.GetTickCount();
                MapItem.DropBaseObject = DropCreat;
                MapItem.IsDeathDrop = boDieDrop;
                GetDropPosition(m_nCurrX, m_nCurrY, nScatterRange, ref dx, ref dy);
                pr = (MapItem)m_PEnvir.AddToMap(dx, dy, CellType.OS_ITEMOBJECT, MapItem);
                if (pr == MapItem)
                {
                    SendRefMsg(Grobal2.RM_ITEMSHOW, MapItem.Looks, MapItem.Id, dx, dy, MapItem.Name);
                    if (boDieDrop)
                    {
                        logcap = "15";
                    }
                    else
                    {
                        logcap = "7";
                    }
                    if (!M2Share.IsCheapStuff(StdItem.StdMode))
                    {
                        if (StdItem.NeedIdentify == 1)
                        {
                            M2Share.AddGameDataLog(logcap + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + HUtil32.BoolToIntStr(m_btRaceServer == Grobal2.RC_PLAYOBJECT) + "\t" + '0');
                        }
                    }
                    GameSvr.Scripting.RareDropAnnouncements.Notify(
                        UserItem,
                        StdItem,
                        GameSvr.Scripting.RareDropAnnouncements.CreateDropContext(DropCreat, ItemOfCreat, StdItem));
                    RecordScatterItemContext(MapItem, dx, dy, ItemOfCreat, DropCreat);
                    TriggerScatterItemFunctionNpc(MapItem, UserItem, StdItem, ItemOfCreat, DropCreat);
                    TriggerUseItemDropFunctionNpc(MapItem, UserItem, StdItem, ItemOfCreat, DropCreat);
                    TryDropRatedExtraItem(UserItem, nScatterRange, boDieDrop, ItemOfCreat, DropCreat);
                    TryDropScriptKillMonBurstExtraItem(UserItem, nScatterRange, boDieDrop, ItemOfCreat, DropCreat);
                    result = true;
                }
                else
                {
                    MapItem = null;
                }
            }
            return result;
        }

        private static bool TryCancelDropItemByFunctionNpc(
            TUserItem userItem,
            GoodItem stdItem,
            bool dieDrop,
            TBaseObject owner,
            TBaseObject dropper)
        {
            if (!dieDrop
                || M2Share.g_FunctionNPC == null
                || userItem == null
                || dropper == null
                || dropper.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                return false;
            }

            var playObject = owner as TPlayObject ?? owner?.m_Master as TPlayObject;
            if (playObject == null)
            {
                return false;
            }

            var itemName = ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = stdItem?.Name ?? M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
            }

            var oldDropItemScriptContext = playObject.m_boDropItemScriptContext;
            var oldScriptStopDropItem = playObject.m_boScriptStopDropItem;
            var oldScriptDropItemName = playObject.m_sScriptDropItemName;
            var oldScriptDropItemMakeIndex = playObject.m_nScriptDropItemMakeIndex;
            var oldScriptDropItemSlot = playObject.m_nScriptDropItemSlot;
            var cancelDrop = false;
            playObject.m_boDropItemScriptContext = true;
            playObject.m_boScriptStopDropItem = false;
            playObject.m_sScriptDropItemName = itemName;
            playObject.m_nScriptDropItemMakeIndex = userItem.MakeIndex;
            playObject.m_nScriptDropItemSlot = -1;
            try
            {
                M2Share.g_FunctionNPC.GotoLable(playObject, "@M2DropItem", false);
            }
            finally
            {
                cancelDrop = playObject.m_boScriptStopDropItem;
                playObject.m_boDropItemScriptContext = oldDropItemScriptContext;
                playObject.m_boScriptStopDropItem = oldScriptStopDropItem;
                playObject.m_sScriptDropItemName = oldScriptDropItemName;
                playObject.m_nScriptDropItemMakeIndex = oldScriptDropItemMakeIndex;
                playObject.m_nScriptDropItemSlot = oldScriptDropItemSlot;
            }

            return cancelDrop;
        }

        private void RecordScatterItemContext(MapItem mapItem, int x, int y, TBaseObject owner, TBaseObject dropper)
        {
            var playObject = dropper as TPlayObject ?? owner as TPlayObject;
            if (playObject == null || mapItem == null)
            {
                return;
            }

            playObject.m_sScatterItemName = mapItem.Name ?? string.Empty;
            playObject.m_sScatterItemOwnerName = owner?.m_sCharName ?? string.Empty;
            playObject.m_sScatterItemMapName = m_PEnvir?.sMapName ?? m_sMapName ?? string.Empty;
            playObject.m_sScatterItemMapDesc = m_PEnvir?.sMapDesc ?? string.Empty;
            playObject.m_nScatterItemX = x;
            playObject.m_nScatterItemY = y;
        }

        private static void TriggerScatterItemFunctionNpc(
            MapItem mapItem,
            TUserItem userItem,
            GoodItem stdItem,
            TBaseObject owner,
            TBaseObject dropper)
        {
            if (M2Share.g_FunctionNPC == null || mapItem == null || userItem == null)
            {
                return;
            }

            var scriptObject = dropper as TPlayObject ?? owner as TPlayObject;
            if (scriptObject == null || scriptObject.m_nScriptDropItemTriggerDepth > 0)
            {
                return;
            }

            var scriptRoot = scriptObject;
            var label = "@爆物品";
            if (scriptObject.m_Master is TPlayObject heroOwner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(heroOwner, scriptObject, out _))
            {
                scriptRoot = heroOwner;
                label = "@英雄爆物品";
            }

            var itemName = mapItem.Name ?? ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = stdItem?.Name ?? M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
            }

            var oldDropItemScriptContext = scriptObject.m_boDropItemScriptContext;
            var oldScriptStopDropItem = scriptObject.m_boScriptStopDropItem;
            var oldScriptDropItemName = scriptObject.m_sScriptDropItemName;
            var oldScriptDropItemMakeIndex = scriptObject.m_nScriptDropItemMakeIndex;
            var oldScriptDropItemSlot = scriptObject.m_nScriptDropItemSlot;
            scriptObject.m_boDropItemScriptContext = true;
            scriptObject.m_boScriptStopDropItem = false;
            scriptObject.m_sScriptDropItemName = itemName;
            scriptObject.m_nScriptDropItemMakeIndex = userItem.MakeIndex;
            scriptObject.m_nScriptDropItemSlot = -1;
            try
            {
                scriptObject.m_nScriptDropItemTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLableIfExists(scriptRoot, label, false);
            }
            finally
            {
                scriptObject.m_nScriptDropItemTriggerDepth = Math.Max(0, scriptObject.m_nScriptDropItemTriggerDepth - 1);
                scriptObject.m_boDropItemScriptContext = oldDropItemScriptContext;
                scriptObject.m_boScriptStopDropItem = oldScriptStopDropItem;
                scriptObject.m_sScriptDropItemName = oldScriptDropItemName;
                scriptObject.m_nScriptDropItemMakeIndex = oldScriptDropItemMakeIndex;
                scriptObject.m_nScriptDropItemSlot = oldScriptDropItemSlot;
            }
        }

        private static void TriggerUseItemDropFunctionNpc(
            MapItem mapItem,
            TUserItem userItem,
            GoodItem stdItem,
            TBaseObject owner,
            TBaseObject dropper)
        {
            if (M2Share.g_FunctionNPC == null
                || userItem == null
                || dropper is not TPlayObject dropperPlayObject
                || !TryFindUseItemSlot(dropperPlayObject, userItem, out var slot))
            {
                return;
            }

            var scriptRoot = dropperPlayObject;
            var label = "@HumDropItem";
            if (dropperPlayObject.m_Master is TPlayObject heroOwner
                && LimitedHeroSnapshots.TryGetAttachedPlayerHero(heroOwner, dropperPlayObject, out _))
            {
                scriptRoot = heroOwner;
                label = "@HeroDropItem";
            }

            var itemName = mapItem?.Name ?? ItmUnit.GetItemName(userItem);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = stdItem?.Name ?? M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
            }

            var oldDropItemScriptContext = dropperPlayObject.m_boDropItemScriptContext;
            var oldScriptStopDropItem = dropperPlayObject.m_boScriptStopDropItem;
            var oldScriptDropItemName = dropperPlayObject.m_sScriptDropItemName;
            var oldScriptDropItemMakeIndex = dropperPlayObject.m_nScriptDropItemMakeIndex;
            var oldScriptDropItemSlot = dropperPlayObject.m_nScriptDropItemSlot;
            dropperPlayObject.m_boDropItemScriptContext = true;
            dropperPlayObject.m_boScriptStopDropItem = false;
            dropperPlayObject.m_sScriptDropItemName = itemName;
            dropperPlayObject.m_nScriptDropItemMakeIndex = userItem.MakeIndex;
            dropperPlayObject.m_nScriptDropItemSlot = slot;
            try
            {
                M2Share.g_FunctionNPC.GotoLable(scriptRoot, label, false);
            }
            finally
            {
                dropperPlayObject.m_boDropItemScriptContext = oldDropItemScriptContext;
                dropperPlayObject.m_boScriptStopDropItem = oldScriptStopDropItem;
                dropperPlayObject.m_sScriptDropItemName = oldScriptDropItemName;
                dropperPlayObject.m_nScriptDropItemMakeIndex = oldScriptDropItemMakeIndex;
                dropperPlayObject.m_nScriptDropItemSlot = oldScriptDropItemSlot;
            }
        }

        private static bool TryFindUseItemSlot(TPlayObject playObject, TUserItem userItem, out int slot)
        {
            slot = -1;
            if (playObject?.m_UseItems == null || userItem == null)
            {
                return false;
            }

            for (var i = playObject.m_UseItems.GetLowerBound(0); i <= playObject.m_UseItems.GetUpperBound(0); i++)
            {
                var useItem = playObject.m_UseItems[i];
                if (ReferenceEquals(useItem, userItem)
                    || useItem != null
                    && userItem.MakeIndex > 0
                    && useItem.MakeIndex == userItem.MakeIndex)
                {
                    slot = i;
                    return true;
                }
            }

            return false;
        }

        public void GoldChanged()
        {
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                SendUpdateMsg(this, Grobal2.RM_GOLDCHANGED, 0, 0, 0, 0, "");
                if (this is TPlayObject playObject)
                {
                    GoldChangeScriptService.NotifyChanged(playObject);
                }
            }
        }

        public void GameGoldChanged()
        {
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                SendUpdateMsg(this, Grobal2.RM_GAMEGOLDCHANGED, 0, 0, 0, 0, "");
                if (this is TPlayObject playObject)
                {
                    GoldChangeScriptService.NotifyChanged(playObject);
                }
            }
        }

        public void RecalcLevelAbilitys()
        {
            int n;
            double nLevel = m_Abil.Level;
            switch (m_btJob)
            {
                case M2Share.jTaos:
                    m_Abil.MaxHP = (ushort)HUtil32._MIN(short.MaxValue, 14 + HUtil32.Round((nLevel / M2Share.g_Config.nLevelValueOfTaosHP + M2Share.g_Config.nLevelValueOfTaosHPRate) * nLevel));
                    m_Abil.MaxMP = (ushort)HUtil32._MIN(short.MaxValue, 13 + HUtil32.Round(nLevel / M2Share.g_Config.nLevelValueOfTaosMP * 2.2 * nLevel));
                    m_Abil.MaxWeight = (ushort)(50 + HUtil32.Round(nLevel / 4 * nLevel));
                    m_Abil.MaxWearWeight = (ushort)(15 + HUtil32.Round(nLevel / 50 * nLevel));
                    m_Abil.MaxHandWeight = (ushort)(12 + HUtil32.Round(nLevel / 42 * nLevel));
                    n = (int)(nLevel / 7);
                    m_Abil.DC = HUtil32.MakeLong(HUtil32._MAX(n - 1, 0), HUtil32._MAX(1, n));
                    m_Abil.MC = 0;
                    m_Abil.SC = HUtil32.MakeLong(HUtil32._MAX(n - 1, 0), HUtil32._MAX(1, n));
                    m_Abil.AC = 0;
                    n = HUtil32.Round(nLevel / 6);
                    m_Abil.MAC = HUtil32.MakeLong(n / 2, n + 1);
                    break;
                case M2Share.jWizard:
                    m_Abil.MaxHP = (ushort)HUtil32._MIN(short.MaxValue, 14 + HUtil32.Round((nLevel / M2Share.g_Config.nLevelValueOfWizardHP + M2Share.g_Config.nLevelValueOfWizardHPRate) * nLevel));
                    m_Abil.MaxMP = (ushort)HUtil32._MIN(short.MaxValue, 13 + HUtil32.Round((nLevel / 5 + 2) * 2.2 * nLevel));
                    m_Abil.MaxWeight = (ushort)(50 + HUtil32.Round(nLevel / 5 * nLevel));
                    m_Abil.MaxWearWeight = (ushort)HUtil32._MIN(short.MaxValue, 15 + HUtil32.Round(nLevel / 100 * nLevel));
                    m_Abil.MaxHandWeight = (ushort)(12 + HUtil32.Round(nLevel / 90 * nLevel));
                    n = (int)(nLevel / 7);
                    m_Abil.DC = HUtil32.MakeLong(HUtil32._MAX(n - 1, 0), HUtil32._MAX(1, n));
                    m_Abil.MC = HUtil32.MakeLong(HUtil32._MAX(n - 1, 0), HUtil32._MAX(1, n));
                    m_Abil.SC = 0;
                    m_Abil.AC = 0;
                    m_Abil.MAC = 0;
                    break;
                case M2Share.jWarr:
                    m_Abil.MaxHP = (ushort)HUtil32._MIN(short.MaxValue, 14 + HUtil32.Round((nLevel / M2Share.g_Config.nLevelValueOfWarrHP + M2Share.g_Config.nLevelValueOfWarrHPRate + nLevel / 20) * nLevel));
                    m_Abil.MaxMP = (ushort)HUtil32._MIN(short.MaxValue, 11 + HUtil32.Round(nLevel * 3.5));
                    m_Abil.MaxWeight = (ushort)(50 + HUtil32.Round(nLevel / 3 * nLevel));
                    m_Abil.MaxWearWeight = (ushort)(15 + HUtil32.Round(nLevel / 20 * nLevel));
                    m_Abil.MaxHandWeight = (ushort)(12 + HUtil32.Round(nLevel / 13 * nLevel));
                    m_Abil.DC = HUtil32.MakeLong(HUtil32._MAX((int)(nLevel / 5) - 1, 1), HUtil32._MAX(1, (int)(nLevel / 5)));
                    m_Abil.SC = 0;
                    m_Abil.MC = 0;
                    m_Abil.AC = HUtil32.MakeLong(0, nLevel / 7);
                    m_Abil.MAC = 0;
                    break;
            }
            if (m_Abil.HP > m_Abil.MaxHP)
            {
                m_Abil.HP = m_Abil.MaxHP;
            }
            if (m_Abil.MP > m_Abil.MaxMP)
            {
                m_Abil.MP = m_Abil.MaxMP;
            }
        }

        public void HasLevelUp(int nLevel)
        {
            m_Abil.MaxExp = GetLevelExp(m_Abil.Level);
            RecalcLevelAbilitys();
            RecalcAbilitys();
            SendMsg(this, Grobal2.RM_LEVELUP, 0, m_Abil.Exp, 0, 0, "");
#if FOR_ABIL_POINT
            // 4/16老 何磐 利侩
            if (prevlevel + 1 == Abil.Level)
            {
                BonusPoint = BonusPoint + GetBonusPoint(Job, Abil.Level);
                SendMsg(this, grobal2.RM_ADJUST_BONUS, 0, 0, 0, 0, "");
            }
            else
            {
                if (prevlevel != Abil.Level)
                {
                    // 焊呈胶 器牢飘甫 贸澜何磐 促矫 拌魂茄促.
                    BonusPoint = GetLevelBonusSum(Job, Abil.Level);
                    FillChar(BonusAbil, sizeof(TNakedAbility), '\0');
                    FillChar(CurBonusAbil, sizeof(TNakedAbility), '\0');
                    RecalcLevelAbilitys();
                    SendMsg(this, grobal2.RM_ADJUST_BONUS, 0, 0, 0, 0, "");
                }
            }
#endif
            var playObject = this as TPlayObject;
            if (playObject != null && M2Share.g_FunctionNPC != null)
            {
                var levelUpHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerLevelUp(playObject, nLevel, m_Abil.Level) ?? GameSvr.Scripting.ScriptHookResult.Continue;
                var hasLevelUpHook = M2Share.CSharpScriptManager?.HasRegisteredKey(GameSvr.Scripting.ScriptHookKeys.OnPlayerLevelUp) == true;
                if (levelUpHookResult == GameSvr.Scripting.ScriptHookResult.Continue)
                {
                    if (!hasLevelUpHook || GameSvr.Scripting.ScriptModePolicy.CanRunTxtScript(GameSvr.Scripting.ScriptHookKeys.OnPlayerLevelUp))
                    {
                        playObject.TriggerLevelUpFunctionNpc(nLevel);
                    }
                    else
                    {
                        M2Share.MainOutMessage("[CSharpScripts] 玩家升级 Hook 未处理且禁止 txt 回落 player=" + playObject.m_sCharName);
                    }
                }
            }
        }

        protected virtual void GetScriptMoveIgnore(out bool ignoreHuman, out bool ignoreMonster)
        {
            ignoreHuman = false;
            ignoreMonster = false;
        }

        protected bool CanWalkExForMove(int nX, int nY, bool boFlag)
        {
            GetScriptMoveIgnore(out var ignoreHuman, out var ignoreMonster);
            return m_PEnvir.CanWalkEx(nX, nY, boFlag, ignoreHuman, ignoreMonster);
        }

        protected int MoveToMovingObjectForMove(int nCX, int nCY, TBaseObject cert, int nX, int nY, bool boFlag)
        {
            GetScriptMoveIgnore(out var ignoreHuman, out var ignoreMonster);
            return m_PEnvir.MoveToMovingObject(nCX, nCY, cert, nX, nY, boFlag, ignoreHuman, ignoreMonster);
        }

        public bool WalkTo(byte btDir, bool boFlag)
        {
            short nOX = 0;
            short nOY = 0;
            short nNX = 0;
            short nNY = 0;
            short n20 = 0;
            short n24 = 0;
            bool bo29;
            const string sExceptionMsg = "[Exception] TBaseObject::WalkTo";
            bool result = false;
            if (m_boHolySeize)
            {
                return result;
            }
            try
            {
                nOX = m_nCurrX;
                nOY = m_nCurrY;
                m_btDirection = btDir;
                nNX = 0;
                nNY = 0;
                switch (btDir)
                {
                    case Grobal2.DR_UP:
                        nNX = m_nCurrX;
                        nNY = (short)(m_nCurrY - 1);
                        break;
                    case Grobal2.DR_UPRIGHT:
                        nNX = (short)(m_nCurrX + 1);
                        nNY = (short)(m_nCurrY - 1);
                        break;
                    case Grobal2.DR_RIGHT:
                        nNX = (short)(m_nCurrX + 1);
                        nNY = m_nCurrY;
                        break;
                    case Grobal2.DR_DOWNRIGHT:
                        nNX = (short)(m_nCurrX + 1);
                        nNY = (short)(m_nCurrY + 1);
                        break;
                    case Grobal2.DR_DOWN:
                        nNX = m_nCurrX;
                        nNY = (short)(m_nCurrY + 1);
                        break;
                    case Grobal2.DR_DOWNLEFT:
                        nNX = (short)(m_nCurrX - 1);
                        nNY = (short)(m_nCurrY + 1);
                        break;
                    case Grobal2.DR_LEFT:
                        nNX = (short)(m_nCurrX - 1);
                        nNY = m_nCurrY;
                        break;
                    case Grobal2.DR_UPLEFT:
                        nNX = (short)(m_nCurrX - 1);
                        nNY = (short)(m_nCurrY - 1);
                        break;
                }
                if (nNX >= 0 && m_PEnvir.wWidth - 1 >= nNX && nNY >= 0 && m_PEnvir.wHeight - 1 >= nNY)
                {
                    bo29 = true;
                    if (bo2BA && !m_PEnvir.CanSafeWalk(nNX, nNY))
                    {
                        bo29 = false;
                    }
                    if (m_Master != null)
                    {
                        m_Master.m_PEnvir.GetNextPosition(m_Master.m_nCurrX, m_Master.m_nCurrY, m_Master.m_btDirection, 1, ref n20, ref n24);
                        if (nNX == n20 && nNY == n24)
                        {
                            bo29 = false;
                        }
                    }
                    if (bo29)
                    {
                        if (MoveToMovingObjectForMove(m_nCurrX, m_nCurrY, this, nNX, nNY, boFlag) > 0)
                        {
                            m_nCurrX = nNX;
                            m_nCurrY = nNY;
                        }
                    }
                }
                if (m_nCurrX != nOX || m_nCurrY != nOY)
                {
                    if (Walk(Grobal2.RM_WALK))
                    {
                        if (m_boTransparent && m_boHideMode)
                        {
                            SetStatusTime(Grobal2.STATE_TRANSPARENT, 1, false);
                        }
                        result = true;
                    }
                    else
                    {
                        m_PEnvir.DeleteFromMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
                        m_nCurrX = nOX;
                        m_nCurrY = nOY;
                        m_PEnvir.AddToMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
                    }
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
            return result;
        }

        public bool IsGroupMember(TBaseObject target)
        {
            bool result = false;
            if (m_GroupOwner == null)
            {
                return result;
            }
            for (int i = 0; i < m_GroupOwner.m_GroupMembers.Count; i++)
            {
                if (m_GroupOwner.m_GroupMembers[i] == target)
                {
                    result = true;
                    break;
                }
            }
            return result;
        }

        public int PKLevel()
        {
            return m_nPkPoint / 100;
        }

        public void HealthSpellChanged()
        {
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                SendUpdateMsg(this, Grobal2.RM_HEALTHSPELLCHANGED, 0, 0, 0, 0, "");
            }
            if (m_boShowHP)
            {
                SendRefMsg(Grobal2.RM_HEALTHSPELLCHANGED, 0, 0, 0, 0, "");
            }
        }

        public int CalcGetExp(int nLevel, int nExp)
        {
            int result;
            if (M2Share.g_Config.boHighLevelKillMonFixExp
                || (this is TPlayObject playObject && playObject.IsScriptHighLevelKillMonFixExpActive())
                || (m_Abil.Level < (nLevel + 10)))
            {
                result = nExp;
            }
            else
            {
                result = nExp - HUtil32.Round(nExp / 15 * (m_Abil.Level - (nLevel + 10)));
            }
            if (result <= 0)
            {
                result = 1;
            }
            return result;
        }

        public void RefNameColor()
        {
            SendRefMsg(Grobal2.RM_CHANGENAMECOLOR, 0, 0, 0, 0, "");
        }

        public void SetTemporaryHearMsgColor(byte fColor, int minutes)
        {
            if (minutes <= 0)
            {
                m_boTemporaryHearMsgColorEnabled = false;
                m_dwTemporaryHearMsgColorTick = 0;
                m_nTemporaryHearMsgColorDuration = 0;
                return;
            }

            m_btTemporaryHearMsgFColor = fColor;
            m_dwTemporaryHearMsgColorTick = HUtil32.GetTickCount();
            m_nTemporaryHearMsgColorDuration = minutes * 60 * 1000;
            m_boTemporaryHearMsgColorEnabled = true;
        }

        public byte GetHearMsgFColor()
        {
            if (m_boTemporaryHearMsgColorEnabled)
            {
                if (HUtil32.GetTickCount() - m_dwTemporaryHearMsgColorTick <= m_nTemporaryHearMsgColorDuration)
                {
                    return m_btTemporaryHearMsgFColor;
                }

                m_boTemporaryHearMsgColorEnabled = false;
                m_dwTemporaryHearMsgColorTick = 0;
                m_nTemporaryHearMsgColorDuration = 0;
            }

            return M2Share.g_Config.btHearMsgFColor;
        }

        public byte GetHearMsgBColor()
        {
            return M2Share.g_Config.btHearMsgBColor;
        }

        private int GainSlaveUpKillCount()
        {
            int tCount;
            if (m_btSlaveExpLevel < Grobal2.SLAVEMAXLEVEL - 2)
            {
                tCount = M2Share.g_Config.MonUpLvNeedKillCount[m_btSlaveExpLevel];
            }
            else
            {
                tCount = 0;
            }
            return (m_Abil.Level * M2Share.g_Config.nMonUpLvRate) - m_Abil.Level + M2Share.g_Config.nMonUpLvNeedKillBase + tCount;
        }

        private void GainSlaveExp(int nLevel)
        {
            if (m_boNoSlaveLevelUp)
            {
                return;
            }

            m_nKillMonCount += nLevel;
            if (GainSlaveUpKillCount() < m_nKillMonCount)
            {
                m_nKillMonCount -= GainSlaveUpKillCount();
                if (m_btSlaveExpLevel < (m_btSlaveMakeLevel * 2 + 1))
                {
                    m_btSlaveExpLevel++;
                    RecalcAbilitys();
                    RefNameColor();
                }
            }
        }

        protected bool DropGoldDown(int nGold, bool boFalg, TBaseObject GoldOfCreat, TBaseObject DropGoldCreat)
        {
            bool result = false;
            int nX = 0;
            int nY = 0;
            string s20;
            int DropWide = HUtil32._MIN(M2Share.g_Config.nDropItemRage, 7);
            nGold = ApplyGoldDropRate(nGold, boFalg, GoldOfCreat, DropGoldCreat);
            if (nGold <= 0)
            {
                return false;
            }
            MapItem MapItem = new MapItem
            {
                Name = Grobal2.sSTRING_GOLDNAME,
                Count = nGold,
                Looks = M2Share.GetGoldShape(nGold),
                OfBaseObject = GoldOfCreat,
                CanPickUpTick = HUtil32.GetTickCount(),
                DropBaseObject = DropGoldCreat,
                IsDeathDrop = boFalg
            };
            GetDropPosition(m_nCurrX, m_nCurrY, 3, ref nX, ref nY);
            MapItem MapItemA = (MapItem)m_PEnvir.AddToMap(nX, nY, CellType.OS_ITEMOBJECT, MapItem);
            if (MapItemA != null)
            {
                if (MapItemA != MapItem)
                {
                    MapItem = null;
                    MapItem = MapItemA;
                }

                SendRefMsg(Grobal2.RM_ITEMSHOW, MapItem.Looks, MapItem.Id, nX, nY, MapItem.Name);
                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                {
                    if (boFalg)
                    {
                        s20 = "15";
                    }
                    else
                    {
                        s20 = "7";
                    }
                    if (M2Share.g_boGameLogGold)
                    {
                        M2Share.AddGameDataLog(s20 + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + Grobal2.sSTRING_GOLDNAME + "\t" + nGold + "\t" +
                                               HUtil32.BoolToIntStr(m_btRaceServer == Grobal2.RC_PLAYOBJECT) + "\t" + '0');
                    }
                }
                result = true;
            }
            else
            {
                MapItem = null;
            }
            return result;
        }

        public int GetGuildRelation(TBaseObject cert1, TBaseObject cert2)
        {
            int result = 0;
            m_boGuildWarArea = false;
            if ((cert1.m_MyGuild == null) || (cert2.m_MyGuild == null))
            {
                return result;
            }
            if (cert1.InSafeArea() || cert2.InSafeArea())
            {
                return result;
            }
            if (cert1.m_MyGuild.GetRelationsSnapshot().Wars.Count <= 0)
            {
                return result;
            }
            m_boGuildWarArea = true;
            if (cert1.m_MyGuild.IsWarGuild(cert2.m_MyGuild) && cert2.m_MyGuild.IsWarGuild(cert1.m_MyGuild))
            {
                result = 2;
            }
            if (cert1.m_MyGuild == cert2.m_MyGuild)
            {
                result = 1;
            }
            if (cert1.m_MyGuild.IsAllyGuild(cert2.m_MyGuild) && cert2.m_MyGuild.IsAllyGuild(cert1.m_MyGuild))
            {
                result = 3;
            }
            return result;
        }

        protected void IncPkPoint(int nPoint)
        {
            var nOldPKLevel = PKLevel();
            m_nPkPoint += nPoint;
            if (PKLevel() != nOldPKLevel)
            {
                if (PKLevel() <= 2)
                {
                    RefNameColor();
                }
            }
        }

        private void DecPKPoint(int nPoint)
        {
            int nC = PKLevel();
            m_nPkPoint -= nPoint;
            if (m_nPkPoint < 0)
            {
                m_nPkPoint = 0;
            }
            if ((PKLevel() != nC) && (nC > 0) && (nC <= 2))
            {
                RefNameColor();
            }
        }

        protected void AddBodyLuck(double dLuck)
        {
            if ((dLuck > 0) && (m_dBodyLuck < 5 * M2Share.BODYLUCKUNIT))
            {
                m_dBodyLuck = m_dBodyLuck + dLuck;
            }
            if ((dLuck < 0) && (m_dBodyLuck > -(5 * M2Share.BODYLUCKUNIT)))
            {
                m_dBodyLuck = m_dBodyLuck + dLuck;
            }
            int n = Convert.ToInt32(m_dBodyLuck / M2Share.BODYLUCKUNIT);
            if (n > 5)
            {
                n = 5;
            }
            if (n < -10)
            {
                n = -10;
            }
            m_nBodyLuckLevel = n;
        }

        protected void MakeWeaponUnlock()
        {
            if (m_UseItems[Grobal2.U_WEAPON] == null)
            {
                return;
            }
            if (m_UseItems[Grobal2.U_WEAPON].wIndex <= 0)
            {
                return;
            }
            if (m_UseItems[Grobal2.U_WEAPON].btValue[3] > 0)
            {
                m_UseItems[Grobal2.U_WEAPON].btValue[3] -= 1;
                SysMsg(M2Share.g_sTheWeaponIsCursed, MsgColor.Red, MsgType.Hint);
            }
            else
            {
                if (m_UseItems[Grobal2.U_WEAPON].btValue[4] < 10)
                {
                    if (this is TPlayObject playObject
                        && playObject.TryCancelWeaponCurseByFunctionNpc(m_UseItems[Grobal2.U_WEAPON], Grobal2.U_WEAPON))
                    {
                        return;
                    }

                    m_UseItems[Grobal2.U_WEAPON].btValue[4]++;
                    SysMsg(M2Share.g_sTheWeaponIsCursed, MsgColor.Red, MsgType.Hint);
                }
            }
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                RecalcAbilitys();
                SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
                SendMsg(this, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, "");
            }
        }

        public ushort GetAttackPower(int nBasePower, int nPower)
        {
            int result;
            TPlayObject PlayObject;
            if (nPower < 0)
            {
                nPower = 0;
            }
            if (m_nLuck > 0)
            {
                if (M2Share.RandomNumber.Random(10 - HUtil32._MIN(9, m_nLuck)) == 0)
                {
                    result = nBasePower + nPower;
                }
                else
                {
                    result = nBasePower + M2Share.RandomNumber.Random(nPower + 1);
                }
            }
            else
            {
                result = nBasePower + M2Share.RandomNumber.Random(nPower + 1);
                if (m_nLuck < 0)
                {
                    if (M2Share.RandomNumber.Random(10 - HUtil32._MAX(0, -m_nLuck)) == 0)
                    {
                        result = nBasePower;
                    }
                }
            }
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                PlayObject = this as TPlayObject;
                if (PlayObject.m_boPowerItem)
                {
                    result = HUtil32.Round(m_rPowerItem * result);
                }
            }
            if (m_boAutoChangeColor)
            {
                result = result * m_nAutoChangeIdx + 1;
            }
            if (m_boFixColor)
            {
                result = result * m_nFixColorIdx + 1;
            }
            return (ushort)result;
        }

        private static int ApplyOutgoingScriptPowerRate(TBaseObject attacker, TBaseObject target, int damage)
        {
            if (damage <= 0 || attacker is not TPlayObject playObject)
            {
                return damage;
            }

            var rate = IsScriptPowerRateHumanTarget(target)
                ? playObject.m_nPowerRate
                : playObject.m_nAttackMonPowerRate;
            if (rate == 100)
            {
                return damage;
            }

            return HUtil32.Round(damage * (rate / 100.0));
        }

        private static int GetCurrentScriptSkillPowerMagicId(TBaseObject attacker)
        {
            return attacker is TPlayObject playObject
                ? playObject.GetCurrentScriptSkillPowerMagicId()
                : 0;
        }

        private static int ApplyOutgoingScriptSkillPowerDamage(TBaseObject attacker, TBaseObject target, int damage)
        {
            if (damage <= 0 || attacker is not TPlayObject playObject)
            {
                return damage;
            }

            return playObject.ApplyScriptSkillPowerDamage(GetCurrentScriptSkillPowerMagicId(attacker), target, damage);
        }

        private static int ApplyOutgoingScriptSkillPowerDefense(TBaseObject attacker, int defense)
        {
            if (defense <= 0 || attacker is not TPlayObject playObject)
            {
                return defense;
            }

            return playObject.ApplyScriptSkillPowerDefense(GetCurrentScriptSkillPowerMagicId(attacker), defense);
        }

        private static int ApplyScriptNextDamageRate(TBaseObject attacker, int damage)
        {
            if (damage <= 0 || attacker == null || !attacker.m_boScriptNextDamageRateActive)
            {
                return damage;
            }

            var rate = Math.Max(0, attacker.m_nScriptNextDamageRate);
            attacker.m_boScriptNextDamageRateActive = false;
            attacker.m_nScriptNextDamageRate = 100;
            var scaledDamage = damage * (rate / 100.0);
            if (scaledDamage >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return Math.Max(0, HUtil32.Round(scaledDamage));
        }

        private static int ApplyScriptIgnoreTargetDefense(TBaseObject attacker, int defense)
        {
            if (attacker == null || attacker.m_nScriptIgnoreTargetDefenseValue <= 0)
            {
                return defense;
            }

            if (attacker.m_dwScriptIgnoreTargetDefenseExpireTick > 0
                && HUtil32.GetTickCount() > attacker.m_dwScriptIgnoreTargetDefenseExpireTick)
            {
                attacker.m_nScriptIgnoreTargetDefenseType = 0;
                attacker.m_nScriptIgnoreTargetDefenseValue = 0;
                attacker.m_dwScriptIgnoreTargetDefenseExpireTick = 0;
                return defense;
            }

            if (defense <= 0)
            {
                return defense;
            }

            var ignoredDefense = attacker.m_nScriptIgnoreTargetDefenseType == 0
                ? HUtil32.Round(defense * (attacker.m_nScriptIgnoreTargetDefenseValue / 100.0))
                : attacker.m_nScriptIgnoreTargetDefenseValue;
            return Math.Max(0, defense - Math.Max(0, ignoredDefense));
        }

        private static bool IsScriptPowerRateHumanTarget(TBaseObject target)
        {
            if (target == null)
            {
                return true;
            }

            return target.m_btRaceServer == Grobal2.RC_PLAYOBJECT
                || target.m_Master?.m_btRaceServer == Grobal2.RC_PLAYOBJECT;
        }

        public int GetActiveChangeModeExMagicShieldRate(int nowTick = int.MinValue)
        {
            return GetActiveChangeModeExRate(m_dwChangeModeExMagicShieldTick, m_nChangeModeExMagicShieldRate, nowTick);
        }

        public bool HasActiveChangeModeExTeleport(int nowTick = int.MinValue)
        {
            if (m_dwChangeModeExTeleportTick <= 0)
            {
                return false;
            }

            if (nowTick == int.MinValue)
            {
                nowTick = HUtil32.GetTickCount();
            }

            return nowTick <= m_dwChangeModeExTeleportTick;
        }

        public bool BlocksParalysisByProtection()
        {
            if (m_boUnParalysis)
            {
                return true;
            }

            return RollActiveChangeModeExRate(m_dwChangeModeExUnParalysisTick, m_nChangeModeExUnParalysisRate);
        }

        public bool BlocksRevivalByProtectionBreak()
        {
            if (m_boUnRevival)
            {
                return true;
            }

            return RollActiveChangeModeExRate(m_dwChangeModeExUnRevivalTick, m_nChangeModeExUnRevivalRate);
        }

        private static int GetActiveChangeModeExRate(int expireTick, int rate, int nowTick)
        {
            if (expireTick <= 0 || rate <= 0)
            {
                return 0;
            }

            if (nowTick == int.MinValue)
            {
                nowTick = HUtil32.GetTickCount();
            }

            return nowTick <= expireTick ? Math.Clamp(rate, 1, 100) : 0;
        }

        private static bool RollActiveChangeModeExRate(int expireTick, int rate)
        {
            var activeRate = GetActiveChangeModeExRate(expireTick, rate, int.MinValue);
            if (activeRate <= 0)
            {
                return false;
            }

            return activeRate >= 100 || M2Share.RandomNumber.Random(100) < activeRate;
        }

        /// <summary>
        /// 减少生命值
        /// </summary>
        /// <param name="nDamage"></param>
        private void DamageHealth(int nDamage)
        {
            if (((m_LastHiter == null) || !m_LastHiter.m_boUnMagicShield) && (nDamage > 0) && (m_WAbil.MP > 0))
            {
                var scriptShieldRate = GetActiveChangeModeExMagicShieldRate();
                if (scriptShieldRate > 0)
                {
                    var absorbDamage = HUtil32.Round(nDamage * (scriptShieldRate / 100.0));
                    if (absorbDamage > 0)
                    {
                        var realAbsorb = Math.Min(absorbDamage, m_WAbil.MP);
                        m_WAbil.MP = (ushort)(m_WAbil.MP - realAbsorb);
                        nDamage = Math.Max(0, nDamage - realAbsorb);
                        HealthSpellChanged();
                    }
                }
                else if (m_boMagicShield)
                {
                    var nSpdam = HUtil32.Round(nDamage * 1.5);
                    if (m_WAbil.MP >= nSpdam)
                    {
                        m_WAbil.MP = (ushort)(m_WAbil.MP - nSpdam);
                        nSpdam = 0;
                    }
                    else
                    {
                        nSpdam = nSpdam - m_WAbil.MP;
                        m_WAbil.MP = 0;
                    }
                    nDamage = HUtil32.Round(nSpdam / 1.5);
                    HealthSpellChanged();
                }
            }
            if (nDamage > 0)
            {
                if (TryApplyScriptProtectHp(nDamage))
                {
                    return;
                }

                if ((m_WAbil.HP - nDamage) > 0)
                {
                    m_WAbil.HP = (ushort)(m_WAbil.HP - nDamage);
                }
                else
                {
                    m_WAbil.HP = 0;
                }
            }
            else
            {
                if ((m_WAbil.HP - nDamage) < m_WAbil.MaxHP)
                {
                    m_WAbil.HP = (ushort)(m_WAbil.HP - nDamage);
                }
                else
                {
                    m_WAbil.HP = m_WAbil.MaxHP;
                }
            }
        }

        public byte GetBackDir(int nDir)
        {
            byte result = 0;
            switch (nDir)
            {
                case Grobal2.DR_UP:
                    result = Grobal2.DR_DOWN;
                    break;
                case Grobal2.DR_DOWN:
                    result = Grobal2.DR_UP;
                    break;
                case Grobal2.DR_LEFT:
                    result = Grobal2.DR_RIGHT;
                    break;
                case Grobal2.DR_RIGHT:
                    result = Grobal2.DR_LEFT;
                    break;
                case Grobal2.DR_UPLEFT:
                    result = Grobal2.DR_DOWNRIGHT;
                    break;
                case Grobal2.DR_UPRIGHT:
                    result = Grobal2.DR_DOWNLEFT;
                    break;
                case Grobal2.DR_DOWNLEFT:
                    result = Grobal2.DR_UPRIGHT;
                    break;
                case Grobal2.DR_DOWNRIGHT:
                    result = Grobal2.DR_UPLEFT;
                    break;
            }
            return result;
        }

        public int CharPushed(byte nDir, int nPushCount)
        {
            short nx = 0;
            short ny = 0;
            int result = 0;
            byte olddir = m_btDirection;
            int oldx = m_nCurrX;
            int oldy = m_nCurrY;
            m_btDirection = nDir;
            byte nBackDir = GetBackDir(nDir);
            for (var i = 0; i < nPushCount; i++)
            {
                GetFrontPosition(ref nx, ref ny);
                if (m_PEnvir.CanWalk(nx, ny, false))
                {
                    if (m_PEnvir.MoveToMovingObject(m_nCurrX, m_nCurrY, this, nx, ny, false) > 0)
                    {
                        m_nCurrX = nx;
                        m_nCurrY = ny;
                        SendRefMsg(Grobal2.RM_PUSH, nBackDir, m_nCurrX, m_nCurrY, 0, "");
                        result++;
                        if (m_btRaceServer >= Grobal2.RC_ANIMAL)
                        {
                            m_dwWalkTick = m_dwWalkTick + 800;
                        }
                    }
                    else
                    {
                        break;
                    }
                }
                else
                {
                    break;
                }
            }
            m_btDirection = nBackDir;
            if (result == 0)
            {
                m_btDirection = olddir;
            }
            return result;
        }

        public int MagPassThroughMagic(short sx, short sy, short tx, short ty, int ndir, int magpwr, bool undeadattack)
        {
            TBaseObject BaseObject;
            int tcount = 0;
            for (int i = 0; i <= 12; i++)
            {
                BaseObject = m_PEnvir.GetMovingObject(sx, sy, true) as TBaseObject;
                if (BaseObject != null)
                {
                    if (IsProperTarget(BaseObject))
                    {
                        if (M2Share.RandomNumber.Random(10) >= BaseObject.m_nAntiMagic)
                        {
                            if (undeadattack)
                            {
                                magpwr = HUtil32.Round(magpwr * 1.5);
                            }
                            BaseObject.SendDelayMsg(this, Grobal2.RM_MAGSTRUCK, 0, magpwr, 0, 0, "", 600);
                            tcount++;
                        }
                    }
                }
                if (!((Math.Abs(sx - tx) <= 0) && (Math.Abs(sy - ty) <= 0)))
                {
                    ndir = M2Share.GetNextDirection(sx, sy, tx, ty);
                    if (!m_PEnvir.GetNextPosition(sx, sy, ndir, 1, ref sx, ref sy))
                    {
                        break;
                    }
                }
                else
                {
                    break;
                }
            }
            return tcount;
        }

        private void BreakOpenHealth()
        {
            if (m_boShowHP)
            {
                m_boShowHP = false;
                m_nCharStatusEx = m_nCharStatusEx ^ Grobal2.STATE_OPENHEATH;
                m_nCharStatus = GetCharStatus();
                SendRefMsg(Grobal2.RM_CLOSEHEALTH, 0, 0, 0, 0, "");
            }
        }

        private void MakeOpenHealth()
        {
            m_boShowHP = true;
            m_nCharStatusEx = m_nCharStatusEx | Grobal2.STATE_OPENHEATH;
            m_nCharStatus = GetCharStatus();
            SendRefMsg(Grobal2.RM_OPENHEALTH, 0, m_WAbil.HP, m_WAbil.MaxHP, 0, "");
        }

        protected void IncHealthSpell(int nHP, int nMP)
        {
            if ((nHP < 0) || (nMP < 0))
            {
                return;
            }
            if ((m_WAbil.HP + nHP) >= m_WAbil.MaxHP)
            {
                m_WAbil.HP = m_WAbil.MaxHP;
            }
            else
            {
                m_WAbil.HP += (ushort)nHP;
            }
            if ((m_WAbil.MP + nMP) >= m_WAbil.MaxMP)
            {
                m_WAbil.MP = m_WAbil.MaxMP;
            }
            else
            {
                m_WAbil.MP += (ushort)nMP;
            }
            HealthSpellChanged();
        }

        private void ItemDamageRevivalRing()
        {
            GoodItem pSItem;
            ushort nDura;
            ushort tDura;
            TPlayObject PlayObject;
            for (int i = m_UseItems.GetLowerBound(0); i <= m_UseItems.GetUpperBound(0); i++)
            {
                if (m_UseItems[i] != null && m_UseItems[i].wIndex > 0)
                {
                    pSItem = M2Share.UserEngine.GetStdItem(m_UseItems[i].wIndex);
                    if (pSItem != null)
                    {
                        if (HotPathValueSets.IsSpecialWeaponVisual(pSItem.Shape) || (((i == Grobal2.U_WEAPON) || (i == Grobal2.U_RIGHTHAND)) && HotPathValueSets.IsSpecialWeaponVisual(pSItem.AniCount)))
                        {
                            nDura = m_UseItems[i].Dura;
                            tDura = (ushort)HUtil32.Round(nDura / 1000.0);// 1.03
                            nDura -= 1000;
                            if (nDura <= 0)
                            {
                                nDura = 0;
                                m_UseItems[i].Dura = nDura;
                                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                {
                                    PlayObject = this as TPlayObject;
                                    TriggerItemDamageFunctionNpc(m_UseItems[i], i);
                                    PlayObject.SendDelItems(m_UseItems[i]);
                                }
                                m_UseItems[i].wIndex = 0;
                                RecalcAbilitys();
                            }
                            else
                            {
                                m_UseItems[i].Dura = nDura;
                            }
                            if (tDura != HUtil32.Round(nDura / 1000.0)) // 1.03
                            {
                                SendMsg(this, Grobal2.RM_DURACHANGE, i, nDura, m_UseItems[i].DuraMax, 0, "");
                            }
                        }
                    }
                }
            }
        }

        public bool GetFrontPosition(ref short nX, ref short nY)
        {
            bool result;
            Envirnoment Envir = m_PEnvir;
            nX = m_nCurrX;
            nY = m_nCurrY;
            switch (m_btDirection)
            {
                case Grobal2.DR_UP:
                    if (nY > 0)
                    {
                        nY -= 1;
                    }
                    break;
                case Grobal2.DR_UPRIGHT:
                    if ((nX < (Envir.wWidth - 1)) && (nY > 0))
                    {
                        nX++;
                        nY -= 1;
                    }
                    break;
                case Grobal2.DR_RIGHT:
                    if (nX < (Envir.wWidth - 1))
                    {
                        nX++;
                    }
                    break;
                case Grobal2.DR_DOWNRIGHT:
                    if ((nX < (Envir.wWidth - 1)) && (nY < (Envir.wHeight - 1)))
                    {
                        nX++;
                        nY++;
                    }
                    break;
                case Grobal2.DR_DOWN:
                    if (nY < (Envir.wHeight - 1))
                    {
                        nY++;
                    }
                    break;
                case Grobal2.DR_DOWNLEFT:
                    if ((nX > 0) && (nY < (Envir.wHeight - 1)))
                    {
                        nX -= 1;
                        nY++;
                    }
                    break;
                case Grobal2.DR_LEFT:
                    if (nX > 0)
                    {
                        nX -= 1;
                    }
                    break;
                case Grobal2.DR_UPLEFT:
                    if ((nX > 0) && (nY > 0))
                    {
                        nX -= 1;
                        nY -= 1;
                    }
                    break;
            }
            result = true;
            return result;
        }

        private bool SpaceMove_GetRandXY(Envirnoment Envir, ref short nX, ref short nY)
        {
            int n14;
            short n18;
            int n1C;
            bool result = false;
            if (Envir.wWidth < 80)
            {
                n18 = 3;
            }
            else
            {
                n18 = 10;
            }
            if (Envir.wHeight < 150)
            {
                if (Envir.wHeight < 50)
                {
                    n1C = 2;
                }
                else
                {
                    n1C = 15;
                }
            }
            else
            {
                n1C = 50;
            }
            n14 = 0;
            while (true)
            {
                if (Envir.CanWalk(nX, nY, true))
                {
                    result = true;
                    break;
                }
                if (nX < (Envir.wWidth - n1C - 1))
                {
                    nX += n18;
                }
                else
                {
                    nX = (short)M2Share.RandomNumber.Random(Envir.wWidth);
                    if (nY < (Envir.wHeight - n1C - 1))
                    {
                        nY += n18;
                    }
                    else
                    {
                        nY = (short)M2Share.RandomNumber.Random(Envir.wHeight);
                    }
                }
                n14++;
                if (n14 >= 201)
                {
                    break;
                }
            }
            return result;
        }

        public void SpaceMove(string sMap, short nX, short nY, int nInt)
        {
            if (Volatile.Read(ref m_nCrossMapTransferFrozen) != 0)
            {
                return;
            }

            if (M2Share.UserEngine?.TryDeferCrossMapMoveFromShard(this, sMap, nX, nY, nInt) == true)
            {
                return;
            }

            int nOldX;
            int nOldY;
            bool bo21;
            TPlayObject PlayObject;
            var sourceMapName = m_sMapName;
            var sourceMapFileName = m_sMapFileName;
            var sourceX = m_nCurrX;
            var sourceY = m_nCurrY;
            var targetMapName = sMap;
            var targetMapFileName = string.Empty;
            var targetX = (int)nX;
            var targetY = (int)nY;
            var teleportSuccess = false;
            if (!TryHandlePlayerMapTeleportBeforeHook(ref sMap, ref nX, ref nY, nInt))
            {
                return;
            }

            targetMapName = sMap;
            targetX = nX;
            targetY = nY;
            Envirnoment Envir = M2Share.MapManager.FindMap(sMap);
            if (Envir != null)
            {
                targetMapName = Envir.sMapName;
                targetMapFileName = Envir.m_sMapFileName;
                if (M2Share.nServerIndex == Envir.nServerIndex)
                {
                    Envirnoment OldEnvir = m_PEnvir;
                    nOldX = m_nCurrX;
                    nOldY = m_nCurrY;
                    bo21 = false;
                    var transactionAttempted = false;
                    var transactionRouteValidationAttempted = false;
                    if (!ReferenceEquals(OldEnvir, Envir)
                        && M2Share.UserEngine?.CrossMapTransactionsEnabled == true
                        && SpaceMove_GetRandXY(Envir, ref nX, ref nY))
                    {
                        transactionAttempted = true;
                        bo21 = M2Share.UserEngine.TryExecuteCrossMapTransfer(
                            this,
                            Envir,
                            nX,
                            nY,
                            () =>
                            {
                                transactionRouteValidationAttempted = true;
                                return TryHandlePlayerMapCoordHook();
                            });
                    }

                    // 路由钩子一旦执行（无论接受、拒绝或抛错）都不能再走旧路径，避免钩子副作用重复。
                    if (!bo21 && (!transactionAttempted || !transactionRouteValidationAttempted))
                    {
                        m_PEnvir.DeleteFromMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
                        m_VisibleHumanList.Clear();
                        for (int i = 0; i < m_VisibleItems.Count; i++)
                        {
                            m_VisibleItems[i] = null;
                        }
                        m_VisibleItems.Clear();
                        for (int i = 0; i < m_VisibleActors.Count; i++)
                        {
                            m_VisibleActors[i] = null;
                        }
                        m_VisibleActors.Clear();
                        m_VisibleEvents.Clear();
                        m_PEnvir = Envir;
                        m_sMapName = Envir.sMapName;
                        m_sMapFileName = Envir.m_sMapFileName;
                        m_nCurrX = nX;
                        m_nCurrY = nY;
                        if (SpaceMove_GetRandXY(m_PEnvir, ref m_nCurrX, ref m_nCurrY))
                        {
                            var addObj = m_PEnvir.AddToMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
                            if (addObj != null)
                            {
                                if (!TryHandlePlayerMapCoordHook())
                                {
                                    m_PEnvir.DeleteFromMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
                                }
                                else
                                {
                                    bo21 = true;
                                }
                            }
                        }
                        if (!bo21)
                        {
                            m_PEnvir = OldEnvir;
                            m_sMapName = OldEnvir.sMapName;
                            m_sMapFileName = OldEnvir.m_sMapFileName;
                            m_nCurrX = (short)nOldX;
                            m_nCurrY = (short)nOldY;
                            m_PEnvir.AddToMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
                        }
                    }

                    if (bo21)
                    {
                        SendMsg(this, Grobal2.RM_CLEAROBJECTS, 0, 0, 0, 0, "");
                        SendMsg(this, Grobal2.RM_CHANGEMAP, 0, 0, 0, 0, m_sMapFileName);
                        if (nInt == 1)
                        {
                            SendRefMsg(Grobal2.RM_SPACEMOVE_SHOW2, m_btDirection, m_nCurrX, m_nCurrY, 0, "");
                        }
                        else
                        {
                            SendRefMsg(Grobal2.RM_SPACEMOVE_SHOW, m_btDirection, m_nCurrX, m_nCurrY, 0, "");
                        }
                        m_dwMapMoveTick = HUtil32.GetTickCount();
                        m_bo316 = true;
                        teleportSuccess = true;
                        targetMapName = m_sMapName;
                        targetMapFileName = m_sMapFileName;
                        targetX = m_nCurrX;
                        targetY = m_nCurrY;
                    }
                    OnEnvirnomentChanged();
                }
                else
                {
                    if (SpaceMove_GetRandXY(Envir, ref nX, ref nY))
                    {
                        if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                        {
                            DisappearA();
                            m_bo316 = true;
                            PlayObject = this as TPlayObject;
                            PlayObject.m_sSwitchMapName = Envir.sMapName;
                            PlayObject.m_nSwitchMapX = nX;
                            PlayObject.m_nSwitchMapY = nY;
                            PlayObject.m_boSwitchData = true;
                            PlayObject.m_nServerIndex = Envir.nServerIndex;
                            PlayObject.m_boEmergencyClose = true;
                            PlayObject.m_boReconnection = true;
                            teleportSuccess = true;
                            targetX = nX;
                            targetY = nY;
                        }
                        else
                        {
                            KickException();
                        }
                    }
                }
            }

            TryHandlePlayerMapTeleportAfterHook(
                sourceMapName,
                sourceMapFileName,
                sourceX,
                sourceY,
                targetMapName,
                targetMapFileName,
                targetX,
                targetY,
                nInt,
                teleportSuccess);

            if (teleportSuccess && this is TPlayObject movedPlayer)
            {
                M2Share.RuntimeServices.EventMaps?.HandlePlayerSpaceMove(movedPlayer, sourceMapName, targetMapName, teleportSuccess);
                M2Share.RuntimeServices.DuelChallenges?.HandlePlayerSpaceMove(movedPlayer, sourceMapName, targetMapName, teleportSuccess);
                M2Share.RuntimeServices.Shooter?.RemoveAllForOwner(movedPlayer, save: false);
            }
        }

        public void RefShowName()
        {
            SendRefMsg(Grobal2.RM_USERNAME, 0, 0, 0, 0, GetShowName());
        }

        public TBaseObject MakeSlave(string sMonName, int nMakeLevel, int nExpLevel, int nMaxMob, int dwRoyaltySec)
        {
            short nX = 0;
            short nY = 0;
            TBaseObject result = null;
            if (m_SlaveList.Count < nMaxMob)
            {
                GetFrontPosition(ref nX, ref nY);
                var MonObj = M2Share.UserEngine.RegenMonsterByName(m_PEnvir.sMapName, nX, nY, sMonName);
                if (MonObj != null)
                {
                    MonObj.m_Master = this;
                    MonObj.m_dwMasterRoyaltyTick = HUtil32.GetTickCount() + (dwRoyaltySec * 1000);
                    MonObj.m_btSlaveMakeLevel = (byte)nMakeLevel;
                    MonObj.m_btSlaveExpLevel = (byte)nExpLevel;
                    MonObj.RecalcAbilitys();
                    if (MonObj.m_WAbil.HP < MonObj.m_WAbil.MaxHP)
                    {
                        MonObj.m_WAbil.HP = (ushort)(MonObj.m_WAbil.HP + (MonObj.m_WAbil.MaxHP - MonObj.m_WAbil.HP) / 2);
                    }
                    MonObj.RefNameColor();
                    m_SlaveList.Add(MonObj);
                    result = MonObj;
                }
            }
            return result;
        }

        /// <summary>
        /// 地图随机移动
        /// </summary>
        /// <param name="sMapName"></param>
        /// <param name="nInt"></param>
        public void MapRandomMove(string sMapName, int nInt)
        {
            int nEgdey;
            Envirnoment Envir = M2Share.MapManager.FindMap(sMapName);
            if (Envir != null)
            {
                if (Envir.wHeight < 150)
                {
                    if (Envir.wHeight < 30)
                    {
                        nEgdey = 2;
                    }
                    else
                    {
                        nEgdey = 20;
                    }
                }
                else
                {
                    nEgdey = 50;
                }
                short nX = (short)(M2Share.RandomNumber.Random(Envir.wWidth - nEgdey - 1) + nEgdey);
                short nY = (short)(M2Share.RandomNumber.Random(Envir.wHeight - nEgdey - 1) + nEgdey);
                SpaceMove(sMapName, nX, nY, nInt);
            }
        }

        public bool AddItemToBag(TUserItem UserItem)
        {
            bool result = false;
            if (m_ItemList.Count < Grobal2.MAXBAGITEM)
            {
                m_ItemList.Add(UserItem);
                WeightChanged();
                result = true;
                if (this is TPlayObject playObject)
                {
                    playObject.TriggerAddBagFunctionNpc(UserItem, m_ItemList.Count - 1);
                }
            }
            return result;
        }

        /// <summary>
        /// 检查心灵启示
        /// </summary>
        /// <param name="Magic"></param>
        protected void CheckSeeHealGauge(TUserMagic Magic)
        {
            if (Magic.MagicInfo.wMagicID == 28)
            {
                if (Magic.btLevel >= 2)
                {
                    m_boAbilSeeHealGauge = true;
                }
            }
        }

        public int GetQuestFalgStatus(int nFlag)
        {
            int result = 0;
            nFlag -= 1;
            if (nFlag < 0)
            {
                return result;
            }
            int n10 = nFlag / 8;
            int n14 = nFlag % 8;
            if ((n10 - m_QuestFlag.Length) < 0)
            {
                if (((128 >> n14) & m_QuestFlag[n10]) != 0)
                {
                    result = 1;
                }
                else
                {
                    result = 0;
                }
            }
            return result;
        }

        public void SetQuestFlagStatus(int nFlag, int nValue)
        {
            nFlag -= 1;
            if (nFlag < 0)
            {
                return;
            }
            int n10 = nFlag / 8;
            int n14 = nFlag % 8;
            if ((n10 - m_QuestFlag.Length) < 0)
            {
                byte bt15 = m_QuestFlag[n10];
                if (nValue == 0)
                {
                    m_QuestFlag[n10] = (byte)((~(128 >> n14)) & bt15);
                }
                else
                {
                    m_QuestFlag[n10] = (byte)((128 >> n14) | bt15);
                }
            }
        }

        public int GetQuestUnitOpenStatus(int nFlag)
        {
            var result = 0;
            nFlag -= 1;
            if (nFlag < 0)
            {
                return result;
            }
            var n10 = nFlag / 8;
            var n14 = nFlag % 8;
            if ((n10 - m_QuestUnitOpen.Length) < 0)
            {
                if (((128 >> n14) & m_QuestUnitOpen[n10]) != 0)
                {
                    result = 1;
                }
                else
                {
                    result = 0;
                }
            }
            return result;
        }

        public void SetQuestUnitOpenStatus(int nFlag, int nValue)
        {
            var originalFlag = nFlag;
            var wasOpen = GetQuestUnitOpenStatus(originalFlag) != 0;
            var changedToOpen = false;
            nFlag -= 1;
            if (nFlag < 0)
            {
                return;
            }
            var n10 = nFlag / 8;
            var n14 = nFlag % 8;
            if ((n10 - m_QuestUnitOpen.Length) < 0)
            {
                var bt15 = m_QuestUnitOpen[n10];
                if (nValue == 0)
                {
                    m_QuestUnitOpen[n10] = (byte)((~(128 >> n14)) & bt15);
                }
                else
                {
                    m_QuestUnitOpen[n10] = (byte)((128 >> n14) | bt15);
                    changedToOpen = !wasOpen;
                }
            }

            if (changedToOpen && this is TPlayObject player)
            {
                M2Share.CSharpScriptManager?.TryHandlePlayerAcceptQuest(player, originalFlag);
            }
        }

        public int GetQuestUnitStatus(int nFlag)
        {
            int result = 0;
            nFlag -= 1;
            if (nFlag < 0)
            {
                return result;
            }
            int n10 = nFlag / 8;
            int n14 = nFlag % 8;
            if ((n10 - m_QuestUnit.Length) < 0)
            {
                if (((128 >> n14) & m_QuestUnit[n10]) != 0)
                {
                    result = 1;
                }
                else
                {
                    result = 0;
                }
            }
            return result;
        }

        public void SetQuestUnitStatus(int nFlag, int nValue)
        {
            var originalFlag = nFlag;
            var wasCompleted = GetQuestUnitStatus(originalFlag) != 0;
            var changedToCompleted = false;
            nFlag -= 1;
            if (nFlag < 0)
            {
                return;
            }
            var n10 = nFlag / 8;
            var n14 = nFlag % 8;
            if ((n10 - m_QuestUnit.Length) < 0)
            {
                var bt15 = m_QuestUnit[n10];
                if (nValue == 0)
                {
                    m_QuestUnit[n10] = (byte)((~(128 >> n14)) & bt15);
                }
                else
                {
                    m_QuestUnit[n10] = (byte)((128 >> n14) | bt15);
                    changedToCompleted = !wasCompleted;
                }
            }

            if (changedToCompleted && this is TPlayObject player)
            {
                M2Share.CSharpScriptManager?.TryHandlePlayerFinishQuest(player, originalFlag);
            }
        }

        private bool KillFunc()
        {
            const string sExceptionMsg = "[Exception] TBaseObject::KillFunc";
            bool result = false;
            try
            {
                if ((M2Share.g_FunctionNPC != null) && (m_PEnvir != null) && m_PEnvir.Flag.boKILLFUNC)
                {
                    if (m_btRaceServer != Grobal2.RC_PLAYOBJECT)
                    {
                        var monsterKillHandled = false;
                        if (m_ExpHitter != null)
                        {
                            if (m_ExpHitter.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                            {
                                monsterKillHandled =
                                    (M2Share.CSharpScriptManager?.TryHandlePlayerKillMonster(m_ExpHitter as TPlayObject, this)
                                        ?? GameSvr.Scripting.ScriptHookResult.Continue) != GameSvr.Scripting.ScriptHookResult.Continue;
                                if (!monsterKillHandled)
                                {
                                    M2Share.g_FunctionNPC.GotoLable(m_ExpHitter as TPlayObject, "@KillPlayMon" + m_PEnvir.Flag.nKILLFUNCNO, false);
                                }
                            }
                            if (m_ExpHitter.m_Master != null)
                            {
                                if (!monsterKillHandled)
                                {
                                    M2Share.g_FunctionNPC.GotoLable(m_ExpHitter.m_Master as TPlayObject, "@KillPlayMon" + m_PEnvir.Flag.nKILLFUNCNO, false);
                                }
                            }
                        }
                        else
                        {
                            if (m_LastHiter != null)
                            {
                                if (m_LastHiter.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                {
                                    monsterKillHandled =
                                        (M2Share.CSharpScriptManager?.TryHandlePlayerKillMonster(m_LastHiter as TPlayObject, this)
                                            ?? GameSvr.Scripting.ScriptHookResult.Continue) != GameSvr.Scripting.ScriptHookResult.Continue;
                                    if (!monsterKillHandled)
                                    {
                                        M2Share.g_FunctionNPC.GotoLable(m_LastHiter as TPlayObject, "@KillPlayMon" + m_PEnvir.Flag.nKILLFUNCNO, false);
                                    }
                                }
                                if (m_LastHiter.m_Master != null)
                                {
                                    if (!monsterKillHandled)
                                    {
                                        M2Share.g_FunctionNPC.GotoLable(m_LastHiter.m_Master as TPlayObject, "@KillPlayMon" + m_PEnvir.Flag.nKILLFUNCNO, false);
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        if ((m_LastHiter != null) && (m_LastHiter.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
                        {
                            var killPlayerResult = M2Share.CSharpScriptManager?.TryHandlePlayerKillPlayer(m_LastHiter as TPlayObject, this as TPlayObject)
                                ?? GameSvr.Scripting.ScriptHookResult.Continue;
                            if (killPlayerResult == GameSvr.Scripting.ScriptHookResult.Continue)
                            {
                                M2Share.g_FunctionNPC.GotoLable(m_LastHiter as TPlayObject, "@KillPlay" + m_PEnvir.Flag.nKILLFUNCNO, false);
                            }
                        }
                    }
                    result = true;
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(e.Message);
            }
            return result;
        }

        /// <summary>
        /// 蜡烛勋章减少持久
        /// </summary>
        private void UseLamp()
        {
            const string sExceptionMsg = "[Exception] TBaseObject::UseLamp";
            try
            {
                if (m_UseItems[Grobal2.U_RIGHTHAND] != null && m_UseItems[Grobal2.U_RIGHTHAND].wIndex > 0)
                {
                    var stdItem = M2Share.UserEngine.GetStdItem(m_UseItems[Grobal2.U_RIGHTHAND].wIndex);
                    if ((stdItem == null) || (stdItem.Source != 0))
                    {
                        return;
                    }
                    var nOldDura = HUtil32.Round(m_UseItems[Grobal2.U_RIGHTHAND].Dura / 1000);
                    int nDura = 0;
                    if (M2Share.g_Config.boDecLampDura)
                    {
                        nDura = m_UseItems[Grobal2.U_RIGHTHAND].Dura - 1;
                    }
                    else
                    {
                        nDura = m_UseItems[Grobal2.U_RIGHTHAND].Dura;
                    }
                    if (nDura <= 0)
                    {
                        m_UseItems[Grobal2.U_RIGHTHAND].Dura = 0;
                        TriggerItemDamageFunctionNpc(m_UseItems[Grobal2.U_RIGHTHAND], Grobal2.U_RIGHTHAND);
                        if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                        {
                            var PlayObject = this as TPlayObject;
                            PlayObject.SendDelItems(m_UseItems[Grobal2.U_RIGHTHAND]);
                        }
                        m_UseItems[Grobal2.U_RIGHTHAND].wIndex = 0;
                        m_nLight = 0;
                        SendRefMsg(Grobal2.RM_CHANGELIGHT, 0, 0, 0, 0, "");
                        SendMsg(this, Grobal2.RM_LAMPCHANGEDURA, 0, m_UseItems[Grobal2.U_RIGHTHAND].Dura, 0, 0, "");
                        RecalcAbilitys();
                    }
                    else
                    {
                        m_UseItems[Grobal2.U_RIGHTHAND].Dura = (ushort)nDura;
                    }
                    if (nOldDura != HUtil32.Round(nDura / 1000))
                    {
                        SendMsg(this, Grobal2.RM_LAMPCHANGEDURA, 0, m_UseItems[Grobal2.U_RIGHTHAND].Dura, 0, 0, "");
                    }
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
        }

        public TBaseObject GetPoseCreate()
        {
            short nX = 0;
            short nY = 0;
            TBaseObject result = null;
            if (GetFrontPosition(ref nX, ref nY))
            {
                result = (TBaseObject)m_PEnvir.GetMovingObject(nX, nY, true);
            }
            return result;
        }

        public bool GetAttackDir(TBaseObject BaseObject, ref byte btDir)
        {
            bool result = false;
            if ((m_nCurrX - 1 <= BaseObject.m_nCurrX) && (m_nCurrX + 1 >= BaseObject.m_nCurrX) && (m_nCurrY - 1 <= BaseObject.m_nCurrY) && (m_nCurrY + 1 >= BaseObject.m_nCurrY) && ((m_nCurrX != BaseObject.m_nCurrX) || (m_nCurrY != BaseObject.m_nCurrY)))
            {
                result = true;
                if (((m_nCurrX - 1) == BaseObject.m_nCurrX) && (m_nCurrY == BaseObject.m_nCurrY))
                {
                    btDir = Grobal2.DR_LEFT;
                    return result;
                }
                if (((m_nCurrX + 1) == BaseObject.m_nCurrX) && (m_nCurrY == BaseObject.m_nCurrY))
                {
                    btDir = Grobal2.DR_RIGHT;
                    return result;
                }
                if ((m_nCurrX == BaseObject.m_nCurrX) && ((m_nCurrY - 1) == BaseObject.m_nCurrY))
                {
                    btDir = Grobal2.DR_UP;
                    return result;
                }
                if ((m_nCurrX == BaseObject.m_nCurrX) && ((m_nCurrY + 1) == BaseObject.m_nCurrY))
                {
                    btDir = Grobal2.DR_DOWN;
                    return result;
                }
                if (((m_nCurrX - 1) == BaseObject.m_nCurrX) && ((m_nCurrY - 1) == BaseObject.m_nCurrY))
                {
                    btDir = Grobal2.DR_UPLEFT;
                    return result;
                }
                if (((m_nCurrX + 1) == BaseObject.m_nCurrX) && ((m_nCurrY - 1) == BaseObject.m_nCurrY))
                {
                    btDir = Grobal2.DR_UPRIGHT;
                    return result;
                }
                if (((m_nCurrX - 1) == BaseObject.m_nCurrX) && ((m_nCurrY + 1) == BaseObject.m_nCurrY))
                {
                    btDir = Grobal2.DR_DOWNLEFT;
                    return result;
                }
                if (((m_nCurrX + 1) == BaseObject.m_nCurrX) && ((m_nCurrY + 1) == BaseObject.m_nCurrY))
                {
                    btDir = Grobal2.DR_DOWNRIGHT;
                    return result;
                }
                btDir = 0;
            }
            return result;
        }

        public bool GetAttackDir(TBaseObject BaseObject, int nRange, ref byte btDir)
        {
            short nX = 0;
            short nY = 0;
            btDir = M2Share.GetNextDirection(m_nCurrX, m_nCurrY, BaseObject.m_nCurrX, BaseObject.m_nCurrY);
            if (m_PEnvir.GetNextPosition(m_nCurrX, m_nCurrY, btDir, nRange, ref nX, ref nY))
            {
                return BaseObject == (TBaseObject)m_PEnvir.GetMovingObject(nX, nY, true);
            }
            return false;
        }

        public bool TargetInSpitRange(TBaseObject BaseObject, ref byte btDir)
        {
            bool result = false;
            if ((Math.Abs(BaseObject.m_nCurrX - m_nCurrX) <= 2) && (Math.Abs(BaseObject.m_nCurrY - m_nCurrY) <= 2))
            {
                int nX = BaseObject.m_nCurrX - m_nCurrX;
                int nY = BaseObject.m_nCurrY - m_nCurrY;
                if ((Math.Abs(nX) <= 1) && (Math.Abs(nY) <= 1))
                {
                    GetAttackDir(BaseObject, ref btDir);
                    result = true;
                    return result;
                }
                nX += 2;
                nY += 2;
                if ((nX >= 0) && (nX <= 4) && (nY >= 0) && (nY <= 4))
                {
                    btDir = M2Share.GetNextDirection(m_nCurrX, m_nCurrY, BaseObject.m_nCurrX, BaseObject.m_nCurrY);
                    if (M2Share.g_Config.SpitMap[btDir, nY, nX] == 1)
                    {
                        result = true;
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// 计算包裹物品重量
        /// </summary>
        /// <returns></returns>
        protected ushort RecalcBagWeight()
        {
            ushort result = 0;
            TUserItem UserItem;
            GoodItem StdItem;
            for (int i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                if (StdItem != null)
                {
                    result += StdItem.Weight;
                }
            }
            return result;
        }

        /// <summary>
        /// 计算攻击速度
        /// </summary>
        private void RecalcHitSpeed()
        {
            TUserMagic UserMagic;
            TNakedAbility BonusTick = null;
            switch (m_btJob)
            {
                case M2Share.jWarr:
                    BonusTick = M2Share.g_Config.BonusAbilofWarr;
                    break;
                case M2Share.jWizard:
                    BonusTick = M2Share.g_Config.BonusAbilofWizard;
                    break;
                case M2Share.jTaos:
                    BonusTick = M2Share.g_Config.BonusAbilofTaos;
                    break;
            }
            m_btHitPoint = (byte)(M2Share.DEFHIT + m_BonusAbil.Hit / BonusTick.Hit);
            switch (m_btJob)
            {
                case M2Share.jTaos:
                    m_btSpeedPoint = (byte)(M2Share.DEFSPEED + m_BonusAbil.Speed / BonusTick.Speed + 3);
                    break;
                default:
                    m_btSpeedPoint = (byte)(M2Share.DEFSPEED + m_BonusAbil.Speed / BonusTick.Speed);
                    break;
            }
            m_nHitPlus = 0;
            m_nHitDouble = 0;
            for (int i = 0; i < m_MagicList.Count; i++)
            {
                UserMagic = m_MagicList[i];
                m_MagicArr[UserMagic.wMagIdx] = UserMagic;
                switch (UserMagic.wMagIdx)
                {
                    case SpellsDef.SKILL_ONESWORD:// 基本剑法
                        if (UserMagic.btLevel > 0)
                        {
                            m_btHitPoint = (byte)(m_btHitPoint + HUtil32.Round(9 / 3 * UserMagic.btLevel));
                        }
                        break;
                    case SpellsDef.SKILL_ILKWANG:// 精神力战法
                        if (UserMagic.btLevel > 0)
                        {
                            m_btHitPoint = (byte)(m_btHitPoint + HUtil32.Round(8 / 3 * UserMagic.btLevel));
                        }
                        break;
                    case SpellsDef.SKILL_YEDO:// 攻杀剑法
                        if (UserMagic.btLevel > 0)
                        {
                            m_btHitPoint = (byte)(m_btHitPoint + HUtil32.Round(3 / 3 * UserMagic.btLevel));
                        }
                        m_nHitPlus = (byte)(M2Share.DEFHIT + UserMagic.btLevel);
                        m_btAttackSkillCount = (byte)(7 - UserMagic.btLevel);
                        m_btAttackSkillPointCount = (byte)M2Share.RandomNumber.Random(m_btAttackSkillCount);
                        break;
                    case SpellsDef.SKILL_FIRESWORD:// 烈火剑法
                        m_nHitDouble = (byte)(4 + UserMagic.btLevel * 4);
                        break;
                }
            }
        }

        public void AddItemSkill(int nIndex)
        {
            TMagic Magic = null;
            switch (nIndex)
            {
                case 1:
                    Magic = M2Share.UserEngine.FindMagic(M2Share.g_Config.sFireBallSkill);
                    break;
                case 2:
                    Magic = M2Share.UserEngine.FindMagic(M2Share.g_Config.sHealSkill);
                    break;
            }
            if (Magic != null)
            {
                if (!IsTrainingSkill(Magic.wMagicID))
                {
                    var UserMagic = new TUserMagic
                    {
                        MagicInfo = Magic,
                        wMagIdx = Magic.wMagicID,
                        btKey = 0,
                        btLevel = 1,
                        nTranPoint = 0
                    };
                    m_MagicList.Add(UserMagic);
                    if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                    {
                        (this as TPlayObject).SendAddMagic(UserMagic);
                    }
                }
            }
        }

        private bool AddToMap()
        {
            bool result;
            object Point = m_PEnvir.AddToMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
            if (Point != null)
            {
                result = true;
            }
            else
            {
                result = false;
            }
            if (!m_boFixedHideMode)
            {
                SendRefMsg(Grobal2.RM_TURN, m_btDirection, m_nCurrX, m_nCurrY, 0, "");
            }
            return result;
        }

        /// <summary>
        /// 计算施法魔法值
        /// </summary>
        /// <param name="UserMagic"></param>
        /// <returns></returns>
        public short GetMagicSpell(TUserMagic UserMagic)
        {
            return (short)HUtil32.Round(UserMagic.MagicInfo.wSpell / (UserMagic.MagicInfo.btTrainLv + 1) * (UserMagic.btLevel + 1));
        }

        private void CheckPKStatus()
        {
            if (m_boPKFlag && ((HUtil32.GetTickCount() - m_dwPKTick) > M2Share.g_Config.dwPKFlagTime))// 60 * 1000
            {
                m_boPKFlag = false;
                RefNameColor();
            }
        }

        /// <summary>
        /// 减少魔法值
        /// </summary>
        /// <param name="nSpellPoint"></param>
        public void DamageSpell(ushort nSpellPoint)
        {
            if (nSpellPoint > 0)
            {
                if ((m_WAbil.MP - nSpellPoint) > 0)
                {
                    m_WAbil.MP -= nSpellPoint;
                }
                else
                {
                    m_WAbil.MP = 0;
                }
            }
            else
            {
                if ((m_WAbil.MP - nSpellPoint) < m_WAbil.MaxMP)
                {
                    m_WAbil.MP -= nSpellPoint;
                }
                else
                {
                    m_WAbil.MP = m_WAbil.MaxMP;
                }
            }
        }

        public void DelItemSkill_DeleteSkill(string sSkillName)
        {
            TUserMagic UserMagic;
            TPlayObject PlayObject;
            for (int i = 0; i < m_MagicList.Count; i++)
            {
                UserMagic = m_MagicList[i];
                if (UserMagic.MagicInfo.sMagicName == sSkillName)
                {
                    PlayObject = this as TPlayObject;
                    PlayObject.SendDelMagic(UserMagic);
                    UserMagic = null;
                    m_MagicList.RemoveAt(i);
                    break;
                }
            }
        }

        public void DelItemSkill(int nIndex)
        {
            if (m_btRaceServer != Grobal2.RC_PLAYOBJECT)
            {
                return;
            }
            switch (nIndex)
            {
                case 1:
                    if (m_btJob != M2Share.jWizard)
                    {
                        DelItemSkill_DeleteSkill(M2Share.g_Config.sFireBallSkill);
                    }
                    break;
                case 2:
                    if (m_btJob != M2Share.jTaos)
                    {
                        DelItemSkill_DeleteSkill(M2Share.g_Config.sHealSkill);
                    }
                    break;
            }
        }

        public void DelMember(TBaseObject BaseObject)
        {
            TPlayObject PlayObject;
            if (m_GroupOwner != BaseObject)
            {
                for (int i = 0; i < m_GroupMembers.Count; i++)
                {
                    if (m_GroupMembers[i] == BaseObject)
                    {
                        BaseObject.LeaveGroup();
                        m_GroupMembers.RemoveAt(i);
                        break;
                    }
                }
            }
            else
            {
                for (int i = m_GroupMembers.Count - 1; i >= 0; i--)
                {
                    m_GroupMembers[i].LeaveGroup();
                    m_GroupMembers.RemoveAt(i);
                }
            }
            PlayObject = this as TPlayObject;
            if (!PlayObject.CancelGroup())
            {
                PlayObject.SendDefMessage(Grobal2.SM_GROUPCANCEL, 0, 0, 0, 0, "");
            }
            else
            {
                PlayObject.SendGroupMembers();
            }
        }

        public void DoDamageWeapon(int nWeaponDamage)
        {
            if (m_UseItems[Grobal2.U_WEAPON] == null || m_UseItems[Grobal2.U_WEAPON].wIndex <= 0)
            {
                return;
            }
            int nDura = m_UseItems[Grobal2.U_WEAPON].Dura;
            var nDuraPoint = HUtil32.Round(nDura / 1.03);
            nDura -= nWeaponDamage;
            if (nDura <= 0)
            {
                nDura = 0;
                m_UseItems[Grobal2.U_WEAPON].Dura = (ushort)nDura;
                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                {
                    var PlayObject = this as TPlayObject;
                    TriggerItemDamageFunctionNpc(m_UseItems[Grobal2.U_WEAPON], Grobal2.U_WEAPON);
                    PlayObject.SendDelItems(m_UseItems[Grobal2.U_WEAPON]);
                    var StdItem = M2Share.UserEngine.GetStdItem(m_UseItems[Grobal2.U_WEAPON].wIndex);
                    if (StdItem.NeedIdentify == 1)
                    {
                        M2Share.AddGameDataLog('3' + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + StdItem.Name + "\t" + m_UseItems[Grobal2.U_WEAPON].MakeIndex + "\t" + HUtil32.BoolToIntStr(m_btRaceServer == Grobal2.RC_PLAYOBJECT) + "\t" + '0');
                    }
                }
                m_UseItems[Grobal2.U_WEAPON].wIndex = 0;
                SendMsg(this, Grobal2.RM_DURACHANGE, Grobal2.U_WEAPON, nDura, m_UseItems[Grobal2.U_WEAPON].DuraMax, 0, "");
            }
            else
            {
                m_UseItems[Grobal2.U_WEAPON].Dura = (ushort)nDura;
            }
            if ((nDura / 1.03) != nDuraPoint)
            {
                SendMsg(this, Grobal2.RM_DURACHANGE, Grobal2.U_WEAPON, m_UseItems[Grobal2.U_WEAPON].Dura, m_UseItems[Grobal2.U_WEAPON].DuraMax, 0, "");
            }
        }

        protected byte GetCharColor(TBaseObject BaseObject)
        {
            TUserCastle Castle;
            byte result = BaseObject.GetNamecolor();
            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                if (BaseObject.PKLevel() < 2)
                {
                    if (BaseObject.m_boPKFlag)
                    {
                        result = M2Share.g_Config.btPKFlagNameColor;
                    }
                    var n10 = GetGuildRelation(this, BaseObject);
                    switch (n10)
                    {
                        case 1:
                        case 3:
                            result = M2Share.g_Config.btAllyAndGuildNameColor;
                            break;
                        case 2:
                            result = M2Share.g_Config.btWarGuildNameColor;
                            break;
                    }
                    if (BaseObject.m_PEnvir.Flag.boFight3Zone)
                    {
                        if (m_MyGuild == BaseObject.m_MyGuild)
                        {
                            result = M2Share.g_Config.btAllyAndGuildNameColor;
                        }
                        else
                        {
                            result = M2Share.g_Config.btWarGuildNameColor;
                        }
                    }
                }
                Castle = M2Share.CastleManager.InCastleWarArea(BaseObject);
                if ((Castle != null) && Castle.IsUnderWar && m_boInFreePKArea && BaseObject.m_boInFreePKArea)
                {
                    result = M2Share.g_Config.btInFreePKAreaNameColor;
                    m_boGuildWarArea = true;
                    if (m_MyGuild == null)
                    {
                        return result;
                    }
                    if (Castle.IsMasterGuild(m_MyGuild))
                    {
                        if ((m_MyGuild == BaseObject.m_MyGuild) || m_MyGuild.IsAllyGuild(BaseObject.m_MyGuild))
                        {
                            result = M2Share.g_Config.btAllyAndGuildNameColor;
                        }
                        else
                        {
                            if (Castle.IsAttackGuild(BaseObject.m_MyGuild))
                            {
                                result = M2Share.g_Config.btWarGuildNameColor;
                            }
                        }
                    }
                    else
                    {
                        if (Castle.IsAttackGuild(m_MyGuild))
                        {
                            if ((m_MyGuild == BaseObject.m_MyGuild) || m_MyGuild.IsAllyGuild(BaseObject.m_MyGuild))
                            {
                                result = M2Share.g_Config.btAllyAndGuildNameColor;
                            }
                            else
                            {
                                if (Castle.IsMember(BaseObject))
                                {
                                    result = M2Share.g_Config.btWarGuildNameColor;
                                }
                            }
                        }
                    }
                }
            }
            else if (BaseObject.m_btRaceServer == Grobal2.RC_NPC) //增加NPC名字颜色单独控制
            {
                result = M2Share.g_Config.NpcNameColor;
                if (BaseObject.m_boCrazyMode) //疯狂模式(红名)
                {
                    result = 0xF9;
                }
                if (BaseObject.m_boHolySeize) //不能走动模式(困魔咒)
                {
                    result = 0x7D;
                }
            }
            else
            {
                if (BaseObject.m_boScriptNameColor)
                {
                    result = BaseObject.m_btNameColor;
                }
                else if (BaseObject.m_btSlaveExpLevel <= Grobal2.SLAVEMAXLEVEL)
                {
                    result = M2Share.g_Config.SlaveColor[BaseObject.m_btSlaveExpLevel];
                }
                else
                {
                    result = 255;
                }
                if (BaseObject.m_boCrazyMode)
                {
                    result = 0xF9;
                }
                if (BaseObject.m_boHolySeize)
                {
                    result = 0x7D;
                }
            }
            return result;
        }

        public int GetLevelExp(int nLevel)
        {
            int result;
            if (nLevel <= Grobal2.MAXLEVEL)
            {
                result = M2Share.g_Config.dwNeedExps[nLevel];
            }
            else
            {
                result = M2Share.g_Config.dwNeedExps[M2Share.g_Config.dwNeedExps.GetUpperBound(0)];
            }
            return result;
        }

        private byte GetNamecolor()
        {
            byte result = m_btNameColor;
            if (PKLevel() == 1)
            {
                result = M2Share.g_Config.btPKLevel1NameColor;
            }
            if (PKLevel() >= 2)
            {
                result = M2Share.g_Config.btPKLevel2NameColor;
            }
            return result;
        }

        public void HearMsg(string sMsg)
        {
            if (!string.IsNullOrEmpty(sMsg))
            {
                SendMsg(null, Grobal2.RM_HEAR, 0, GetHearMsgFColor(), GetHearMsgBColor(), 0, sMsg);
            }
        }

        protected bool InSafeArea()
        {
            bool result = false;
            int n14;
            int n18;
            if (m_PEnvir == null)
            {
                return result;
            }
            result = m_PEnvir.Flag.boSAFE;
            if (result)
            {
                return result;
            }
            for (int i = 0; i < M2Share.StartPointList.Count; i++)
            {
                if (M2Share.StartPointList[i].m_sMapName == m_PEnvir.sMapName)
                {
                    if (M2Share.StartPointList[i] != null)
                    {
                        n14 = M2Share.StartPointList[i].m_nCurrX;
                        n18 = M2Share.StartPointList[i].m_nCurrY;
                        if ((Math.Abs(m_nCurrX - n14) <= 60) && (Math.Abs(m_nCurrY - n18) <= 60))
                        {
                            result = true;
                        }
                    }
                }
            }
            return result;
        }

        public void MonsterRecalcAbilitys()
        {
            m_WAbil.DC = HUtil32.MakeLong(HUtil32.LoWord(m_WAbil.DC), HUtil32.HiWord(m_Abil.DC));
            int n8 = 0;
            if ((m_btRaceServer == M2Share.MONSTER_WHITESKELETON) || (m_btRaceServer == M2Share.MONSTER_ELFMONSTER) || (m_btRaceServer == M2Share.MONSTER_ELFWARRIOR))
            {
                m_WAbil.DC = HUtil32.MakeLong(HUtil32.LoWord(m_WAbil.DC), HUtil32.Round((m_btSlaveExpLevel * 0.1 + 0.3) * 3.0 * m_btSlaveExpLevel + HUtil32.HiWord(m_WAbil.DC)));
                n8 = n8 + HUtil32.Round((m_btSlaveExpLevel * 0.1 + 0.3) * m_Abil.MaxHP) * m_btSlaveExpLevel;
                n8 = n8 + m_Abil.MaxHP;
                if (m_btSlaveExpLevel > 0)
                {
                    m_WAbil.MaxHP = (ushort)n8;
                }
                else
                {
                    m_WAbil.MaxHP = m_Abil.MaxHP;
                }
            }
            else
            {
                n8 = m_Abil.MaxHP;
                m_WAbil.DC = HUtil32.MakeLong(HUtil32.LoWord(m_WAbil.DC), HUtil32.Round(m_btSlaveExpLevel * 2 + HUtil32.HiWord(m_WAbil.DC)));
                n8 = n8 + HUtil32.Round(m_Abil.MaxHP * 0.15) * m_btSlaveExpLevel;
                m_WAbil.MaxHP = (ushort)HUtil32._MIN(HUtil32.Round(m_Abil.MaxHP + m_btSlaveExpLevel * 60), n8);
            }
        }

        public void SendFirstMsg(TBaseObject BaseObject, short wIdent, short wParam, int lParam1, int lParam2, int lParam3, string sMsg)
        {
            SendMessage SendMessage;
            try
            {
                HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
                if (!m_boGhost)
                {
                    SendMessage = new SendMessage
                    {
                        wIdent = wIdent,
                        wParam = wParam,
                        nParam1 = lParam1,
                        nParam2 = lParam2,
                        nParam3 = lParam3,
                        dwDeliveryTime = 0,
                        BaseObject = BaseObject
                    };
                    if (!string.IsNullOrEmpty(sMsg))
                    {
                        SendMessage.Buff = sMsg;
                    }
                    m_MsgList.Insert(0, SendMessage);
                    M2Share.UserEngine?.WakeMonsterAi(this);
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
        }

        public void SendMsg(TBaseObject BaseObject, int wIdent, int wParam, int nParam1, int nParam2, int nParam3, string sMsg)
        {
            SendMessage SendMessage;
            try
            {
                HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
                if (!m_boGhost)
                {
                    SendMessage = new SendMessage
                    {
                        wIdent = wIdent,
                        wParam = wParam,
                        nParam1 = nParam1,
                        nParam2 = nParam2,
                        nParam3 = nParam3,
                        dwDeliveryTime = 0,
                        BaseObject = BaseObject,
                        boLateDelivery = false
                    };
                    if (!string.IsNullOrEmpty(sMsg))
                    {
                        SendMessage.Buff = sMsg;
                    }
                    m_MsgList.Add(SendMessage);
                    M2Share.UserEngine?.WakeMonsterAi(this);
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
        }

        /// <summary>
        /// 发送延时消息
        /// </summary>
        public void SendDelayMsg(TBaseObject BaseObject, int wIdent, int wParam, int lParam1, int lParam2, int lParam3, string sMsg, int dwDelay)
        {
            if (wIdent == Grobal2.RM_DELAYMAGIC)
            {
                int scriptMagicId = CaptureScriptSkillPowerMagicId(BaseObject, sMsg);
                if (ProjectileAuthorityBridge.TrySubmit(
                        this, BaseObject, wParam, lParam1, lParam2, lParam3, scriptMagicId, dwDelay))
                {
                    return;
                }
            }
            SendMessage SendMessage;
            try
            {
                HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
                if (!m_boGhost)
                {
                    SendMessage = new SendMessage
                    {
                        wIdent = wIdent,
                        wParam = wParam,
                        nParam1 = lParam1,
                        nParam2 = lParam2,
                        nParam3 = lParam3,
                        dwDeliveryTime = HUtil32.GetTickCount() + dwDelay,
                        BaseObject = BaseObject,
                        boLateDelivery = true
                    };
                    sMsg = BuildScriptSkillPowerDelayMessage(BaseObject, wIdent, sMsg);
                    if (!string.IsNullOrEmpty(sMsg))
                    {
                        SendMessage.Buff = sMsg;
                    }
                    m_MsgList.Add(SendMessage);
                    M2Share.UserEngine?.WakeMonsterAi(this);
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
        }

        /// <summary>
        /// 发送延时消息
        /// </summary>
        public void SendDelayMsg(int BaseObject, short wIdent, int wParam, int lParam1, int lParam2, int lParam3, string sMsg, int dwDelay)
        {
            SendMessage SendMessage;
            try
            {
                HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
                if (!m_boGhost)
                {
                    SendMessage = new SendMessage
                    {
                        wIdent = wIdent,
                        wParam = wParam,
                        nParam1 = lParam1,
                        nParam2 = lParam2,
                        nParam3 = lParam3,
                        dwDeliveryTime = HUtil32.GetTickCount() + dwDelay,
                        boLateDelivery = true
                    };
                    if (BaseObject == Grobal2.RM_STRUCK)
                    {
                        SendMessage.ObjectId = Grobal2.RM_STRUCK;
                    }
                    else
                    {
                        SendMessage.BaseObject = M2Share.ObjectManager.Get(BaseObject);
                    }
                    if (!string.IsNullOrEmpty(sMsg))
                    {
                        SendMessage.Buff = sMsg;
                    }
                    m_MsgList.Add(SendMessage);
                    M2Share.UserEngine?.WakeMonsterAi(this);
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
        }

        private void SendUpdateDelayMsg(TBaseObject BaseObject, short wIdent, short wParam, int lParam1, int lParam2, int lParam3, string sMsg, int dwDelay)
        {
            SendMessage SendMessage;
            int i;
            HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
            try
            {
                i = 0;
                while (true)
                {
                    if (m_MsgList.Count <= i)
                    {
                        break;
                    }
                    SendMessage = m_MsgList[i];
                    if ((SendMessage.wIdent == wIdent) && (SendMessage.nParam1 == lParam1))
                    {
                        m_MsgList.RemoveAt(i);
                        Dispose(SendMessage);
                        continue;
                    }
                    i++;
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
            SendDelayMsg(BaseObject, wIdent, wParam, lParam1, lParam2, lParam3, sMsg, dwDelay);
        }

        public void SendUpdateMsg(TBaseObject BaseObject, int wIdent, int wParam, int lParam1, int lParam2, int lParam3, string sMsg)
        {
            SendMessage SendMessage;
            int i;
            try
            {
                HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
                i = 0;
                while (true)
                {
                    if (m_MsgList.Count <= i)
                    {
                        break;
                    }
                    SendMessage = m_MsgList[i];
                    if (SendMessage.wIdent == wIdent)
                    {
                        m_MsgList.RemoveAt(i);
                        Dispose(SendMessage);
                        continue;
                    }
                    i++;
                }
            }
            finally
            {

                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
            SendMsg(BaseObject, wIdent, wParam, lParam1, lParam2, lParam3, sMsg);
        }

        public void SendActionMsg(TBaseObject BaseObject, int wIdent, int wParam, int lParam1, int lParam2, int lParam3, string sMsg)
        {
            SendMessage SendMessage;
            int i;
            HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
            try
            {
                i = 0;
                while (true)
                {
                    if (m_MsgList.Count <= i)
                    {
                        break;
                    }
                    SendMessage = m_MsgList[i];
                    if ((SendMessage.wIdent == Grobal2.CM_TURN) || (SendMessage.wIdent == Grobal2.CM_WALK) || (SendMessage.wIdent == Grobal2.CM_SITDOWN) || (SendMessage.wIdent == Grobal2.CM_HORSERUN) || (SendMessage.wIdent == Grobal2.CM_RUN) || (SendMessage.wIdent == Grobal2.CM_HIT) || (SendMessage.wIdent == Grobal2.CM_HEAVYHIT) || (SendMessage.wIdent == Grobal2.CM_BIGHIT) || (SendMessage.wIdent == Grobal2.CM_POWERHIT) || (SendMessage.wIdent == Grobal2.CM_LONGHIT) || (SendMessage.wIdent == Grobal2.CM_WIDEHIT) || (SendMessage.wIdent == Grobal2.CM_FIREHIT))
                    {
                        m_MsgList.RemoveAt(i);
                        Dispose(SendMessage);
                        continue;
                    }
                    i++;
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
            SendMsg(BaseObject, wIdent, wParam, lParam1, lParam2, lParam3, sMsg);
        }

        protected virtual bool GetMessage(ref TProcessMessage Msg)
        {
            bool result = false;
            int I;
            SendMessage SendMessage;
            HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
            try
            {
                I = 0;
                while (m_MsgList.Count > I)
                {
                    if (m_MsgList.Count <= I)
                    {
                        break;
                    }
                    SendMessage = m_MsgList[I];
                    if ((SendMessage.dwDeliveryTime != 0) && (HUtil32.GetTickCount() < SendMessage.dwDeliveryTime))//延时消息
                    {
                        I++;
                        continue;
                    }
                    m_MsgList.RemoveAt(I);
                    Msg = new TProcessMessage();
                    Msg.wIdent = SendMessage.wIdent;
                    Msg.wParam = SendMessage.wParam;
                    Msg.nParam1 = SendMessage.nParam1;
                    Msg.nParam2 = SendMessage.nParam2;
                    Msg.nParam3 = SendMessage.nParam3;
                    if (SendMessage.BaseObject != null)
                    {
                        Msg.BaseObject = SendMessage.BaseObject.ObjectId;
                    }
                    else if (SendMessage.ObjectId > 0)
                    {
                        Msg.BaseObject = SendMessage.ObjectId;
                    }
                    Msg.dwDeliveryTime = SendMessage.dwDeliveryTime;
                    Msg.boLateDelivery = SendMessage.boLateDelivery;
                    if (!string.IsNullOrEmpty(SendMessage.Buff))
                    {
                        Msg.sMsg = SendMessage.Buff;
                    }
                    else
                    {
                        Msg.sMsg = string.Empty;
                    }
                    result = true;
                    break;
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
            return result;
        }

        public bool GetMapBaseObjects(Envirnoment tEnvir, int nX, int nY, int nRage, IList<TBaseObject> rList)
        {
            MapCellinfo MapCellInfo;
            CellObject OSObject;
            TBaseObject BaseObject;
            const string sExceptionMsg = "[Exception] TBaseObject::GetMapBaseObjects";
            if (rList == null)
            {
                return false;
            }
            try
            {
                int nStartX = nX - nRage;
                int nEndX = nX + nRage;
                int nStartY = nY - nRage;
                int nEndY = nY + nRage;
                for (var x = nStartX; x <= nEndX; x++)
                {
                    for (var y = nStartY; y <= nEndY; y++)
                    {
                        var mapCell = false;
                        MapCellInfo = tEnvir.GetMapCellInfo(x, y, ref mapCell);
                        if (mapCell && (MapCellInfo.ObjList != null))
                        {
                            for (var j = 0; j < MapCellInfo.Count; j++)
                            {
                                OSObject = MapCellInfo.ObjList[j];
                                if ((OSObject != null) && (OSObject.CellType == CellType.OS_MOVINGOBJECT))
                                {
                                    BaseObject = OSObject.CellObj as TBaseObject;
                                    if ((BaseObject != null) && (!BaseObject.m_boDeath) && (!BaseObject.m_boGhost))
                                    {
                                        rList.Add(BaseObject);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg);
            }
            return true;
        }

        public void SendRefMsg(int wIdent, int wParam, int nParam1, int nParam2, int nParam3, string sMsg)
        {
            MapCellinfo MapCellInfo;
            CellObject OSObject;
            TBaseObject BaseObject;
            const string sExceptionMsg = "[Exception] TBaseObject::SendRefMsg Name = {0}";
            if (m_PEnvir == null)
            {
                M2Share.ErrorMessage(m_sCharName + " SendRefMsg nil PEnvir ");
                return;
            }
            if (m_boObMode || m_boFixedHideMode)
            {
                SendMsg(this, wIdent, wParam, nParam1, nParam2, nParam3, sMsg); // 如果隐身模式则只发送信息给自己
                return;
            }
            HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
            try
            {
                if (((HUtil32.GetTickCount() - m_SendRefMsgTick) >= 500) || (m_VisibleHumanList.Count == 0))
                {
                    m_SendRefMsgTick = HUtil32.GetTickCount();
                    m_VisibleHumanList.Clear();
                    var nLX = m_nCurrX - M2Share.g_Config.nSendRefMsgRange; // 12
                    var nHX = m_nCurrX + M2Share.g_Config.nSendRefMsgRange; // 12
                    var nLY = m_nCurrY - M2Share.g_Config.nSendRefMsgRange; // 12
                    var nHY = m_nCurrY + M2Share.g_Config.nSendRefMsgRange; // 12
                    for (var nCX = nLX; nCX <= nHX; nCX++)
                    {
                        for (var nCY = nLY; nCY <= nHY; nCY++)
                        {
                            var mapCell = false;
                            MapCellInfo = m_PEnvir.GetMapCellInfo(nCX, nCY, ref mapCell);
                            if (mapCell)
                            {
                                if (MapCellInfo.ObjList != null)
                                {
                                    for (var i = MapCellInfo.Count - 1; i >= 0; i--)
                                    {
                                        OSObject = MapCellInfo.ObjList[i];
                                        if (OSObject != null)
                                        {
                                            if (OSObject.CellType == CellType.OS_MOVINGOBJECT)
                                            {
                                                if ((HUtil32.GetTickCount() - OSObject.dwAddTime) >= 60 * 1000)
                                                {
                                                    OSObject = null;
                                                    MapCellInfo.Remove(i);
                                                    if (MapCellInfo.Count <= 0)
                                                    {
                                                        MapCellInfo.Dispose();
                                                        break;
                                                    }
                                                }
                                                else
                                                {
                                                    try
                                                    {
                                                        BaseObject = OSObject.CellObj as TBaseObject;
                                                        if ((BaseObject != null) && !BaseObject.m_boGhost)
                                                        {
                                                            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                                            {
                                                                BaseObject.SendMsg(this, wIdent, wParam, nParam1, nParam2, nParam3, sMsg);
                                                                m_VisibleHumanList.Add(BaseObject);
                                                            }
                                                            else if (BaseObject.m_boWantRefMsg)
                                                            {
                                                                if ((wIdent == Grobal2.RM_STRUCK) || (wIdent == Grobal2.RM_HEAR) || (wIdent == Grobal2.RM_DEATH))
                                                                {
                                                                    BaseObject.SendMsg(this, wIdent, wParam, nParam1, nParam2, nParam3, sMsg);
                                                                    m_VisibleHumanList.Add(BaseObject);
                                                                }
                                                            }
                                                        }
                                                    }
                                                    catch (Exception e)
                                                    {
                                                        MapCellInfo.Remove(i);
                                                        if (MapCellInfo.Count <= 0)
                                                        {
                                                            MapCellInfo.Dispose();
                                                        }
                                                        M2Share.ErrorMessage(format(sExceptionMsg, m_sCharName));
                                                        M2Share.ErrorMessage(e.Message);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    return;
                }
                for (var nC = 0; nC < m_VisibleHumanList.Count; nC++)
                {
                    BaseObject = m_VisibleHumanList[nC];
                    if (BaseObject.m_boGhost)
                    {
                        continue;
                    }
                    if ((BaseObject.m_PEnvir == m_PEnvir) && (Math.Abs(BaseObject.m_nCurrX - m_nCurrX) < 11) && (Math.Abs(BaseObject.m_nCurrY - m_nCurrY) < 11))
                    {
                        if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                        {
                            BaseObject.SendMsg(this, wIdent, wParam, nParam1, nParam2, nParam3, sMsg);
                        }
                        else if (BaseObject.m_boWantRefMsg)
                        {
                            if ((wIdent == Grobal2.RM_STRUCK) || (wIdent == Grobal2.RM_HEAR) || (wIdent == Grobal2.RM_DEATH))
                            {
                                BaseObject.SendMsg(this, wIdent, wParam, nParam1, nParam2, nParam3, sMsg);
                            }
                        }
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
        }

        public int GetFeatureToLong()
        {
            return GetFeature(null);
        }

        public ushort GetFeatureEx()
        {
            ushort result;
            if (m_boOnHorse)
            {
                result = HUtil32.MakeWord(m_btHorseType, m_btDressEffType);
            }
            else
            {
                result = HUtil32.MakeWord(0, m_btDressEffType);
            }
            return result;
        }

        public int GetFeature(TBaseObject BaseObject)
        {
            int result;
            GoodItem StdItem;
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT || m_btRaceServer == Grobal2.RC_PLAYCLONE)
            {
                if (this is TPlayObject { m_boScriptChangeApprActive: true } playObject)
                {
                    return Grobal2.MakeMonsterFeature(0, m_btMonsterWeapon, playObject.m_wScriptChangeAppr);
                }

                var humanFeatureOverride = this as TPlayObject;
                byte nDress = 0;
                if (humanFeatureOverride is { m_boScriptHumanFeatureOverrideActive: true })
                {
                    nDress = (byte)(humanFeatureOverride.m_btScriptHumanDressShape * 2);
                }
                else if (m_UseItems != null && m_UseItems[Grobal2.U_DRESS] != null && m_UseItems[Grobal2.U_DRESS].wIndex > 0)// 衣服
                {
                    StdItem = M2Share.UserEngine.GetStdItem(m_UseItems[Grobal2.U_DRESS].wIndex);
                    if (StdItem != null)
                    {
                        nDress = (byte)(StdItem.GetItemShape(m_UseItems[Grobal2.U_DRESS]) * 2);
                    }
                }
                nDress += (byte)m_btGender;
                byte nWeapon = 0;
                if (humanFeatureOverride is { m_boScriptHumanFeatureOverrideActive: true })
                {
                    nWeapon = (byte)(humanFeatureOverride.m_btScriptHumanWeaponShape * 2);
                }
                else if (m_UseItems != null && m_UseItems[Grobal2.U_WEAPON] != null && m_UseItems[Grobal2.U_WEAPON].wIndex > 0)// 武器
                {
                    StdItem = M2Share.UserEngine.GetStdItem(m_UseItems[Grobal2.U_WEAPON].wIndex);
                    if (StdItem != null)
                    {
                        nWeapon = (byte)(StdItem.GetItemShape(m_UseItems[Grobal2.U_WEAPON]) * 2);
                    }
                }
                nWeapon += (byte)m_btGender;
                // Delphi client expects Feature.Hair to be the hair style index (sex comes from Dress&1).
                // Including sex here makes clients apply sex twice (hair*2+sex), producing wrong hair/helmet
                // and out-of-range sprite indices.
                byte nHair = m_btHair;
                result = Grobal2.MakeHumanFeature(0, nDress, nWeapon, nHair);
                return result;
            }
            bool bo25 = false;
            if ((BaseObject != null) && BaseObject.m_boRaceImg)
            {
                bo25 = true;
            }
            if (bo25)
            {
                byte nRaceImg = m_btRaceImg;
                byte nAppr = (byte)m_wAppr;
                switch (nAppr)
                {
                    case 0:
                        nRaceImg = 12;
                        nAppr = 5;
                        break;
                    case 1:
                        nRaceImg = 11;
                        nAppr = 9;
                        break;
                    case 160:
                        nRaceImg = 10;
                        nAppr = 0;
                        break;
                    case 161:
                        nRaceImg = 10;
                        nAppr = 1;
                        break;
                    case 162:
                        nRaceImg = 11;
                        nAppr = 6;
                        break;
                    case 163:
                        nRaceImg = 11;
                        nAppr = 3;
                        break;
                }
                result = Grobal2.MakeMonsterFeature(nRaceImg, m_btMonsterWeapon, nAppr);
                return result;
            }
            result = Grobal2.MakeMonsterFeature(m_btRaceImg, m_btMonsterWeapon, m_wAppr);
            return result;
        }

        public int GetCharStatus()
        {
            long nStatus = 0;
            for (int i = m_wStatusTimeArr.GetLowerBound(0); i <= m_wStatusTimeArr.GetUpperBound(0); i++)
            {
                if (m_wStatusTimeArr[i] > 0)
                {
                    nStatus = (0x80000000 >> i) | nStatus;
                }
            }
            var status = (m_nCharStatusEx & 0xFFFFF) | nStatus;
            return status >= int.MaxValue ? 0 : (int)status;
        }

        public void AbilCopyToWAbil()
        {
            m_WAbil = CloneAbility(m_Abil);
        }

        protected static TAbility CloneAbility(TAbility source)
        {
            source ??= new TAbility();
            return new TAbility
            {
                Level = source.Level,
                AC = source.AC,
                MAC = source.MAC,
                DC = source.DC,
                MC = source.MC,
                SC = source.SC,
                HP = source.HP,
                MP = source.MP,
                MaxHP = source.MaxHP,
                MaxMP = source.MaxMP,
                Exp = source.Exp,
                MaxExp = source.MaxExp,
                Weight = source.Weight,
                MaxWeight = source.MaxWeight,
                WearWeight = source.WearWeight,
                MaxWearWeight = source.MaxWearWeight,
                HandWeight = source.HandWeight,
                MaxHandWeight = source.MaxHandWeight
            };
        }

        public virtual void Initialize()
        {
            TUserMagic UserMagic;
            AbilCopyToWAbil();
            for (int i = 0; i < m_MagicList.Count; i++)
            {
                UserMagic = m_MagicList[i];
                if (UserMagic.btLevel >= 4)
                {
                    UserMagic.btLevel = 0;
                }
            }
            m_boAddtoMapSuccess = true;
            if (m_PEnvir.CanWalk(m_nCurrX, m_nCurrY, true) && AddToMap())
            {
                m_boAddtoMapSuccess = false;
            }
            m_nCharStatus = GetCharStatus();
            AddBodyLuck(0);
            LoadSayMsg();
            if (M2Share.g_Config.boMonSayMsg)
            {
                MonsterSayMsg(null, MonStatus.MonGen);
            }
        }

        /// <summary>
        /// 取怪物说话信息列表
        /// </summary>
        private void LoadSayMsg()
        {
            for (var i = 0; i < M2Share.g_MonSayMsgList.Count; i++)
            {
                if (M2Share.g_MonSayMsgList.TryGetValue(m_sCharName, out m_SayMsgList))
                {
                    break;
                }
            }
        }

        public virtual void Disappear()
        {

        }

        public void FeatureChanged()
        {
            SendRefMsg(Grobal2.RM_FEATURECHANGED, GetFeatureEx(), GetFeatureToLong(), 0, 0, "");
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT || m_btRaceServer == Grobal2.RC_PLAYCLONE)
            {
                SendRefMsg(
                    Grobal2.RM_APPEARANCECOLORCHANGED,
                    HUtil32.MakeWord(m_btHairColor, m_btWearColor),
                    GetFeatureToLong(),
                    0,
                    0,
                    BuildAppearanceColorMessage());
            }
        }

        public void SetHairPaletteColor(byte color)
        {
            m_btHairColor = color;
            m_boHairRgbColorActive = false;
            m_btHairColorRed = 0;
            m_btHairColorGreen = 0;
            m_btHairColorBlue = 0;
        }

        public void SetHairRgbColor(byte red, byte green, byte blue)
        {
            m_btHairColor = 0;
            m_boHairRgbColorActive = true;
            m_btHairColorRed = red;
            m_btHairColorGreen = green;
            m_btHairColorBlue = blue;
        }

        public string BuildAppearanceColorMessage()
        {
            return m_boHairRgbColorActive
                ? "HAIRRGB:" + m_btHairColorRed + "," + m_btHairColorGreen + "," + m_btHairColorBlue
                : string.Empty;
        }

        private static string BuildScriptSkillPowerDelayMessage(TBaseObject baseObject, int ident, string message)
        {
            if (ident != Grobal2.RM_DELAYMAGIC
                || !string.IsNullOrEmpty(message)
                || baseObject is not TPlayObject playObject)
            {
                return message ?? string.Empty;
            }

            var magicId = playObject.GetCurrentScriptSkillPowerMagicId();
            return magicId > 0 ? ScriptSkillPowerMessagePrefix + magicId : string.Empty;
        }

        private static int CaptureScriptSkillPowerMagicId(TBaseObject baseObject, string message)
        {
            if (!string.IsNullOrEmpty(message)) return ParseScriptSkillPowerDelayMessage(message);
            return baseObject is TPlayObject playObject
                ? playObject.GetCurrentScriptSkillPowerMagicId()
                : 0;
        }

        private static int ParseScriptSkillPowerDelayMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message)
                || !message.StartsWith(ScriptSkillPowerMessagePrefix, StringComparison.Ordinal))
            {
                return 0;
            }

            return int.TryParse(message[ScriptSkillPowerMessagePrefix.Length..], out var magicId) && magicId > 0
                ? magicId
                : 0;
        }

        public void StatusChanged()
        {
            SendRefMsg(Grobal2.RM_CHARSTATUSCHANGED, m_nHitSpeed, m_nCharStatus, 0, 0, "");
        }

        protected void DisappearA()
        {
            m_PEnvir.DeleteFromMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
            SendRefMsg(Grobal2.RM_DISAPPEAR, 0, 0, 0, 0, "");
        }

        protected void KickException()
        {
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                m_sMapName = M2Share.g_Config.sHomeMap;
                m_nCurrX = M2Share.g_Config.nHomeX;
                m_nCurrY = M2Share.g_Config.nHomeY;
                TPlayObject PlayObject = this as TPlayObject;
                PlayObject.m_boEmergencyClose = true;
            }
            else
            {
                m_boDeath = true;
                m_dwDeathTick = HUtil32.GetTickCount();
                MakeGhost();
            }
        }

        protected bool Walk(int nIdent)
        {
            CellObject OSObject;
            TGateObj GateObj = null;
            TPlayObject PlayObject;
            const string sExceptionMsg = "[Exception] TBaseObject::Walk {0} {1} {2}:{3}";
            bool result = true;
            if (m_PEnvir == null)
            {
                M2Share.ErrorMessage("Walk nil PEnvir");
                return result;
            }
            try
            {
                if (nIdent != Grobal2.RM_TURN && !TryHandlePlayerMapCoordHook())
                {
                    return false;
                }

                bool mapCell = false;
                var MapCellInfo = m_PEnvir.GetMapCellInfo(m_nCurrX, m_nCurrY, ref mapCell);
                if (mapCell && (MapCellInfo.ObjList != null))
                {
                    for (int i = 0; i < MapCellInfo.Count; i++)
                    {
                        OSObject = MapCellInfo.ObjList[i];
                        switch (OSObject.CellType)
                        {
                            case CellType.OS_GATEOBJECT:
                                GateObj = (TGateObj)OSObject.CellObj;
                                if ((GateObj != null))
                                {
                                    if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                                    {
                                        if (m_PEnvir.ArroundDoorOpened(m_nCurrX, m_nCurrY))
                                        {
                                            if ((!GateObj.DEnvir.Flag.boNEEDHOLE) || (M2Share.EventManager.GetEvent(m_PEnvir, m_nCurrX, m_nCurrY, Grobal2.ET_DIGOUTZOMBI) != null))
                                            {
                                                if (M2Share.nServerIndex == GateObj.DEnvir.nServerIndex)
                                                {
                                                    if (!EnterAnotherMap(GateObj.DEnvir, GateObj.nDMapX, GateObj.nDMapY))
                                                    {
                                                        result = false;
                                                    }
                                                }
                                                else
                                                {
                                                    DisappearA();
                                                    m_bo316 = true;
                                                    PlayObject = this as TPlayObject;
                                                    PlayObject.m_sSwitchMapName = GateObj.DEnvir.sMapName;
                                                    PlayObject.m_nSwitchMapX = GateObj.nDMapX;
                                                    PlayObject.m_nSwitchMapY = GateObj.nDMapY;
                                                    PlayObject.m_boSwitchData = true;
                                                    PlayObject.m_nServerIndex = GateObj.DEnvir.nServerIndex;
                                                    PlayObject.m_boEmergencyClose = true;
                                                    PlayObject.m_boReconnection = true;
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        result = false;
                                    }
                                }
                                break;
                            case CellType.OS_EVENTOBJECT:
                                {
                                    Event __Event = null;
                                    if (((Event)OSObject.CellObj).m_OwnBaseObject != null)
                                    {
                                        __Event = (Event)OSObject.CellObj;
                                    }
                                    if (__Event != null)
                                    {
                                        if (__Event.m_OwnBaseObject.IsProperTarget(this))
                                        {
                                            SendMsg(__Event.m_OwnBaseObject, Grobal2.RM_MAGSTRUCK_MINE, 0, __Event.m_nDamage, 0, 0, "");
                                        }
                                    }
                                    if (this is TPlayObject eventPlayer)
                                    {
                                        M2Share.RuntimeServices.ItemEvents?.TriggerItemEvent(
                                            eventPlayer,
                                            "*",
                                            0,
                                            GameSvr.Scripting.ItemEventTypes.MapTouch,
                                            "map-touch",
                                            m_PEnvir,
                                            m_sMapName);
                                    }
                                    break;
                                }
                            case CellType.OS_MAPEVENT:
                                break;
                            case CellType.OS_DOOR:
                                break;
                            case CellType.OS_ROON:
                                break;
                        }
                    }
                }
                if (result)
                {
                    SendRefMsg(nIdent, m_btDirection, m_nCurrX, m_nCurrY, 0, "");
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(format(sExceptionMsg, new object[] { m_sCharName, m_sMapName, m_nCurrX, m_nCurrY }));
                M2Share.ErrorMessage(e.Message);
            }
            return result;
        }

        /// <summary>
        /// 切换地图
        /// </summary>
        private bool EnterAnotherMap(Envirnoment Envir, int nDMapX, int nDMapY)
        {
            bool result = false;
            Envirnoment OldEnvir;
            int nOldX;
            int nOldY;
            TUserCastle Castle;
            const string sExceptionMsg7 = "[Exception] TBaseObject::EnterAnotherMap";
            try
            {
                if (m_Abil.Level < Envir.nRequestLevel)
                {
                    SysMsg($"需要 {Envir.Flag.nL - 1} 级以上才能进入 {Envir.sMapDesc}", MsgColor.Red, MsgType.Hint);
                    return false;
                }
                if (Envir.QuestNPC != null)
                {
                    ((Merchant)Envir.QuestNPC).Click(this as TPlayObject);
                }
                if (Envir.Flag.nNEEDSETONFlag >= 0)
                {
                    if (GetQuestFalgStatus(Envir.Flag.nNEEDSETONFlag) != Envir.Flag.nNeedONOFF)
                    {
                        return false;
                    }
                }
                var mapCell = false;
                Envir.GetMapCellInfo(nDMapX, nDMapY, ref mapCell);
                if (!mapCell)
                {
                    return false;
                }
                Castle = M2Share.CastleManager.IsCastlePalaceEnvir(Envir);
                if ((Castle != null) && (m_btRaceServer == Grobal2.RC_PLAYOBJECT))
                {
                    if (!Castle.CheckInPalace(m_nCurrX, m_nCurrY, this))
                    {
                        return false;
                    }
                }
                if (Envir.Flag.boNOHORSE)
                {
                    m_boOnHorse = false;
                }
                OldEnvir = m_PEnvir;
                nOldX = m_nCurrX;
                nOldY = m_nCurrY;
                DisappearA();
                m_VisibleHumanList.Clear();
                for (var i = 0; i < m_VisibleItems.Count; i++)
                {
                    m_VisibleItems[i] = null;
                }
                m_VisibleItems.Clear();
                m_VisibleEvents.Clear();
                for (var i = 0; i < m_VisibleActors.Count; i++)
                {
                    m_VisibleActors[i] = null;
                }
                m_VisibleActors.Clear();
                SendMsg(this, Grobal2.RM_CLEAROBJECTS, 0, 0, 0, 0, "");
                m_PEnvir = Envir;
                m_sMapName = Envir.sMapName;
                m_sMapFileName = Envir.m_sMapFileName;
                m_nCurrX = (short)nDMapX;
                m_nCurrY = (short)nDMapY;
                SendMsg(this, Grobal2.RM_CHANGEMAP, 0, 0, 0, 0, Envir.m_sMapFileName);
                if (AddToMap())
                {
                    if (this is TPlayObject playObject && playObject.m_nMval != null)
                    {
                        Array.Clear(playObject.m_nMval, 0, playObject.m_nMval.Length);
                    }
                    m_dwMapMoveTick = HUtil32.GetTickCount();
                    m_bo316 = true;
                    result = true;
                }
                else
                {
                    m_PEnvir = OldEnvir;
                    m_nCurrX = (short)nOldX;
                    m_nCurrY = (short)nOldY;
                    m_PEnvir.AddToMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
                }
                OnEnvirnomentChanged();
                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)  // 复位泡点，及金币，时间
                {
                    (this as TPlayObject).m_dwIncGamePointTick = HUtil32.GetTickCount();
                    (this as TPlayObject).m_dwIncGameGoldTick = HUtil32.GetTickCount();
                    (this as TPlayObject).m_dwAutoGetExpTick = HUtil32.GetTickCount();
                }
                if (m_PEnvir.Flag.boFight3Zone && (m_PEnvir.Flag.boFight3Zone != OldEnvir.Flag.boFight3Zone))
                {
                    RefShowName();
                }
            }
            catch
            {
                M2Share.ErrorMessage(sExceptionMsg7);
            }
            return result;
        }

        protected void TurnTo(byte nDir)
        {
            m_btDirection = nDir;
            SendRefMsg(Grobal2.RM_TURN, nDir, m_nCurrX, m_nCurrY, 0, "");
        }

        public void SysMsg(string sMsg, MsgColor MsgColor, MsgType MsgType)
        {
            if (M2Share.g_Config.boShowPreFixMsg)
            {
                switch (MsgType)
                {
                    case MsgType.Mon:
                        sMsg = M2Share.g_Config.sMonSayMsgpreFix + sMsg;
                        break;
                    case MsgType.Hint:
                        sMsg = M2Share.g_Config.sHintMsgPreFix + sMsg;
                        break;
                    case MsgType.GM:
                        sMsg = M2Share.g_Config.sGMRedMsgpreFix + sMsg;
                        break;
                    case MsgType.System:
                        sMsg = M2Share.g_Config.sSysMsgPreFix + sMsg;
                        break;
                    case MsgType.Cust:
                        sMsg = M2Share.g_Config.sCustMsgpreFix + sMsg;
                        break;
                    case MsgType.Castle:
                        sMsg = M2Share.g_Config.sCastleMsgpreFix + sMsg;
                        break;
                }
            }

            if (MsgType == MsgType.Notice)// 如果发的是公告
            {
                string str = string.Empty;
                string FColor = string.Empty;
                string BColor = string.Empty;
                string nTime = string.Empty;
                if (sMsg[0] == '[')// 顶部滚动公告
                {
                    sMsg = HUtil32.ArrestStringEx(sMsg, '[', ']', ref str);
                    BColor = HUtil32.GetValidStrCap(str, ref FColor, new string[] { "," });
                    if (M2Share.g_Config.boShowPreFixMsg)
                    {
                        sMsg = M2Share.g_Config.sLineNoticePreFix + sMsg;
                    }
                    SendMsg(this, Grobal2.RM_MOVEMESSAGE, 0, HUtil32.Str_ToInt(FColor, 255), HUtil32.Str_ToInt(BColor, 255), 0, sMsg);
                }
                else if (sMsg[0] == '<')// 聊天框彩色公告
                {
                    sMsg = HUtil32.ArrestStringEx(sMsg, '<', '>', ref str);
                    BColor = HUtil32.GetValidStrCap(str, ref FColor, new string[] { "," });
                    if (M2Share.g_Config.boShowPreFixMsg)
                    {
                        sMsg = M2Share.g_Config.sLineNoticePreFix + sMsg;
                    }
                    SendMsg(this, Grobal2.RM_SYSMESSAGE, 0, HUtil32.Str_ToInt(FColor, 255), HUtil32.Str_ToInt(BColor, 255), 0, sMsg);
                }
                else if (sMsg[0] == '{')// 屏幕居中公告
                {
                    sMsg = HUtil32.ArrestStringEx(sMsg, '{', '}', ref str);
                    str = HUtil32.GetValidStrCap(str, ref FColor, new string[] { "," });
                    str = HUtil32.GetValidStrCap(str, ref BColor, new string[] { "," });
                    str = HUtil32.GetValidStrCap(str, ref nTime, new string[] { "," });
                    if (M2Share.g_Config.boShowPreFixMsg)
                    {
                        sMsg = M2Share.g_Config.sLineNoticePreFix + sMsg;
                    }
                    SendMsg(this, Grobal2.RM_MOVEMESSAGE, 1, HUtil32.Str_ToInt(FColor, 255), HUtil32.Str_ToInt(BColor, 255), HUtil32.Str_ToInt(nTime, 0), sMsg);
                }
                else
                {
                    switch (MsgColor)
                    {
                        case MsgColor.Red:// 控制公告的颜色
                            if (M2Share.g_Config.boShowPreFixMsg)
                            {
                                sMsg = M2Share.g_Config.sLineNoticePreFix + sMsg;
                            }
                            SendMsg(this, Grobal2.RM_SYSMESSAGE, 0, M2Share.g_Config.btRedMsgFColor, M2Share.g_Config.btRedMsgBColor, 0, sMsg);
                            break;
                        case MsgColor.Green:
                            if (M2Share.g_Config.boShowPreFixMsg)
                            {
                                sMsg = M2Share.g_Config.sLineNoticePreFix + sMsg;
                            }
                            SendMsg(this, Grobal2.RM_SYSMESSAGE, 0, M2Share.g_Config.btGreenMsgFColor, M2Share.g_Config.btGreenMsgBColor, 0, sMsg);
                            break;
                        case MsgColor.Blue:
                            if (M2Share.g_Config.boShowPreFixMsg)
                            {
                                sMsg = M2Share.g_Config.sLineNoticePreFix + sMsg;
                            }
                            SendMsg(this, Grobal2.RM_SYSMESSAGE, 0, M2Share.g_Config.btBlueMsgFColor, M2Share.g_Config.btBlueMsgBColor, 0, sMsg);
                            break;
                    }
                }
            }
            else
            {
                switch (MsgColor)
                {
                    case MsgColor.Green:
                        SendMsg(this, Grobal2.RM_SYSMESSAGE, 0, M2Share.g_Config.btGreenMsgFColor, M2Share.g_Config.btGreenMsgBColor, 0, sMsg);
                        break;
                    case MsgColor.Blue:
                        SendMsg(this, Grobal2.RM_SYSMESSAGE, 0, M2Share.g_Config.btBlueMsgFColor, M2Share.g_Config.btBlueMsgBColor, 0, sMsg);
                        break;
                    default:
                        if (MsgType == MsgType.Cust)
                        {
                            SendMsg(this, Grobal2.RM_SYSMESSAGE, 0, M2Share.g_Config.btCustMsgFColor, M2Share.g_Config.btCustMsgBColor, 0, sMsg);
                        }
                        else
                        {
                            SendMsg(this, Grobal2.RM_SYSMESSAGE, 0, M2Share.g_Config.btRedMsgFColor, M2Share.g_Config.btRedMsgBColor, 0, sMsg);
                        }
                        break;
                }
            }
        }

        /// <summary>
        /// 怪物说话
        /// </summary>
        /// <param name="AttackBaseObject"></param>
        /// <param name="MonStatus"></param>
        protected void MonsterSayMsg(TBaseObject AttackBaseObject, MonStatus MonStatus)
        {
            if (m_SayMsgList == null)
            {
                return;
            }
            if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                return;
            }
            string sAttackName = string.Empty;
            if (AttackBaseObject != null)
            {
                if ((AttackBaseObject.m_btRaceServer != Grobal2.RC_PLAYOBJECT) && (AttackBaseObject.m_Master == null))
                {
                    return;
                }
                if (AttackBaseObject.m_Master != null)
                {
                    sAttackName = AttackBaseObject.m_Master.m_sCharName;
                }
                else
                {
                    sAttackName = AttackBaseObject.m_sCharName;
                }
            }
            TMonSayMsg MonSayMsg = null;
            string sMsg = string.Empty;
            for (var i = 0; i < m_SayMsgList.Count; i++)
            {
                MonSayMsg = m_SayMsgList[i];
                sMsg = MonSayMsg.sSayMsg.Replace("%s", M2Share.FilterShowName(m_sCharName));
                sMsg = sMsg.Replace("%d", sAttackName);
                if ((MonSayMsg.State == MonStatus) && (M2Share.RandomNumber.Random(MonSayMsg.nRate) == 0))
                {
                    if (MonStatus == MonStatus.MonGen)
                    {
                        M2Share.UserEngine.SendBroadCastMsg(sMsg, MsgType.Mon);
                        break;
                    }
                    if (MonSayMsg.Color == MsgColor.White)
                    {
                        ProcessSayMsg(sMsg);
                    }
                    else
                    {
                        AttackBaseObject.SysMsg(sMsg, MonSayMsg.Color, MsgType.Mon);
                    }
                    break;
                }
            }
        }

        public void SendGroupText(string sMsg)
        {
            TPlayObject PlayObject;
            sMsg = M2Share.g_Config.sGroupMsgPreFix + sMsg;
            if (m_GroupOwner != null)
            {
                for (int i = 0; i < m_GroupOwner.m_GroupMembers.Count; i++)
                {
                    PlayObject = m_GroupOwner.m_GroupMembers[i];
                    PlayObject.SendMsg(this, Grobal2.RM_GROUPMESSAGE, 0, M2Share.g_Config.btGroupMsgFColor, M2Share.g_Config.btGroupMsgBColor, 0, sMsg);
                }
            }
        }

        /// <summary>
        /// 设置肉的品质
        /// </summary>
        protected void ApplyMeatQuality()
        {
            for (int i = 0; i < m_ItemList.Count; i++)
            {
                var UserItem = m_ItemList[i];
                var StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                if (StdItem != null)
                {
                    if (StdItem.StdMode == 40)
                    {
                        UserItem.Dura = m_nMeatQuality;
                    }
                }
            }
        }

        protected bool TakeBagItems(TBaseObject BaseObject)
        {
            bool result = false;
            TUserItem UserItem;
            TPlayObject PlayObject;
            while (true)
            {
                if (BaseObject.m_ItemList.Count <= 0)
                {
                    break;
                }
                UserItem = BaseObject.m_ItemList[0];
                if (!AddItemToBag(UserItem))
                {
                    break;
                }
                if (this is TPlayObject)
                {
                    PlayObject = this as TPlayObject;
                    PlayObject.SendAddItem(UserItem);
                    result = true;
                }
                BaseObject.m_ItemList.RemoveAt(0);
            }
            return result;
        }

        /// <summary>
        /// 散落金币
        /// </summary>
        /// <param name="GoldOfCreat"></param>
        private void ScatterGolds(TBaseObject GoldOfCreat)
        {
            int I;
            int nGold;
            if (m_nGold > 0)
            {
                I = 0;
                while (true)
                {
                    if (m_nGold > M2Share.g_Config.nMonOneDropGoldCount)
                    {
                        nGold = M2Share.g_Config.nMonOneDropGoldCount;
                        m_nGold = m_nGold - M2Share.g_Config.nMonOneDropGoldCount;
                    }
                    else
                    {
                        nGold = m_nGold;
                        m_nGold = 0;
                    }
                    if (nGold > 0)
                    {
                        if (!DropGoldDown(nGold, true, GoldOfCreat, this))
                        {
                            m_nGold = m_nGold + nGold;
                            break;
                        }
                    }
                    else
                    {
                        break;
                    }
                    I++;
                    if (I >= 17)
                    {
                        break;
                    }
                }
                GoldChanged();
            }
        }

        public void SetLastHiter(TBaseObject BaseObject)
        {
            m_LastHiter = BaseObject;
            m_LastHiterTick = HUtil32.GetTickCount();
            if (m_ExpHitter == null)
            {
                m_ExpHitter = BaseObject;
                m_ExpHitterTick = HUtil32.GetTickCount();
            }
            else
            {
                if (m_ExpHitter == BaseObject)
                {
                    m_ExpHitterTick = HUtil32.GetTickCount();
                }
            }
        }

        public void SetPKFlag(TBaseObject BaseObject)
        {
            if ((PKLevel() < 2) && (BaseObject.PKLevel() < 2) && (!m_PEnvir.Flag.boFightZone) && (!m_PEnvir.Flag.boFight3Zone) && !m_boPKFlag)
            {
                BaseObject.m_dwPKTick = HUtil32.GetTickCount();
                if (!BaseObject.m_boPKFlag)
                {
                    BaseObject.m_boPKFlag = true;
                    BaseObject.RefNameColor();
                }
            }
        }

        public bool IsGoodKilling(TBaseObject cert)
        {
            return cert.m_boPKFlag;
        }

        public bool IsAttackTarget_sub_4C88E4()
        {
            return true;
        }

        /// <summary>
        /// 是否可以攻击的目标
        /// </summary>
        /// <param name="BaseObject"></param>
        /// <returns></returns>
        public virtual bool IsAttackTarget(TBaseObject BaseObject)
        {
            bool result = false;
            if ((BaseObject == null) || (BaseObject == this))
            {
                return result;
            }
            if (m_btRaceServer >= Grobal2.RC_ANIMAL)
            {
                if (m_Master != null)
                {
                    if ((m_Master.m_LastHiter == BaseObject) || (m_Master.m_ExpHitter == BaseObject) || (m_Master.m_TargetCret == BaseObject))
                    {
                        result = true;
                    }
                    if (BaseObject.m_TargetCret != null)
                    {
                        if ((BaseObject.m_TargetCret == m_Master) || (BaseObject.m_TargetCret.m_Master == m_Master) && (BaseObject.m_btRaceServer != Grobal2.RC_PLAYOBJECT))
                        {
                            result = true;
                        }
                    }
                    if ((BaseObject.m_TargetCret == this) && (BaseObject.m_btRaceServer >= Grobal2.RC_ANIMAL))
                    {
                        result = true;
                    }
                    if (BaseObject.m_Master != null)
                    {
                        if ((BaseObject.m_Master == m_Master.m_LastHiter) || (BaseObject.m_Master == m_Master.m_TargetCret))
                        {
                            result = true;
                        }
                    }
                    if (BaseObject.m_Master == m_Master)
                    {
                        result = false;
                    }
                    if (BaseObject.m_boHolySeize)
                    {
                        result = false;
                    }
                    if (m_Master.m_boSlaveRelax)
                    {
                        result = false;
                    }
                    if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                    {
                        if (BaseObject.InSafeZone())
                        {
                            result = false;
                        }
                    }
                    BreakCrazyMode();
                }
                else
                {
                    if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                    {
                        result = true;
                    }
                    if ((m_btRaceServer > Grobal2.RC_PEACENPC) && (m_btRaceServer < Grobal2.RC_ANIMAL))
                    {
                        result = true;
                    }
                    if (BaseObject.m_Master != null)
                    {
                        result = true;
                    }
                }
                if (m_boCrazyMode && ((BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT) || (BaseObject.m_btRaceServer > Grobal2.RC_PEACENPC)))
                {
                    result = true;
                }
                if (m_boNastyMode && ((BaseObject.m_btRaceServer < Grobal2.RC_NPC) || (BaseObject.m_btRaceServer > Grobal2.RC_PEACENPC)))
                {
                    result = true;
                }
            }
            else
            {
                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                {
                    switch (m_btAttatckMode)
                    {
                        case M2Share.HAM_ALL:
                            if ((BaseObject.m_btRaceServer < Grobal2.RC_NPC) || (BaseObject.m_btRaceServer > Grobal2.RC_PEACENPC))
                            {
                                result = true;
                            }
                            if (M2Share.g_Config.boNonPKServer)
                            {
                                result = IsAttackTarget_sub_4C88E4();
                            }
                            break;
                        case M2Share.HAM_PEACE:
                            if (BaseObject.m_btRaceServer >= Grobal2.RC_ANIMAL)
                            {
                                result = true;
                            }
                            break;
                        case M2Share.HAM_DEAR:
                            if (BaseObject != (this as TPlayObject).m_DearHuman)
                            {
                                result = true;
                            }
                            break;
                        case M2Share.HAM_MASTER:
                            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                            {
                                result = true;
                                if ((this as TPlayObject).m_boMaster)
                                {
                                    for (var i = 0; i < (this as TPlayObject).m_MasterList.Count; i++)
                                    {
                                        if ((this as TPlayObject).m_MasterList[i] == BaseObject)
                                        {
                                            result = false;
                                            break;
                                        }
                                    }
                                }
                                if ((BaseObject as TPlayObject).m_boMaster)
                                {
                                    for (var i = 0; i < (BaseObject as TPlayObject).m_MasterList.Count; i++)
                                    {
                                        if ((BaseObject as TPlayObject).m_MasterList[i] == this)
                                        {
                                            result = false;
                                            break;
                                        }
                                    }
                                }
                            }
                            else
                            {
                                result = true;
                            }
                            break;
                        case M2Share.HAM_GROUP:
                            if ((BaseObject.m_btRaceServer < Grobal2.RC_NPC) || (BaseObject.m_btRaceServer > Grobal2.RC_PEACENPC))
                            {
                                result = true;
                            }
                            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                            {
                                if (IsGroupMember(BaseObject))
                                {
                                    result = false;
                                }
                            }
                            if (M2Share.g_Config.boNonPKServer)
                            {
                                result = IsAttackTarget_sub_4C88E4();
                            }
                            break;
                        case M2Share.HAM_GUILD:
                            if ((BaseObject.m_btRaceServer < Grobal2.RC_NPC) || (BaseObject.m_btRaceServer > Grobal2.RC_PEACENPC))
                            {
                                result = true;
                            }
                            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                            {
                                if (m_MyGuild != null)
                                {
                                    if (m_MyGuild.IsMember(BaseObject.m_sCharName))
                                    {
                                        result = false;
                                    }
                                    if (m_boGuildWarArea && (BaseObject.m_MyGuild != null))
                                    {
                                        if (m_MyGuild.IsAllyGuild(BaseObject.m_MyGuild))
                                        {
                                            result = false;
                                        }
                                    }
                                }
                            }
                            if (M2Share.g_Config.boNonPKServer)
                            {
                                result = IsAttackTarget_sub_4C88E4();
                            }
                            break;
                        case M2Share.HAM_PKATTACK:
                            if ((BaseObject.m_btRaceServer < Grobal2.RC_NPC) || (BaseObject.m_btRaceServer > Grobal2.RC_PEACENPC))
                            {
                                result = true;
                            }
                            if (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                            {
                                if (PKLevel() >= 2)
                                {
                                    if (BaseObject.PKLevel() < 2)
                                    {
                                        result = true;
                                    }
                                    else
                                    {
                                        result = false;
                                    }
                                }
                                else
                                {
                                    if (BaseObject.PKLevel() >= 2)
                                    {
                                        result = true;
                                    }
                                    else
                                    {
                                        result = false;
                                    }
                                }
                            }
                            if (M2Share.g_Config.boNonPKServer)
                            {
                                result = IsAttackTarget_sub_4C88E4();
                            }
                            break;
                    }
                }
                else
                {
                    result = true;
                }
            }
            if (BaseObject.m_boAdminMode || BaseObject.m_boStoneMode)
            {
                result = false;
            }
            if (result && !IsScriptNationAttackAllowed(this, BaseObject))
            {
                result = false;
            }
            return result;
        }

        public virtual bool IsProperTarget(TBaseObject BaseObject)
        {
            bool result = IsAttackTarget(BaseObject);
            if (result)
            {
                if ((m_btRaceServer == Grobal2.RC_PLAYOBJECT) && (BaseObject.m_btRaceServer == Grobal2.RC_PLAYOBJECT))
                {
                    result = IsProtectTarget(BaseObject);
                }
            }
            if ((BaseObject != null) && (m_btRaceServer == Grobal2.RC_PLAYOBJECT) && (BaseObject.m_Master != null) && (BaseObject.m_btRaceServer != Grobal2.RC_PLAYOBJECT))
            {
                if (BaseObject.m_Master == this)
                {
                    if (m_btAttatckMode != M2Share.HAM_ALL)
                    {
                        result = false;
                    }
                }
                else
                {
                    result = IsAttackTarget(BaseObject.m_Master);
                    if (InSafeZone() || BaseObject.InSafeZone())
                    {
                        result = false;
                    }
                }
            }
            if (result && !IsScriptNationAttackAllowed(this, BaseObject))
            {
                result = false;
            }
            return result;
        }

        private static bool IsScriptNationAttackAllowed(TBaseObject attacker, TBaseObject target)
        {
            if (attacker == null || target == null)
            {
                return true;
            }

            var attackerNation = attacker.m_nScriptNationId;
            var targetNation = target.m_nScriptNationId;
            if (attackerNation <= 0 || targetNation <= 0)
            {
                return true;
            }

            var attackerIsMonster = IsScriptNationMonster(attacker);
            var targetIsMonster = IsScriptNationMonster(target);
            var attackerIsPlayer = attacker.m_btRaceServer == Grobal2.RC_PLAYOBJECT;
            var targetIsPlayer = target.m_btRaceServer == Grobal2.RC_PLAYOBJECT;
            var sameNation = attackerNation == targetNation;

            if (attackerIsMonster && targetIsPlayer && sameNation)
            {
                return attacker.m_boScriptNationCanAttackSameNationPlayer;
            }

            if (attackerIsPlayer && targetIsMonster && sameNation)
            {
                return target.m_boScriptNationCanBeAttackedBySameNationPlayer;
            }

            if (attackerIsMonster && targetIsMonster)
            {
                if (sameNation)
                {
                    return attacker.m_boScriptNationCanAttackSameNationMonster;
                }

                return attacker.m_boScriptNationDifferentNationMonsterCanPk
                    && target.m_boScriptNationDifferentNationMonsterCanPk;
            }

            return true;
        }

        private static bool IsScriptNationMonster(TBaseObject baseObject)
        {
            return baseObject.m_btRaceServer >= Grobal2.RC_ANIMAL;
        }

        protected void WeightChanged()
        {
            m_WAbil.Weight = RecalcBagWeight();
            SendUpdateMsg(this, Grobal2.RM_WEIGHTCHANGED, 0, 0, 0, 0, "");
        }

        public bool InSafeZone()
        {
            int nSafeX;
            int nSafeY;
            if (m_PEnvir == null)
            {
                return true;
            }
            var result = m_PEnvir.Flag.boSAFE;
            if (result)
            {
                return true;
            }
            if ((m_PEnvir.sMapName != M2Share.g_Config.sRedHomeMap) || (Math.Abs(m_nCurrX - M2Share.g_Config.nRedHomeX) > M2Share.g_Config.nSafeZoneSize) || (Math.Abs(m_nCurrY - M2Share.g_Config.nRedHomeY) > M2Share.g_Config.nSafeZoneSize))
            {
                result = false;
            }
            else
            {
                result = true;
            }
            if (result)
            {
                return result;
            }
            for (int i = 0; i < M2Share.StartPointList.Count; i++)
            {
                if (M2Share.StartPointList[i].m_sMapName == m_PEnvir.sMapName)
                {
                    if (M2Share.StartPointList[i] != null)
                    {
                        nSafeX = M2Share.StartPointList[i].m_nCurrX;
                        nSafeY = M2Share.StartPointList[i].m_nCurrY;
                        if ((Math.Abs(m_nCurrX - nSafeX) <= M2Share.g_Config.nSafeZoneSize) && (Math.Abs(m_nCurrY - nSafeY) <= M2Share.g_Config.nSafeZoneSize))
                        {
                            result = true;
                        }
                    }
                }
            }
            return result;
        }

        public bool InSafeZone(Envirnoment Envir, int nX, int nY)
        {
            int nSafeX;
            int nSafeY;
            if (m_PEnvir == null)
            {
                return true;
            }
            bool result = m_PEnvir.Flag.boSAFE;
            if (result)
            {
                return true;
            }
            if ((Envir.sMapName != M2Share.g_Config.sRedHomeMap) || (Math.Abs(nX - M2Share.g_Config.nRedHomeX) > M2Share.g_Config.nSafeZoneSize) || (Math.Abs(nY - M2Share.g_Config.nRedHomeY) > M2Share.g_Config.nSafeZoneSize))
            {
                result = false;
            }
            else
            {
                return true;
            }
            for (int i = 0; i < M2Share.StartPointList.Count; i++)
            {
                if (M2Share.StartPointList[i].m_sMapName == Envir.sMapName)
                {
                    if (M2Share.StartPointList[i] != null)
                    {
                        nSafeX = M2Share.StartPointList[i].m_nCurrX;
                        nSafeY = M2Share.StartPointList[i].m_nCurrY;
                        if ((Math.Abs(nX - nSafeX) <= M2Share.g_Config.nSafeZoneSize) && (Math.Abs(nY - nSafeY) <= M2Share.g_Config.nSafeZoneSize))
                        {
                            result = true;
                        }
                    }
                }
            }
            return result;
        }

        public void OpenHolySeizeMode(int dwInterval)
        {
            m_boHolySeize = true;
            m_dwHolySeizeTick = HUtil32.GetTickCount();
            m_dwHolySeizeInterval = dwInterval;
            RefNameColor();
        }

        public void BreakHolySeizeMode()
        {
            m_boHolySeize = false;
            RefNameColor();
        }

        public void OpenCrazyMode(int nTime)
        {
            m_boCrazyMode = true;
            m_dwCrazyModeTick = HUtil32.GetTickCount();
            m_dwCrazyModeInterval = nTime * 1000;
            RefNameColor();
        }

        public void BreakCrazyMode()
        {
            if (m_boCrazyMode)
            {
                m_boCrazyMode = false;
                RefNameColor();
            }
        }

        private void LeaveGroup()
        {
            const string sExitGropMsg = "{0} 已经退出了本组.";
            if (this is TPlayObject playObject)
            {
                playObject.TryRunGroupFunctionLabel("@LeaveGroup");
            }
            SendGroupText(format(sExitGropMsg, m_sCharName));
            m_GroupOwner = null;
            SendMsg(this, Grobal2.RM_GROUPCANCEL, 0, 0, 0, 0, "");
        }

        protected TUserMagic GetMagicInfo(int nMagicID)
        {
            TUserMagic result = null;
            TUserMagic UserMagic;
            for (int i = 0; i < m_MagicList.Count; i++)
            {
                UserMagic = m_MagicList[i];
                if (UserMagic.MagicInfo.wMagicID == nMagicID)
                {
                    result = UserMagic;
                    break;
                }
            }
            return result;
        }

        public void TrainSkill(TUserMagic UserMagic, int nTranPoint)
        {
            if (m_boFastTrain)
            {
                nTranPoint = nTranPoint * 3;
            }
            if (m_nSkillGainRatePercent > 0)
            {
                nTranPoint += HUtil32.Round(nTranPoint * (m_nSkillGainRatePercent / 100.0));
            }
            UserMagic.nTranPoint += nTranPoint;
        }

        private void TryDropRatedExtraItem(TUserItem sourceItem, int scatterRange, bool dieDrop, TBaseObject owner, TBaseObject dropper)
        {
            if (!dieDrop || sourceItem == null || owner == null || owner.m_nItemDropRatePercent == 0 || dropper == null || dropper.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                return;
            }

            var extraCount = RollExtraDropCount(owner.m_nItemDropRatePercent);
            for (var i = 0; i < extraCount; i++)
            {
                var extraItem = new TUserItem(sourceItem)
                {
                    MakeIndex = M2Share.GetItemNumber(),
                    btValue = sourceItem.btValue == null ? new byte[14] : (byte[])sourceItem.btValue.Clone()
                };
                DropItemDown(extraItem, scatterRange, false, owner, dropper);
            }
        }

        private void TryDropScriptKillMonBurstExtraItem(TUserItem sourceItem, int scatterRange, bool dieDrop, TBaseObject owner, TBaseObject dropper)
        {
            var rate = GetScriptKillMonBurstRate(owner, dropper);
            if (!dieDrop || sourceItem == null || rate <= 100)
            {
                return;
            }

            var extraCount = RollExtraDropCount(rate - 100);
            for (var i = 0; i < extraCount; i++)
            {
                var extraItem = new TUserItem(sourceItem)
                {
                    MakeIndex = M2Share.GetItemNumber(),
                    btValue = sourceItem.btValue == null ? new byte[14] : (byte[])sourceItem.btValue.Clone()
                };
                DropItemDown(extraItem, scatterRange, false, owner, dropper);
            }
        }

        private static int ApplyGoldDropRate(int gold, bool dieDrop, TBaseObject owner, TBaseObject dropper)
        {
            gold = ApplyScriptKillMonBurstGoldRate(gold, dieDrop, owner, dropper);
            if (!dieDrop || gold <= 0 || owner == null || owner.m_nGoldDropRatePercent == 0 || dropper == null || dropper.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                return gold;
            }

            var extraProduct = (long)gold * owner.m_nGoldDropRatePercent;
            var extraGold = extraProduct / 100;
            var remainder = extraProduct % 100;
            if (remainder > 0 && M2Share.RandomNumber.Random(100) < remainder)
            {
                extraGold++;
            }

            return (int)Math.Min(int.MaxValue, gold + extraGold);
        }

        private static bool ShouldDropScriptKillMonBurstBaseItem(bool dieDrop, TBaseObject owner, TBaseObject dropper)
        {
            var rate = GetScriptKillMonBurstRate(owner, dropper);
            if (!dieDrop || rate >= 100)
            {
                return true;
            }

            if (rate <= 0)
            {
                return false;
            }

            return M2Share.RandomNumber.Random(100) < rate;
        }

        private static int ApplyScriptKillMonBurstGoldRate(int gold, bool dieDrop, TBaseObject owner, TBaseObject dropper)
        {
            var rate = GetScriptKillMonBurstRate(owner, dropper);
            if (!dieDrop || gold <= 0 || rate == 100)
            {
                return gold;
            }

            if (rate <= 0)
            {
                return 0;
            }

            var product = (long)gold * rate;
            var ratedGold = product / 100;
            var remainder = product % 100;
            if (remainder > 0 && M2Share.RandomNumber.Random(100) < remainder)
            {
                ratedGold++;
            }

            return (int)Math.Min(int.MaxValue, ratedGold);
        }

        private static int GetScriptKillMonBurstRate(TBaseObject owner, TBaseObject dropper)
        {
            if (dropper == null || dropper.m_btRaceServer == Grobal2.RC_PLAYOBJECT || owner is not TPlayObject playObject)
            {
                return 100;
            }

            return playObject.m_nKillMonBurstRate;
        }

        private static int RollExtraDropCount(int ratePercent)
        {
            if (ratePercent <= 0)
            {
                return 0;
            }

            var count = ratePercent / 100;
            var remainder = ratePercent % 100;
            if (remainder > 0 && M2Share.RandomNumber.Random(100) < remainder)
            {
                count++;
            }

            return count;
        }

        protected void ApplyExtendedHitStatusEffects(TBaseObject target)
        {
            if (target == null || target == this || target.m_boDeath)
            {
                return;
            }

            if (m_nFreezingRate > 0 && M2Share.RandomNumber.Random(100) < m_nFreezingRate)
            {
                target.MakePosion(Grobal2.POISON_DONTMOVE, 3, 0);
            }

            if (m_nPoisonAttackRate > 0 && M2Share.RandomNumber.Random(100) < m_nPoisonAttackRate)
            {
                target.MakePosion(Grobal2.POISON_DECHEALTH, 30, 1);
            }
        }

        public bool CheckMagicLevelup(TUserMagic UserMagic)
        {
            bool result = false;
            int nLevel;
            if ((UserMagic.btLevel < 4) && (UserMagic.MagicInfo.btTrainLv >= UserMagic.btLevel))
            {
                nLevel = UserMagic.btLevel;
            }
            else
            {
                nLevel = 0;
            }
            if ((UserMagic.MagicInfo.btTrainLv > UserMagic.btLevel) && (UserMagic.MagicInfo.MaxTrain[nLevel] <= UserMagic.nTranPoint))
            {
                if (UserMagic.MagicInfo.btTrainLv > UserMagic.btLevel)
                {
                    UserMagic.nTranPoint -= UserMagic.MagicInfo.MaxTrain[nLevel];
                    UserMagic.btLevel++;
                    SendUpdateDelayMsg(this, Grobal2.RM_MAGIC_LVEXP, 0, UserMagic.MagicInfo.wMagicID, UserMagic.btLevel, UserMagic.nTranPoint, "", 800);
                    CheckSeeHealGauge(UserMagic);
                }
                else
                {
                    UserMagic.nTranPoint = UserMagic.MagicInfo.MaxTrain[nLevel];
                }
                result = true;
            }
            return result;
        }

        /// <summary>
        /// 召唤属下
        /// </summary>
        /// <param name="sSlaveName"></param>
        public void RecallSlave(string sSlaveName)
        {
            short nX = 0;
            short nY = 0;
            int nFlag = -1;
            GetFrontPosition(ref nX, ref nY);
            if (sSlaveName == M2Share.g_Config.sDragon)
            {
                nFlag = 1;
            }
            for (int i = m_SlaveList.Count - 1; i >= 0; i--)
            {
                if (nFlag == 1)
                {
                    if ((m_SlaveList[i].m_sCharName == M2Share.g_Config.sDragon) || (m_SlaveList[i].m_sCharName == M2Share.g_Config.sDragon1))
                    {
                        m_SlaveList[i].SpaceMove(m_PEnvir.sMapName, nX, nY, 1);
                        break;
                    }
                }
                else if (m_SlaveList[i].m_sCharName == sSlaveName)
                {
                    m_SlaveList[i].SpaceMove(m_PEnvir.sMapName, nX, nY, 1);
                    break;
                }
            }
        }

        private int ApplyActorPhysicalDamageScripts(TBaseObject attacker, TBaseObject victim, int damage)
        {
            if (damage <= 0 || attacker == null || victim == null || M2Share.g_FunctionNPC == null)
            {
                return Math.Max(0, damage);
            }

            var currentDamage = damage;
            if (attacker is TPlayObject attackHero && TryResolveHeroSlaveScriptOwner(attackHero, out var attackHeroOwner))
            {
                currentDamage = RunHeroDamageScriptContext(
                    attackHeroOwner,
                    ScriptSlaveDamageContextAttack,
                    attackHero,
                    victim,
                    currentDamage,
                    "@HeroAttack");
            }
            else if (attacker.m_Master is TPlayObject attackOwner)
            {
                if (TryResolveHeroSlaveScriptOwner(attackOwner, out var heroOwner))
                {
                    currentDamage = RunSlaveDamageScriptContext(
                        heroOwner,
                        ScriptSlaveDamageContextAttack,
                        attacker,
                        victim,
                        currentDamage,
                        "@HeroSlaveAttack",
                        null,
                        attackOwner);
                }
                else
                {
                    currentDamage = RunSlaveDamageScriptContext(
                        attackOwner,
                        ScriptSlaveDamageContextAttack,
                        attacker,
                        victim,
                        currentDamage,
                        "@SlaveAttackDamage",
                        "@SlaveAttack");
                }
            }
            else if (attacker is TPlayObject attackPlayer)
            {
                currentDamage = RunPlayerDamageScriptContext(
                    attackPlayer,
                    ScriptSlaveDamageContextAttack,
                    victim,
                    currentDamage,
                    "@Attack");
            }

            if (victim is TPlayObject struckHero && TryResolveHeroSlaveScriptOwner(struckHero, out var struckHeroOwner))
            {
                currentDamage = RunHeroDamageScriptContext(
                    struckHeroOwner,
                    ScriptSlaveDamageContextStruck,
                    struckHero,
                    attacker,
                    currentDamage,
                    "@HeroStruck");
            }
            else if (victim.m_Master is TPlayObject struckOwner)
            {
                if (TryResolveHeroSlaveScriptOwner(struckOwner, out var heroOwner))
                {
                    currentDamage = RunSlaveDamageScriptContext(
                        heroOwner,
                        ScriptSlaveDamageContextStruck,
                        victim,
                        attacker,
                        currentDamage,
                        "@HeroSlaveStruck",
                        null,
                        struckOwner);
                }
                else
                {
                    currentDamage = RunSlaveDamageScriptContexts(
                        struckOwner,
                        ScriptSlaveDamageContextStruck,
                        victim,
                        attacker,
                        currentDamage,
                        null,
                        "@GamePetStruckDamage",
                        "@SlaveStruckDamage",
                        "@SlaveStruck");
                }
            }
            else if (victim is TPlayObject struckPlayer)
            {
                currentDamage = RunPlayerDamageScriptContext(
                    struckPlayer,
                    ScriptSlaveDamageContextStruck,
                    attacker,
                    currentDamage,
                    "@Struck");
            }

            return Math.Max(0, currentDamage);
        }

        private int ApplyActorMagicDamageScripts(TBaseObject attacker, TBaseObject victim, int damage)
        {
            if (damage <= 0 || attacker == null || victim == null || M2Share.g_FunctionNPC == null)
            {
                return Math.Max(0, damage);
            }

            var currentDamage = damage;
            if (attacker is TPlayObject attackHero && TryResolveHeroSlaveScriptOwner(attackHero, out var attackHeroOwner))
            {
                currentDamage = RunHeroDamageScriptContext(
                    attackHeroOwner,
                    ScriptSlaveDamageContextAttack,
                    attackHero,
                    victim,
                    currentDamage,
                    "@HeroMagicAttack");
            }
            else if (attacker.m_Master is TPlayObject attackOwner)
            {
                if (TryResolveHeroSlaveScriptOwner(attackOwner, out var heroOwner))
                {
                    currentDamage = RunSlaveDamageScriptContext(
                        heroOwner,
                        ScriptSlaveDamageContextAttack,
                        attacker,
                        victim,
                        currentDamage,
                        "@HeroSlaveMagicAttack",
                        null,
                        attackOwner);
                }
                else
                {
                    currentDamage = RunSlaveDamageScriptContext(
                        attackOwner,
                        ScriptSlaveDamageContextAttack,
                        attacker,
                        victim,
                        currentDamage,
                        "@SlaveMagicAttack",
                        null);
                }
            }
            else if (attacker is TPlayObject attackPlayer)
            {
                currentDamage = RunPlayerDamageScriptContext(
                    attackPlayer,
                    ScriptSlaveDamageContextAttack,
                    victim,
                    currentDamage,
                    "@MagicAttack");
            }

            if (victim is TPlayObject struckHero && TryResolveHeroSlaveScriptOwner(struckHero, out var struckHeroOwner))
            {
                currentDamage = RunHeroDamageScriptContext(
                    struckHeroOwner,
                    ScriptSlaveDamageContextStruck,
                    struckHero,
                    attacker,
                    currentDamage,
                    "@HeroMagicStruck");
            }
            else if (victim.m_Master is TPlayObject struckOwner)
            {
                if (TryResolveHeroSlaveScriptOwner(struckOwner, out var heroOwner))
                {
                    currentDamage = RunSlaveDamageScriptContext(
                        heroOwner,
                        ScriptSlaveDamageContextStruck,
                        victim,
                        attacker,
                        currentDamage,
                        "@HeroSlaveMagicStruck",
                        null,
                        struckOwner);
                }
                else
                {
                    currentDamage = RunSlaveDamageScriptContext(
                        struckOwner,
                        ScriptSlaveDamageContextStruck,
                        victim,
                        attacker,
                        currentDamage,
                        "@SlaveMagicStruck",
                        null);
                }
            }
            else if (victim is TPlayObject struckPlayer)
            {
                currentDamage = RunPlayerDamageScriptContext(
                    struckPlayer,
                    ScriptSlaveDamageContextStruck,
                    attacker,
                    currentDamage,
                    "@MagicStruck");
            }

            return Math.Max(0, currentDamage);
        }

        private static int RunPlayerDamageScriptContext(
            TPlayObject player,
            byte context,
            TBaseObject target,
            int damage,
            string label)
        {
            var functionNpc = M2Share.g_FunctionNPC;
            if (player == null
                || target == null
                || functionNpc == null
                || player.m_btScriptSlaveDamageContext != 0
                || !functionNpc.HasGotoLabel(label))
            {
                return damage;
            }

            var oldLastHiter = player.m_LastHiter;
            var oldTargetCret = player.m_TargetCret;
            try
            {
                player.m_LastHiter = target;
                player.m_TargetCret = target;
                return RunSlaveDamageScriptContext(
                    player,
                    context,
                    player,
                    target,
                    damage,
                    label,
                    null);
            }
            finally
            {
                player.m_LastHiter = oldLastHiter;
                player.m_TargetCret = oldTargetCret;
            }
        }

        private static int RunHeroDamageScriptContext(
            TPlayObject owner,
            byte context,
            TPlayObject hero,
            TBaseObject target,
            int damage,
            string label)
        {
            var functionNpc = M2Share.g_FunctionNPC;
            if (owner == null
                || hero == null
                || target == null
                || functionNpc == null
                || owner.m_btScriptSlaveDamageContext != 0
                || !functionNpc.HasGotoLabel(label))
            {
                return damage;
            }

            var oldLastHiter = hero.m_LastHiter;
            var oldTargetCret = hero.m_TargetCret;
            try
            {
                hero.m_LastHiter = target;
                hero.m_TargetCret = target;
                return RunSlaveDamageScriptContext(
                    owner,
                    context,
                    hero,
                    target,
                    damage,
                    label,
                    null,
                    hero);
            }
            finally
            {
                hero.m_LastHiter = oldLastHiter;
                hero.m_TargetCret = oldTargetCret;
            }
        }

        private static int RunPlayerDamageScriptContexts(
            TPlayObject player,
            byte context,
            TBaseObject target,
            int damage,
            params string[] labels)
        {
            if (player == null || target == null)
            {
                return damage;
            }

            var oldLastHiter = player.m_LastHiter;
            var oldTargetCret = player.m_TargetCret;
            try
            {
                player.m_LastHiter = target;
                player.m_TargetCret = target;
                return RunSlaveDamageScriptContexts(
                    player,
                    context,
                    player,
                    target,
                    damage,
                    null,
                    labels);
            }
            finally
            {
                player.m_LastHiter = oldLastHiter;
                player.m_TargetCret = oldTargetCret;
            }
        }

        private static int RunHeroDamageScriptContexts(
            TPlayObject owner,
            byte context,
            TPlayObject hero,
            TBaseObject target,
            int damage,
            params string[] labels)
        {
            if (owner == null || hero == null || target == null)
            {
                return damage;
            }

            var oldLastHiter = hero.m_LastHiter;
            var oldTargetCret = hero.m_TargetCret;
            try
            {
                hero.m_LastHiter = target;
                hero.m_TargetCret = target;
                return RunSlaveDamageScriptContexts(
                    owner,
                    context,
                    hero,
                    target,
                    damage,
                    hero,
                    labels);
            }
            finally
            {
                hero.m_LastHiter = oldLastHiter;
                hero.m_TargetCret = oldTargetCret;
            }
        }

        private static int RunSlaveDamageScriptContexts(
            TPlayObject owner,
            byte context,
            TBaseObject slave,
            TBaseObject target,
            int damage,
            TPlayObject hero,
            params string[] labels)
        {
            var functionNpc = M2Share.g_FunctionNPC;
            if (owner == null || functionNpc == null || owner.m_btScriptSlaveDamageContext != 0)
            {
                return damage;
            }

            var hasLabel = false;
            if (labels != null)
            {
                foreach (var label in labels)
                {
                    if (!string.IsNullOrWhiteSpace(label) && functionNpc.HasGotoLabel(label))
                    {
                        hasLabel = true;
                        break;
                    }
                }
            }

            if (!hasLabel)
            {
                return damage;
            }

            var oldContext = owner.m_btScriptSlaveDamageContext;
            var oldHero = owner.m_ScriptSlaveDamageHero;
            var oldSlave = owner.m_ScriptSlaveDamageSlave;
            var oldTarget = owner.m_ScriptSlaveDamageTarget;
            var oldDamage = owner.m_nScriptSlaveDamageValue;
            try
            {
                owner.m_btScriptSlaveDamageContext = context;
                owner.m_ScriptSlaveDamageHero = hero;
                owner.m_ScriptSlaveDamageSlave = slave;
                owner.m_ScriptSlaveDamageTarget = target;
                owner.m_nScriptSlaveDamageValue = Math.Max(0, damage);

                foreach (var label in labels)
                {
                    if (!string.IsNullOrWhiteSpace(label) && functionNpc.HasGotoLabel(label))
                    {
                        functionNpc.GotoLable(owner, label, false);
                        owner.m_nScriptSlaveDamageValue = Math.Max(0, owner.m_nScriptSlaveDamageValue);
                    }
                }

                return Math.Max(0, owner.m_nScriptSlaveDamageValue);
            }
            finally
            {
                owner.m_btScriptSlaveDamageContext = oldContext;
                owner.m_ScriptSlaveDamageHero = oldHero;
                owner.m_ScriptSlaveDamageSlave = oldSlave;
                owner.m_ScriptSlaveDamageTarget = oldTarget;
                owner.m_nScriptSlaveDamageValue = oldDamage;
            }
        }

        private static int RunSlaveDamageScriptContext(
            TPlayObject owner,
            byte context,
            TBaseObject slave,
            TBaseObject target,
            int damage,
            string damageLabel,
            string afterLabel,
            TPlayObject hero = null)
        {
            if (owner == null || M2Share.g_FunctionNPC == null || owner.m_btScriptSlaveDamageContext != 0)
            {
                return damage;
            }

            var oldContext = owner.m_btScriptSlaveDamageContext;
            var oldHero = owner.m_ScriptSlaveDamageHero;
            var oldSlave = owner.m_ScriptSlaveDamageSlave;
            var oldTarget = owner.m_ScriptSlaveDamageTarget;
            var oldDamage = owner.m_nScriptSlaveDamageValue;
            try
            {
                owner.m_btScriptSlaveDamageContext = context;
                owner.m_ScriptSlaveDamageHero = hero;
                owner.m_ScriptSlaveDamageSlave = slave;
                owner.m_ScriptSlaveDamageTarget = target;
                owner.m_nScriptSlaveDamageValue = Math.Max(0, damage);

                M2Share.g_FunctionNPC.GotoLable(owner, damageLabel, false);
                owner.m_nScriptSlaveDamageValue = Math.Max(0, owner.m_nScriptSlaveDamageValue);
                if (!string.IsNullOrWhiteSpace(afterLabel))
                {
                    M2Share.g_FunctionNPC.GotoLable(owner, afterLabel, false);
                }

                return Math.Max(0, owner.m_nScriptSlaveDamageValue);
            }
            finally
            {
                owner.m_btScriptSlaveDamageContext = oldContext;
                owner.m_ScriptSlaveDamageHero = oldHero;
                owner.m_ScriptSlaveDamageSlave = oldSlave;
                owner.m_ScriptSlaveDamageTarget = oldTarget;
                owner.m_nScriptSlaveDamageValue = oldDamage;
            }
        }

        private static bool TryResolveHeroSlaveScriptOwner(TPlayObject hero, out TPlayObject owner)
        {
            owner = null;
            if (hero?.m_Master is not TPlayObject candidateOwner || candidateOwner.m_SlaveList == null)
            {
                return false;
            }

            for (var i = 0; i < candidateOwner.m_SlaveList.Count; i++)
            {
                if (ReferenceEquals(candidateOwner.m_SlaveList[i], hero)
                    && LimitedHeroSnapshots.TryGetAttachedPlayerHero(candidateOwner, candidateOwner.m_SlaveList[i], out var attachedHero)
                    && ReferenceEquals(attachedHero, hero))
                {
                    owner = candidateOwner;
                    return true;
                }
            }

            return false;
        }

        public ushort GetHitStruckDamage(TBaseObject Target, int nDamage)
        {
            return GetHitStruckDamage(Target, nDamage, true, true);
        }

        public ushort GetHitStruckDamage(TBaseObject Target, int nDamage, bool allowReflect)
        {
            return GetHitStruckDamage(Target, nDamage, allowReflect, true);
        }

        private static bool ShouldRunPlayerDamageHooks(TBaseObject attacker, TBaseObject target)
        {
            return (attacker?.m_nScriptReleaseMagicDamageHookSuppressDepth ?? 0) <= 0
                && (target?.m_nScriptReleaseMagicDamageHookSuppressDepth ?? 0) <= 0;
        }

        private ushort GetHitStruckDamage(TBaseObject Target, int nDamage, bool allowReflect, bool allowAttackBonus)
        {
            if (CombatPipelineBridge.TryResolvePhysicalHit(this, Target, nDamage, allowReflect, allowAttackBonus, out ushort result))
            {
                return result;
            }

            result = ApplyHitStruckDamagePipelineCore(Target, nDamage, allowReflect, allowAttackBonus);
            CombatPipelineBridge.ObservePhysicalHit(this, Target, nDamage, allowReflect, allowAttackBonus, result);
            return result;
        }

        internal ushort ApplyHitStruckDamagePipelineCore(TBaseObject Target, int nDamage, bool allowReflect, bool allowAttackBonus)
        {
            int result;
            int nArmor;
            var nRnd = HUtil32.HiWord(m_WAbil.AC) - HUtil32.LoWord(m_WAbil.AC) + 1;
            if (nRnd > 0)
            {
                nArmor = HUtil32.LoWord(m_WAbil.AC) + M2Share.RandomNumber.Random(nRnd);
            }
            else
            {
                nArmor = HUtil32.LoWord(m_WAbil.AC);
            }
            var runPlayerDamageHooks = ShouldRunPlayerDamageHooks(Target, this);
            if (runPlayerDamageHooks && this is TPlayObject playerTarget)
            {
                var damageRequest = new GameSvr.Scripting.PlayerDamageRequest(
                    incoming: true,
                    damageKind: "Physical",
                    attacker: Target,
                    target: this,
                    damage: nDamage,
                    armour: nArmor);
                var hookResult = M2Share.CSharpScriptManager?.TryHandlePlayerDamageBefore(playerTarget, damageRequest) ?? GameSvr.Scripting.ScriptHookResult.Continue;
                nDamage = damageRequest.Damage;
                nArmor = damageRequest.Armour;
                if (hookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
                {
                    return 0;
                }
            }
            if (allowAttackBonus && Target != null)
            {
                nDamage += Target.m_nAttackBonus;
            }
            nDamage = ApplyOutgoingScriptPowerRate(Target, this, nDamage);
            nDamage = ApplyOutgoingScriptSkillPowerDamage(Target, this, nDamage);
            if (allowAttackBonus)
            {
                nDamage = ApplyScriptNextDamageRate(Target, nDamage);
            }
            if (allowReflect && Target != null && Target != this && m_nReflect > 0 && M2Share.RandomNumber.Random(100) < m_nReflect)
            {
                var reflectedDamage = HUtil32._MAX(0, Target.GetHitStruckDamage(this, nDamage, false, false));
                if (reflectedDamage > 0)
                {
                    Target.StruckDamage(reflectedDamage);
                    Target.SendDelayMsg(Grobal2.RM_STRUCK, Grobal2.RM_10101, reflectedDamage, Target.m_WAbil.HP, Target.m_WAbil.MaxHP, ObjectId, "", 200);
                    if (Target.m_btRaceServer != Grobal2.RC_PLAYOBJECT)
                    {
                        Target.SendMsg(Target, Grobal2.RM_STRUCK, reflectedDamage, Target.m_WAbil.HP, Target.m_WAbil.MaxHP, ObjectId, "");
                    }
                }
                return 0;
            }
            if (allowAttackBonus)
            {
                nArmor = ApplyScriptIgnoreTargetDefense(Target, nArmor);
                nArmor = ApplyOutgoingScriptSkillPowerDefense(Target, nArmor);
            }
            nDamage = HUtil32._MAX(0, nDamage - nArmor);
            if (nDamage > 0)
            {
                if ((m_btLifeAttrib == Grobal2.LA_UNDEAD) && (Target != null))
                {
                    nDamage += Target.m_AddAbil.btUndead;
                }
                nDamage = ApplyIncomingCriticalDamage(Target, this, nDamage, "Physical");
                if (m_boAbilMagBubbleDefence)
                {
                    nDamage = HUtil32.Round(nDamage / 1.0e2 * (m_btMagBubbleDefenceLevel + 2) * 8.0);
                    DamageBubbleDefence(nDamage);
                }
            }
            if (allowAttackBonus)
            {
                nDamage = ApplyOutgoingInnerDamageIncrease(Target, nDamage);
            }
            nDamage = ApplyIncomingStruckDamageAbsorb(Target, nDamage);
            nDamage = ApplyIncomingDamageAbsorb(nDamage);
            nDamage = M2Share.RuntimeServices.EventMaps?.ApplyEventDamage(Target, this, nDamage, "Physical") ?? nDamage;
            nDamage = ApplyActorPhysicalDamageScripts(Target, this, nDamage);
            nDamage = Math.Clamp(nDamage, 0, ushort.MaxValue);
            if (runPlayerDamageHooks && this is TPlayObject playerResult)
            {
                M2Share.CSharpScriptManager?.TryHandlePlayerDamageAfter(
                    playerResult,
                    new GameSvr.Scripting.PlayerDamageResult(
                        incoming: true,
                        damageKind: "Physical",
                        attacker: Target,
                        target: this,
                        damage: nDamage,
                        armour: nArmor,
                        appliedDamage: nDamage));
            }
            result = nDamage;
            return (ushort)result;
        }

        public int GetMagStruckDamage(TBaseObject BaseObject, int nDamage)
        {
            return GetMagStruckDamage(BaseObject, nDamage, true, true);
        }

        private int GetMagStruckDamage(TBaseObject BaseObject, int nDamage, bool allowReflect, bool allowAttackBonus)
        {
            if (CombatPipelineBridge.TryResolveMagicHit(this, BaseObject, nDamage, allowReflect, allowAttackBonus, out int result))
            {
                return result;
            }

            result = ApplyMagStruckDamagePipelineCore(BaseObject, nDamage, allowReflect, allowAttackBonus);
            CombatPipelineBridge.ObserveMagicHit(this, BaseObject, nDamage, allowReflect, allowAttackBonus, result);
            return result;
        }

        internal int ApplyMagStruckDamagePipelineCore(TBaseObject BaseObject, int nDamage, bool allowReflect, bool allowAttackBonus)
        {
            int n14 = HUtil32.LoWord(m_WAbil.MAC) + M2Share.RandomNumber.Random(HUtil32.HiWord(m_WAbil.MAC) - HUtil32.LoWord(m_WAbil.MAC) + 1);
            var runPlayerDamageHooks = ShouldRunPlayerDamageHooks(BaseObject, this);
            if (runPlayerDamageHooks && this is TPlayObject playerTarget)
            {
                var damageRequest = new GameSvr.Scripting.PlayerDamageRequest(
                    incoming: true,
                    damageKind: "Magic",
                    attacker: BaseObject,
                    target: this,
                    damage: nDamage,
                    armour: n14);
                var hookResult = M2Share.CSharpScriptManager?.TryHandlePlayerDamageBefore(playerTarget, damageRequest) ?? GameSvr.Scripting.ScriptHookResult.Continue;
                nDamage = damageRequest.Damage;
                n14 = damageRequest.Armour;
                if (hookResult == GameSvr.Scripting.ScriptHookResult.Cancel)
                {
                    return 0;
                }
            }
            if (allowAttackBonus && BaseObject != null)
            {
                nDamage += BaseObject.m_nAttackBonus;
            }
            nDamage = ApplyOutgoingScriptPowerRate(BaseObject, this, nDamage);
            nDamage = ApplyOutgoingScriptSkillPowerDamage(BaseObject, this, nDamage);
            if (allowAttackBonus)
            {
                nDamage = ApplyScriptNextDamageRate(BaseObject, nDamage);
            }
            if (allowReflect && BaseObject != null && BaseObject != this && m_nReflect > 0 && M2Share.RandomNumber.Random(100) < m_nReflect)
            {
                var reflectedDamage = HUtil32._MAX(0, BaseObject.GetMagStruckDamage(this, nDamage, false, false));
                if (reflectedDamage > 0)
                {
                    BaseObject.StruckDamage(reflectedDamage);
                    BaseObject.SendDelayMsg(Grobal2.RM_STRUCK, Grobal2.RM_10101, reflectedDamage, BaseObject.m_WAbil.HP, BaseObject.m_WAbil.MaxHP, ObjectId, "", 200);
                    if (BaseObject.m_btRaceServer != Grobal2.RC_PLAYOBJECT)
                    {
                        BaseObject.SendMsg(BaseObject, Grobal2.RM_STRUCK, reflectedDamage, BaseObject.m_WAbil.HP, BaseObject.m_WAbil.MaxHP, ObjectId, "");
                    }
                }
                return 0;
            }
            if (allowAttackBonus)
            {
                n14 = ApplyScriptIgnoreTargetDefense(BaseObject, n14);
                n14 = ApplyOutgoingScriptSkillPowerDefense(BaseObject, n14);
            }
            nDamage = HUtil32._MAX(0, nDamage - n14);
            if ((m_btLifeAttrib == Grobal2.LA_UNDEAD) && (BaseObject != null))
            {
                nDamage += m_AddAbil.btUndead;
            }
            nDamage = ApplyIncomingCriticalDamage(BaseObject, this, nDamage, "Magic");
            if ((nDamage > 0) && m_boAbilMagBubbleDefence)
            {
                nDamage = HUtil32.Round(nDamage / 1.0e2 * (m_btMagBubbleDefenceLevel + 2) * 8.0);
                DamageBubbleDefence(nDamage);
            }
            if (allowAttackBonus)
            {
                nDamage = ApplyOutgoingInnerDamageIncrease(BaseObject, nDamage);
            }
            nDamage = ApplyIncomingStruckDamageAbsorb(BaseObject, nDamage);
            nDamage = ApplyIncomingDamageAbsorb(nDamage);
            nDamage = M2Share.RuntimeServices.EventMaps?.ApplyEventDamage(BaseObject, this, nDamage, "Magic") ?? nDamage;
            nDamage = ApplyActorMagicDamageScripts(BaseObject, this, nDamage);
            nDamage = Math.Max(0, nDamage);
            if (runPlayerDamageHooks && this is TPlayObject playerResult)
            {
                M2Share.CSharpScriptManager?.TryHandlePlayerDamageAfter(
                    playerResult,
                    new GameSvr.Scripting.PlayerDamageResult(
                        incoming: true,
                        damageKind: "Magic",
                        attacker: BaseObject,
                        target: this,
                        damage: nDamage,
                        armour: n14,
                        appliedDamage: nDamage));
            }
            return nDamage;
        }

        private static int ApplyOutgoingInnerDamageIncrease(TBaseObject attacker, int damage)
        {
            var increase = attacker?.m_nInnerDamageIncrease ?? 0;
            if (increase <= 0)
            {
                return Math.Max(0, damage);
            }

            var result = (long)Math.Max(0, damage) + increase;
            return result > int.MaxValue ? int.MaxValue : (int)result;
        }

        private int ApplyIncomingDamageAbsorb(int damage)
        {
            var result = Math.Max(0, damage);
            if (result <= 0)
            {
                return 0;
            }

            if (m_nInnerDamageReduce > 0)
            {
                result = Math.Max(0, result - m_nInnerDamageReduce);
            }

            if (result <= 0 || m_nScriptSuckDamage <= 0)
            {
                return result;
            }

            var absorbRate = Math.Clamp(m_nScriptSuckDamageRate, 0, 1000);
            var successRate = Math.Clamp(m_nScriptSuckDamageSuccessRate, 0, 100);
            if (absorbRate <= 0 || successRate <= 0)
            {
                return result;
            }

            if (successRate < 100 && M2Share.RandomNumber.Random(100) >= successRate)
            {
                return result;
            }

            var absorbDamage = HUtil32.Round(result * (absorbRate / 1000.0));
            absorbDamage = Math.Min(Math.Max(0, absorbDamage), result);
            absorbDamage = Math.Min(absorbDamage, m_nScriptSuckDamage);
            if (absorbDamage <= 0)
            {
                return result;
            }

            m_nScriptSuckDamage = Math.Max(0, m_nScriptSuckDamage - absorbDamage);
            return Math.Max(0, result - absorbDamage);
        }

        public void SetScriptStruckDamageAbsorb(string monsterName, int successRate, int absorbRate, int durationSeconds)
        {
            m_sScriptStruckDamageAbsorbMonsterName = string.IsNullOrWhiteSpace(monsterName) ? "*" : monsterName.Trim();
            m_nScriptStruckDamageAbsorbSuccessRate = Math.Clamp(successRate, 0, 100);
            m_nScriptStruckDamageAbsorbRate = Math.Clamp(absorbRate, 0, 100);
            m_dwScriptStruckDamageAbsorbExpireTick = durationSeconds > 0
                ? GetScriptDurationExpireTick(durationSeconds)
                : 0;
        }

        private int ApplyIncomingStruckDamageAbsorb(TBaseObject attacker, int damage)
        {
            var result = Math.Max(0, damage);
            if (result <= 0
                || attacker == null
                || !IsScriptStruckDamageAbsorbActive(attacker))
            {
                return result;
            }

            var absorbRate = Math.Clamp(m_nScriptStruckDamageAbsorbRate, 0, 100);
            var successRate = Math.Clamp(m_nScriptStruckDamageAbsorbSuccessRate, 0, 100);
            if (absorbRate <= 0 || successRate <= 0)
            {
                return result;
            }

            if (successRate < 100 && M2Share.RandomNumber.Random(100) >= successRate)
            {
                return result;
            }

            var absorbDamage = HUtil32.Round(result * (absorbRate / 100.0));
            absorbDamage = Math.Min(Math.Max(0, absorbDamage), result);
            return Math.Max(0, result - absorbDamage);
        }

        private bool IsScriptStruckDamageAbsorbActive(TBaseObject attacker)
        {
            if (m_nScriptStruckDamageAbsorbSuccessRate <= 0
                || m_nScriptStruckDamageAbsorbRate <= 0)
            {
                return false;
            }

            if (m_dwScriptStruckDamageAbsorbExpireTick > 0
                && unchecked(HUtil32.GetTickCount() - m_dwScriptStruckDamageAbsorbExpireTick) >= 0)
            {
                ClearScriptStruckDamageAbsorb();
                return false;
            }

            if (attacker.m_btRaceServer < Grobal2.RC_ANIMAL)
            {
                return false;
            }

            var monsterName = m_sScriptStruckDamageAbsorbMonsterName;
            if (string.IsNullOrWhiteSpace(monsterName)
                || monsterName == "*"
                || string.Equals(monsterName, "ALL", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return string.Equals(attacker.m_sCharName, monsterName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(attacker.GetShowName(), monsterName, StringComparison.OrdinalIgnoreCase);
        }

        private void ClearScriptStruckDamageAbsorb()
        {
            m_sScriptStruckDamageAbsorbMonsterName = string.Empty;
            m_nScriptStruckDamageAbsorbSuccessRate = 0;
            m_nScriptStruckDamageAbsorbRate = 0;
            m_dwScriptStruckDamageAbsorbExpireTick = 0;
        }

        private static int GetScriptDurationExpireTick(int durationSeconds)
        {
            if (durationSeconds <= 0)
            {
                return 0;
            }

            var durationMilliseconds = durationSeconds > int.MaxValue / 1000 ? int.MaxValue : durationSeconds * 1000;
            var expireTick = unchecked(HUtil32.GetTickCount() + durationMilliseconds);
            return expireTick == 0 ? 1 : expireTick;
        }

        private static int ApplyIncomingCriticalDamage(TBaseObject attacker, TBaseObject victim, int damage, string damageKind)
        {
            if (attacker == null || damage <= 0 || attacker.m_nCriticalRate == 0)
            {
                return damage;
            }

            if (M2Share.RandomNumber.Random(100) >= attacker.m_nCriticalRate * 5)
            {
                return damage;
            }

            var itemCriticalDamage = HUtil32._MIN(int.MaxValue, damage + HUtil32.Round(damage * (attacker.m_nCriticalDamage / 50.0 * 10)));
            if (TryResolveScriptBlastHitDamage(attacker, damage, out var scriptDamage))
            {
                itemCriticalDamage = Math.Max(itemCriticalDamage, scriptDamage);
            }

            return ApplyBlastAttackScript(attacker, victim, itemCriticalDamage, damageKind);
        }

        private static int ApplyBlastAttackScript(TBaseObject attacker, TBaseObject victim, int damage, string damageKind)
        {
            if (damage <= 0 || attacker == null || victim == null || M2Share.g_FunctionNPC == null)
            {
                return damage;
            }

            var magic = string.Equals(damageKind, "Magic", StringComparison.OrdinalIgnoreCase);
            if (attacker is TPlayObject attackHero && TryResolveHeroSlaveScriptOwner(attackHero, out var attackHeroOwner))
            {
                return RunHeroDamageScriptContexts(
                    attackHeroOwner,
                    ScriptSlaveDamageContextAttack,
                    attackHero,
                    victim,
                    damage,
                    magic ? "@HeroBlastMagicAttack" : "@HeroBlastAttack",
                    magic ? "@HeroFatalMagicAttack" : "@HeroFatalAttack");
            }

            if (attacker is TPlayObject attackPlayer)
            {
                return RunPlayerDamageScriptContexts(
                    attackPlayer,
                    ScriptSlaveDamageContextAttack,
                    victim,
                    damage,
                    magic ? "@BlastMagicAttack" : "@BlastAttack",
                    magic ? "@FatalMagicAttack" : "@FatalAttack");
            }

            return damage;
        }

        private static bool TryResolveScriptBlastHitDamage(TBaseObject attacker, int damage, out int scriptDamage)
        {
            scriptDamage = damage;
            if (attacker == null || damage <= 0 || !attacker.m_boScriptBlastHitRateActive)
            {
                return false;
            }

            if (attacker.m_dwScriptBlastHitRateExpireTick > 0
                && HUtil32.GetTickCount() > attacker.m_dwScriptBlastHitRateExpireTick)
            {
                attacker.m_boScriptBlastHitRateActive = false;
                attacker.m_nScriptBlastHitRate = 100;
                attacker.m_dwScriptBlastHitRateExpireTick = 0;
                return false;
            }

            var rate = Math.Max(0, attacker.m_nScriptBlastHitRate);
            var scaledDamage = damage * (rate / 100.0);
            if (scaledDamage >= int.MaxValue)
            {
                scriptDamage = int.MaxValue;
                return true;
            }

            scriptDamage = Math.Max(0, HUtil32.Round(scaledDamage));
            return true;
        }

        public void ApplyHpDrainFromDamage(int appliedDamage)
        {
            if (appliedDamage <= 0 || m_nHpDrainRatePercent == 0)
            {
                return;
            }

            m_dbHpDrain += Math.Max(0, (appliedDamage / 100.0) * m_nHpDrainRatePercent);
            if (m_dbHpDrain < 2.0)
            {
                return;
            }

            var hpGain = (int)Math.Floor(m_dbHpDrain);
            m_dbHpDrain -= hpGain;
            DamageHealth(-hpGain);
        }

        public void StruckDamage(int nDamage)
        {
            int beforeHealth = m_WAbil.HP;
            if (CombatPipelineBridge.TryApplyDamage(this, nDamage))
            {
                return;
            }

            ApplyStruckDamagePipelineCore(nDamage);
            CombatPipelineBridge.ObserveDamage(this, nDamage, beforeHealth);
        }

        internal void ApplyStruckDamagePipelineCore(int nDamage)
        {
            int nDam;
            int nDura;
            int nOldDura;
            TPlayObject PlayObject;
            GoodItem StdItem;
            bool bo19;
            if (nDamage <= 0)
            {
                return;
            }
            if ((m_btRaceServer >= 50) && (m_LastHiter != null) && (m_LastHiter.m_btRaceServer == Grobal2.RC_PLAYOBJECT)) // 人攻击怪物
            {
                switch (m_LastHiter.m_btJob)
                {
                    case 0:
                        nDamage = nDamage * M2Share.g_Config.nWarrMon / 10;
                        break;
                    case 1:
                        nDamage = nDamage * M2Share.g_Config.nWizardMon / 10;
                        break;
                    case 2:
                        nDamage = nDamage * M2Share.g_Config.nTaosMon / 10;
                        break;
                }
            }
            if ((m_btRaceServer == Grobal2.RC_PLAYOBJECT) && (m_LastHiter != null) && (m_LastHiter.m_Master != null))// 怪物攻击人
            {
                nDamage = nDamage * M2Share.g_Config.nMonHum / 10;
            }
            nDam = M2Share.RandomNumber.Random(10) + 5;  // 1 0x62
            if (m_wStatusTimeArr[Grobal2.POISON_DAMAGEARMOR] > 0)
            {
                nDam = HUtil32.Round(nDam * (M2Share.g_Config.nPosionDamagarmor / 10));// 1.2
                nDamage = HUtil32.Round(nDamage * (M2Share.g_Config.nPosionDamagarmor / 10));// 1.2
            }
            bo19 = false;
            if (m_UseItems[Grobal2.U_DRESS] != null && m_UseItems[Grobal2.U_DRESS].wIndex > 0)
            {
                nDura = m_UseItems[Grobal2.U_DRESS].Dura;
                nOldDura = HUtil32.Round(nDura / 1000);
                nDura -= nDam;
                if (nDura <= 0)
                {
                    if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                    {
                        PlayObject = this as TPlayObject;
                        TriggerItemDamageFunctionNpc(m_UseItems[Grobal2.U_DRESS], Grobal2.U_DRESS);
                        PlayObject.SendDelItems(m_UseItems[Grobal2.U_DRESS]);
                        StdItem = M2Share.UserEngine.GetStdItem(m_UseItems[Grobal2.U_DRESS].wIndex);
                        if (StdItem.NeedIdentify == 1)
                        {
                            M2Share.AddGameDataLog('3' + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + StdItem.Name + "\t" + m_UseItems[Grobal2.U_DRESS].MakeIndex + "\t"
                                + HUtil32.BoolToIntStr(m_btRaceServer == Grobal2.RC_PLAYOBJECT) + "\t" + '0');
                        }
                        m_UseItems[Grobal2.U_DRESS].wIndex = 0;
                        FeatureChanged();
                    }
                    m_UseItems[Grobal2.U_DRESS].wIndex = 0;
                    m_UseItems[Grobal2.U_DRESS].Dura = 0;
                    bo19 = true;
                }
                else
                {
                    m_UseItems[Grobal2.U_DRESS].Dura = (ushort)nDura;
                }
                if (nOldDura != HUtil32.Round(nDura / 1000))
                {
                    SendMsg(this, Grobal2.RM_DURACHANGE, Grobal2.U_DRESS, nDura, m_UseItems[Grobal2.U_DRESS].DuraMax, 0, "");
                }
            }
            for (var i = m_UseItems.GetLowerBound(0); i <= m_UseItems.GetUpperBound(0); i++)
            {
                if ((m_UseItems[i] != null) && (m_UseItems[i].wIndex > 0) && (M2Share.RandomNumber.Random(8) == 0))
                {
                    nDura = m_UseItems[i].Dura;
                    nOldDura = HUtil32.Round(nDura / 1000);
                    nDura -= nDam;
                    if (nDura <= 0)
                    {
                        if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                        {
                            PlayObject = this as TPlayObject;
                            TriggerItemDamageFunctionNpc(m_UseItems[i], i);
                            PlayObject.SendDelItems(m_UseItems[i]);
                            StdItem = M2Share.UserEngine.GetStdItem(m_UseItems[i].wIndex);
                            if (StdItem.NeedIdentify == 1)
                            {
                                M2Share.AddGameDataLog('3' + "\t" + m_sMapName + "\t" + m_nCurrX + "\t" + m_nCurrY + "\t" + m_sCharName + "\t" + StdItem.Name + "\t" + m_UseItems[i].MakeIndex + "\t"
                                    + HUtil32.BoolToIntStr(m_btRaceServer == Grobal2.RC_PLAYOBJECT) + "\t" + '0');
                            }
                            m_UseItems[i].wIndex = 0;
                            FeatureChanged();
                        }
                        m_UseItems[i].wIndex = 0;
                        m_UseItems[i].Dura = 0;
                        bo19 = true;
                    }
                    else
                    {
                        m_UseItems[i].Dura = (ushort)nDura;
                    }
                    if (nOldDura != HUtil32.Round(nDura / 1000))
                    {
                        SendMsg(this, Grobal2.RM_DURACHANGE, i, nDura, m_UseItems[i].DuraMax, 0, "");
                    }
                }
            }
            if (bo19)
            {
                RecalcAbilitys();
            }
            DamageHealth(nDamage);
        }

        public virtual string GeTBaseObjectInfo()
        {
            string result = m_sCharName + ' ' + "地图:" + m_sMapName + '(' + m_PEnvir.sMapDesc + ") " + "座标:" + m_nCurrX + '/' + m_nCurrY + ' ' + "等级:" + m_Abil.Level + ' ' + "经验:" + m_Abil.Exp + ' '
                + "生命值: " + m_WAbil.HP + '-' + m_WAbil.MaxHP + ' ' + "魔法值: " + m_WAbil.MP + '-' + m_WAbil.MaxMP + ' ' + "攻击力: " + HUtil32.LoWord(m_WAbil.DC) + '-' + HUtil32.HiWord(m_WAbil.DC) + ' '
                + "魔法力: " + HUtil32.LoWord(m_WAbil.MC) + '-' + HUtil32.HiWord(m_WAbil.MC) + ' ' + "道术: " + HUtil32.LoWord(m_WAbil.SC) + '-' + HUtil32.HiWord(m_WAbil.SC) + ' '
                + "防御力: " + HUtil32.LoWord(m_WAbil.AC) + '-' + HUtil32.HiWord(m_WAbil.AC) + ' ' + "魔防力: " + HUtil32.LoWord(m_WAbil.MAC) + '-' + HUtil32.HiWord(m_WAbil.MAC) + ' ' + "准确:" + m_btHitPoint + ' '
                + "敏捷:" + m_btSpeedPoint;
            return result;
        }

        public bool GetBackPosition(ref short nX, ref short nY)
        {
            bool result;
            Envirnoment Envir;
            Envir = m_PEnvir;
            nX = m_nCurrX;
            nY = m_nCurrY;
            switch (m_btDirection)
            {
                case Grobal2.DR_UP:
                    if (nY < (Envir.wHeight - 1))
                    {
                        nY++;
                    }
                    break;
                case Grobal2.DR_DOWN:
                    if (nY > 0)
                    {
                        nY -= 1;
                    }
                    break;
                case Grobal2.DR_LEFT:
                    if (nX < (Envir.wWidth - 1))
                    {
                        nX++;
                    }
                    break;
                case Grobal2.DR_RIGHT:
                    if (nX > 0)
                    {
                        nX -= 1;
                    }
                    break;
                case Grobal2.DR_UPLEFT:
                    if ((nX < (Envir.wWidth - 1)) && (nY < (Envir.wHeight - 1)))
                    {
                        nX++;
                        nY++;
                    }
                    break;
                case Grobal2.DR_UPRIGHT:
                    if ((nX < (Envir.wWidth - 1)) && (nY > 0))
                    {
                        nX -= 1;
                        nY++;
                    }
                    break;
                case Grobal2.DR_DOWNLEFT:
                    if ((nX > 0) && (nY < (Envir.wHeight - 1)))
                    {
                        nX++;
                        nY -= 1;
                    }
                    break;
                case Grobal2.DR_DOWNRIGHT:
                    if ((nX > 0) && (nY > 0))
                    {
                        nX -= 1;
                        nY -= 1;
                    }
                    break;
            }
            result = true;
            return result;
        }

        public bool MakePosion(int nType, int nTime, int nPoint)
        {
            bool result = false;
            if (nType < Grobal2.MAX_STATUS_ATTRIBUTE)
            {
                var nOldCharStatus = m_nCharStatus;
                ushort duration = (ushort)Math.Max(m_wStatusTimeArr[nType], nTime);
                SetStatusTime(nType, duration);
                m_nCharStatus = GetCharStatus();
                m_btGreenPoisoningPoint = (byte)nPoint;
                if (nOldCharStatus != m_nCharStatus)
                {
                    StatusChanged();
                }
                if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
                {
                    SysMsg(format(M2Share.sYouPoisoned, nTime, nPoint), MsgColor.Red, MsgType.Hint);
                }
                result = true;
            }
            return result;
        }

        /// <summary>
        /// 检查是否正有跨服数据
        /// </summary>
        /// <returns></returns>
        public bool CheckServerMakeSlave()
        {
            bool result = false;
            HUtil32.EnterCriticalSection(M2Share.ProcessMsgCriticalSection);
            try
            {
                for (var i = 0; i < m_MsgList.Count; i++)
                {
                    if (m_MsgList[i].wIdent == Grobal2.RM_10401)
                    {
                        result = true;
                        break;
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(M2Share.ProcessMsgCriticalSection);
            }
            return result;
        }

        protected bool GetRecallXY(short nX, short nY, int nRange, ref short nDX, ref short nDY)
        {
            bool result = false;
            if (m_PEnvir.GetMovingObject(nX, nY, true) == null)
            {
                result = true;
                nDX = nX;
                nDY = nY;
            }
            if (!result)
            {
                for (int i = 0; i <= nRange; i++)
                {
                    for (int j = -i; j <= i; j++)
                    {
                        for (int k = -i; k <= i; k++)
                        {
                            nDX = (short)(nX + k);
                            nDY = (short)(nY + j);
                            if (m_PEnvir.GetMovingObject(nDX, nDY, true) == null)
                            {
                                result = true;
                                break;
                            }
                        }
                        if (result)
                        {
                            break;
                        }
                    }
                    if (result)
                    {
                        break;
                    }
                }
            }
            if (!result)
            {
                nDX = nX;
                nDY = nY;
            }
            return result;
        }

        public bool IsTrainingSkill(int nIndex)
        {
            bool result = false;
            TUserMagic UserMagic;
            for (int i = 0; i < m_MagicList.Count; i++)
            {
                UserMagic = m_MagicList[i];
                if ((UserMagic != null) && (UserMagic.wMagIdx == nIndex))
                {
                    result = true;
                    break;
                }
            }
            return result;
        }

        private void DamageBubbleDefence(int nInt)
        {
            if (m_wStatusTimeArr[Grobal2.STATE_BUBBLEDEFENCEUP] > 0)
            {
                if (m_wStatusTimeArr[Grobal2.STATE_BUBBLEDEFENCEUP] > 3)
                {
                    SetStatusTime(Grobal2.STATE_BUBBLEDEFENCEUP, (ushort)(m_wStatusTimeArr[Grobal2.STATE_BUBBLEDEFENCEUP] - 3), false);
                }
                else
                {
                    SetStatusTime(Grobal2.STATE_BUBBLEDEFENCEUP, 1, false);
                }
            }
        }

        public bool IsGuildMaster()
        {
            return (m_MyGuild != null) && (m_nGuildRankNo == 1);
        }

        public bool MagCanHitTarget(short nX, short nY, TBaseObject TargeTBaseObject)
        {
            bool result = false;
            int n18;
            if (TargeTBaseObject == null)
            {
                return result;
            }
            int n20 = Math.Abs(nX - TargeTBaseObject.m_nCurrX) + Math.Abs(nY - TargeTBaseObject.m_nCurrY);
            int n14 = 0;
            while (n14 < 13)
            {
                n18 = M2Share.GetNextDirection(nX, nY, TargeTBaseObject.m_nCurrX, TargeTBaseObject.m_nCurrY);
                if (m_PEnvir.GetNextPosition(nX, nY, n18, 1, ref nX, ref nY) && m_PEnvir.IsValidCell(nX, nY))
                {
                    if ((nX == TargeTBaseObject.m_nCurrX) && (nY == TargeTBaseObject.m_nCurrY))
                    {
                        result = true;
                        break;
                    }
                    else
                    {
                        int n1C = Math.Abs(nX - TargeTBaseObject.m_nCurrX) + Math.Abs(nY - TargeTBaseObject.m_nCurrY);
                        if (n1C > n20)
                        {
                            result = true;
                            break;
                        }
                        n1C = n20;
                    }
                }
                else
                {
                    break;
                }
                n14++;
            }
            return result;
        }

        private bool IsProperFriend_IsFriend(TBaseObject cret)
        {
            bool result = false;
            if (cret.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            {
                switch (m_btAttatckMode)
                {
                    case M2Share.HAM_ALL:
                        result = true;
                        break;
                    case M2Share.HAM_PEACE:
                        result = true;
                        break;
                    case M2Share.HAM_DEAR:
                        if ((this == cret) || (cret == (this as TPlayObject).m_DearHuman))
                        {
                            result = true;
                        }
                        break;
                    case M2Share.HAM_MASTER:
                        if (this == cret)
                        {
                            result = true;
                        }
                        else if ((this as TPlayObject).m_boMaster)
                        {
                            for (int i = 0; i < (this as TPlayObject).m_MasterList.Count; i++)
                            {
                                if ((this as TPlayObject).m_MasterList[i] == cret)
                                {
                                    result = true;
                                    break;
                                }
                            }
                        }
                        else if ((cret as TPlayObject).m_boMaster)
                        {
                            for (int i = 0; i < (cret as TPlayObject).m_MasterList.Count; i++)
                            {
                                if ((cret as TPlayObject).m_MasterList[i] == this)
                                {
                                    result = true;
                                    break;
                                }
                            }
                        }
                        break;
                    case M2Share.HAM_GROUP:
                        if (cret == this)
                        {
                            result = true;
                        }
                        if (IsGroupMember(cret))
                        {
                            result = true;
                        }
                        break;
                    case M2Share.HAM_GUILD:
                        if (cret == this)
                        {
                            result = true;
                        }
                        if (m_MyGuild != null)
                        {
                            if (m_MyGuild.IsMember(cret.m_sCharName))
                            {
                                result = true;
                            }
                            if (m_boGuildWarArea && (cret.m_MyGuild != null))
                            {
                                if (m_MyGuild.IsAllyGuild(cret.m_MyGuild))
                                {
                                    result = true;
                                }
                            }
                        }
                        break;
                    case M2Share.HAM_PKATTACK:
                        if (cret == this)
                        {
                            result = true;
                        }
                        if (PKLevel() >= 2)
                        {
                            if (cret.PKLevel() < 2)
                            {
                                result = true;
                            }
                        }
                        else
                        {
                            if (cret.PKLevel() >= 2)
                            {
                                result = true;
                            }
                        }
                        break;
                }
            }
            return result;
        }

        public int MagMakeDefenceArea(int nX, int nY, int nRange, ushort nSec, byte btState)
        {
            MapCellinfo MapCellInfo;
            CellObject OSObject;
            TBaseObject BaseObject;
            int result = 0;
            int nStartX = nX - nRange;
            int nEndX = nX + nRange;
            int nStartY = nY - nRange;
            int nEndY = nY + nRange;
            for (int i = nStartX; i <= nEndX; i++)
            {
                for (int j = nStartY; j <= nEndY; j++)
                {
                    var mapCell = false;
                    MapCellInfo = m_PEnvir.GetMapCellInfo(i, j, ref mapCell);
                    if (mapCell && (MapCellInfo.ObjList != null))
                    {
                        for (int k = 0; k < MapCellInfo.Count; k++)
                        {
                            OSObject = MapCellInfo.ObjList[k];
                            if ((OSObject != null) && (OSObject.CellType == CellType.OS_MOVINGOBJECT))
                            {
                                BaseObject = OSObject.CellObj as TBaseObject;
                                if ((BaseObject != null) && (!BaseObject.m_boGhost))
                                {
                                    if (IsProperFriend(BaseObject))
                                    {
                                        if (btState == 0)
                                        {
                                            BaseObject.DefenceUp(nSec);
                                        }
                                        else
                                        {
                                            BaseObject.MagDefenceUp(nSec);
                                        }
                                        result++;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            return result;
        }

        private bool DefenceUp(ushort nSec)
        {
            ushort oldValue = m_wStatusTimeArr[Grobal2.STATE_DEFENCEUP];
            bool result = oldValue == 0 || oldValue < nSec;
            SetStatusTime(Grobal2.STATE_DEFENCEUP, Math.Max(oldValue, nSec));
            SysMsg(format(M2Share.g_sDefenceUpTime, nSec), MsgColor.Green, MsgType.Hint);
            RecalcAbilitys();
            SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
            return result;
        }

        public bool AttPowerUp(int nPower, int nTime)
        {
            SetTemporaryAbilityStatus(0, (ushort)nPower, HUtil32.GetTickCount() + nTime * 1000);
            int nMin = nTime / 60;
            int nSec = nTime % 60;
            SysMsg(format(M2Share.g_sAttPowerUpTime, nMin, nSec), MsgColor.Green, MsgType.Hint);
            RecalcAbilitys();
            SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
            return true;
        }

        private bool MagDefenceUp(ushort nSec)
        {
            ushort oldValue = m_wStatusTimeArr[Grobal2.STATE_MAGDEFENCEUP];
            bool result = oldValue == 0 || oldValue < nSec;
            SetStatusTime(Grobal2.STATE_MAGDEFENCEUP, Math.Max(oldValue, nSec));
            SysMsg(format(M2Share.g_sMagDefenceUpTime, nSec), MsgColor.Green, MsgType.Hint);
            RecalcAbilitys();
            SendMsg(this, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
            return result;
        }

        /// <summary>
        /// 魔法盾
        /// </summary>
        /// <returns></returns>
        public bool MagBubbleDefenceUp(byte nLevel, ushort nSec)
        {
            if (m_wStatusTimeArr[Grobal2.STATE_BUBBLEDEFENCEUP] != 0)
            {
                return false;
            }
            var nOldStatus = m_nCharStatus;
            SetStatusTime(Grobal2.STATE_BUBBLEDEFENCEUP, nSec);
            m_dwStatusArrTick[Grobal2.STATE_BUBBLEDEFENCEUP] = HUtil32.GetTickCount();
            m_nCharStatus = GetCharStatus();
            if (nOldStatus != m_nCharStatus)
            {
                StatusChanged();
            }
            m_boAbilMagBubbleDefence = true;
            m_btMagBubbleDefenceLevel = nLevel;
            return true;
        }

        public TUserItem CheckItemCount(string sItemName, ref int nCount)
        {
            TUserItem result = null;
            nCount = 0;
            for (int i = m_UseItems.GetLowerBound(0); i <= m_UseItems.GetUpperBound(0); i++)
            {
                if (m_UseItems[i] == null)
                {
                    continue;
                }
                var sName = M2Share.UserEngine.GetStdItemName(m_UseItems[i].wIndex);
                if (string.Compare(sName, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    result = m_UseItems[i];
                    nCount++;
                }
            }
            return result;
        }

        public TUserItem CheckItems(string sItemName)
        {
            TUserItem result = null;
            TUserItem UserItem;
            for (int i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                if (UserItem == null)
                {
                    continue;
                }
                if (string.Compare(M2Share.UserEngine.GetStdItemName(UserItem.wIndex), sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    result = UserItem;
                    break;
                }
            }
            return result;
        }

        protected void DelBagItem(int nIndex)
        {
            if ((nIndex < 0) || (nIndex >= m_ItemList.Count))
            {
                return;
            }
            Dispose(m_ItemList[nIndex]);
            m_ItemList.RemoveAt(nIndex);
        }

        public bool DelBagItem(int nItemIndex, string sItemName)
        {
            TUserItem UserItem;
            bool result = false;
            for (int i = 0; i < m_ItemList.Count; i++)
            {
                UserItem = m_ItemList[i];
                if ((UserItem.MakeIndex == nItemIndex) && string.Compare(M2Share.UserEngine.GetStdItemName(UserItem.wIndex), sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    Dispose(UserItem);
                    m_ItemList.RemoveAt(i);
                    result = true;
                    break;
                }
            }
            if (result)
            {
                WeightChanged();
            }
            return result;
        }

        public bool CanMove(short nX, short nY, bool boFlag)
        {
            if (Math.Abs(m_nCurrX - nX) <= 1 && Math.Abs(m_nCurrX - nY) <= 1)
            {
                return CanWalkExForMove(nX, nY, boFlag);
            }
            return CanRun(nX, nY, boFlag);
        }

        public bool CanMove(short nCurrX, short nCurrY, short nX, short nY, bool boFlag)
        {
            if ((Math.Abs(nCurrX - nX) <= 1) && (Math.Abs(nCurrY - nY) <= 1))
            {
                return CanWalkExForMove(nX, nY, boFlag);
            }
            else
            {
                return CanRun(nCurrX, nCurrY, nX, nY, boFlag);
            }
        }

        public bool CanRun(short nCurrX, short nCurrY, short nX, short nY, bool boFlag)
        {
            var result = false;
            var btDir = M2Share.GetNextDirection(nCurrX, nCurrY, nX, nY);
            switch (btDir)
            {
                case Grobal2.DR_UP:
                    if (nCurrY > 1)
                    {
                        if ((CanWalkExForMove(nCurrX, nCurrY - 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone()))
                                && (CanWalkExForMove(nCurrX, nCurrY - 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                        {
                            result = true;
                            return result;
                        }
                    }
                    break;
                case Grobal2.DR_UPRIGHT:
                    if (nCurrX < m_PEnvir.wWidth - 2 && nCurrY > 1)
                    {
                        if ((CanWalkExForMove(nCurrX + 1, nCurrY - 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())) &&
                            (CanWalkExForMove(nCurrX + 2, nCurrY - 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                        {
                            result = true;
                            return result;
                        }
                    }
                    break;
                case Grobal2.DR_RIGHT:
                    if (nCurrX < m_PEnvir.wWidth - 2)
                    {
                        if (CanWalkExForMove(nCurrX + 1, nCurrY, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone()) &&
                         (CanWalkExForMove(nCurrX + 2, nCurrY, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                        {
                            result = true;
                            return result;
                        }
                    }
                    break;
                case Grobal2.DR_DOWNRIGHT:
                    if ((nCurrX < m_PEnvir.wWidth - 2) && (nCurrY < m_PEnvir.wHeight - 2) && (CanWalkExForMove(nCurrX + 1, nCurrY + 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) ||
                        M2Share.g_Config.boSafeAreaLimited && InSafeZone()) && (CanWalkExForMove(nCurrX + 2, nCurrY + 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                    {
                        result = true;
                        return result;
                    }
                    break;
                case Grobal2.DR_DOWN:
                    if ((nCurrY < m_PEnvir.wHeight - 2) &&
                        (CanWalkExForMove(nCurrX, nCurrY + 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone()) &&
                        (CanWalkExForMove(nCurrX, nCurrY + 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone()))))
                    {
                        result = true;
                        return result;
                    }
                    break;
                case Grobal2.DR_DOWNLEFT:
                    if ((nCurrX > 1) && (nCurrY < m_PEnvir.wHeight - 2) && (CanWalkExForMove(nCurrX - 1, nCurrY + 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())) &&
                    (CanWalkExForMove(nCurrX - 2, nCurrY + 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                    {
                        result = true;
                        return result;
                    }
                    break;
                case Grobal2.DR_LEFT:
                    if ((nCurrX > 1) && (CanWalkExForMove(nCurrX - 1, nCurrY, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())) &&
                    (CanWalkExForMove(nCurrX - 2, nCurrY, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                    {
                        result = true;
                        return result;
                    }
                    break;
                case Grobal2.DR_UPLEFT:
                    if ((nCurrX > 1) && (nCurrY > 1) && (CanWalkExForMove(nCurrX - 1, nCurrY - 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll))
                    || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())) && (CanWalkExForMove(nCurrX - 2, nCurrY - 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) ||
                    (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                    {
                        result = true;
                        return result;
                    }
                    break;
            }
            return false;
        }

        private bool CanRun(short nX, short nY, bool boFlag)
        {
            var result = false;
            var btDir = M2Share.GetNextDirection(m_nCurrX, m_nCurrY, nX, nY);
            switch (btDir)
            {
                case Grobal2.DR_UP:
                    if (m_nCurrY > 1)
                    {
                        if ((CanWalkExForMove(m_nCurrX, m_nCurrY - 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone()))
                                && (CanWalkExForMove(m_nCurrX, m_nCurrY - 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                        {
                            result = true;
                            return result;
                        }
                    }
                    break;
                case Grobal2.DR_UPRIGHT:
                    if (m_nCurrX < m_PEnvir.wWidth - 2 && m_nCurrY > 1)
                    {
                        if ((CanWalkExForMove(m_nCurrX + 1, m_nCurrY - 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())) &&
                            (CanWalkExForMove(m_nCurrX + 2, m_nCurrY - 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                        {
                            result = true;
                            return result;
                        }
                    }
                    break;
                case Grobal2.DR_RIGHT:
                    if (m_nCurrX < m_PEnvir.wWidth - 2)
                    {
                        if (CanWalkExForMove(m_nCurrX + 1, m_nCurrY, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone()) &&
                         (CanWalkExForMove(m_nCurrX + 2, m_nCurrY, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                        {
                            result = true;
                            return result;
                        }
                    }
                    break;
                case Grobal2.DR_DOWNRIGHT:
                    if ((m_nCurrX < m_PEnvir.wWidth - 2) && (m_nCurrY < m_PEnvir.wHeight - 2) && (CanWalkExForMove(m_nCurrX + 1, m_nCurrY + 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) ||
                        M2Share.g_Config.boSafeAreaLimited && InSafeZone()) && (CanWalkExForMove(m_nCurrX + 2, m_nCurrY + 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                    {
                        result = true;
                        return result;
                    }
                    break;
                case Grobal2.DR_DOWN:
                    if ((m_nCurrY < m_PEnvir.wHeight - 2) &&
                        (CanWalkExForMove(m_nCurrX, m_nCurrY + 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone()) &&
                        (CanWalkExForMove(m_nCurrX, m_nCurrY + 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone()))))
                    {
                        result = true;
                        return result;
                    }
                    break;
                case Grobal2.DR_DOWNLEFT:
                    if ((m_nCurrX > 1) && (m_nCurrY < m_PEnvir.wHeight - 2) && (CanWalkExForMove(m_nCurrX - 1, m_nCurrY + 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())) &&
                    (CanWalkExForMove(m_nCurrX - 2, m_nCurrY + 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                    {
                        result = true;
                        return result;
                    }
                    break;
                case Grobal2.DR_LEFT:
                    if ((m_nCurrX > 1) && (CanWalkExForMove(m_nCurrX - 1, m_nCurrY, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())) &&
                    (CanWalkExForMove(m_nCurrX - 2, m_nCurrY, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                    {
                        result = true;
                        return result;
                    }
                    break;
                case Grobal2.DR_UPLEFT:
                    if ((m_nCurrX > 1) && (m_nCurrY > 1) && (CanWalkExForMove(m_nCurrX - 1, m_nCurrY - 1, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll))
                    || (M2Share.g_Config.boSafeAreaLimited && InSafeZone())) && (CanWalkExForMove(m_nCurrX - 2, m_nCurrY - 2, M2Share.g_Config.boDiableHumanRun || ((m_btPermission > 9) && M2Share.g_Config.boGMRunAll)) ||
                    (M2Share.g_Config.boSafeAreaLimited && InSafeZone())))
                    {
                        result = true;
                        return result;
                    }
                    break;
            }
            return false;
        }

        public TBaseObject GetMaster()
        {
            if (m_btRaceServer != Grobal2.RC_PLAYOBJECT)
            {
                TBaseObject MasterObject = m_Master;
                if (MasterObject != null)
                {
                    while (true)
                    {
                        if (MasterObject.m_Master != null)
                        {
                            MasterObject = MasterObject.m_Master;
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                return MasterObject;
            }
            return null;
        }

        public bool ReAliveEx(MonGenInfo MonGen)
        {
            m_WAbil = CloneAbility(m_Abil);
            m_nGold = 0;
            //m_boStrike = false;
            m_boNoItem = false;
            m_boStoneMode = false;
            m_boSkeleton = false;
            m_boHolySeize = false;
            m_boCrazyMode = false;
            m_boShowHP = false;
            //m_boPlayerDupMode = false;
            m_boFixedHideMode = false;

            if (this is CastleDoor)
            {
                ((CastleDoor)(this)).m_boOpened = false;
                ((CastleDoor)(this)).m_boStickMode = true;
            }
            if (this is MagicMonster)
            {
                ((MagicMonster)(this)).m_boDupMode = false;
            }
            if (this is MagicMonObject)
            {
                ((MagicMonObject)(this)).m_boUseMagic = false;
            }
            if (this is RockManObject)
            {
                ((RockManObject)(this)).m_boHideMode = false;
            }
            if (this is WallStructure)
            {
                ((WallStructure)(this)).boSetMapFlaged = false;
            }
            if (this is SoccerBall)
            {
                ((SoccerBall)(this)).n550 = 0;
                ((SoccerBall)(this)).m_nTargetX = -1;
            }
            if (this is FrostTiger)
            {
                //((TFrostTiger)(this)).m_boApproach = false;
            }
            if (this is CowKingMonster)
            {
                /*((TCowKingMonster)(this)).m_boCowKingMon = true;
                ((TCowKingMonster)(this)).m_nDangerLevel = 0;
                ((TCowKingMonster)(this)).m_boDanger = false;
                ((TCowKingMonster)(this)).m_boCrazy = false;*/
            }
            if (this is DigOutZombi)
            {
                ((DigOutZombi)(this)).m_boFixedHideMode = true;
            }
            if (this is WhiteSkeleton)
            {
                ((WhiteSkeleton)(this)).m_boIsFirst = true;
                ((WhiteSkeleton)(this)).m_boFixedHideMode = true;
            }
            if (this is ScultureMonster)
            {
                ((DigOutZombi)(this)).m_boFixedHideMode = true;
            }
            if (this is ScultureKingMonster)
            {
                ((ScultureKingMonster)(this)).m_boStoneMode = true;
                ((ScultureKingMonster)(this)).m_nCharStatusEx = Grobal2.STATE_STONE_MODE;
            }
            if (this is ElfMonster)
            {
                ((ElfMonster)(this)).m_boFixedHideMode = true;
                ((ElfMonster)(this)).m_boNoAttackMode = true;
                ((ElfMonster)(this)).boIsFirst = true;
            }
            if (this is ElfWarriorMonster)
            {
                ((ElfWarriorMonster)(this)).m_boFixedHideMode = true;
                ((ElfWarriorMonster)(this)).boIsFirst = true;
                ((ElfWarriorMonster)(this)).m_boUsePoison = false;
            }
            if (this is ElectronicScolpionMon)
            {
                ((ElectronicScolpionMon)(this)).m_boUseMagic = false;
                //((TElectronicScolpionMon)(this)).m_boApproach = false;
            }
            if (this is DoubleCriticalMonster)
            {
                //((TDoubleCriticalMonster)(this)).m_n7A0 = 0;
            }
            if (this is StickMonster)
            {
                ((StickMonster)(this)).m_dwSearchTick = HUtil32.GetTickCount();
                ((StickMonster)(this)).m_boFixedHideMode = true;
                ((StickMonster)(this)).m_boStickMode = true;
            }

            m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(3500) + 3000);
            //m_nBodyLeathery = m_nPerBodyLeathery;
            m_nProcessRunCount = 0;
            //m_nPushedCount = 0;
            //m_nBodyState = 0;

            switch (this.m_btRaceServer)
            {
                case 51:
                    m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(3500) + 3000);
                    m_nBodyLeathery = 50;
                    break;
                case 52:
                    if (M2Share.RandomNumber.Random(30) == 0)
                    {
                        m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(20000) + 10000);
                        m_nBodyLeathery = 150;
                    }
                    else
                    {
                        m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(8000) + 8000);
                        m_nBodyLeathery = 150;
                    }
                    break;
                case 53:
                    m_nMeatQuality = (ushort)(M2Share.RandomNumber.Random(8000) + 8000);
                    m_nBodyLeathery = 150;
                    break;
                case 54:
                    m_boAnimal = true;
                    break;
                case 95:
                    if (M2Share.RandomNumber.Random(2) == 0)
                    {
                        // m_boSafeWalk = true;
                    }
                    break;
                case 96:
                    if (M2Share.RandomNumber.Random(4) == 0)
                    {
                        // m_boSafeWalk = true;
                    }
                    break;
                case 97:
                    if (M2Share.RandomNumber.Random(2) == 0)
                    {
                        // m_boSafeWalk = true;
                    }
                    break;
                case 169:
                    m_boStickMode = false;
                    break;
                case 170:
                    m_boStickMode = true;
                    break;
            }
            // Keep the equipment array consistent with Grobal2.U_* indices (0..12).
            // Some logic (e.g. DropUseItems) iterates those indices and will crash
            // if this array is shorter.
            m_UseItems = new TUserItem[13];
            m_GodBlessItems = CreateEmptyScriptGodBlessItems();
            m_FashionGodBlessItems = CreateEmptyScriptGodBlessItems();
            m_JewelryCasketItems = CreateEmptyScriptJewelryCasketItems();
            m_FashionJewelryCasketItems = CreateEmptyScriptJewelryCasketItems();
            for (int i = 0; i < m_ItemList.Count; i++)
            {
                m_ItemList[i] = null;
            }
            m_ItemList.Clear();

            OnEnvirnomentChanged();
            m_nCharStatus = GetCharStatus();
            StatusChanged();
            if (m_PEnvir == null)
            {
                return false;
            }
            var nX = (MonGen.nX - MonGen.nRange) + M2Share.RandomNumber.Random(MonGen.nRange * 2 + 1);
            var nY = (MonGen.nY - MonGen.nRange) + M2Share.RandomNumber.Random(MonGen.nRange * 2 + 1);
            var m_boErrorOnInit = true;
            if (m_PEnvir.CanWalk(nX, nY, true))
            {
                m_nCurrX = (short)nX;
                m_nCurrY = (short)nY;
                if (AddToMap())
                {
                    m_boErrorOnInit = false;
                }
            }
            var nRange = 0;
            var nRange2 = 0;
            if (m_boErrorOnInit)
            {
                if (m_PEnvir.wWidth < 50)
                {
                    nRange = 2;
                }
                else
                {
                    nRange = 3;
                }
                if ((m_PEnvir.wHeight < 250))
                {
                    if ((m_PEnvir.wHeight < 30))
                    {
                        nRange2 = 2;
                    }
                    else
                    {
                        nRange2 = 20;
                    }
                }
                else
                {
                    nRange2 = 50;
                }
            }

            var nC = 0;
            object addObj = null;
            var nX2 = m_nCurrX;
            var nY2 = m_nCurrY;
            while (true)
            {
                if (!m_PEnvir.CanWalk(nX, nY, false))
                {
                    if ((m_PEnvir.wWidth - nRange2 - 1) > nX)
                    {
                        nX = nX + nRange;
                    }
                    else
                    {
                        nX = M2Share.RandomNumber.Random(m_PEnvir.wWidth / 2) + nRange2;
                    }
                    if (m_PEnvir.wHeight - nRange2 - 1 > nY)
                    {
                        nY = nY + nRange;
                    }
                    else
                    {
                        nY = M2Share.RandomNumber.Random(m_PEnvir.wHeight / 2) + nRange2;
                    }
                }
                else
                {
                    m_nCurrX = (short)nX;
                    m_nCurrY = (short)nY;
                    addObj = m_PEnvir.AddToMap(nX, nY, CellType.OS_MOVINGOBJECT, this);
                    break;
                }
                nC++;
                if (nC > 46)
                {
                    break;
                }
            }
            if (addObj == null)
            {
                m_nCurrX = nX2;
                m_nCurrY = nY2;
                m_PEnvir.AddToMap(m_nCurrX, m_nCurrY, CellType.OS_MOVINGOBJECT, this);
            }

            m_Abil.HP = m_Abil.MaxHP;
            m_Abil.MP = m_Abil.MaxMP;
            m_WAbil.HP = m_WAbil.MaxHP;
            m_WAbil.MP = m_WAbil.MaxMP;

            RecalcAbilitys();

            m_boDeath = false;
            m_boInvisible = false;

            SendRefMsg(Grobal2.RM_TURN, m_btDirection, m_nCurrX, m_nCurrY, GetFeatureToLong(), "");

            if (M2Share.g_Config.boMonSayMsg)
            {
                MonsterSayMsg(null, MonStatus.MonGen);
            }
            return true;
        }

        private bool TryHandlePlayerMapCoordHook()
        {
            if (!(this is TPlayObject playObject) || m_PEnvir == null)
            {
                return true;
            }

            var mapFileName = string.IsNullOrWhiteSpace(playObject.m_sMapFileName)
                ? m_PEnvir.m_sMapFileName
                : playObject.m_sMapFileName;
            if (string.IsNullOrWhiteSpace(mapFileName))
            {
                return true;
            }

            var result = M2Share.CSharpScriptManager?.TryHandlePlayerMapCoord(playObject, mapFileName, m_nCurrX, m_nCurrY)
                ?? GameSvr.Scripting.ScriptHookResult.Continue;
            return result != GameSvr.Scripting.ScriptHookResult.Cancel;
        }

        private bool TryHandlePlayerMapTeleportBeforeHook(ref string targetMapName, ref short targetX, ref short targetY, int moveMode)
        {
            if (!(this is TPlayObject playObject))
            {
                return true;
            }

            var request = new GameSvr.Scripting.PlayerMapTeleportRequest(
                m_sMapName,
                m_sMapFileName,
                m_nCurrX,
                m_nCurrY,
                targetMapName,
                targetX,
                targetY,
                moveMode);
            var result = M2Share.CSharpScriptManager?.TryHandlePlayerMapTeleportBefore(playObject, request)
                ?? GameSvr.Scripting.ScriptHookResult.Continue;
            if (result == GameSvr.Scripting.ScriptHookResult.Cancel || request.Decision == GameSvr.Scripting.ScriptHookResult.Cancel)
            {
                return false;
            }

            if (playObject.TryCancelTeleportByFunctionNpc(request))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(request.TargetMapName))
            {
                targetMapName = request.TargetMapName;
            }

            targetX = ClampToInt16(request.TargetX);
            targetY = ClampToInt16(request.TargetY);
            return true;
        }

        private void TryHandlePlayerMapTeleportAfterHook(
            string sourceMapName,
            string sourceMapFileName,
            int sourceX,
            int sourceY,
            string targetMapName,
            string targetMapFileName,
            int targetX,
            int targetY,
            int moveMode,
            bool success)
        {
            if (!(this is TPlayObject playObject))
            {
                return;
            }

            var teleportResult = new GameSvr.Scripting.PlayerMapTeleportResult(
                sourceMapName,
                sourceMapFileName,
                sourceX,
                sourceY,
                targetMapName,
                targetMapFileName,
                targetX,
                targetY,
                moveMode,
                success);
            M2Share.CSharpScriptManager?.TryHandlePlayerMapTeleportAfter(playObject, teleportResult);
        }

        private static short ClampToInt16(int value)
        {
            if (value < short.MinValue)
            {
                return short.MinValue;
            }

            if (value > short.MaxValue)
            {
                return short.MaxValue;
            }

            return (short)value;
        }

        internal void OnEnvirnomentChanged()
        {
            if (m_boCanReAlive)
            {
                if ((m_pMonGen != null) && (m_pMonGen.Envir != m_PEnvir))
                {
                    m_boCanReAlive = false;
                    if (m_pMonGen.nActiveCount > 0)
                    {
                        m_pMonGen.nActiveCount--;
                    }
                    m_pMonGen = null;
                }
            }

            if (this is TPlayObject playObject && m_PEnvir != null)
            {
                var mapFileName = string.IsNullOrWhiteSpace(playObject.m_sMapFileName) ? m_PEnvir.m_sMapFileName : playObject.m_sMapFileName;
                if (!string.IsNullOrWhiteSpace(mapFileName))
                {
                    M2Share.CSharpScriptManager?.TryHandlePlayerMapEnter(playObject, mapFileName);
                    playObject.TriggerMapEnterFunctionNpc();
                }
            }
            //if ((m_PEnvir != null))
            //{
            //    if (m_nLastMapSecret != m_PEnvir.Flag.nSecret)
            //    {
            //        if (m_btRaceServer == Grobal2.RC_PLAYOBJECT)
            //        {
            //            if ((m_btRaceServer = Grobal2.RC_PLAYOBJECT) && (m_nLastMapSecret != -1))
            //            {
            //                var i = GetFeatureToLong();
            //                var sSENDMSG = string.Empty;
            //                var nSafeX = GetTitleIndex();
            //                if (nSafeX > 0)
            //                {
            //                    var MessageBodyW = new TMessageBodyW();
            //                    MessageBodyW.Param1 = HUtil32.MakeWord(nSafeX, 0);
            //                    MessageBodyW.Param2 = 0;
            //                    MessageBodyW.Tag1 = 0;
            //                    MessageBodyW.Tag2 = 0;
            //                    sSENDMSG = EDcode.EncodeBuffer(@MessageBodyW);
            //                }
            //                ((TPlayObject)(this)).m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_FEATURECHANGED, this.ObjectId, HUtil32.LoWord(i), HUtil32.HiWord(i), GetFeatureEx());
            //                ((TPlayObject)(this)).SendSocket(((TPlayObject)(this)).m_DefMsg, sSENDMSG);
            //                ((TPlayObject)(this)).InternalPowerPointChanged();
            //                SendUpdateMsg(this, Grobal2.RM_USERNAME, 0, 0, 0, 0, GetShowName());
            //            }
            //            HealthSpellChanged();
            //        }
            //        m_nLastMapSecret = m_PEnvir.Flag.nSecret;
            //    }
            //}
            //m_nCurEnvirIdx = -1;
            //m_nCastleEnvirListIdx = -1;
            //m_CurSafeZoneList.Clear();
            //for (int i = 0; i < M2Share.StartPointList.Count; i++)
            //{
            //    var StartPointInfo = M2Share.StartPointList[i];
            //    if (StartPointInfo.m_sMapName == m_PEnvir.sMapName)
            //    {
            //        m_CurSafeZoneList.Add(StartPointInfo);
            //    }
            //}
            //if ((m_btRaceServer == Grobal2.RC_PLAYOBJECT) && !((TPlayObject)(this)).m_boOffLineFlag)
            //{
            //   ((TPlayObject)(this)).CheckMapEvent(5, "");
            //}
        }

        internal void Dispose(object obj)
        {
            obj = null;
        }

        internal string format(string str, params object[] par)
        {
            return string.Format(str, par);
        }
    }
}
