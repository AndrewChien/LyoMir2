using ProtoBuf;

namespace SystemModule
{
    [ProtoContract]
    public class THumDataInfo
    {
        [ProtoMember(1)] public TRecordHeader Header { get; set; }
        [ProtoMember(2)] public THumInfoData Data { get; set; }

        public THumDataInfo()
        {
            Header = new TRecordHeader();
            Data = new THumInfoData();
        }
    }

    [ProtoContract]
    public class SaveHumDataPacket : CmdPacket
    {
        [ProtoMember(1)]
        public string sAccount { get; set; }
        [ProtoMember(2)]
        public string sCharName { get; set; }
        [ProtoMember(3)]
        public THumDataInfo HumDataInfo { get; set; }
    }

    [ProtoContract]
    public class LoadHumDataPacket : CmdPacket
    {
        [ProtoMember(1)]
        public string sAccount { get; set; }
        [ProtoMember(2)]
        public string sChrName { get; set; }
        [ProtoMember(3)]
        public string sUserAddr { get; set; }
        [ProtoMember(4)]
        public int nSessionID { get; set; }
        [ProtoMember(5)]
        public bool boRobotSessionLoad { get; set; }
    }

    [ProtoContract]
    public class RenameHumDataPacket : CmdPacket
    {
        [ProtoMember(1)]
        public string sOldCharName { get; set; }
        [ProtoMember(2)]
        public string sNewCharName { get; set; }
    }

    [ProtoContract]
    public class RenameHumDataResponsePacket : CmdPacket
    {
        [ProtoMember(1)]
        public int nPlayerId { get; set; }
        [ProtoMember(2)]
        public string sMessage { get; set; }
    }

    [ProtoContract]
    public class THumInfoData
    {
        public const int UnlimitedStoragePositionOffset = 1000000;
        public const int GodBlessSlotCount = 12;
        public const int JewelryCasketSlotCount = 6;
        public const int ExtendedEquipSlotCount = 16;

        [ProtoMember(1)]
        public string sCharName;
        [ProtoMember(2)]
        public string sCurMap;
        [ProtoMember(3)]
        public short wCurX;
        [ProtoMember(4)]
        public short wCurY;
        [ProtoMember(5)]
        public byte btDir;
        [ProtoMember(6)]
        public byte btHair;
        [ProtoMember(7)]
        public byte btSex;
        [ProtoMember(8)]
        public byte btJob;
        [ProtoMember(9)]
        public int nGold;
        [ProtoMember(10)]
        public TAbility Abil;
        [ProtoMember(11)]
        public ushort[] wStatusTimeArr;
        [ProtoMember(12)]
        public string sHomeMap;
        [ProtoMember(13)]
        public short wHomeX;
        [ProtoMember(14)]
        public short wHomeY;
        [ProtoMember(15)]
        public TNakedAbility BonusAbil;
        [ProtoMember(16)]
        public int nBonusPoint;
        [ProtoMember(17)]
        public byte btCreditPoint;
        [ProtoMember(18)]
        public byte btReLevel;
        [ProtoMember(19)]
        public string sMasterName;
        [ProtoMember(20)]
        public bool boMaster;
        [ProtoMember(21)]
        public string sDearName;
        [ProtoMember(22)]
        public string sStoragePwd;
        [ProtoMember(23)]
        public int nGameGold;
        [ProtoMember(24)]
        public int nGamePoint;
        [ProtoMember(25)]
        public int nPayMentPoint;
        [ProtoMember(26)]
        public int nPKPoint;
        [ProtoMember(27)]
        public byte btAllowGroup;
        [ProtoMember(28)]
        public byte btF9;
        [ProtoMember(29)]
        public byte btAttatckMode;
        [ProtoMember(30)]
        public byte btIncHealth;
        [ProtoMember(31)]
        public byte btIncSpell;
        [ProtoMember(32)]
        public byte btIncHealing;
        [ProtoMember(33)]
        public byte btFightZoneDieCount;
        [ProtoMember(34)]
        public byte btEE;
        [ProtoMember(35)]
        public byte btEF;
        [ProtoMember(36)]
        public string sAccount;
        [ProtoMember(37)]
        public bool boLockLogon;
        [ProtoMember(38)]
        public short wContribution;
        [ProtoMember(39)]
        public int nHungerStatus;
        [ProtoMember(40)]
        public bool boAllowGuildReCall;
        [ProtoMember(41)]
        public short wGroupRcallTime;
        [ProtoMember(42)]
        public double dBodyLuck;
        [ProtoMember(43)]
        public bool boAllowGroupReCall;
        [ProtoMember(44)]
        public byte[] QuestUnitOpen;
        [ProtoMember(45)]
        public byte[] QuestUnit;
        [ProtoMember(46)]
        public byte[] QuestFlag;
        [ProtoMember(47)]
        public byte MarryCount;
        [ProtoMember(48)]
        public TUserItem[] HumItems;
        [ProtoMember(49)]
        public TUserItem[] BagItems;
        [ProtoMember(50)]
        public TUserItem[] StorageItems;
        [ProtoMember(51)]
        public TMagicRcd[] Magic;
        [ProtoMember(52)]
        public TLimitedHeroData[] LimitedHeroes;
        [ProtoMember(53)]
        public byte btHairColor;
        [ProtoMember(54)]
        public byte btWearColor;
        [ProtoMember(55)]
        public string sDailyQuestState;
        [ProtoMember(56)]
        public string sScriptCommandState;
        [ProtoMember(57)]
        public int nAddMaxBagWeight;
        [ProtoMember(58)]
        public TUserItem[] UnlimitedStorageItems;
        [ProtoMember(59)]
        public bool boHairRgbColorActive;
        [ProtoMember(60)]
        public byte btHairColorRed;
        [ProtoMember(61)]
        public byte btHairColorGreen;
        [ProtoMember(62)]
        public byte btHairColorBlue;
        [ProtoMember(63)]
        public TUserItem[] GodBlessItems;
        [ProtoMember(64)]
        public TUserItem[] FashionGodBlessItems;
        [ProtoMember(65)]
        public TUserItem[] JewelryCasketItems;
        [ProtoMember(66)]
        public TUserItem[] FashionJewelryCasketItems;
        [ProtoMember(67)]
        public TUserItem[] ExtendedEquipItems;

        public THumInfoData()
        {

        }

        public void Initialization()
        {
            QuestUnitOpen = new byte[128];
            QuestUnit = new byte[128];
            QuestFlag = new byte[128];
            HumItems = new TUserItem[13];
            BagItems = new TUserItem[46];
            StorageItems = new TUserItem[50];
            UnlimitedStorageItems = new TUserItem[0];
            GodBlessItems = CreateEmptyUserItems(GodBlessSlotCount);
            FashionGodBlessItems = CreateEmptyUserItems(GodBlessSlotCount);
            JewelryCasketItems = CreateEmptyUserItems(JewelryCasketSlotCount);
            FashionJewelryCasketItems = CreateEmptyUserItems(JewelryCasketSlotCount);
            ExtendedEquipItems = CreateEmptyUserItems(ExtendedEquipSlotCount);
            Magic = new TMagicRcd[Grobal2.MAXMAGIC];
            LimitedHeroes = new TLimitedHeroData[0];
            sDailyQuestState = string.Empty;
            sScriptCommandState = string.Empty;
            Abil = new TAbility();
            BonusAbil = new TNakedAbility();
            wStatusTimeArr = new ushort[12];
        }

        private static TUserItem[] CreateEmptyUserItems(int length)
        {
            var items = new TUserItem[length];
            for (var i = 0; i < items.Length; i++)
            {
                items[i] = new TUserItem();
            }

            return items;
        }
    }

    [ProtoContract]
    public class TLimitedHeroData
    {
        public const int LegacyHeroClientBagSize = 40;
        public const int LegacyHeroBagCapacity = Grobal2.MAXBAGITEM - 6;
        public const int LegacyHeroUseItemSlotCount = 13;
        public const int LegacyHeroMagicCapacity = Grobal2.MAXMAGIC;
        public const int GodBlessSlotCount = THumInfoData.GodBlessSlotCount;
        public const int JewelryCasketSlotCount = THumInfoData.JewelryCasketSlotCount;
        public const int ExtendedEquipSlotCount = THumInfoData.ExtendedEquipSlotCount;
        public const int HERO_MIIDX_OFFSET = 5000;
        public const int SAVE_MIIDX_OFFSET = HERO_MIIDX_OFFSET + 500;
        public const int STALL_MIIDX_OFFSET = HERO_MIIDX_OFFSET + 500 + 50;
        public const int DETECT_MIIDX_OFFSET = HERO_MIIDX_OFFSET + 500 + 50 + 10 + 1;

        [ProtoMember(1)]
        public int Slot;
        [ProtoMember(2)]
        public string sHeroName;
        [ProtoMember(3)]
        public bool boSealed;
        [ProtoMember(4)]
        public string sMapName;
        [ProtoMember(5)]
        public short wCurrX;
        [ProtoMember(6)]
        public short wCurrY;
        [ProtoMember(7)]
        public byte btDir;
        [ProtoMember(8)]
        public byte btSex;
        [ProtoMember(9)]
        public byte btJob;
        [ProtoMember(10)]
        public TAbility Abil;
        [ProtoMember(11)]
        public TAbility WAbil;
        [ProtoMember(12)]
        public TUserItem[] HumItems;
        [ProtoMember(13)]
        public TUserItem[] BagItems;
        [ProtoMember(14)]
        public TUserItem[] StorageItems;
        [ProtoMember(15)]
        public TMagicRcd[] Magic;
        [ProtoMember(16)]
        public long UpdatedUtcTicks;
        [ProtoMember(17)]
        public int nLegacyHeroBagSize;
        [ProtoMember(18)]
        public int nLegacyHeroBagCapacity;
        [ProtoMember(19)]
        public int nLegacyHeroUseItemSlotCount;
        [ProtoMember(20)]
        public int nLegacyHeroMagicCapacity;
        [ProtoMember(21)]
        public int nLegacyHeroMakeIndexOffset;
        [ProtoMember(22)]
        public int nLegacyHeroSaveMakeIndexOffset;
        [ProtoMember(23)]
        public TLimitedHeroRuntimeState RuntimeState;
        [ProtoMember(24)]
        public int nPKPoint;
        [ProtoMember(25)]
        public int nLoyalPoint;
        [ProtoMember(26)]
        public string sScriptCommandState;
        [ProtoMember(27)]
        public int nScriptSuckDamage;
        [ProtoMember(28)]
        public int nScriptSuckDamageRate;
        [ProtoMember(29)]
        public int nScriptSuckDamageSuccessRate;
        [ProtoMember(30)]
        public TUserItem[] GodBlessItems;
        [ProtoMember(31)]
        public TUserItem[] FashionGodBlessItems;
        [ProtoMember(32)]
        public TUserItem[] JewelryCasketItems;
        [ProtoMember(33)]
        public TUserItem[] FashionJewelryCasketItems;
        [ProtoMember(34)]
        public TUserItem[] ExtendedEquipItems;

        public TLimitedHeroData()
        {
            Initialization();
        }

        public void Initialization()
        {
            sHeroName = string.Empty;
            sMapName = string.Empty;
            sScriptCommandState = string.Empty;
            Abil = new TAbility();
            WAbil = new TAbility();
            HumItems = new TUserItem[LegacyHeroUseItemSlotCount];
            BagItems = new TUserItem[LegacyHeroBagCapacity];
            StorageItems = new TUserItem[50];
            GodBlessItems = new TUserItem[GodBlessSlotCount];
            FashionGodBlessItems = new TUserItem[GodBlessSlotCount];
            JewelryCasketItems = new TUserItem[JewelryCasketSlotCount];
            FashionJewelryCasketItems = new TUserItem[JewelryCasketSlotCount];
            ExtendedEquipItems = new TUserItem[ExtendedEquipSlotCount];
            Magic = new TMagicRcd[LegacyHeroMagicCapacity];
            nLegacyHeroBagSize = LegacyHeroClientBagSize;
            nLegacyHeroBagCapacity = LegacyHeroBagCapacity;
            nLegacyHeroUseItemSlotCount = LegacyHeroUseItemSlotCount;
            nLegacyHeroMagicCapacity = LegacyHeroMagicCapacity;
            nLegacyHeroMakeIndexOffset = HERO_MIIDX_OFFSET;
            nLegacyHeroSaveMakeIndexOffset = SAVE_MIIDX_OFFSET;
            RuntimeState = new TLimitedHeroRuntimeState();
            for (var i = 0; i < HumItems.Length; i++)
            {
                HumItems[i] = new TUserItem();
            }

            for (var i = 0; i < BagItems.Length; i++)
            {
                BagItems[i] = new TUserItem();
            }

            for (var i = 0; i < StorageItems.Length; i++)
            {
                StorageItems[i] = new TUserItem();
            }

            for (var i = 0; i < GodBlessItems.Length; i++)
            {
                GodBlessItems[i] = new TUserItem();
            }

            for (var i = 0; i < FashionGodBlessItems.Length; i++)
            {
                FashionGodBlessItems[i] = new TUserItem();
            }

            for (var i = 0; i < JewelryCasketItems.Length; i++)
            {
                JewelryCasketItems[i] = new TUserItem();
            }

            for (var i = 0; i < FashionJewelryCasketItems.Length; i++)
            {
                FashionJewelryCasketItems[i] = new TUserItem();
            }

            for (var i = 0; i < ExtendedEquipItems.Length; i++)
            {
                ExtendedEquipItems[i] = new TUserItem();
            }

            for (var i = 0; i < Magic.Length; i++)
            {
                Magic[i] = new TMagicRcd();
            }
        }
    }

    [ProtoContract]
    public class TLimitedHeroRuntimeState
    {
        [ProtoMember(1)] public bool boOnlineAtSave;
        [ProtoMember(2)] public int nOwnerTargetId;
        [ProtoMember(3)] public short wOwnerTargetX;
        [ProtoMember(4)] public short wOwnerTargetY;
        [ProtoMember(5)] public int nHeroTargetId;
        [ProtoMember(6)] public short wHeroTargetX;
        [ProtoMember(7)] public short wHeroTargetY;
        [ProtoMember(8)] public int dwHeroTargetFocusTick;
        [ProtoMember(9)] public ushort[] HeroStatusTimeArr;
        [ProtoMember(10)] public bool boHeroHideMode;
        [ProtoMember(11)] public bool boHeroTransparent;
        [ProtoMember(12)] public bool boHeroMagicShield;
        [ProtoMember(13)] public bool boGuardPointActive;
        [ProtoMember(14)] public short wGuardX;
        [ProtoMember(15)] public short wGuardY;
        [ProtoMember(16)] public bool boProtectionHpEnabled;
        [ProtoMember(17)] public bool boProtectionMpEnabled;
        [ProtoMember(18)] public bool boProtectionSpecialEnabled;
        [ProtoMember(19)] public bool boProtectionSpecialOnMpLow;
        [ProtoMember(20)] public int nProtectionHpPercent;
        [ProtoMember(21)] public int nProtectionMpPercent;
        [ProtoMember(22)] public int nProtectionSpecialPercent;
        [ProtoMember(23)] public int nProtectionHpInterval;
        [ProtoMember(24)] public int nProtectionMpInterval;
        [ProtoMember(25)] public int nProtectionSpecialInterval;
        [ProtoMember(26)] public int nAiMoveCount;
        [ProtoMember(27)] public int nAiAttackCount;
        [ProtoMember(28)] public int nAiLastTargetId;
        [ProtoMember(29)] public int nAiLastDamage;
        [ProtoMember(30)] public int nAiSpellCount;
        [ProtoMember(31)] public int nAiLastSpellId;
        [ProtoMember(32)] public int nAiLastSpellTargetId;
        [ProtoMember(33)] public int nAiLastSpellMpCost;
        [ProtoMember(34)] public int dwAiSpellTick;
        [ProtoMember(35)] public int dwAiFireWallTick;
        [ProtoMember(36)] public int dwAiWizardKillUndeadTick;
        [ProtoMember(37)] public int dwAiWarriorPowerHitTick;
        [ProtoMember(38)] public int dwAiWarriorGroupDeDingTick;
        [ProtoMember(39)] public int nAiSlaveTargetCount;
        [ProtoMember(40)] public int nAiLastSlaveTargetId;
        [ProtoMember(41)] public int dwAiSlaveTargetTick;
        [ProtoMember(42)] public int nAiRecallCount;
        [ProtoMember(43)] public int nAiLastRecallCount;
        [ProtoMember(44)] public int nAiLastRecalledSlaveId;
        [ProtoMember(45)] public int nAiRecallTargetCount;
        [ProtoMember(46)] public int nAiRecallFollowCount;
        [ProtoMember(47)] public int nAiRecallGuardCount;
        [ProtoMember(48)] public int dwAiRecallTick;
        [ProtoMember(49)] public int nAiSupplyCount;
        [ProtoMember(50)] public int nAiLastSupplyMakeIndex;
        [ProtoMember(51)] public int nAiLastSupplyStdMode;
        [ProtoMember(52)] public int nAiLastSupplyType;
        [ProtoMember(53)] public int dwAiSupplyTick;
        [ProtoMember(54)] public int dwAiSpecialSupplyTick;
        [ProtoMember(55)] public int nAiPickupCount;
        [ProtoMember(56)] public int nAiLastPickupMakeIndex;
        [ProtoMember(57)] public short wAiLastPickupX;
        [ProtoMember(58)] public short wAiLastPickupY;
        [ProtoMember(59)] public int nAiPickupFilterSkipCount;
        [ProtoMember(60)] public int nAiLastPickupFilterMakeIndex;
        [ProtoMember(61)] public int nAiPathMoveCount;
        [ProtoMember(62)] public short wAiLastPathTargetX;
        [ProtoMember(63)] public short wAiLastPathTargetY;
        [ProtoMember(64)] public int dwAiPickupTick;
        [ProtoMember(65)] public int dwAiTick;
        [ProtoMember(66)] public bool boJointAttackQueued;
        [ProtoMember(67)] public bool boJointAttackExecuted;
        [ProtoMember(68)] public int nJointAttackMagicId;
        [ProtoMember(69)] public int nJointAttackTargetId;
        [ProtoMember(70)] public int nJointAttackDamage;
        [ProtoMember(71)] public int dwJointAttackTick;
        [ProtoMember(72)] public int dwJointAttackExecutedTick;
        [ProtoMember(73)] public int dwJointAttackLastSuccessTick;
        [ProtoMember(74)] public int dwJointAttackCooldownUntilTick;
        [ProtoMember(75)] public int nJointAttackLockedTargetId;
        [ProtoMember(76)] public short wJointAttackLockedTargetX;
        [ProtoMember(77)] public short wJointAttackLockedTargetY;
        [ProtoMember(78)] public int nJointAttackDuraMessageCount;
        [ProtoMember(79)] public int nJointAttackPowerMessageCount;
        [ProtoMember(80)] public int nJointAttackSpellMessageCount;
        [ProtoMember(81)] public int nJointAttackLastDuraMessageDura;
        [ProtoMember(82)] public int nJointAttackLastDuraMessageMax;
        [ProtoMember(83)] public int nJointAttackLastPowerMessageEnergy;
        [ProtoMember(84)] public int nJointAttackLastPowerMessageMax;
        [ProtoMember(85)] public int nJointAttackLastSpellMessageHeroId;
        [ProtoMember(86)] public int nJointAttackLastSpellMessageMagicId;
        [ProtoMember(87)] public short wJointAttackLastSpellMessageTargetX;
        [ProtoMember(88)] public short wJointAttackLastSpellMessageTargetY;
        [ProtoMember(89)] public int nJointAttackFailCount;
        [ProtoMember(90)] public int nJointAttackCooldownRejectCount;
        [ProtoMember(91)] public int nJointAttackLastFailMagicId;
        [ProtoMember(92)] public int nJointAttackLastFailTargetId;
        [ProtoMember(93)] public int dwJointAttackLastFailTick;
        [ProtoMember(94)] public string sJointAttackLastFailReason;
        [ProtoMember(95)] public int nAngryRecoverIntervalReduction;
        [ProtoMember(96)] public int dwAngryRecoverReductionExpireTick;
        [ProtoMember(97)] public int dwAngryRecoverTick;

        public TLimitedHeroRuntimeState()
        {
            Initialization();
        }

        public void Initialization()
        {
            HeroStatusTimeArr = new ushort[12];
            boProtectionHpEnabled = true;
            boProtectionMpEnabled = true;
            boProtectionSpecialEnabled = true;
            boProtectionSpecialOnMpLow = true;
            nProtectionHpPercent = 88;
            nProtectionMpPercent = 88;
            nProtectionSpecialPercent = 88;
            nProtectionHpInterval = 4000;
            nProtectionMpInterval = 4000;
            nProtectionSpecialInterval = 1000;
            sJointAttackLastFailReason = string.Empty;
        }
    }
}
