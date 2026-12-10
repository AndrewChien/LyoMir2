using OpenMir2;
using OpenMir2.Common;
using OpenMir2.Consts;
using OpenMir2.Data;
using OpenMir2.Enums;
using OpenMir2.Packets.ClientPackets;
using ScriptSystem;
using ScriptSystem.Consts;
using SystemModule;
using SystemModule.Actors;
using SystemModule.Castles;
using SystemModule.Const;
using SystemModule.Data;
using SystemModule.Enums;
using SystemModule.MagicEvent;
using SystemModule.MagicEvent.Events;
using SystemModule.Maps;
using SystemModule.ModuleEvent;
using SystemModule.SubSystem;

namespace ScriptSystem.Processings
{
    /// <summary>
    /// 脚本命令执行处理模块
    /// </summary>
    public class ExecutionProcessingSys : ProcessingBase
    {
        /// <summary>
        /// 全局变量消息处理列表
        /// </summary>
        private static Dictionary<int, HandleExecutionMessage> ProcessExecutionMessage;
        private static readonly object ScriptRandomMapGateLock = new object();
        private static readonly Dictionary<string, List<ScriptRandomMapGate>> ScriptRandomMapGates = new(StringComparer.OrdinalIgnoreCase);
        private static readonly object ScriptMapRouteLock = new object();
        private static readonly Dictionary<int, ScriptMapRoute> ScriptMapRoutes = new();
        private const int JewelExpStdMode = 49;
        private const int JewelExpUnit = 10000;
        private static readonly object DealGoldLock = new object();
        private static readonly Dictionary<long, DealGoldContext> DealGoldContexts = new();
        private const int ItemUpgradeCountDescIndex = 9;
        private const int TagMapSlotMin = 1;
        private const int TagMapSlotMax = 6;
        private const int DealGoldContextTimeout = 60 * 1000;
        private const int ChangeModeExDcUp = 0;
        private const int ChangeModeExMcUp = 1;
        private const int ChangeModeExScUp = 2;
        private const int ChangeModeExHitSpeedUp = 3;
        private const int ChangeModeExHpUp = 4;
        private const int ChangeModeExMpUp = 5;
        private const int ChangeHumAbilityCount = 20;
        private const int ChangeHumAbilityMaxValue = 65535;
        private const string DealGoldStartLabel = "@startdealgold";
        private const string DealGoldPositionLabel = "@dealgoldpost";
        private const string DealGoldFailLabel = "@dealgoldFail";
        private const string DealGoldInputFailLabel = "@dealgoldInputFail";
        private const string DealGoldPlayErrorLabel = "@dealgoldPlayError";
        private const string DealGoldSuccessLabel = "@dealgoldPlayOK";
        // CHM 256色值表漏写 32 的编号且 255 未设置 bgColor，分别按相邻色和 HTML 默认白色兼容。
        private static readonly int[] ItemNameColorPalette =
        {
            0x000000, 0x800000, 0x008000, 0x808000, 0x000080, 0x800080, 0x008080, 0xC0C0C0,
            0x558097, 0x9DB9C8, 0x7B7373, 0x2D2929, 0x5A5252, 0x635A5A, 0x423939, 0x1D1818,
            0x181010, 0x291818, 0x100808, 0xF27971, 0xE1675F, 0xFF5A5A, 0xFF3131, 0xD65A52,
            0x941000, 0x942918, 0x390800, 0x731000, 0xB51800, 0xBD6352, 0x421810, 0xFFAA99,
            0x733929, 0x733929, 0xA54A31, 0x947B73, 0xBD5231, 0x522110, 0x7B3118, 0x2D1810,
            0x8C4A31, 0x942900, 0xBD3100, 0xC67352, 0x6B3118, 0xC66B42, 0xCE4A00, 0xA56339,
            0x5A3118, 0x2A1000, 0x150800, 0x3A1800, 0x080000, 0x290000, 0x4A0000, 0x9D0000,
            0xDC0000, 0xDE0000, 0xFB0000, 0x9C7352, 0x946B4A, 0x734A29, 0x523118, 0x8C4A18,
            0x884411, 0x4A2100, 0x211810, 0xD6945A, 0xC66B21, 0xEF6B00, 0xFF7700, 0xA59484,
            0x423121, 0x181008, 0x291808, 0x211000, 0x392918, 0x8C6339, 0x422910, 0x6B4218,
            0x7B4A18, 0x944A00, 0x8C847B, 0x6B635A, 0x4A4239, 0x292118, 0x463929, 0xB5A594,
            0x7B6B5A, 0xCEB194, 0xA58C73, 0x8C735A, 0xB59473, 0xD6A573, 0xEFA54A, 0xEFC68C,
            0x7B6342, 0x6B5639, 0xBD945A, 0x633900, 0xD6C6AD, 0x524229, 0x946318, 0xEFD6AD,
            0xA58C63, 0x635A4A, 0xBDA57B, 0x5A4218, 0xBD8C31, 0x353129, 0x948463, 0x7B6B4A,
            0xA58C5A, 0x5A4A29, 0x9C7B39, 0x423110, 0xEFAD21, 0x181000, 0x292100, 0x9C6B00,
            0x94845A, 0x524218, 0x6B5A29, 0x7B6321, 0x9C7B21, 0xDEA500, 0x5A5239, 0x312910,
            0xCEBD7B, 0x635A39, 0x94844A, 0xC6A529, 0x109C18, 0x428C4A, 0x318C42, 0x109429,
            0x081810, 0x081818, 0x082910, 0x184229, 0xA5B5AD, 0x6B7373, 0x182929, 0x18424A,
            0x31424A, 0x63C6DE, 0x44DDFF, 0x8CD6EF, 0x736B39, 0xF7DE39, 0xF7EF8C, 0xF7E700,
            0x6B6B5A, 0x5A8CA5, 0x39B5EF, 0x4A9CCE, 0x3184B5, 0x31526B, 0xDEDED6, 0xBDBDB5,
            0x8C8C84, 0xF7F7DE, 0x000818, 0x081839, 0x081029, 0x081800, 0x082900, 0x0052A5,
            0x007BDE, 0x10294A, 0x10396B, 0x10528C, 0x215AA5, 0x10315A, 0x104284, 0x315284,
            0x182131, 0x4A5A7B, 0x526BA5, 0x293963, 0x104ADE, 0x292921, 0x4A4A39, 0x292918,
            0x4A4A29, 0x7B7B42, 0x9C9C4A, 0x5A5A29, 0x424214, 0x393900, 0x595900, 0xCA352C,
            0x6B7321, 0x293100, 0x313910, 0x313918, 0x424A00, 0x526318, 0x5A7329, 0x314A18,
            0x182100, 0x183100, 0x183910, 0x63844A, 0x6BBD4A, 0x63B54A, 0x63BD4A, 0x5A9C4A,
            0x4A8C39, 0x63C64A, 0x63D64A, 0x52844A, 0x317329, 0x63C65A, 0x52BD4A, 0x10FF00,
            0x182918, 0x4A884A, 0x4AE74A, 0x005A00, 0x008800, 0x009400, 0x00DE00, 0x00EE00,
            0x00FB00, 0x4A5A94, 0x6373B5, 0x7B8CD6, 0x6B7BD6, 0x7788FF, 0xC6C6CE, 0x94949C,
            0x9C94C6, 0x313139, 0x291884, 0x180084, 0x4A4252, 0x52427B, 0x635A73, 0xCEB5F7,
            0x8C7B9C, 0x7722CC, 0xDDAAFF, 0xF0B42A, 0xDF009F, 0xE317B3, 0xFFFBF0, 0xA0A0A4,
            0x808080, 0xFF0000, 0x00FF00, 0xFFFF00, 0x0000FF, 0xFF00FF, 0x00FFFF, 0xFFFFFF
        };

        internal static bool TryGetItemNameColorRgb(int colorIndex, out int rgb)
        {
            if (colorIndex < 0 || colorIndex >= ItemNameColorPalette.Length)
            {
                rgb = 0;
                return false;
            }

            rgb = ItemNameColorPalette[colorIndex];
            return true;
        }
        private delegate void HandleExecutionMessage(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success);

        private sealed class ScriptRandomMapGate
        {
            public string Name { get; init; }
            public IEnvirnoment SourceEnvir { get; init; }
            public string SourceMap { get; init; }
            public short SourceX { get; init; }
            public short SourceY { get; init; }
            public string DestMap { get; init; }
            public short DestX { get; init; }
            public short DestY { get; init; }
            public int RouteId { get; init; }
        }

        private sealed class ScriptMapRoute
        {
            public int RouteId { get; init; }
            public IEnvirnoment SourceEnvir { get; set; }
            public string SourceMap { get; set; } = string.Empty;
            public short SourceX { get; set; }
            public short SourceY { get; set; }
            public bool HasSource { get; set; }
            public IEnvirnoment DestEnvir { get; set; }
            public string DestMap { get; set; } = string.Empty;
            public short DestX { get; set; }
            public short DestY { get; set; }
            public bool HasDest { get; set; }
        }

        private readonly record struct DealGoldContext(int TargetActorId, int StartTick);

        public ExecutionProcessingSys()
        {
        }

        public void Initialize()
        {
            ProcessExecutionMessage = new Dictionary<int, HandleExecutionMessage>();
            ProcessExecutionMessage[(int)ExecutionCode.Set] = ActionOfSet;
            ProcessExecutionMessage[(int)ExecutionCode.ReSet] = ActionOfReSet;
            ProcessExecutionMessage[(int)ExecutionCode.SetOpen] = ActionOfSetOpen;
            ProcessExecutionMessage[(int)ExecutionCode.SetUnit] = ActionOfSetUnit;
            ProcessExecutionMessage[(int)ExecutionCode.ResetUnit] = ActionOfResetUnit;
            ProcessExecutionMessage[(int)ExecutionCode.Break] = ActionOfBreak;
            ProcessExecutionMessage[(int)ExecutionCode.Give] = ActionOfGiveItem;
            ProcessExecutionMessage[(int)ExecutionCode.GiveEx] = ActionOfGiveItem;
            ProcessExecutionMessage[(int)ExecutionCode.ThrowItem] = ActionOfThrowitem;
            ProcessExecutionMessage[(int)ExecutionCode.DropItemMap] = ActionOfDropItemMap;
            ProcessExecutionMessage[(int)ExecutionCode.RandomMove] = ActionOfRandomMove;
            ProcessExecutionMessage[(int)ExecutionCode.ReCallMob] = ActionOfRecallmob;
            ProcessExecutionMessage[(int)ExecutionCode.MonreCall] = ActionOfRecallmob;
            ProcessExecutionMessage[(int)ExecutionCode.Monpwr] = ActionOfMonPwr;
            ProcessExecutionMessage[(int)ExecutionCode.MonGenp] = ActionOfMonGenp;
            ProcessExecutionMessage[(int)ExecutionCode.Hairstyle] = ActionOfChangeHairStyle;
            ProcessExecutionMessage[(int)ExecutionCode.ReCallgroupMembers] = ActionOfRecallGroupMembers;
            ProcessExecutionMessage[(int)ExecutionCode.Return] = ActionOfBreak;
            ProcessExecutionMessage[(int)ExecutionCode.ClearNameList] = ActionOfClearList;
            ProcessExecutionMessage[(int)ExecutionCode.Mapting] = ActionOfMapTing;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeLevel] = ActionOfChangeLevel;
            ProcessExecutionMessage[(int)ExecutionCode.Marry] = ActionOfMarry;
            ProcessExecutionMessage[(int)ExecutionCode.Master] = ActionOfMaster;
            ProcessExecutionMessage[(int)ExecutionCode.UnMaster] = ActionOfUnMaster;
            ProcessExecutionMessage[(int)ExecutionCode.UnMarry] = ActionOfUnMarry;
            ProcessExecutionMessage[(int)ExecutionCode.GetMarried] = ActionOfGetMarried;
            ProcessExecutionMessage[(int)ExecutionCode.Divorce] = ActionOfDivorce;
            ProcessExecutionMessage[(int)ExecutionCode.GetMarry] = ActionOfGetMarry;
            ProcessExecutionMessage[(int)ExecutionCode.GetMaster] = ActionOfGetMaster;
            ProcessExecutionMessage[(int)ExecutionCode.ClearSkill] = ActionOfClearSkill;
            ProcessExecutionMessage[(int)ExecutionCode.DelnoJobSkill] = ActionOfDelNoJobSkill;
            ProcessExecutionMessage[(int)ExecutionCode.DelSkill] = ActionOfDelSkill;
            ProcessExecutionMessage[(int)ExecutionCode.AddSkill] = ActionOfAddSkill;
            ProcessExecutionMessage[(int)ExecutionCode.SkillLevel] = ActionOfSkillLevel;
            ProcessExecutionMessage[(int)ExecutionCode.ChangePkPoint] = ActionOfChangePkPoint;
            ProcessExecutionMessage[(int)ExecutionCode.ChangExp] = ActionOfChangeExp;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeExp] = ActionOfChangeExp;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeJob] = ActionOfChangeJob;
            ProcessExecutionMessage[(int)ExecutionCode.Mission] = ActionOfMission;
            ProcessExecutionMessage[(int)ExecutionCode.SetMission] = ActionOfMission;
            ProcessExecutionMessage[(int)ExecutionCode.ActMission] = ActionOfMission;
            ProcessExecutionMessage[(int)ExecutionCode.MobPlace] = ActionOfMobPlace;
            ProcessExecutionMessage[(int)ExecutionCode.ApplyMonMission] = ActionOfMobPlace;
            ProcessExecutionMessage[(int)ExecutionCode.SetMemberType] = ActionOfSetMemberType;
            ProcessExecutionMessage[(int)ExecutionCode.SetMemberLevel] = ActionOfSetMemberLevel;
            ProcessExecutionMessage[(int)ExecutionCode.GameGold] = ActionOfGameGold;
            ProcessExecutionMessage[(int)ExecutionCode.GamePoint] = ActionOfGamePoint;
            ProcessExecutionMessage[(int)ExecutionCode.OffLine] = ActionOfOffLine;
            ProcessExecutionMessage[(int)ExecutionCode.OffLinePlay] = ActionOfOffLinePlay;
            ProcessExecutionMessage[(int)ExecutionCode.StarttakeGold] = ActionOfStartTakeGold;
            ProcessExecutionMessage[(int)ExecutionCode.TakeOnItem] = ActionOfTakeOnItem;
            ProcessExecutionMessage[(int)ExecutionCode.GetUserItemName] = ActionOfGetUserItemName;
            ProcessExecutionMessage[(int)ExecutionCode.TakeOffItem] = ActionOfTakeOffItem;
            ProcessExecutionMessage[(int)ExecutionCode.TakeItemList] = ActionOfTakeItemList;
            ProcessExecutionMessage[(int)ExecutionCode.TakeMine] = ActionOfTakeMine;
            ProcessExecutionMessage[(int)ExecutionCode.GiveFoundryItem] = ActionOfGiveFoundryItem;
            ProcessExecutionMessage[(int)ExecutionCode.ShowFoundryItem] = ActionOfShowFoundryItem;
            ProcessExecutionMessage[(int)ExecutionCode.ReadrandomStr] = ActionOfReadRandomStr;
            ProcessExecutionMessage[(int)ExecutionCode.Read] = ActionOfLoadVar;
            ProcessExecutionMessage[(int)ExecutionCode.Write] = ActionOfSaveVar;
            ProcessExecutionMessage[(int)ExecutionCode.LoadGen] = ActionOfLoadGen;
            ProcessExecutionMessage[(int)ExecutionCode.SetOnTimer] = ActionOfSetOnTimer;
            ProcessExecutionMessage[(int)ExecutionCode.KillScTimer] = ActionOfKillScTimer;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeIpAddress] = ActionOfChangeIpAddress;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeAttatckMode] = ActionOfChangeAttackMode;
            ProcessExecutionMessage[(int)ExecutionCode.Regoto] = ActionOfRegoto;
            ProcessExecutionMessage[(int)ExecutionCode.Lock] = ActionOfLock;
            ProcessExecutionMessage[(int)ExecutionCode.Unlock] = ActionOfUnlock;
            ProcessExecutionMessage[(int)ExecutionCode.DelLineList] = ActionOfDelLineList;
            ProcessExecutionMessage[(int)ExecutionCode.AddTextList] = ActionOfAddTextList;
            ProcessExecutionMessage[(int)ExecutionCode.DelTextList] = ActionOfDelTextList;
            ProcessExecutionMessage[(int)ExecutionCode.GetListString] = ActionOfGetListString;
            ProcessExecutionMessage[(int)ExecutionCode.GetStringPos] = ActionOfGetStringPos;
            ProcessExecutionMessage[(int)ExecutionCode.GetRandomText] = ActionOfGetRandomText;
            ProcessExecutionMessage[(int)ExecutionCode.AddTextListEx] = ActionOfAddTextListEx;
            ProcessExecutionMessage[(int)ExecutionCode.SetStringBlank] = ActionOfSetStringBlank;
            ProcessExecutionMessage[(int)ExecutionCode.AnsirePlaceText] = ActionOfAnsiReplaceText;
            ProcessExecutionMessage[(int)ExecutionCode.EncodeText] = ActionOfEncodeText;
            ProcessExecutionMessage[(int)ExecutionCode.DecodeText] = ActionOfDecodeText;
            ProcessExecutionMessage[(int)ExecutionCode.AddStr] = ActionOfAddStr;
            ProcessExecutionMessage[(int)ExecutionCode.CreateFile] = ActionOfCreateFile;
            ProcessExecutionMessage[(int)ExecutionCode.ForceDirectories] = ActionOfForceDirectories;
            ProcessExecutionMessage[(int)ExecutionCode.FormatStr] = ActionOfFormatStr;
            ProcessExecutionMessage[(int)ExecutionCode.IntToStr] = ActionOfIntToStr;
            ProcessExecutionMessage[(int)ExecutionCode.StrToInt] = ActionOfStrToInt;
            ProcessExecutionMessage[(int)ExecutionCode.LoadValue] = ActionOfLoadValue;
            ProcessExecutionMessage[(int)ExecutionCode.SaveValue] = ActionOfSaveValue;
            ProcessExecutionMessage[(int)ExecutionCode.SaveLog] = ActionOfSaveLog;
            ProcessExecutionMessage[(int)ExecutionCode.ReadValueSql] = ActionOfReadValueSql;
            ProcessExecutionMessage[(int)ExecutionCode.ReadStringSql] = ActionOfReadStringSql;
            ProcessExecutionMessage[(int)ExecutionCode.WriteValueSql] = ActionOfWriteValueSql;
            ProcessExecutionMessage[(int)ExecutionCode.IncValueSql] = ActionOfExecuteValueSql;
            ProcessExecutionMessage[(int)ExecutionCode.DecValueSql] = ActionOfExecuteValueSql;
            ProcessExecutionMessage[(int)ExecutionCode.UpDateValueSql] = ActionOfWriteValueSql;
            ProcessExecutionMessage[(int)ExecutionCode.MapMover] = ActionOfMapMover;
            ProcessExecutionMessage[(int)ExecutionCode.MoveToGmeMap] = ActionOfMapMover;
            ProcessExecutionMessage[(int)ExecutionCode.PasteMap] = ActionOfChangeMapDesc;
            ProcessExecutionMessage[(int)ExecutionCode.AddRandomMapGate] = ActionOfAddRandomMapGate;
            ProcessExecutionMessage[(int)ExecutionCode.DelRandomMapGate] = ActionOfDelRandomMapGate;
            ProcessExecutionMessage[(int)ExecutionCode.GetRandommApGate] = ActionOfGetRandomMapGate;
            ProcessExecutionMessage[(int)ExecutionCode.AddPath] = ActionOfAddPath;
            ProcessExecutionMessage[(int)ExecutionCode.ApplyPath] = ActionOfApplyPath;
            ProcessExecutionMessage[(int)ExecutionCode.ClearPath] = ActionOfClearPath;
            ProcessExecutionMessage[(int)ExecutionCode.GetMapRouteInfo] = ActionOfGetMapRouteInfo;
            ProcessExecutionMessage[(int)ExecutionCode.GroupMove] = ActionOfGroupMove;
            ProcessExecutionMessage[(int)ExecutionCode.GroupMapMove] = ActionOfGroupMapMove;
            ProcessExecutionMessage[(int)ExecutionCode.GuildMove] = ActionOfGuildMove;
            ProcessExecutionMessage[(int)ExecutionCode.GuildMapMove] = ActionOfGuildMapMove;
            ProcessExecutionMessage[(int)ExecutionCode.ReCallHuman] = ActionOfRecallHuman;
            ProcessExecutionMessage[(int)ExecutionCode.GoHome] = ActionOfGoHome;
            ProcessExecutionMessage[(int)ExecutionCode.SendScrollMsg] = ActionOfSendScrollMsg;
            ProcessExecutionMessage[(int)ExecutionCode.SendMoveMsg] = ActionOfSendMoveMsg;
            ProcessExecutionMessage[(int)ExecutionCode.SendDelayMsg] = ActionOfSendDelayMsg;
            ProcessExecutionMessage[(int)ExecutionCode.SendCenterMsg] = ActionOfSendCenterMsg;
            ProcessExecutionMessage[(int)ExecutionCode.TagMapinfo] = ActionOfTagMapInfo;
            ProcessExecutionMessage[(int)ExecutionCode.TagMapMove] = ActionOfTagMapMove;
            ProcessExecutionMessage[(int)ExecutionCode.ClearreMember] = ActionOfClearRemember;
            ProcessExecutionMessage[(int)ExecutionCode.SetOffLinePlay] = ActionOfSetOfflinePlay;
            ProcessExecutionMessage[(int)ExecutionCode.AutoAddGameGold] = ActionOfAutoAddGameGold;
            ProcessExecutionMessage[(int)ExecutionCode.AutoSubGameGold] = ActionOfAutoSubGameGold;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeNameColor] = ActionOfChangeNameColor;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeSlaveNameColor] = ActionOfChangeSlaveNameColor;
            ProcessExecutionMessage[(int)ExecutionCode.ClearPassword] = ActionOfClearPassword;
            ProcessExecutionMessage[(int)ExecutionCode.SavePasswd] = ActionOfSavePasswd;
            ProcessExecutionMessage[(int)ExecutionCode.EnableSendSay] = ActionOfEnableSendSay;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeHearMsgColor] = ActionOfChangeHearMsgColor;
            ProcessExecutionMessage[(int)ExecutionCode.SaveSlaves] = ActionOfSaveSlaves;
            ProcessExecutionMessage[(int)ExecutionCode.GetPoseName] = ActionOfGetPoseName;
            ProcessExecutionMessage[(int)ExecutionCode.GetOppositeHumName] = ActionOfGetPoseName;
            ProcessExecutionMessage[(int)ExecutionCode.Renewlevel] = ActionOfReNewLevel;
            ProcessExecutionMessage[(int)ExecutionCode.KillSlave] = ActionOfKillSlave;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeGender] = ActionOfChangeGender;
            ProcessExecutionMessage[(int)ExecutionCode.KillMonExpRate] = ActionOfKillMonExpRate;
            ProcessExecutionMessage[(int)ExecutionCode.PowerRate] = ActionOfPowerRate;
            ProcessExecutionMessage[(int)ExecutionCode.ChangePerMission] = ActionOfChangePerMission;
            ProcessExecutionMessage[(int)ExecutionCode.BonusPoint] = ActionOfBonusPoint;
            ProcessExecutionMessage[(int)ExecutionCode.TakeBonus] = ActionOfRestBonusPoint;
            ProcessExecutionMessage[(int)ExecutionCode.UseBonusPoint] = ActionOfUseBonusPoint;
            ProcessExecutionMessage[(int)ExecutionCode.AbilityAdd] = ActionOfAbilityAdd;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeHumAbility] = ActionOfChangeHumAbility;
            ProcessExecutionMessage[(int)ExecutionCode.Restrenewlevel] = ActionOfRestReNewLevel;
            ProcessExecutionMessage[(int)ExecutionCode.DelMarry] = ActionOfDelMarry;
            ProcessExecutionMessage[(int)ExecutionCode.CancelMarriagering] = ActionOfDelMarry;
            ProcessExecutionMessage[(int)ExecutionCode.DelMaster] = ActionOfDelMaster;
            ProcessExecutionMessage[(int)ExecutionCode.CreditPoint] = ActionOfChangeCreditPoint;
            ProcessExecutionMessage[(int)ExecutionCode.IncFame] = ActionOfIncFame;
            ProcessExecutionMessage[(int)ExecutionCode.DecFame] = ActionOfDecFame;
            ProcessExecutionMessage[(int)ExecutionCode.SetFame] = ActionOfSetFame;
            ProcessExecutionMessage[(int)ExecutionCode.ClearNeedItems] = ActionOfClearNeedItems;
            ProcessExecutionMessage[(int)ExecutionCode.ClearMakeItems] = ActionOfClearMakeItems;
            ProcessExecutionMessage[(int)ExecutionCode.SetSendMsgFlag] = ActionOfSetSendMsgFlag;
            ProcessExecutionMessage[(int)ExecutionCode.UpgradeItems] = ActionOfUpgradeItems;
            ProcessExecutionMessage[(int)ExecutionCode.UpgradeItemSex] = ActionOfUpgradeItemsEx;
            ProcessExecutionMessage[(int)ExecutionCode.RefineWeapon] = ActionOfRefineWeapon;
            ProcessExecutionMessage[(int)ExecutionCode.ResetrefineWeapon] = ActionOfResetRefineWeapon;
            ProcessExecutionMessage[(int)ExecutionCode.WriteWeaponName] = ActionOfWriteWeaponName;
            ProcessExecutionMessage[(int)ExecutionCode.RandoMupgradeItem] = ActionOfRandomUpgradeItem;
            ProcessExecutionMessage[(int)ExecutionCode.GetBackUpgItem] = ActionOfGetBackUpgItem;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeItemvalue] = ActionOfChangeItemValue;
            ProcessExecutionMessage[(int)ExecutionCode.ClearStoneUpgrade] = ActionOfClearStoneUpgrade;
            ProcessExecutionMessage[(int)ExecutionCode.SetItemsLight] = ActionOfSetItemsLight;
            ProcessExecutionMessage[(int)ExecutionCode.SetItemslightex] = ActionOfSetItemsLight;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeItemDura] = ActionOfChangeItemDura;
            ProcessExecutionMessage[(int)ExecutionCode.GetDlgItemValue] = ActionOfGetDlgItemValue;
            ProcessExecutionMessage[(int)ExecutionCode.AddFunItemDura] = ActionOfAddFunItemDura;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeUseItemStarsLevel] = ActionOfChangeUseItemStarsLevel;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeBagItemStarsLevel] = ActionOfChangeBagItemStarsLevel;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeItems] = ActionOfChangeItemNameColor;
            ProcessExecutionMessage[(int)ExecutionCode.BindbagItem] = ActionOfBindBagItem;
            ProcessExecutionMessage[(int)ExecutionCode.SetItemState] = ActionOfSetItemState;
            ProcessExecutionMessage[(int)ExecutionCode.GiveStateItem] = ActionOfGiveStateItem;
            ProcessExecutionMessage[(int)ExecutionCode.HorseCall] = ActionOfHorseCall;
            ProcessExecutionMessage[(int)ExecutionCode.KillHorse] = ActionOfKillHorse;
            ProcessExecutionMessage[(int)ExecutionCode.HorseRidingBan] = ActionOfHorseRidingBan;
            ProcessExecutionMessage[(int)ExecutionCode.UseremerGencyClose] = ActionOfUserEmergencyClose;
            ProcessExecutionMessage[(int)ExecutionCode.GiveExp] = ActionOfGiveExp;
            ProcessExecutionMessage[(int)ExecutionCode.GiveExpMap] = ActionOfGiveExpMap;
            ProcessExecutionMessage[(int)ExecutionCode.MapKillMonExpRate] = ActionOfMapKillMonExpRate;
            ProcessExecutionMessage[(int)ExecutionCode.MonGenex] = ActionOfMonGenEx;
            ProcessExecutionMessage[(int)ExecutionCode.ApplyMonex] = ActionOfMonGenEx;
            ProcessExecutionMessage[(int)ExecutionCode.ClearMapMon] = ActionOfClearMapMon;
            ProcessExecutionMessage[(int)ExecutionCode.ChangemonLevel] = ActionOfChangeMonLevel;
            ProcessExecutionMessage[(int)ExecutionCode.ClearItemMap] = ActionOfClearItemMap;
            ProcessExecutionMessage[(int)ExecutionCode.SetMapMode] = ActionOfSetMapMode;
            ProcessExecutionMessage[(int)ExecutionCode.Changeweather] = ActionOfChangeWeather;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeMapAttr] = ActionOfChangeMapAttr;
            ProcessExecutionMessage[(int)ExecutionCode.ResetMapAttr] = ActionOfResetMapAttr;
            ProcessExecutionMessage[(int)ExecutionCode.PvpZone] = ActionOfPkZone;
            ProcessExecutionMessage[(int)ExecutionCode.PvpZoneEx] = ActionOfPkZone;
            ProcessExecutionMessage[(int)ExecutionCode.RestBonusPoint] = ActionOfRestBonusPoint;
            ProcessExecutionMessage[(int)ExecutionCode.TakeCastleGold] = ActionOfTakeCastleGold;
            ProcessExecutionMessage[(int)ExecutionCode.GetBackCastleGold] = ActionOfGetBackCastleGold;
            ProcessExecutionMessage[(int)ExecutionCode.HumanHp] = ActionOfHumanHp;
            ProcessExecutionMessage[(int)ExecutionCode.HumanMp] = ActionOfHumanMp;
            ProcessExecutionMessage[(int)ExecutionCode.BuildPoint] = ActionOfGuildBuildPoint;
            ProcessExecutionMessage[(int)ExecutionCode.AuraePoint] = ActionOfGuildAuraePoint;
            ProcessExecutionMessage[(int)ExecutionCode.StabilityPoint] = ActionOfGuildstabilityPoint;
            ProcessExecutionMessage[(int)ExecutionCode.FlourishPoint] = ActionOfGuildFlourishPoint;
            ProcessExecutionMessage[(int)ExecutionCode.GuildMemberMaxLimit] = ActionOfGuildMemberMaxLimit;
            ProcessExecutionMessage[(int)ExecutionCode.BuildGuild] = ActionOfBuildGuild;
            ProcessExecutionMessage[(int)ExecutionCode.DissolutionGuild] = ActionOfDissolutionGuild;
            ProcessExecutionMessage[(int)ExecutionCode.AddGuildMember] = ActionOfAddGuildMember;
            ProcessExecutionMessage[(int)ExecutionCode.DelGuildMember] = ActionOfDelGuildMember;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeGuildMaster] = ActionOfChangeGuildMaster;
            ProcessExecutionMessage[(int)ExecutionCode.Proposecastlewar] = ActionOfProposeCastleWar;
            ProcessExecutionMessage[(int)ExecutionCode.Finishcastlewar] = ActionOfFinishCastleWar;
            ProcessExecutionMessage[(int)ExecutionCode.TingWar] = ActionOfFinishCastleWar;
            ProcessExecutionMessage[(int)ExecutionCode.TingCastleVisitor] = ActionOfTingCastleVisitor;
            ProcessExecutionMessage[(int)ExecutionCode.ClearCastleOwner] = ActionOfClearCastleOwner;
            ProcessExecutionMessage[(int)ExecutionCode.CreateNpc] = ActionOfCreateNpc;
            ProcessExecutionMessage[(int)ExecutionCode.DelNpc] = ActionOfDelNpc;
            ProcessExecutionMessage[(int)ExecutionCode.MoveNpc] = ActionOfMoveNpc;
            ProcessExecutionMessage[(int)ExecutionCode.Guildwar] = ActionOfGuildWar;
            ProcessExecutionMessage[(int)ExecutionCode.CapturecastleFlag] = ActionOfCaptureCastleFlag;
            ProcessExecutionMessage[(int)ExecutionCode.MakeCastleDoor] = ActionOfMakeCastleDoor;
            ProcessExecutionMessage[(int)ExecutionCode.RepairCastleDoor] = ActionOfRepairCastleDoor;
            ProcessExecutionMessage[(int)ExecutionCode.OpenMagicbox] = ActionOfOpenMagicBox;
            ProcessExecutionMessage[(int)ExecutionCode.SetRankLevelName] = ActionOfSetRankLevelName;
            ProcessExecutionMessage[(int)ExecutionCode.ShowRankLevlName] = ActionOfShowRankLevelName;
            ProcessExecutionMessage[(int)ExecutionCode.GmExecute] = ActionOfGmExecute;
            ProcessExecutionMessage[(int)ExecutionCode.SendCmd] = ActionOfGmExecute;
            ProcessExecutionMessage[(int)ExecutionCode.GuildChiefItemCount] = ActionOfGuildChiefItemCount;
            ProcessExecutionMessage[(int)ExecutionCode.AddNameDateList] = ActionOfAddNameDateList;
            ProcessExecutionMessage[(int)ExecutionCode.AddNameDateTimeList] = ActionOfAddNameDateTimeList;
            ProcessExecutionMessage[(int)ExecutionCode.DelNameDateList] = ActionOfDelNameDateList;
            ProcessExecutionMessage[(int)ExecutionCode.AddGuildNamedateList] = ActionOfAddGuildNameDateList;
            ProcessExecutionMessage[(int)ExecutionCode.DelGuildNamedateList] = ActionOfDelGuildNameDateList;
            ProcessExecutionMessage[(int)ExecutionCode.MobFireburn] = ActionOfMobFireBurn;
            ProcessExecutionMessage[(int)ExecutionCode.Spell] = ActionOfMapSpell;
            ProcessExecutionMessage[(int)ExecutionCode.MapSpell] = ActionOfMapSpell;
            ProcessExecutionMessage[(int)ExecutionCode.AddMapMagicEvent] = ActionOfAddMapMagicEvent;
            ProcessExecutionMessage[(int)ExecutionCode.RandomAddMapMagicEvent] = ActionOfRandomAddMapMagicEvent;
            ProcessExecutionMessage[(int)ExecutionCode.MakeHealZone] = ActionOfMakeHealZone;
            ProcessExecutionMessage[(int)ExecutionCode.MakeDamageZone] = ActionOfMakeDamageZone;
            ProcessExecutionMessage[(int)ExecutionCode.ClearZone] = ActionOfClearZone;
            ProcessExecutionMessage[(int)ExecutionCode.MessageBox] = ActionOfMessageBox;
            ProcessExecutionMessage[(int)ExecutionCode.WebBrowser] = ActionOfWebBrowser;
            ProcessExecutionMessage[(int)ExecutionCode.OpenHomePage] = ActionOfOpenHomePage;
            ProcessExecutionMessage[(int)ExecutionCode.OpenBook] = ActionOfOpenBook;
            ProcessExecutionMessage[(int)ExecutionCode.OpenBox] = ActionOfOpenBox;
            ProcessExecutionMessage[(int)ExecutionCode.OpenbigDialogBox] = ActionOfOpenBigDialogBox;
            ProcessExecutionMessage[(int)ExecutionCode.CloseBigDialogBox] = ActionOfCloseBigDialogBox;
            ProcessExecutionMessage[(int)ExecutionCode.SysMsg] = ActionOfSysMsg;
            ProcessExecutionMessage[(int)ExecutionCode.SetscriptFlag] = ActionOfSetScriptFlag;
            ProcessExecutionMessage[(int)ExecutionCode.SetautogetExp] = ActionOfAutoGetExp;
            ProcessExecutionMessage[(int)ExecutionCode.Var] = ActionOfVar;
            ProcessExecutionMessage[(int)ExecutionCode.LoadVar] = ActionOfLoadVar;
            ProcessExecutionMessage[(int)ExecutionCode.SaveVar] = ActionOfSaveVar;
            ProcessExecutionMessage[(int)ExecutionCode.ActvarList] = ActionOfActVarList;
            ProcessExecutionMessage[(int)ExecutionCode.SortHumVarToList] = ActionOfSortHumVarToList;
            ProcessExecutionMessage[(int)ExecutionCode.SortHumVarToListEx] = ActionOfSortHumVarToListEx;
            ProcessExecutionMessage[(int)ExecutionCode.CalcVar] = ActionOfCalcVar;
            ProcessExecutionMessage[(int)ExecutionCode.TimeOpen] = ActionOfTimeOpen;
            ProcessExecutionMessage[(int)ExecutionCode.TimeClose] = ActionOfTimeClose;
            ProcessExecutionMessage[(int)ExecutionCode.GuildReCall] = ActionOfGuildRecall;
            ProcessExecutionMessage[(int)ExecutionCode.GroupAddList] = ActionOfGroupAddList;
            ProcessExecutionMessage[(int)ExecutionCode.CreateGroupFail] = ActionOfCreateGroupFail;
            ProcessExecutionMessage[(int)ExecutionCode.ClearList] = ActionOfClearList;
            ProcessExecutionMessage[(int)ExecutionCode.GroupReCall] = ActionOfGroupRecall;
            ProcessExecutionMessage[(int)ExecutionCode.GroupMoveMap] = ActionOfGroupMoveMap;
            ProcessExecutionMessage[(int)ExecutionCode.RepairAll] = ActionOfRepairAllItem;
            ProcessExecutionMessage[(int)ExecutionCode.RepairItem] = ActionOfRepairItem;
            ProcessExecutionMessage[(int)ExecutionCode.GetrepairCost] = ActionOfGetRepairCost;
            ProcessExecutionMessage[(int)ExecutionCode.ClearMission] = ActionOfClearMission;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeMode] = ActionOfChangeMode;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeModeEx] = ActionOfChangeModeEx;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeNewStatus] = ActionOfChangeNewStatus;
            ProcessExecutionMessage[(int)ExecutionCode.Kill] = ActionOfKill;
            ProcessExecutionMessage[(int)ExecutionCode.Kick] = ActionOfKick;
            ProcessExecutionMessage[(int)ExecutionCode.KickAll] = ActionOfKickAll;
            ProcessExecutionMessage[(int)ExecutionCode.KickOffline] = ActionOfKickOffline;
            ProcessExecutionMessage[(int)ExecutionCode.DelayGoto] = ActionOfDelayGoto;
            ProcessExecutionMessage[(int)ExecutionCode.OpenYbDeal] = ActionOfOpenSaleDeal;
            ProcessExecutionMessage[(int)ExecutionCode.QueryYbSell] = ActionOfQuerySaleSell;
            ProcessExecutionMessage[(int)ExecutionCode.QueryYbDeal] = ActionOfQueryTrustDeal;
            ProcessExecutionMessage[(int)ExecutionCode.LineMsg] = ActionOfLineMsg;
            ProcessExecutionMessage[(int)ExecutionCode.SendMsg] = ActionOfLineMsg;
            ProcessExecutionMessage[(int)ExecutionCode.EventMsg] = ActionOfEventMsg;
            ProcessExecutionMessage[(int)ExecutionCode.SendColorMsg] = ActionOfSendColorMsg;
            ProcessExecutionMessage[(int)ExecutionCode.SoundMsg] = ActionOfSoundMsg;
            ProcessExecutionMessage[(int)ExecutionCode.Speak] = ActionOfSpeak;
            ProcessExecutionMessage[(int)ExecutionCode.CaptureSaying] = ActionOfCaptureSaying;
            ProcessExecutionMessage[(int)ExecutionCode.CanUseItem] = ActionOfCanUseItem;
            ProcessExecutionMessage[(int)ExecutionCode.SetShowItemMsg] = ActionOfSetShowItemMsg;
            ProcessExecutionMessage[(int)ExecutionCode.SetMasked] = ActionOfSetMasked;
            ProcessExecutionMessage[(int)ExecutionCode.OpenUserMarket] = ActionOfOpenUserMarket;
            ProcessExecutionMessage[(int)ExecutionCode.SettypeUserMarket] = ActionOfSetTypeUserMarket;
            ProcessExecutionMessage[(int)ExecutionCode.SetShopItemPriceRate] = ActionOfSetShopItemPriceRate;
            ProcessExecutionMessage[(int)ExecutionCode.CheckSoldItemsUserMarket] = ActionOfCheckSoldItemsUserMarket;
            ProcessExecutionMessage[(int)ExecutionCode.ShowEffect] = ActionOfShowEffect;
            ProcessExecutionMessage[(int)ExecutionCode.QueryBagItems] = ActionOfQueryBagItems;
            ProcessExecutionMessage[(int)ExecutionCode.QueryValue] = ActionOfQueryValue;
            ProcessExecutionMessage[(int)ExecutionCode.KillSlaveName] = ActionOfKillSlaveName;
            ProcessExecutionMessage[(int)ExecutionCode.GetCallMob] = ActionOfGetCallMob;
            ProcessExecutionMessage[(int)ExecutionCode.QueryItemDlg] = ActionOfQueryItemDlg;
            ProcessExecutionMessage[(int)ExecutionCode.UpgradeDlgItem] = ActionOfUpgradeDlgItem;
            ProcessExecutionMessage[(int)ExecutionCode.TakeDlgItem] = ActionOfTakeDlgItem;
            ProcessExecutionMessage[(int)ExecutionCode.OpenUpgradeDlg] = ActionOfOpenUpgradeDlg;
            ProcessExecutionMessage[(int)ExecutionCode.OpenItemBoxEx] = ActionOfOpenItemBoxEx;
            ProcessExecutionMessage[(int)ExecutionCode.ReclaimItem] = ActionOfReclaimItem;
            ProcessExecutionMessage[(int)ExecutionCode.LinkPickupItem] = ActionOfLinkPickupItem;
            ProcessExecutionMessage[(int)ExecutionCode.ExchangeMap] = ActionOfExchangeMap;
            ProcessExecutionMessage[(int)ExecutionCode.ReCallMap] = ActionOfReCallMap;
            ProcessExecutionMessage[(int)ExecutionCode.Close] = ActionOfClose;
            ProcessExecutionMessage[(int)ExecutionCode.MapMove] = ActionOfMapMove;
            ProcessExecutionMessage[(int)ExecutionCode.ChallengeMapMove] = ActionOfChallengeMapMove;
            ProcessExecutionMessage[(int)ExecutionCode.HCall] = ActionOfHCall;
            ProcessExecutionMessage[(int)ExecutionCode.GotoLabel] = ActionOfGotoLabel;
            ProcessExecutionMessage[(int)ExecutionCode.GotoLabelEx] = ActionOfGotoLabelEx;
            ProcessExecutionMessage[(int)ExecutionCode.Map] = ActionOfMap;
            ProcessExecutionMessage[(int)ExecutionCode.MonClear] = ActionOfMonClear;
            ProcessExecutionMessage[(int)ExecutionCode.MonGen] = ActionOfMonGen;
            ProcessExecutionMessage[(int)ExecutionCode.ChangeRangeMonPos] = ActionOfChangeRangeMonPos;
            ProcessExecutionMessage[(int)ExecutionCode.TimereCall] = ActionOfTimereCall;
            ProcessExecutionMessage[(int)ExecutionCode.BreakTimereCall] = ActionOfBreakTimereCall;
            ProcessExecutionMessage[(int)ExecutionCode.PkPoint] = ActionOfPkPoint;
            ProcessExecutionMessage[(int)ExecutionCode.DelayCall] = ActionOfDelayCall;
            ProcessExecutionMessage[(int)ExecutionCode.AddNameList] = ActionOfAddNameList;
            ProcessExecutionMessage[(int)ExecutionCode.DelNameList] = ActionOfDelNameList;
            ProcessExecutionMessage[(int)ExecutionCode.AddUserDate] = ActionOfAddUseDateList;
            ProcessExecutionMessage[(int)ExecutionCode.DelUserDate] = ActionOfDelUseDateList;
            ProcessExecutionMessage[(int)ExecutionCode.AddGuildList] = ActionOfAddGuildList;
            ProcessExecutionMessage[(int)ExecutionCode.DelGuildList] = ActionOfDelGuildList;
            ProcessExecutionMessage[(int)ExecutionCode.AddAccountList] = ActionOfAddAccountList;
            ProcessExecutionMessage[(int)ExecutionCode.DelAccountList] = ActionOfDelAccountList;
            ProcessExecutionMessage[(int)ExecutionCode.AddIpList] = ActionOfAddIpList;
            ProcessExecutionMessage[(int)ExecutionCode.DelIpList] = ActionOfDelIpList;
            ProcessExecutionMessage[(int)ExecutionCode.AddBlockIpList] = ActionOfAddBlockIpList;
            ProcessExecutionMessage[(int)ExecutionCode.ClearDelayGoto] = ActionOfClearDelayGoto;
            ProcessExecutionMessage[(int)ExecutionCode.ChangereCommendGameGold] = ActionOfChangeGameGlory;
            ProcessExecutionMessage[(int)ExecutionCode.SetRandomNo] = ActionOfSetRandomNo;
            ProcessExecutionMessage[(int)ExecutionCode.PlayDice] = ActionOfPlayDice;
            ProcessExecutionMessage[(int)ExecutionCode.Exeaction] = ActionOfExeaction;
            ProcessExecutionMessage[(int)ExecutionCode.Dec] = ActionOfDecInteger;
            ProcessExecutionMessage[(int)ExecutionCode.Mov] = ActionOfMovData;
            ProcessExecutionMessage[(int)ExecutionCode.MovData] = ActionOfMovData;
            ProcessExecutionMessage[(int)ExecutionCode.Inc] = ActionOfIncInteger;
            ProcessExecutionMessage[(int)ExecutionCode.Sum] = ActionOfSumData;
            ProcessExecutionMessage[(int)ExecutionCode.Div] = ActionOfDivData;
            ProcessExecutionMessage[(int)ExecutionCode.Mul] = ActionOfMulData;
            ProcessExecutionMessage[(int)ExecutionCode.Percent] = ActionOfPercentData;
            ProcessExecutionMessage[(int)ExecutionCode.Movr] = ActionOfMovrData;
            ProcessExecutionMessage[(int)ExecutionCode.LoadRobotConfig] = ActionOfLoadRobotConfig;
            ProcessExecutionMessage[(int)ExecutionCode.DummyLogon] = ActionOfDummyLogon;
            ProcessExecutionMessage[(int)ExecutionCode.AiLogon] = ActionOfDummyLogon;
            ProcessExecutionMessage[(int)ExecutionCode.AiLogonEx] = ActionOfDummyLogon;
            ProcessExecutionMessage[(int)ExecutionCode.SetDummyConfigFileName] = ActionOfSetDummyConfigFileName;
            ProcessExecutionMessage[(int)ExecutionCode.LoadDummyConfigFile] = ActionOfLoadDummyConfigFile;
            ProcessExecutionMessage[(int)ExecutionCode.GetDummyName] = ActionOfGetDummyName;
            ProcessExecutionMessage[(int)ExecutionCode.SetDummyHeroName] = ActionOfSetDummyHeroName;
            ProcessExecutionMessage[(int)ExecutionCode.RecallHero] = ActionOfRecallHero;
            ProcessExecutionMessage[(int)ExecutionCode.DummyStart] = ActionOfDummyStart;
            ProcessExecutionMessage[(int)ExecutionCode.DummyStop] = ActionOfDummyStop;
            ProcessExecutionMessage[(int)ExecutionCode.AiStart] = ActionOfDummyStart;
            ProcessExecutionMessage[(int)ExecutionCode.AiStop] = ActionOfDummyStop;
            ProcessExecutionMessage[(int)ExecutionCode.DummyAutoTarget] = ActionOfDummyAutoTarget;
            ProcessExecutionMessage[(int)ExecutionCode.AutoUseMagic] = ActionOfAutoUseMagic;
            ProcessExecutionMessage[(int)ExecutionCode.StopAutoUseMagic] = ActionOfStopAutoUseMagic;
            ProcessExecutionMessage[(int)ExecutionCode.AutoGotoxy] = ActionOfAutoGotoxy;
            RegisterNoOpCompatibilityCommands();
        }

        private void RegisterNoOpCompatibilityCommands()
        {
            ExecutionCode[] noOpCommands =
            [
                ExecutionCode.PlaySound,
                ExecutionCode.Vibration,
                ExecutionCode.HairColor,
                ExecutionCode.WearColor,
                ExecutionCode.Hairrndcol,
                ExecutionCode.Randsetdailyquest,
                ExecutionCode.EnableCmd,
                ExecutionCode.EnterOk,
                ExecutionCode.EnterFail,
                ExecutionCode.MonAddItem,
                ExecutionCode.ChangeWeaponatom,
                ExecutionCode.ChangeUserName,
                ExecutionCode.MakeShooter,
                ExecutionCode.KillShooter,
                ExecutionCode.LeaveShooter,
                ExecutionCode.ChargeShooter,
                ExecutionCode.SetareaAttr,
                ExecutionCode.TestFlag,
                ExecutionCode.ApplyFlag,
                ExecutionCode.PasteFlag,
                ExecutionCode.SetGmeMap,
                ExecutionCode.SetGmePoint,
                ExecutionCode.SetGmetTime,
                ExecutionCode.Startnewgme,
                ExecutionCode.FinishgMe,
                ExecutionCode.Continuegme,
                ExecutionCode.SetgmeplayTime,
                ExecutionCode.SetgmepauseTime,
                ExecutionCode.SetgmeLimitUser,
                ExecutionCode.SeteventMap,
                ExecutionCode.ReseteventMap,
                ExecutionCode.TestrefinePoints,
                ExecutionCode.Testrefineaccessories,
                ExecutionCode.RefineAccessories,
                ExecutionCode.SeteventDamage,
                ExecutionCode.SetItemEvent,
                ExecutionCode.ReMoveItemEvent,
                ExecutionCode.ChangeItemNewAddValue,
                ExecutionCode.SNow,
                ExecutionCode.GetdUelItems,
                ExecutionCode.GetChallengeBakItem,
                ExecutionCode.CheckUserDate
            ];

            for (int i = 0; i < noOpCommands.Length; i++)
            {
                ProcessExecutionMessage[(int)noOpCommands[i]] = ActionOfNoOp;
            }
        }

        public static bool TryResolveDealGoldTarget(IPlayerActor playerActor, out IPlayerActor targetActor)
        {
            targetActor = null;
            if (playerActor == null || playerActor.Death || playerActor.Ghost)
            {
                return false;
            }

            if (playerActor.GetPoseCreate() is not IPlayerActor poseHuman
                || poseHuman.ActorId == playerActor.ActorId
                || poseHuman.Race != ActorRace.Play
                || poseHuman.Death
                || poseHuman.Ghost)
            {
                return false;
            }

            if (poseHuman.GetPoseCreate()?.ActorId != playerActor.ActorId)
            {
                return false;
            }

            targetActor = poseHuman;
            return true;
        }

        public static bool TryHandleDealGoldInput(INormNpc normNpc, IPlayerActor playerActor, string inputText)
        {
            if (normNpc == null || playerActor == null)
            {
                return false;
            }

            DealGoldContext context;
            long contextKey = GetDealGoldContextKey(normNpc.ActorId, playerActor.ActorId);
            int currentTick = HUtil32.GetTickCount();
            lock (DealGoldLock)
            {
                CleanupExpiredDealGoldContexts(currentTick);
                if (!DealGoldContexts.TryGetValue(contextKey, out context))
                {
                    GotoDealGoldLabel(normNpc, playerActor, DealGoldPlayErrorLabel);
                    return true;
                }

                DealGoldContexts.Remove(contextKey);
            }

            string amountText = inputText?.Trim() ?? string.Empty;
            int amount = HUtil32.StrToInt(amountText, -1);
            if (amount <= 0)
            {
                GotoDealGoldLabel(normNpc, playerActor, DealGoldInputFailLabel);
                return true;
            }

            if (!TryResolveDealGoldTarget(playerActor, out IPlayerActor targetActor)
                || targetActor.ActorId != context.TargetActorId)
            {
                GotoDealGoldLabel(normNpc, playerActor, DealGoldPositionLabel);
                return true;
            }

            if (playerActor.GameGold < amount)
            {
                GotoDealGoldLabel(normNpc, playerActor, DealGoldFailLabel);
                return true;
            }

            if (targetActor.GameGold > int.MaxValue - amount)
            {
                GotoDealGoldLabel(normNpc, playerActor, DealGoldPlayErrorLabel);
                return true;
            }

            playerActor.GameGold -= amount;
            targetActor.GameGold += amount;
            playerActor.GameGoldChanged();
            targetActor.GameGoldChanged();

            string gameGoldName = SystemShare.Config?.GameGoldName ?? "元宝";
            playerActor.SysMsg($"你向{targetActor.ChrName}转账{amount}{gameGoldName}。", MsgColor.Green, MsgType.Hint);
            targetActor.SysMsg($"{playerActor.ChrName}向你转账{amount}{gameGoldName}。", MsgColor.Green, MsgType.Hint);
            GotoDealGoldLabel(normNpc, playerActor, DealGoldSuccessLabel);
            return true;
        }

        private static void SetDealGoldContext(INormNpc normNpc, IPlayerActor playerActor, IPlayerActor targetActor)
        {
            if (normNpc == null || playerActor == null || targetActor == null)
            {
                return;
            }

            int currentTick = HUtil32.GetTickCount();
            long contextKey = GetDealGoldContextKey(normNpc.ActorId, playerActor.ActorId);
            lock (DealGoldLock)
            {
                CleanupExpiredDealGoldContexts(currentTick);
                DealGoldContexts[contextKey] = new DealGoldContext(targetActor.ActorId, currentTick);
            }
        }

        private static void ClearDealGoldContext(INormNpc normNpc, IPlayerActor playerActor)
        {
            if (normNpc == null || playerActor == null)
            {
                return;
            }

            long contextKey = GetDealGoldContextKey(normNpc.ActorId, playerActor.ActorId);
            lock (DealGoldLock)
            {
                DealGoldContexts.Remove(contextKey);
            }
        }

        private static long GetDealGoldContextKey(int npcActorId, int playerActorId)
        {
            return ((long)npcActorId << 32) ^ (uint)playerActorId;
        }

        private static void CleanupExpiredDealGoldContexts(int currentTick)
        {
            if (DealGoldContexts.Count <= 0)
            {
                return;
            }

            List<long> expiredKeys = null;
            foreach (KeyValuePair<long, DealGoldContext> pair in DealGoldContexts)
            {
                if (currentTick - pair.Value.StartTick > DealGoldContextTimeout)
                {
                    expiredKeys ??= new List<long>();
                    expiredKeys.Add(pair.Key);
                }
            }

            if (expiredKeys == null)
            {
                return;
            }

            for (int i = 0; i < expiredKeys.Count; i++)
            {
                DealGoldContexts.Remove(expiredKeys[i]);
            }
        }

        private static void GotoDealGoldLabel(INormNpc normNpc, IPlayerActor playerActor, string label)
        {
            if (normNpc != null && playerActor != null && !string.IsNullOrWhiteSpace(label))
            {
                normNpc.GotoLable(playerActor, label, false);
            }
        }

        private void ActionOfLoadRobotConfig(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (SystemShare.AutoBot == null)
            {
                LogService.Warn("GOM兼容命令[LOADROBOTCONFIG]执行时机器人系统未初始化，已忽略。");
                Success = true;
                return;
            }

            SystemShare.AutoBot.ReLoadRobot();
            LogService.Info("GOM兼容命令[LOADROBOTCONFIG]已重新加载机器人脚本。");
            Success = true;
        }

        private void ActionOfLoadGen(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string fileName = ResolveScriptText(playerActor, questActionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(fileName))
            {
                ScriptActionError(normNpc, playerActor, "刷怪配置文件名为空", questActionInfo, ExecutionCode.LoadGen);
                return;
            }

            if (SystemShare.WorldEngine == null)
            {
                LogService.Warn("GOM兼容命令[LOADGEN]执行时世界引擎未初始化，已忽略。");
                Success = true;
                return;
            }

            int result = SystemShare.WorldEngine.LoadMonGenFile(fileName, out int monGenCount);
            if (result <= 0)
            {
                ScriptActionError(normNpc, playerActor, $"刷怪配置文件[{fileName}]不存在或无法加载", questActionInfo, ExecutionCode.LoadGen);
                return;
            }

            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor?.SysMsg($"已加载刷怪配置[{fileName}]，新增刷新点[{monGenCount}]个", MsgColor.Green, MsgType.Hint);
            }
            LogService.Info($"GOM兼容命令[LOADGEN]已加载刷怪配置[{fileName}]，新增刷新点[{monGenCount}]个。");
            Success = true;
        }

        private IRobotPlayerSystem GetDummySystem()
        {
            return (SystemShare.ServiceProvider?.GetService(typeof(IRobotPlayerSystem)) as IRobotPlayerSystem)
                ?? (SystemShare.AutoBot as IRobotPlayerSystem);
        }

        private void ActionOfTimeOpen(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (SystemShare.AutoBot == null)
            {
                LogService.Warn("GOM兼容命令[TIMEOPEN]执行时机器人脚本系统未初始化，已忽略。");
                Success = true;
                return;
            }

            SystemShare.AutoBot.Start();
            Success = true;
        }

        private void ActionOfTimeClose(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (SystemShare.AutoBot == null)
            {
                LogService.Warn("GOM兼容命令[TIMECLOSE]执行时机器人脚本系统未初始化，已忽略。");
                Success = true;
                return;
            }

            SystemShare.AutoBot.Stop();
            Success = true;
        }

        private void ActionOfDummyLogon(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ExecutionCode commandCode = (ExecutionCode)questActionInfo.nCmdCode;
            string commandName = commandCode switch
            {
                ExecutionCode.AiLogon => "AILOGON",
                ExecutionCode.AiLogonEx => "AILOGONEX",
                _ => "DUMMYLOGON"
            };

            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                LogService.Warn($"GOM兼容命令[{commandName}]执行时假人系统未初始化，已忽略。");
                Success = true;
                return;
            }

            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            short x = (short)ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            short y = (short)ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            int count = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), -1);
            if (string.IsNullOrWhiteSpace(mapName) || x < 0 || y < 0 || count <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, commandCode);
                return;
            }

            int added = robotSystem.AddDummyLogon(mapName, x, y, count);
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg($"已添加[{added}]个假人登录任务", MsgColor.Green, MsgType.Hint);
            }
            Success = true;
        }

        private void ActionOfSetDummyConfigFileName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                LogService.Warn("GOM兼容命令[SETDUMMYCONFIGFILENAME]执行时假人系统未初始化，已忽略。");
                Success = true;
                return;
            }

            string fileName = ResolveScriptText(playerActor, questActionInfo.sParam1);
            if (playerActor is IRobotPlayer robotPlayer)
            {
                robotSystem.SetDummyConfigFileName(robotPlayer, fileName);
                Success = true;
                return;
            }

            robotSystem.SetDummyConfigFileName(fileName);
            Success = true;
        }

        private void ActionOfLoadDummyConfigFile(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                LogService.Warn("GOM兼容命令[LOADDUMMYCONFIGFILE]执行时假人系统未初始化，已忽略。");
                Success = true;
                return;
            }

            if (playerActor is IRobotPlayer robotPlayer)
            {
                robotSystem.LoadDummyConfigFile(robotPlayer);
                Success = true;
                return;
            }

            robotSystem.LoadDummyConfigFile();
            Success = true;
        }

        private void ActionOfGetDummyName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                LogService.Warn("GOM兼容命令[GETDUMMYNAME]执行时假人系统未初始化，已忽略。");
                Success = true;
                return;
            }

            string resultVar = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int listType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), 0);
            int getType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            bool removeUsed = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), 0) != 0;
            string dummyName = robotSystem.GetDummyName(listType, getType, removeUsed);
            if (!string.IsNullOrWhiteSpace(resultVar))
            {
                SetScriptVariable(playerActor, resultVar, dummyName);
            }
            Success = true;
        }

        private void ActionOfSetDummyHeroName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                LogService.Warn("GOM兼容命令[SETDUMMYHERONAME]执行时假人系统未初始化，已忽略。");
                Success = true;
                return;
            }

            string heroName = ResolveScriptText(playerActor, questActionInfo.sParam1);
            if (playerActor is IRobotPlayer robotPlayer)
            {
                robotSystem.SetDummyHeroName(robotPlayer, heroName);
                Success = true;
                return;
            }

            robotSystem.SetDummyHeroName(heroName);
            Success = true;
        }

        private void ActionOfRecallHero(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                LogService.Warn("GOM兼容命令[RECALLHERO]执行时假人系统未初始化，已忽略。");
                Success = true;
                return;
            }

            if (playerActor is not IRobotPlayer robotPlayer)
            {
                LogService.Warn("GOM兼容命令[RECALLHERO]仅对假人有效，当前执行对象不是假人，已忽略。");
                Success = true;
                return;
            }

            if (!robotSystem.RecallHero(robotPlayer))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.RecallHero);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfDummyStart(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor is IRobotPlayer robotPlayer)
            {
                robotPlayer.Start(FindPathType.Dynamic);
                Success = true;
                return;
            }

            if (GetDummySystem() is IRobotPlayerSystem robotSystem)
            {
                robotSystem.StartAll();
                Success = true;
                return;
            }

            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DummyStart);
        }

        private void ActionOfDummyStop(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor is IRobotPlayer robotPlayer)
            {
                robotPlayer.Stop();
                Success = true;
                return;
            }

            if (GetDummySystem() is IRobotPlayerSystem robotSystem)
            {
                robotSystem.StopAll();
                Success = true;
                return;
            }

            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DummyStop);
        }

        private void ActionOfDummyAutoTarget(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IRobotPlayerSystem robotSystem = GetDummySystem();
            if (robotSystem == null)
            {
                LogService.Warn("GOM兼容命令[DUMMYAUTOTARGET]执行时假人系统未初始化，已忽略。");
                Success = true;
                return;
            }

            bool enabled = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), questActionInfo.nParam1) != 0;
            if (playerActor is IRobotPlayer robotPlayer)
            {
                robotSystem.SetAutoTarget(robotPlayer, enabled);
            }
            else
            {
                robotSystem.SetAutoTarget(enabled);
            }
            Success = true;
        }

        private void ActionOfAutoUseMagic(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int magicId = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), questActionInfo.nParam1);
            int intervalSeconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), questActionInfo.nParam2);
            if (magicId < 0 || magicId > short.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AutoUseMagic);
                return;
            }
            if (intervalSeconds <= 0)
            {
                if (playerActor is IRobotPlayer stopRobotPlayer)
                {
                    StopAutoUseMagic(stopRobotPlayer);
                }
                Success = true;
                return;
            }
            if (playerActor is not IRobotPlayer robotPlayer)
            {
                LogService.Warn("GOM兼容命令[AUTOUSEMAGIC]仅对假人有效，当前执行对象不是假人，已忽略。");
                Success = true;
                return;
            }

            robotPlayer.AutoTrainMagicId = (short)magicId;
            robotPlayer.AutoTrainMagicInterval = Math.Min(intervalSeconds, int.MaxValue / 1000) * 1000;
            robotPlayer.AutoTrainMagicTick = 0;
            Success = true;
        }

        private void ActionOfStopAutoUseMagic(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor is IRobotPlayer robotPlayer)
            {
                StopAutoUseMagic(robotPlayer);
            }

            Success = true;
        }

        private static void StopAutoUseMagic(IRobotPlayer robotPlayer)
        {
            robotPlayer.AutoTrainMagicId = -1;
            robotPlayer.AutoTrainMagicInterval = 0;
            robotPlayer.AutoTrainMagicTick = HUtil32.GetTickCount();
        }

        private void ActionOfAutoGotoxy(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            IEnvirnoment envir = string.IsNullOrWhiteSpace(mapName) ? null : SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || x < 0 || y < 0 || x > short.MaxValue || y > short.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AutoGotoxy);
                return;
            }
            if (playerActor is not IRobotPlayer robotPlayer)
            {
                LogService.Warn("GOM兼容命令[AUTOGOTOXY]仅对假人有效，当前执行对象不是假人，已忽略。");
                Success = true;
                return;
            }
            if (!robotPlayer.SetAutoGoto(envir, (short)x, (short)y))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AutoGotoxy);
                return;
            }

            Success = true;
        }

        public bool IsRegister(int cmdCode)
        {
            return ProcessExecutionMessage.ContainsKey(cmdCode) || IsContextExecutionCommand(cmdCode);
        }

        public void Execute(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questConditionInfo, ref bool success)
        {
            GotoLabParams gotoLabParams = default;
            Execute(normNpc, playerActor, questConditionInfo, ref success, ref gotoLabParams);
        }

        public void Execute(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questConditionInfo, ref bool success, ref GotoLabParams gotoLabParams)
        {
            if (!string.IsNullOrEmpty(questConditionInfo.sOpName))
            {
                if (!TryResolvePrefixedTarget(playerActor, questConditionInfo.sOpName, questConditionInfo.sOpHName, out IPlayerActor targetActor))
                {
                    ActionOfPrefixedTargetNoOp(normNpc, playerActor, questConditionInfo, ref success);
                    return;
                }
                playerActor = targetActor;
            }

            if (TryExecuteContextCommand(normNpc, playerActor, questConditionInfo, ref success, ref gotoLabParams))
            {
                return;
            }

            if (ProcessExecutionMessage.ContainsKey(questConditionInfo.nCmdCode))
            {
                ProcessExecutionMessage[questConditionInfo.nCmdCode](normNpc, playerActor, questConditionInfo, ref success);
            }
        }

        private static bool IsContextExecutionCommand(int cmdCode)
        {
            return (ExecutionCode)cmdCode switch
            {
                ExecutionCode.Take
                    or ExecutionCode.Takew
                    or ExecutionCode.TakecheckItem
                    or ExecutionCode.AddBatch
                    or ExecutionCode.BatchDelay
                    or ExecutionCode.BatchMove
                    or ExecutionCode.Param1
                    or ExecutionCode.Param2
                    or ExecutionCode.Param3
                    or ExecutionCode.Param4
                    or ExecutionCode.MobPlace
                    or ExecutionCode.GoQuest
                    or ExecutionCode.EndQuest
                    or ExecutionCode.Goto => true,
                _ => false
            };
        }

        private bool TryExecuteContextCommand(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool success, ref GotoLabParams gotoLabParams)
        {
            switch ((ExecutionCode)questActionInfo.nCmdCode)
            {
                case ExecutionCode.Take:
                    ActionOfTakeItem(normNpc, playerActor, questActionInfo, ref success, ref gotoLabParams);
                    return true;
                case ExecutionCode.Takew:
                    ActionOfTakeWItem(normNpc, playerActor, questActionInfo, ref success, ref gotoLabParams);
                    return true;
                case ExecutionCode.TakecheckItem:
                    ActionOfTakeCheckItem(normNpc, playerActor, questActionInfo, ref success, ref gotoLabParams);
                    return true;
                case ExecutionCode.AddBatch:
                {
                    string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
                    if (string.IsNullOrEmpty(mapName))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddBatch);
                        success = false;
                        return true;
                    }

                    gotoLabParams.BatchMapMoves ??= new List<BatchMapMoveInfo>();
                    gotoLabParams.BatchMapMoves.Add(new BatchMapMoveInfo(mapName, Math.Max(0, gotoLabParams.BatchDelayMilliseconds)));
                    return true;
                }
                case ExecutionCode.BatchDelay:
                {
                    int delaySeconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), questActionInfo.nParam1);
                    if (delaySeconds < 0)
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.BatchDelay);
                        success = false;
                        return true;
                    }

                    long delayMilliseconds = (long)delaySeconds * 1000L;
                    gotoLabParams.BatchDelayMilliseconds = (int)Math.Min(int.MaxValue, delayMilliseconds);
                    return true;
                }
                case ExecutionCode.BatchMove:
                {
                    if (gotoLabParams.BatchMapMoves == null || gotoLabParams.BatchMapMoves.Count == 0)
                    {
                        return true;
                    }

                    long accumulatedDelay = 0;
                    for (int i = 0; i < gotoLabParams.BatchMapMoves.Count; i++)
                    {
                        BatchMapMoveInfo batchMoveInfo = gotoLabParams.BatchMapMoves[i];
                        int scheduledDelay = (int)Math.Min(int.MaxValue, accumulatedDelay + batchMoveInfo.DelayMilliseconds);
                        playerActor.SendSelfDelayMsg(Messages.RM_RANDOMSPACEMOVE, 0, 0, 0, 0, batchMoveInfo.MapName, scheduledDelay);
                        accumulatedDelay = Math.Min(int.MaxValue, accumulatedDelay + batchMoveInfo.DelayMilliseconds);
                    }

                    gotoLabParams.BatchMapMoves.Clear();
                    gotoLabParams.BatchDelayMilliseconds = 0;
                    return true;
                }
                case ExecutionCode.Param1:
                    gotoLabParams.MissionSpawnX = ResolveScriptInt(playerActor, questActionInfo.sParam1, questActionInfo.nParam1);
                    return true;
                case ExecutionCode.Param2:
                    gotoLabParams.MissionSpawnY = ResolveScriptInt(playerActor, questActionInfo.sParam1, questActionInfo.nParam1);
                    return true;
                case ExecutionCode.Param3:
                    gotoLabParams.MissionSpawnCount = ResolveScriptInt(playerActor, questActionInfo.sParam1, questActionInfo.nParam1);
                    return true;
                case ExecutionCode.Param4:
                    gotoLabParams.MissionSpawnRange = ResolveScriptInt(playerActor, questActionInfo.sParam1, questActionInfo.nParam1);
                    return true;
                case ExecutionCode.MobPlace:
                    ActionOfMobPlace(normNpc, playerActor, questActionInfo, ref success, ref gotoLabParams);
                    return true;
                case ExecutionCode.GoQuest:
                    if (gotoLabParams.GoToQuest != null)
                    {
                        gotoLabParams.GoToQuest(playerActor, normNpc, questActionInfo.nParam1);
                    }
                    return true;
                case ExecutionCode.EndQuest:
                    playerActor.Script = null;
                    return true;
                case ExecutionCode.Goto:
                    if (gotoLabParams.JumpToLabel == null || !gotoLabParams.JumpToLabel(playerActor, normNpc, questActionInfo.sParam1))
                    {
                        LogService.Error("[脚本死循环] NPC:" + normNpc.ChrName + " 位置:" + normNpc.MapName + '(' + normNpc.CurrX + ':' + normNpc.CurrY + ')' + " 命令:" + ExecutionCode.Goto + ' ' + questActionInfo.sParam1);
                        success = false;
                    }
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// 取随机值赋给变量
        /// 拓展可以随机参数2到参数3之间的数
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="QuestActionInfo"></param>
        private void ActionOfMovrData(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string s34 = string.Empty;
            int n14;
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref s34);
                n14 = SystemShare.GetValNameNo(s34);
            }
            else
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (HUtil32.RangeInDefined(n14, 0, 99))
                {
                    if (questActionInfo.nParam3 > questActionInfo.nParam2)
                    {
                        playerActor.MNVal[n14] = questActionInfo.nParam2 + SystemShare.RandomNumber.Random(questActionInfo.nParam3 - questActionInfo.nParam2);
                    }
                    else
                    {
                        playerActor.MNVal[n14] = SystemShare.RandomNumber.Random(questActionInfo.nParam2);
                    }
                }
                else if (HUtil32.RangeInDefined(n14, 100, 119))
                {
                    if (questActionInfo.nParam3 > questActionInfo.nParam2)
                    {
                        SystemShare.Config.GlobalVal[n14 - 100] = questActionInfo.nParam2 + SystemShare.RandomNumber.Random(questActionInfo.nParam3 - questActionInfo.nParam2);
                    }
                    else
                    {
                        SystemShare.Config.GlobalVal[n14 - 100] = SystemShare.RandomNumber.Random(questActionInfo.nParam2);
                    }
                }
                else if (HUtil32.RangeInDefined(n14, 200, 299))
                {
                    if (questActionInfo.nParam3 > questActionInfo.nParam2)
                    {
                        playerActor.MDyVal[n14 - 200] = questActionInfo.nParam2 + SystemShare.RandomNumber.Random(questActionInfo.nParam3 - questActionInfo.nParam2);
                    }
                    else
                    {
                        playerActor.MDyVal[n14 - 200] = SystemShare.RandomNumber.Random(questActionInfo.nParam2);
                    }
                }
                else if (HUtil32.RangeInDefined(n14, 300, 399))
                {
                    if (questActionInfo.nParam3 > questActionInfo.nParam2)
                    {
                        playerActor.MNMval[n14 - 300] = questActionInfo.nParam2 + SystemShare.RandomNumber.Random(questActionInfo.nParam3 - questActionInfo.nParam2);
                    }
                    else
                    {
                        playerActor.MNMval[n14 - 300] = SystemShare.RandomNumber.Random(questActionInfo.nParam2);
                    }
                }
                else if (HUtil32.RangeInDefined(n14, 400, 499))
                {
                    if (questActionInfo.nParam3 > questActionInfo.nParam2)
                    {
                        SystemShare.Config.GlobaDyMval[n14 - 400] = questActionInfo.nParam2 + SystemShare.RandomNumber.Random(questActionInfo.nParam3 - questActionInfo.nParam2);
                    }
                    else
                    {
                        SystemShare.Config.GlobaDyMval[n14 - 400] = SystemShare.RandomNumber.Random(questActionInfo.nParam2);
                    }
                }
                else if (HUtil32.RangeInDefined(n14, 500, 599))
                {
                    if (questActionInfo.nParam3 > questActionInfo.nParam2)
                    {
                        playerActor.MNInteger[n14 - 500] = questActionInfo.nParam2 + SystemShare.RandomNumber.Random(questActionInfo.nParam3 - questActionInfo.nParam2);
                    }
                    else
                    {
                        playerActor.MNInteger[n14 - 500] = SystemShare.RandomNumber.Random(questActionInfo.nParam2);
                    }
                }
                else if (HUtil32.RangeInDefined(n14, 800, 1199))
                {
                    if (questActionInfo.nParam3 > questActionInfo.nParam2)
                    {
                        SystemShare.Config.GlobalVal[n14 - 700] = questActionInfo.nParam2 + SystemShare.RandomNumber.Random(questActionInfo.nParam3 - questActionInfo.nParam2);
                    }
                    else
                    {
                        SystemShare.Config.GlobalVal[n14 - 700] = SystemShare.RandomNumber.Random(questActionInfo.nParam2);
                    }
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Movr);
                }
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Movr);
            }
        }

        private void ActionOfMovData(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            string sValue = string.Empty;
            int nValue = 0;
            int nDataType = 0;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = questActionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = questActionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = questActionInfo.sParam3;
            }
            if (string.IsNullOrEmpty(sParam1))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                return;
            }
            switch (GetMovDataType(questActionInfo))
            {
                case 0:
                    if (GetMovDataHumanInfoValue(normNpc, playerActor, sParam3, ref sValue, ref nValue, ref nDataType))
                    {
                        if (!SetMovDataDynamicVarValue(playerActor, sParam1, sParam2, sValue, nValue, nDataType))
                        {
                            ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam1, sParam2), questActionInfo, ExecutionCode.Mov);
                        }
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                    }
                    break;
                case 1:
                    if (GetMovDataValNameValue(playerActor, sParam3, ref sValue, ref nValue, ref nDataType))
                    {
                        if (!SetMovDataDynamicVarValue(playerActor, sParam1, sParam2, sValue, nValue, nDataType))
                        {
                            ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam1, sParam2), questActionInfo, ExecutionCode.Mov);
                        }
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                    }
                    break;
                case 2:
                    if (!SetMovDataDynamicVarValue(playerActor, sParam1, sParam2, questActionInfo.sParam3, questActionInfo.nParam3, 1))
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam1, sParam2), questActionInfo, ExecutionCode.Mov);
                    }
                    break;
                case 3:
                    if (!SetMovDataDynamicVarValue(playerActor, sParam1, sParam2, questActionInfo.sParam3, questActionInfo.nParam3, 0))
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam1, sParam2), questActionInfo, ExecutionCode.Mov);
                    }
                    break;
                case 4:
                    if (GetMovDataHumanInfoValue(normNpc, playerActor, sParam2, ref sValue, ref nValue, ref nDataType))
                    {
                        if (!SetMovDataValNameValue(playerActor, sParam1, sValue, nValue, nDataType))
                        {
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                        }
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                    }
                    break;
                case 5:
                    if (GetMovDataValNameValue(playerActor, sParam2, ref sValue, ref nValue, ref nDataType))
                    {
                        if (!SetMovDataValNameValue(playerActor, sParam1, sValue, nValue, nDataType))
                        {
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                        }
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                    }
                    break;
                case 6:
                    if (GetMovDataDynamicVarValue(playerActor, sParam2, sParam3, ref sValue, ref nValue, ref nDataType))
                    {
                        if (!SetMovDataValNameValue(playerActor, sParam1, sValue, nValue, nDataType))
                        {
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                        }
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam2, sParam3), questActionInfo, ExecutionCode.Mov);
                    }
                    break;
                case 7:
                    if (GetMovDataValNameValue(playerActor, sParam1, ref sValue, ref nValue, ref nDataType))
                    {
                        if ((!string.IsNullOrEmpty(sParam2)) && (sParam2[0] == '<') && (sParam2[1] == '$'))//  支持:MOV A14 <$USERALLNAME>\天下第一战士 的传值
                        {
                            GetMovDataHumanInfoValue(normNpc, playerActor, sParam2, ref sValue, ref nValue, ref nDataType);// 取人物信息
                            sValue = sValue + sParam2.Substring(sParam2.IndexOf("\\", StringComparison.CurrentCultureIgnoreCase) - 1, sParam2.Length - sParam2.IndexOf("\\", StringComparison.CurrentCultureIgnoreCase) + 1);
                            if (!SetMovDataValNameValue(playerActor, sParam1, sValue, nValue, nDataType))
                            {
                                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                                return;
                            }
                        }
                        else
                        {
                            if (!SetMovDataValNameValue(playerActor, sParam1, questActionInfo.sParam2, questActionInfo.nParam2, nDataType))
                            {
                                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                                return;
                            }
                        }
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                    }
                    break;
                default:
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mov);
                    break;
            }
        }

        private void ActionOfIncInteger(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int n14;
            int n3C = 0;
            string s01 = string.Empty;
            DynamicVar DynamicVar;
            Dictionary<string, DynamicVar> DynamicVarList;
            string sName = string.Empty;
            bool boVarFound;
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            const string sVarTypeError = "变量类型错误，错误类型:{0} 当前支持类型(HUMAN、GUILD、GLOBAL)";
            int n10 = 0;
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = questActionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = questActionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = questActionInfo.sParam3;
            }
            if ((string.IsNullOrEmpty(sParam1)) || (string.IsNullOrEmpty(sParam2)))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Inc);
                return;
            }
            if (!string.IsNullOrEmpty(sParam3))
            {
                if ((!HUtil32.IsVarNumber(sParam1)) && HUtil32.IsVarNumber(sParam2))
                {
                    boVarFound = false;
                    DynamicVarList = GetDynamicVarMap(playerActor, sParam2, ref sName);
                    if (DynamicVarList == null)
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarTypeError, sParam2), questActionInfo, ExecutionCode.Inc);
                        return;
                    }
                    if (DynamicVarList.TryGetValue(sParam3, out DynamicVar))
                    {
                        switch (DynamicVar.VarType)
                        {
                            case VarType.Integer:
                                n3C = DynamicVar.Internet;
                                break;
                            case VarType.String:
                                s01 = DynamicVar.String;
                                break;
                        }
                        boVarFound = true;
                    }
                    if (!boVarFound)
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam3, sParam2), questActionInfo, ExecutionCode.Inc);
                        return;
                    }
                    n14 = SystemShare.GetValNameNo(sParam1);
                    if (n14 >= 0)
                    {
                        if (HUtil32.RangeInDefined(n14, 0, 99))
                        {
                            if (n3C > 1)
                            {
                                playerActor.MNVal[n14] += n3C;
                            }
                            else
                            {
                                playerActor.MNVal[n14]++;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 100, 199))
                        {
                            if (n3C > 1)
                            {
                                SystemShare.Config.GlobalVal[n14 - 100] += n3C;
                            }
                            else
                            {
                                SystemShare.Config.GlobalVal[n14 - 100]++;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 200, 299))
                        {
                            if (n3C > 1)
                            {
                                playerActor.MDyVal[n14 - 200] += n3C;
                            }
                            else
                            {
                                playerActor.MDyVal[n14 - 200]++;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 300, 399))
                        {
                            if (n3C > 1)
                            {
                                playerActor.MNMval[n14 - 300] += n3C;
                            }
                            else
                            {
                                playerActor.MNMval[n14 - 300]++;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 400, 499))
                        {
                            if (n3C > 1)
                            {
                                SystemShare.Config.GlobaDyMval[n14 - 400] += n3C;
                            }
                            else
                            {
                                SystemShare.Config.GlobaDyMval[n14 - 400]++;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 500, 599))
                        {
                            if (n3C > 1)
                            {
                                playerActor.MNInteger[n14 - 500] += n3C;
                            }
                            else
                            {
                                playerActor.MNInteger[n14 - 500]++;
                            }
                        }
                        else if (M2Share.IsPlayerSValNo(n14))
                        {
                            playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] + s01;
                        }
                        else if (HUtil32.RangeInDefined(n14, 700, 799))
                        {
                            SystemShare.Config.GlobalAVal[n14 - 700] = SystemShare.Config.GlobalAVal[n14 - 700] + s01;
                        }
                        else if (HUtil32.RangeInDefined(n14, 800, 1199)) // G变量
                        {
                            if (n3C > 1)
                            {
                                SystemShare.Config.GlobalVal[n14 - 700] += n3C;
                            }
                            else
                            {
                                SystemShare.Config.GlobalVal[n14 - 700]++;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 1200, 1599)) // A变量
                        {
                            SystemShare.Config.GlobalAVal[n14 - 1100] = SystemShare.Config.GlobalAVal[n14 - 1100] + s01;
                        }
                        else
                        {
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Inc);
                        }
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Inc);
                        return;
                    }
                    return;
                }
                if (HUtil32.IsVarNumber(sParam1) && (!HUtil32.IsVarNumber(sParam2)))
                {
                    if ((!string.IsNullOrEmpty(sParam3)) && (!HUtil32.IsStringNumber(sParam3)))
                    {
                        n14 = SystemShare.GetValNameNo(sParam3);
                        if (n14 >= 0)
                        {
                            if (HUtil32.RangeInDefined(n14, 0, 99))
                            {
                                n3C = playerActor.MNVal[n14];
                            }
                            else if (HUtil32.RangeInDefined(n14, 100, 199))
                            {
                                n3C = SystemShare.Config.GlobalVal[n14 - 100];
                            }
                            else if (HUtil32.RangeInDefined(n14, 200, 299))
                            {
                                n3C = playerActor.MDyVal[n14 - 200];
                            }
                            else if (HUtil32.RangeInDefined(n14, 300, 399))
                            {
                                n3C = playerActor.MNMval[n14 - 300];
                            }
                            else if (HUtil32.RangeInDefined(n14, 400, 499))
                            {
                                n3C = SystemShare.Config.GlobaDyMval[n14 - 400];
                            }
                            else if (HUtil32.RangeInDefined(n14, 500, 599))
                            {
                                n3C = playerActor.MNInteger[n14 - 500];
                            }
                            else if (M2Share.IsPlayerSValNo(n14))
                            {
                                s01 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)];
                            }
                            else if (HUtil32.RangeInDefined(n14, 700, 799))
                            {
                                s01 = SystemShare.Config.GlobalAVal[n14 - 700];
                            }
                            else if (HUtil32.RangeInDefined(n14, 800, 1199)) // G变量
                            {
                                n3C = SystemShare.Config.GlobalVal[n14 - 700];
                            }
                            else if (HUtil32.RangeInDefined(n14, 1200, 1599)) // A变量
                            {
                                s01 = SystemShare.Config.GlobalAVal[n14 - 1100];
                            }
                            else
                            {
                                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Inc);
                            }
                        }
                        else
                        {
                            s01 = sParam3;
                        }
                    }
                    else
                    {
                        n3C = questActionInfo.nParam3;
                    }
                    boVarFound = false;
                    DynamicVarList = GetDynamicVarMap(playerActor, sParam1, ref sName);
                    if (DynamicVarList == null)
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarTypeError, sParam1), questActionInfo, ExecutionCode.Inc);
                        return;
                    }
                    if (DynamicVarList.TryGetValue(sParam2, out DynamicVar))
                    {
                        switch (DynamicVar.VarType)
                        {
                            case VarType.Integer:
                                if (n3C > 1)
                                {
                                    DynamicVar.Internet += n3C;
                                }
                                else
                                {
                                    DynamicVar.Internet++;
                                }
                                break;
                            case VarType.String:
                                DynamicVar.String = DynamicVar.String + s01;
                                break;
                        }
                        boVarFound = true;
                    }
                    if (!boVarFound)
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam2, sParam1), questActionInfo, ExecutionCode.Inc);
                        return;
                    }
                    return;
                }
                if (n10 == 0)
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Inc);
                }
            }
            else
            {
                if (((!string.IsNullOrEmpty(sParam2))) && (!HUtil32.IsStringNumber(sParam2)))
                {
                    // 获取第2个变量值
                    n14 = SystemShare.GetValNameNo(sParam2);
                    if (n14 >= 0)
                    {
                        if (HUtil32.RangeInDefined(n14, 0, 99))
                        {
                            n3C = playerActor.MNVal[n14];
                        }
                        else if (HUtil32.RangeInDefined(n14, 100, 199))
                        {
                            n3C = SystemShare.Config.GlobalVal[n14 - 100];
                        }
                        else if (HUtil32.RangeInDefined(n14, 200, 299))
                        {
                            n3C = playerActor.MDyVal[n14 - 200];
                        }
                        else if (HUtil32.RangeInDefined(n14, 300, 399))
                        {
                            n3C = playerActor.MNMval[n14 - 300];
                        }
                        else if (HUtil32.RangeInDefined(n14, 400, 499))
                        {
                            n3C = SystemShare.Config.GlobaDyMval[n14 - 400];
                        }
                        else if (HUtil32.RangeInDefined(n14, 500, 599))
                        {
                            n3C = playerActor.MNInteger[n14 - 500];
                        }
                        else if (M2Share.IsPlayerSValNo(n14))
                        {
                            s01 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)];
                        }
                        else if (HUtil32.RangeInDefined(n14, 700, 799))
                        {
                            s01 = SystemShare.Config.GlobalAVal[n14 - 700];
                        }
                        else if (HUtil32.RangeInDefined(n14, 800, 1199)) // G变量
                        {
                            n3C = SystemShare.Config.GlobalVal[n14 - 700];
                        }
                        else if (HUtil32.RangeInDefined(n14, 1200, 1599)) // A变量
                        {
                            s01 = SystemShare.Config.GlobalAVal[n14 - 1100];
                        }
                        else
                        {
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Inc);
                        }
                    }
                    else
                    {
                        n3C = HUtil32.StrToInt(GetLineVariableText(playerActor, sParam2), 0);// 个人变量
                        s01 = sParam2;
                    }
                }
                else
                {
                    n3C = questActionInfo.nParam2;
                }
                n14 = SystemShare.GetValNameNo(sParam1);
                if (n14 >= 0)
                {
                    if (HUtil32.RangeInDefined(n14, 0, 99))
                    {
                        if (n3C > 1)
                        {
                            playerActor.MNVal[n14] += n3C;
                        }
                        else
                        {
                            playerActor.MNVal[n14]++;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        if (n3C > 1)
                        {
                            SystemShare.Config.GlobalVal[n14 - 100] += n3C;
                        }
                        else
                        {
                            SystemShare.Config.GlobalVal[n14 - 100]++;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 200, 299))
                    {
                        if (n3C > 1)
                        {
                            playerActor.MDyVal[n14 - 200] += n3C;
                        }
                        else
                        {
                            playerActor.MDyVal[n14 - 200]++;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 300, 399))
                    {
                        if (n3C > 1)
                        {
                            playerActor.MNMval[n14 - 300] += n3C;
                        }
                        else
                        {
                            playerActor.MNMval[n14 - 300]++;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 400, 499))
                    {
                        if (n3C > 1)
                        {
                            SystemShare.Config.GlobaDyMval[n14 - 400] += n3C;
                        }
                        else
                        {
                            SystemShare.Config.GlobaDyMval[n14 - 400]++;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 500, 599))
                    {
                        if (n3C > 1)
                        {
                            playerActor.MNInteger[n14 - 500] += n3C;
                        }
                        else
                        {
                            playerActor.MNInteger[n14 - 500]++;
                        }
                    }
                    else if (M2Share.IsPlayerSValNo(n14))
                    {
                        playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] + s01;
                    }
                    else if (HUtil32.RangeInDefined(n14, 700, 799))
                    {
                        SystemShare.Config.GlobalAVal[n14 - 700] = SystemShare.Config.GlobalAVal[n14 - 700] + s01;
                    }
                    else if (HUtil32.RangeInDefined(n14, 800, 1199)) // G变量
                    {
                        if (n3C > 1)
                        {
                            SystemShare.Config.GlobalVal[n14 - 700] += n3C;
                        }
                        else
                        {
                            SystemShare.Config.GlobalVal[n14 - 700]++;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 1200, 1599)) // A变量
                    {
                        SystemShare.Config.GlobalAVal[n14 - 1100] = SystemShare.Config.GlobalAVal[n14 - 1100] + s01;
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Inc);
                    }
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Inc);
                    return;
                }
            }
        }

        /// <summary>
        /// 变量运算 除法  格式: DIV N1 N2 N3 即N1=N2/N3
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="QuestActionInfo"></param>
        private void ActionOfDivData(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string s34 = string.Empty;
            int n18 = 0;
            int n14 = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            if (n14 < 0)
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam2);
                if (n14 >= 0)
                {
                    if (HUtil32.RangeInDefined(n14, 0, 99))
                    {
                        n18 = playerActor.MNVal[n14];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n18 = SystemShare.Config.GlobalVal[n14 - 100];
                    }
                    else if (HUtil32.RangeInDefined(n14, 200, 299))
                    {
                        n18 = playerActor.MDyVal[n14 - 200];
                    }
                    else if (HUtil32.RangeInDefined(n14, 300, 399))
                    {
                        n18 = playerActor.MNMval[n14 - 300];
                    }
                    else if (HUtil32.RangeInDefined(n14, 400, 499))
                    {
                        n18 = SystemShare.Config.GlobaDyMval[n14 - 400];
                    }
                    else if (HUtil32.RangeInDefined(n14, 500, 599))
                    {
                        n18 = playerActor.MNInteger[n14 - 500];
                    }
                    else if (HUtil32.RangeInDefined(n14, 800, 1199))//G变量
                    {
                        n18 = SystemShare.Config.GlobalVal[n14 - 700];
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Div);
                    }
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Div);
                }
            }
            else
            {
                n18 = n14;
            }
            int n1C = 0;
            n14 = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam3), -1);
            if (n14 < 0)
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam3);
                if (n14 >= 0)
                {
                    if (HUtil32.RangeInDefined(n14, 0, 99))
                    {
                        n1C = playerActor.MNVal[n14];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n1C = SystemShare.Config.GlobalVal[n14 - 100];
                    }
                    else if (HUtil32.RangeInDefined(n14, 200, 299))
                    {
                        n1C = playerActor.MDyVal[n14 - 200];
                    }
                    else if (HUtil32.RangeInDefined(n14, 300, 399))
                    {
                        n1C = playerActor.MNMval[n14 - 300];
                    }
                    else if (HUtil32.RangeInDefined(n14, 400, 499))
                    {
                        n1C = SystemShare.Config.GlobaDyMval[n14 - 400];
                    }
                    else if (HUtil32.RangeInDefined(n14, 500, 599))
                    {
                        n1C = playerActor.MNInteger[n14 - 500];
                    }
                    else if (HUtil32.RangeInDefined(n14, 800, 1199))//G变量
                    {
                        n1C = SystemShare.Config.GlobalVal[n14 - 700];
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Div);
                    }
                }
                else
                {
                    // ScriptActionError(IPlayerActor,'',questActionInfo,sSC_DIV);
                }
            }
            else
            {
                n1C = n14;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6))//支持字符串变量
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref s34);
                n14 = SystemShare.GetValNameNo(s34);
            }
            else
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (HUtil32.RangeInDefined(n14, 0, 99))
                {
                    playerActor.MNVal[n14] = n18 / n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    SystemShare.Config.GlobalVal[n14 - 100] = n18 / n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 200, 299))
                {
                    playerActor.MDyVal[n14 - 200] = n18 / n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 300, 399))
                {
                    playerActor.MNMval[n14 - 300] = n18 / n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 400, 499))
                {
                    SystemShare.Config.GlobaDyMval[n14 - 400] = n18 / n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 500, 599))
                {
                    playerActor.MNInteger[n14 - 500] = n18 / n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 800, 1199))//G变量
                {
                    SystemShare.Config.GlobalVal[n14 - 700] = n18 / n1C;
                }
            }
        }

        /// <summary>
        /// 变量运算 乘法  格式: MUL N1 N2 N3 即N1=N2*N3
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="QuestActionInfo"></param>
        private void ActionOfMulData(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string s34 = string.Empty;
            int n18 = 0;
            int n14 = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            if (n14 < 0)
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam2);
                if (n14 >= 0)
                {
                    if (HUtil32.RangeInDefined(n14, 0, 99))
                    {
                        n18 = playerActor.MNVal[n14];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n18 = SystemShare.Config.GlobalVal[n14 - 100];
                    }
                    else if (HUtil32.RangeInDefined(n14, 200, 299))
                    {
                        n18 = playerActor.MDyVal[n14 - 200];
                    }
                    else if (HUtil32.RangeInDefined(n14, 300, 399))
                    {
                        n18 = playerActor.MNMval[n14 - 300];
                    }
                    else if (HUtil32.RangeInDefined(n14, 400, 499))
                    {
                        n18 = SystemShare.Config.GlobaDyMval[n14 - 400];
                    }
                    else if (HUtil32.RangeInDefined(n14, 500, 599))
                    {
                        n18 = playerActor.MNInteger[n14 - 500];
                    }
                    else if (M2Share.IsPlayerSValNo(n14))
                    {
                        n18 = HUtil32.StrToInt(playerActor.MSString[M2Share.GetPlayerSValIndex(n14)], 1);
                    }
                    else if (HUtil32.RangeInDefined(n14, 700, 799))
                    {
                        n18 = HUtil32.StrToInt(SystemShare.Config.GlobalAVal[n14 - 700], 1);
                    }
                    else if (HUtil32.RangeInDefined(n14, 800, 1199))//A变量
                    {
                        n18 = SystemShare.Config.GlobalVal[n14 - 700];
                    }
                    else if (HUtil32.RangeInDefined(n14, 1200, 1599))//G变量
                    {
                        n18 = HUtil32.StrToInt(SystemShare.Config.GlobalAVal[n14 - 1100], 1);
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mul);
                    }
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mul);
                }
            }
            else
            {
                n18 = n14;
            }
            int n1C = 0;
            n14 = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam3), -1);
            if (n14 < 0)
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam3);
                if (n14 >= 0)
                {
                    if (HUtil32.RangeInDefined(n14, 0, 99))
                    {
                        n1C = playerActor.MNVal[n14];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n1C = SystemShare.Config.GlobalVal[n14 - 100];
                    }
                    else if (HUtil32.RangeInDefined(n14, 200, 299))
                    {
                        n1C = playerActor.MDyVal[n14 - 200];
                    }
                    else if (HUtil32.RangeInDefined(n14, 300, 399))
                    {
                        n1C = playerActor.MNMval[n14 - 300];
                    }
                    else if (HUtil32.RangeInDefined(n14, 400, 499))
                    {
                        n1C = SystemShare.Config.GlobaDyMval[n14 - 400];
                    }
                    else if (HUtil32.RangeInDefined(n14, 500, 599))
                    {
                        n1C = playerActor.MNInteger[n14 - 500];
                    }
                    else if (M2Share.IsPlayerSValNo(n14))
                    {
                        n1C = HUtil32.StrToInt(playerActor.MSString[M2Share.GetPlayerSValIndex(n14)], 1);
                    }
                    else if (HUtil32.RangeInDefined(n14, 700, 799))
                    {
                        n1C = HUtil32.StrToInt(SystemShare.Config.GlobalAVal[n14 - 700], 1);
                    }
                    else if (HUtil32.RangeInDefined(n14, 800, 1199)) //G变量
                    {
                        n1C = SystemShare.Config.GlobalVal[n14 - 700];
                    }
                    else if (HUtil32.RangeInDefined(n14, 1200, 1599))//A变量
                    {
                        n1C = HUtil32.StrToInt(SystemShare.Config.GlobalAVal[n14 - 1100], 1);
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mul);
                    }
                }
                else
                {
                    // ScriptActionError(IPlayerActor,'',questActionInfo,sSC_MUL;
                }
            }
            else
            {
                n1C = n14;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6))// 支持字符串变量
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref s34);
                n14 = SystemShare.GetValNameNo(s34);
            }
            else
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam1);// 取第一个变量,并传值给n18
            }
            if (n14 >= 0)
            {
                if (HUtil32.RangeInDefined(n14, 0, 99))
                {
                    playerActor.MNVal[n14] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    SystemShare.Config.GlobalVal[n14 - 100] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 200, 299))
                {
                    playerActor.MDyVal[n14 - 200] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 300, 399))
                {
                    playerActor.MNMval[n14 - 300] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 400, 499))
                {
                    SystemShare.Config.GlobaDyMval[n14 - 400] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 500, 599))
                {
                    playerActor.MNInteger[n14 - 500] = n18 * n1C;
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] = (n18 * n1C).ToString();
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    SystemShare.Config.GlobalAVal[n14 - 700] = (n18 * n1C).ToString();
                }
                else if (HUtil32.RangeInDefined(n14, 800, 1199)) //G变量
                {
                    SystemShare.Config.GlobalVal[n14 - 700] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 1200, 1599))//A变量(100-499)
                {
                    SystemShare.Config.GlobalAVal[n14 - 1100] = (n18 * n1C).ToString();
                }
            }
        }

        /// <summary>
        /// 变量运算 百分比  格式: PERCENT N1 N2 N3 即N1=(N2/N3)*100
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="QuestActionInfo"></param>
        private void ActionOfPercentData(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string s34 = string.Empty;
            int n18 = 0;
            int n14 = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            if (n14 < 0)
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam2); // 取第一个变量,并传值给n18
                if (n14 >= 0)
                {
                    if (HUtil32.RangeInDefined(n14, 0, 99))
                    {
                        n18 = playerActor.MNVal[n14];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n18 = SystemShare.Config.GlobalVal[n14 - 100];
                    }
                    else if (HUtil32.RangeInDefined(n14, 200, 299))
                    {
                        n18 = playerActor.MDyVal[n14 - 200];
                    }
                    else if (HUtil32.RangeInDefined(n14, 300, 399))
                    {
                        n18 = playerActor.MNMval[n14 - 300];
                    }
                    else if (HUtil32.RangeInDefined(n14, 400, 499))
                    {
                        n18 = SystemShare.Config.GlobaDyMval[n14 - 400];
                    }
                    else if (HUtil32.RangeInDefined(n14, 500, 599))
                    {
                        n18 = playerActor.MNInteger[n14 - 500];
                    }
                    else if (HUtil32.RangeInDefined(n14, 800, 1199))//G变量
                    {
                        n18 = SystemShare.Config.GlobalVal[n14 - 700];
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Percent);
                    }
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Percent);
                }
            }
            else
            {
                n18 = n14;
            }
            int n1C = 0;
            n14 = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam3), -1);
            if (n14 < 0)
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam3); // 取第一个变量,并传值给n1C
                if (n14 >= 0)
                {
                    if (HUtil32.RangeInDefined(n14, 0, 99))
                    {
                        n1C = playerActor.MNVal[n14];
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        n1C = SystemShare.Config.GlobalVal[n14 - 100];
                    }
                    else if (HUtil32.RangeInDefined(n14, 200, 299))
                    {
                        n1C = playerActor.MDyVal[n14 - 200];
                    }
                    else if (HUtil32.RangeInDefined(n14, 300, 399))
                    {
                        n1C = playerActor.MNMval[n14 - 300];
                    }
                    else if (HUtil32.RangeInDefined(n14, 400, 499))
                    {
                        n1C = SystemShare.Config.GlobaDyMval[n14 - 400];
                    }
                    else if (HUtil32.RangeInDefined(n14, 500, 599))
                    {
                        n1C = playerActor.MNInteger[n14 - 500];
                    }
                    else if (HUtil32.RangeInDefined(n14, 800, 1199))//G变量
                    {
                        n1C = SystemShare.Config.GlobalVal[n14 - 700];
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Percent);
                    }
                }
                else
                {
                    // ScriptActionError(IPlayerActor,'',questActionInfo,sSC_PERCENT);
                }
            }
            else
            {
                n1C = n14;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6))// 支持字符串变量
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref s34);
                n14 = SystemShare.GetValNameNo(s34);
            }
            else
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (HUtil32.RangeInDefined(n14, 0, 99))
                {
                    playerActor.MNVal[n14] = n18 * n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    SystemShare.Config.GlobalVal[n14 - 100] = n18 / n1C * 100;
                }
                else if (HUtil32.RangeInDefined(n14, 200, 299))
                {
                    playerActor.MDyVal[n14 - 200] = n18 / n1C * 100;
                }
                else if (HUtil32.RangeInDefined(n14, 300, 399))
                {
                    playerActor.MNMval[n14 - 300] = n18 / n1C * 100;
                }
                else if (HUtil32.RangeInDefined(n14, 400, 499))
                {
                    SystemShare.Config.GlobaDyMval[n14 - 400] = n18 / n1C * 100;
                }
                else if (HUtil32.RangeInDefined(n14, 500, 599))
                {
                    playerActor.MNInteger[n14 - 500] = n18 / n1C * 100;
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] = $"{n18 / n1C * 100}%";
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    SystemShare.Config.GlobalAVal[n14 - 700] = $"{n18 / n1C * 100}%";
                }
                else if (HUtil32.RangeInDefined(n14, 800, 1199))//G变量
                {
                    SystemShare.Config.GlobalVal[n14 - 700] = n18 / n1C * 100;
                }
                else if (HUtil32.RangeInDefined(n14, 1200, 1599))//A变量
                {
                    SystemShare.Config.GlobalAVal[n14 - 1100] = $"{n18 / n1C * 100}%";
                }
            }
        }

        private void ActionOfSumData(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int n18 = 0;
            string s34 = string.Empty;
            string s44 = string.Empty;
            string s48 = string.Empty;
            int n14;
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6)) //  SUM 支持字符串变量
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref s34);
                n14 = SystemShare.GetValNameNo(s34);
            }
            else
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (HUtil32.RangeInDefined(n14, 0, 99))
                {
                    n18 = playerActor.MNVal[n14];
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    n18 = SystemShare.Config.GlobalVal[n14 - 100];
                }
                else if (HUtil32.RangeInDefined(n14, 200, 299))
                {
                    n18 = playerActor.MDyVal[n14 - 200];
                }
                else if (HUtil32.RangeInDefined(n14, 300, 399))
                {
                    n18 = playerActor.MNMval[n14 - 300];
                }
                else if (HUtil32.RangeInDefined(n14, 400, 499))
                {
                    n18 = SystemShare.Config.GlobaDyMval[n14 - 400];
                }
                else if (HUtil32.RangeInDefined(n14, 500, 599))
                {
                    n18 = playerActor.MNInteger[n14 - 500];
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    s44 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)];
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    s44 = SystemShare.Config.GlobalAVal[n14 - 700];
                }
                else if (HUtil32.RangeInDefined(n14, 800, 1199))
                {
                    n18 = SystemShare.Config.GlobalVal[n14 - 700];//G变量
                }
                else if (HUtil32.RangeInDefined(n14, 1200, 1599))
                {
                    s44 = SystemShare.Config.GlobalAVal[n14 - 1100];//A变量
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Sum);
                }
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Sum);
            }
            int n1C = 0;
            if (HUtil32.CompareLStr(questActionInfo.sParam2, "<$STR(", 6)) //SUM 支持字符串变量
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam2, "(", ")", ref s34);
                n14 = SystemShare.GetValNameNo(s34);
            }
            else
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam2);
            }
            if (n14 >= 0)
            {
                if (HUtil32.RangeInDefined(n14, 0, 99))
                {
                    n1C = playerActor.MNVal[n14];
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    n1C = SystemShare.Config.GlobalVal[n14 - 100];
                }
                else if (HUtil32.RangeInDefined(n14, 200, 299))
                {
                    n1C = playerActor.MDyVal[n14 - 200];
                }
                else if (HUtil32.RangeInDefined(n14, 300, 399))
                {
                    n1C = playerActor.MNMval[n14 - 300];
                }
                else if (HUtil32.RangeInDefined(n14, 400, 499))
                {
                    n1C = SystemShare.Config.GlobaDyMval[n14 - 400];
                }
                else if (HUtil32.RangeInDefined(n14, 500, 599))
                {
                    n1C = playerActor.MNInteger[n14 - 500];
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    s48 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)];
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    s48 = SystemShare.Config.GlobalAVal[n14 - 700];
                }
                else if (HUtil32.RangeInDefined(n14, 800, 1199))
                {
                    n1C = SystemShare.Config.GlobalVal[n14 - 700];//G变量
                }
                else if (HUtil32.RangeInDefined(n14, 1200, 1599))
                {
                    s48 = SystemShare.Config.GlobalAVal[n14 - 1100];//A变量
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Sum);
                }
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6)) // SUM 支持字符串变量
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref s34);
                n14 = SystemShare.GetValNameNo(s34);
            }
            else
            {
                n14 = SystemShare.GetValNameNo(questActionInfo.sParam1);
            }
            if (n14 >= 0)
            {
                if (HUtil32.RangeInDefined(n14, 0, 99))
                {
                    playerActor.MNVal[n14] = n18 + n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 100, 199))
                {
                    SystemShare.Config.GlobalVal[n14 - 100] = n18 + n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 200, 299))
                {
                    playerActor.MDyVal[n14 - 200] = n18 + n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 300, 399))
                {
                    playerActor.MNMval[n14 - 300] = n18 + n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 400, 499))
                {
                    SystemShare.Config.GlobaDyMval[n14 - 400] = n18 + n1C;
                }
                else if (HUtil32.RangeInDefined(n14, 500, 599))
                {
                    playerActor.MNInteger[n14 - 500] = n18 + n1C;
                }
                else if (M2Share.IsPlayerSValNo(n14))
                {
                    playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] = s44 + s48;
                }
                else if (HUtil32.RangeInDefined(n14, 700, 799))
                {
                    SystemShare.Config.GlobalAVal[n14 - 700] = s44 + s48;
                }
                else if (HUtil32.RangeInDefined(n14, 800, 1199))
                {
                    SystemShare.Config.GlobalVal[n14 - 700] = n18 + n1C;//G变量
                }
                else if (HUtil32.RangeInDefined(n14, 1200, 1599))
                {
                    SystemShare.Config.GlobalAVal[n14 - 1100] = s44 + s48;//A变量
                }
            }
        }

        private void ActionOfDecInteger(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int n14;
            int n3C = 0;
            DynamicVar DynamicVar;
            Dictionary<string, DynamicVar> DynamicVarList;
            string sName = string.Empty;
            string s01 = string.Empty;
            string sParam1 = string.Empty;
            string sParam2 = string.Empty;
            string sParam3 = string.Empty;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            const string sVarTypeError = "变量类型错误，错误类型:{0} 当前支持类型(HUMAN、GUILD、GLOBAL)";
            int n10 = 0;
            if (HUtil32.CompareLStr(questActionInfo.sParam1, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam1, "(", ")", ref sParam1);
            }
            else
            {
                sParam1 = questActionInfo.sParam1;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam2, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam2, "(", ")", ref sParam2);
            }
            else
            {
                sParam2 = questActionInfo.sParam2;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam3, "<$STR(", 6))
            {
                HUtil32.ArrestStringEx(questActionInfo.sParam3, "(", ")", ref sParam3);
            }
            else
            {
                sParam3 = questActionInfo.sParam3;
            }
            if ((string.IsNullOrEmpty(sParam1)) || (string.IsNullOrEmpty(sParam2)))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Dec);
                return;
            }
            string s02;
            string s03;
            if (!string.IsNullOrEmpty(sParam3))
            {
                bool boVarFound;
                if ((!HUtil32.IsVarNumber(sParam1)) && HUtil32.IsVarNumber(sParam2))
                {
                    boVarFound = false;
                    DynamicVarList = GetDynamicVarMap(playerActor, sParam2, ref sName);
                    if (DynamicVarList == null)
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarTypeError, sParam2), questActionInfo, ExecutionCode.Dec);
                        return;
                    }
                    if (DynamicVarList.TryGetValue(sParam3, out DynamicVar))
                    {
                        switch (DynamicVar.VarType)
                        {
                            case VarType.Integer:
                                n3C = DynamicVar.Internet;
                                break;
                            case VarType.String:
                                s01 = DynamicVar.String;
                                break;
                        }
                        boVarFound = true;
                    }
                    if (!boVarFound)
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam3, sParam2), questActionInfo, ExecutionCode.Dec);
                        return;
                    }
                    n14 = SystemShare.GetValNameNo(sParam1);
                    if (n14 >= 0)
                    {
                        if (HUtil32.RangeInDefined(n14, 0, 99))
                        {
                            if (n3C > 1)
                            {
                                playerActor.MNVal[n14] -= n3C;
                            }
                            else
                            {
                                playerActor.MNVal[n14] -= 1;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 100, 199))
                        {
                            if (n3C > 1)
                            {
                                SystemShare.Config.GlobalVal[n14 - 100] -= n3C;
                            }
                            else
                            {
                                SystemShare.Config.GlobalVal[n14 - 100] -= 1;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 200, 299))
                        {
                            if (n3C > 1)
                            {
                                playerActor.MDyVal[n14 - 200] -= n3C;
                            }
                            else
                            {
                                playerActor.MDyVal[n14 - 200] -= 1;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 300, 399))
                        {
                            if (n3C > 1)
                            {
                                playerActor.MNMval[n14 - 300] -= n3C;
                            }
                            else
                            {
                                playerActor.MNMval[n14 - 300] -= 1;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 400, 499))
                        {
                            if (n3C > 1)
                            {
                                SystemShare.Config.GlobaDyMval[n14 - 400] -= n3C;
                            }
                            else
                            {
                                SystemShare.Config.GlobaDyMval[n14 - 400] -= 1;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 500, 599))
                        {
                            if (n3C > 1)
                            {
                                playerActor.MNInteger[n14 - 500] -= n3C;
                            }
                            else
                            {
                                playerActor.MNInteger[n14 - 500] -= 1;
                            }
                        }
                        else if (M2Share.IsPlayerSValNo(n14))
                        {
                            n10 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)].AsSpan().IndexOf(s01, StringComparison.CurrentCultureIgnoreCase);
                            s02 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)][1..n10];
                            s03 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)].Substring(s01.Length + n10, playerActor.MSString[M2Share.GetPlayerSValIndex(n14)].Length);
                            playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] = s02 + s03;
                        }
                        else if (HUtil32.RangeInDefined(n14, 700, 799))
                        {
                            n10 = SystemShare.Config.GlobalAVal[n14 - 700].AsSpan().IndexOf(s01, StringComparison.CurrentCultureIgnoreCase);
                            s02 = SystemShare.Config.GlobalAVal[n14 - 700][1..n10];
                            s03 = SystemShare.Config.GlobalAVal[n14 - 700].Substring(s01.Length + n10, SystemShare.Config.GlobalAVal[n14 - 700].Length);
                            SystemShare.Config.GlobalAVal[n14 - 700] = s02 + s03;
                        }
                        else if (HUtil32.RangeInDefined(n14, 800, 1199)) // G变量
                        {
                            if (n3C > 1)
                            {
                                SystemShare.Config.GlobalVal[n14 - 700] -= n3C;
                            }
                            else
                            {
                                SystemShare.Config.GlobalVal[n14 - 700] -= 1;
                            }
                        }
                        else if (HUtil32.RangeInDefined(n14, 1200, 1599)) // A变量
                        {
                            n10 = SystemShare.Config.GlobalAVal[n14 - 1100].AsSpan().IndexOf(s01, StringComparison.CurrentCultureIgnoreCase);
                            s02 = SystemShare.Config.GlobalAVal[n14 - 1100][1..n10];
                            s03 = SystemShare.Config.GlobalAVal[n14 - 1100].Substring(s01.Length + n10, SystemShare.Config.GlobalAVal[n14 - 1100].Length);
                            SystemShare.Config.GlobalAVal[n14 - 1100] = s02 + s03;
                        }
                        else
                        {
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Dec);
                        }
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Dec);
                        return;
                    }
                    return;
                }
                if (HUtil32.IsVarNumber(sParam1) && (!HUtil32.IsVarNumber(sParam2)))
                {
                    if ((!string.IsNullOrEmpty(sParam3)) && (!HUtil32.IsStringNumber(sParam3)))
                    {
                        n14 = SystemShare.GetValNameNo(sParam3);
                        if (n14 >= 0)
                        {
                            if (HUtil32.RangeInDefined(n14, 0, 99))
                            {
                                n3C = playerActor.MNVal[n14];
                            }
                            else if (HUtil32.RangeInDefined(n14, 100, 199))
                            {
                                n3C = SystemShare.Config.GlobalVal[n14 - 100];
                            }
                            else if (HUtil32.RangeInDefined(n14, 200, 299))
                            {
                                n3C = playerActor.MDyVal[n14 - 200];
                            }
                            else if (HUtil32.RangeInDefined(n14, 300, 399))
                            {
                                n3C = playerActor.MNMval[n14 - 300];
                            }
                            else if (HUtil32.RangeInDefined(n14, 400, 499))
                            {
                                n3C = SystemShare.Config.GlobaDyMval[n14 - 400];
                            }
                            else if (HUtil32.RangeInDefined(n14, 500, 599))
                            {
                                n3C = playerActor.MNInteger[n14 - 500];
                            }
                            else if (M2Share.IsPlayerSValNo(n14))
                            {
                                s01 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)];
                            }
                            else if (HUtil32.RangeInDefined(n14, 700, 799))
                            {
                                s01 = SystemShare.Config.GlobalAVal[n14 - 700];
                            }
                            else if (HUtil32.RangeInDefined(n14, 800, 1199)) // G变量
                            {
                                n3C = SystemShare.Config.GlobalVal[n14 - 700];
                            }
                            else if (HUtil32.RangeInDefined(n14, 1200, 1599)) // A变量
                            {
                                s01 = SystemShare.Config.GlobalAVal[n14 - 1100];
                            }
                            else
                            {
                                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Dec);
                            }
                        }
                        else
                        {
                            s01 = sParam3;
                        }
                    }
                    else
                    {
                        n3C = questActionInfo.nParam3;
                    }
                    boVarFound = false;
                    DynamicVarList = GetDynamicVarMap(playerActor, sParam1, ref sName);
                    if (DynamicVarList == null)
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarTypeError, sParam1), questActionInfo, ExecutionCode.Dec);
                        return;
                    }
                    if (DynamicVarList.TryGetValue(sParam2, out DynamicVar))
                    {
                        switch (DynamicVar.VarType)
                        {
                            case VarType.Integer:
                                if (n3C > 1)
                                {
                                    DynamicVar.Internet -= n3C;
                                }
                                else
                                {
                                    DynamicVar.Internet -= 1;
                                }
                                break;
                            case VarType.String:
                                n10 = DynamicVar.String.AsSpan().IndexOf(s01, StringComparison.CurrentCultureIgnoreCase);
                                s02 = DynamicVar.String[..(n10 - 1)];
                                s03 = DynamicVar.String.Substring(s01.Length + n10 - 1, DynamicVar.String.Length);
                                DynamicVar.String = s02 + s03;
                                break;
                        }
                        boVarFound = true;
                    }
                    if (!boVarFound)
                    {
                        ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sParam2, sParam1), questActionInfo, ExecutionCode.Dec);
                        return;
                    }
                    return;
                }
                if (n10 == 0)
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Dec);
                }
            }
            else
            {
                if ((!string.IsNullOrEmpty(sParam2)) && (!HUtil32.IsStringNumber(sParam2)))
                {
                    // 获取第2个变量值
                    n14 = SystemShare.GetValNameNo(sParam2);
                    if (n14 >= 0)
                    {
                        if (HUtil32.RangeInDefined(n14, 0, 99))
                        {
                            n3C = playerActor.MNVal[n14];
                        }
                        else if (HUtil32.RangeInDefined(n14, 100, 199))
                        {
                            n3C = SystemShare.Config.GlobalVal[n14 - 100];
                        }
                        else if (HUtil32.RangeInDefined(n14, 200, 299))
                        {
                            n3C = playerActor.MDyVal[n14 - 200];
                        }
                        else if (HUtil32.RangeInDefined(n14, 300, 399))
                        {
                            n3C = playerActor.MNMval[n14 - 300];
                        }
                        else if (HUtil32.RangeInDefined(n14, 400, 499))
                        {
                            n3C = SystemShare.Config.GlobaDyMval[n14 - 400];
                        }
                        else if (HUtil32.RangeInDefined(n14, 500, 599))
                        {
                            n3C = playerActor.MNInteger[n14 - 500];
                        }
                        else if (M2Share.IsPlayerSValNo(n14))
                        {
                            s01 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)];
                        }
                        else if (HUtil32.RangeInDefined(n14, 700, 799))
                        {
                            s01 = SystemShare.Config.GlobalAVal[n14 - 700];
                        }
                        else if (HUtil32.RangeInDefined(n14, 800, 1199)) // G变量
                        {
                            n3C = SystemShare.Config.GlobalVal[n14 - 700];
                        }
                        else if (HUtil32.RangeInDefined(n14, 1200, 1599)) // A变量
                        {
                            s01 = SystemShare.Config.GlobalAVal[n14 - 1100];
                        }
                        else
                        {
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Dec);
                        }
                    }
                    else
                    {
                        n3C = HUtil32.StrToInt(GetLineVariableText(playerActor, sParam2), 0);// 个人变量
                        s01 = sParam2;
                    }
                }
                else
                {
                    n3C = questActionInfo.nParam2;
                }
                n14 = SystemShare.GetValNameNo(sParam1);
                if (n14 >= 0)
                {
                    if (HUtil32.RangeInDefined(n14, 0, 99))
                    {
                        if (n3C > 1)
                        {
                            playerActor.MNVal[n14] -= n3C;
                        }
                        else
                        {
                            playerActor.MNVal[n14] -= 1;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 100, 199))
                    {
                        if (n3C > 1)
                        {
                            SystemShare.Config.GlobalVal[n14 - 100] -= n3C;
                        }
                        else
                        {
                            SystemShare.Config.GlobalVal[n14 - 100] -= 1;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 200, 299))
                    {
                        if (n3C > 1)
                        {
                            playerActor.MDyVal[n14 - 200] -= n3C;
                        }
                        else
                        {
                            playerActor.MDyVal[n14 - 200] -= 1;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 300, 399))
                    {
                        if (n3C > 1)
                        {
                            playerActor.MNMval[n14 - 300] -= n3C;
                        }
                        else
                        {
                            playerActor.MNMval[n14 - 300] -= 1;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 400, 499))
                    {
                        if (n3C > 1)
                        {
                            SystemShare.Config.GlobaDyMval[n14 - 400] -= n3C;
                        }
                        else
                        {
                            SystemShare.Config.GlobaDyMval[n14 - 400] -= 1;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 500, 599))
                    {
                        if (n3C > 1)
                        {
                            playerActor.MNInteger[n14 - 500] -= n3C;
                        }
                        else
                        {
                            playerActor.MNInteger[n14 - 500] -= 1;
                        }
                    }
                    else if (M2Share.IsPlayerSValNo(n14))
                    {
                        n10 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)].AsSpan().IndexOf(s01, StringComparison.OrdinalIgnoreCase);
                        s02 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)][1..n10];
                        s03 = playerActor.MSString[M2Share.GetPlayerSValIndex(n14)].Substring(s01.Length + n10, playerActor.MSString[M2Share.GetPlayerSValIndex(n14)].Length);
                        playerActor.MSString[M2Share.GetPlayerSValIndex(n14)] = s02 + s03;
                    }
                    else if (HUtil32.RangeInDefined(n14, 700, 799))
                    {
                        n10 = SystemShare.Config.GlobalAVal[n14 - 700].AsSpan().IndexOf(s01, StringComparison.OrdinalIgnoreCase);
                        s02 = SystemShare.Config.GlobalAVal[n14 - 700][1..n10];
                        s03 = SystemShare.Config.GlobalAVal[n14 - 700].Substring(s01.Length + n10, SystemShare.Config.GlobalAVal[n14 - 700].Length);
                        SystemShare.Config.GlobalAVal[n14 - 700] = s02 + s03;
                    }
                    else if (HUtil32.RangeInDefined(n14, 800, 1199)) // G变量
                    {
                        if (n3C > 1)
                        {
                            SystemShare.Config.GlobalVal[n14 - 700] -= n3C;
                        }
                        else
                        {
                            SystemShare.Config.GlobalVal[n14 - 700] -= 1;
                        }
                    }
                    else if (HUtil32.RangeInDefined(n14, 1200, 1599)) // A变量
                    {
                        n10 = SystemShare.Config.GlobalAVal[n14 - 1100].AsSpan().IndexOf(s01, StringComparison.OrdinalIgnoreCase);
                        s02 = SystemShare.Config.GlobalAVal[n14 - 1100][1..n10];
                        s03 = SystemShare.Config.GlobalAVal[n14 - 1100].Substring(s01.Length + n10, SystemShare.Config.GlobalAVal[n14 - 1100].Length);
                        SystemShare.Config.GlobalAVal[n14 - 1100] = s02 + s03;
                    }
                    else
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Dec);
                    }
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Dec);
                    return;
                }
            }
        }

        private void ActionOfExeaction(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int n40 = questActionInfo.nParam1;
            // normNpc.ExeAction(playerActor,questActionInfo.sParam1, questActionInfo.sParam2, questActionInfo.sParam3, questActionInfo.nParam1, questActionInfo.nParam2, questActionInfo.nParam3);
        }

        private void ActionOfPlayDice(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.PlayDiceLabel = questActionInfo.sParam2;
            playerActor.SendMsg(normNpc, Messages.RM_PLAYDICE, (short)questActionInfo.nParam1, HUtil32.MakeLong(HUtil32.MakeWord((ushort)playerActor.MDyVal[0], (ushort)playerActor.MDyVal[1]), HUtil32.MakeWord((ushort)playerActor.MDyVal[2], (ushort)playerActor.MDyVal[3])), HUtil32.MakeLong(HUtil32.MakeWord((ushort)playerActor.MDyVal[4], (ushort)playerActor.MDyVal[5]), HUtil32.MakeWord((ushort)playerActor.MDyVal[6], (ushort)playerActor.MDyVal[7])), HUtil32.MakeLong(HUtil32.MakeWord((ushort)playerActor.MDyVal[8], (ushort)playerActor.MDyVal[9]), 0), questActionInfo.sParam2);
        }

        private void ActionOfSet(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int n28 = HUtil32.StrToInt(questActionInfo.sParam1, 0);
            int n2C = HUtil32.StrToInt(questActionInfo.sParam2, 0);
            playerActor.SetQuestFlagStatus(n28, n2C);
        }

        private void ActionOfReSet(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            for (int k = 0; k < questActionInfo.nParam2; k++)
            {
                playerActor.SetQuestFlagStatus(questActionInfo.nParam1 + k, 0);
            }
        }

        private void ActionOfSetOpen(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int n28 = HUtil32.StrToInt(questActionInfo.sParam1, 0);
            int n2C = HUtil32.StrToInt(questActionInfo.sParam2, 0);
            playerActor.SetQuestUnitOpenStatus(n28, n2C);
        }

        private void ActionOfSetUnit(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int n28 = HUtil32.StrToInt(questActionInfo.sParam1, 0);
            int n2C = HUtil32.StrToInt(questActionInfo.sParam2, 0);
            playerActor.SetQuestUnitStatus(n28, n2C);
        }

        private void ActionOfResetUnit(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            for (int k = 0; k < questActionInfo.nParam2; k++)
            {
                playerActor.SetQuestUnitStatus(questActionInfo.nParam1 + k, 0);
            }
        }

        private void ActionOfPkPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (questActionInfo.nParam1 == 0)
            {
                playerActor.PkPoint = 0;
            }
            else
            {
                if (questActionInfo.nParam1 < 0)
                {
                    if ((playerActor.PkPoint + questActionInfo.nParam1) >= 0)
                    {
                        playerActor.PkPoint += questActionInfo.nParam1;
                    }
                    else
                    {
                        playerActor.PkPoint = 0;
                    }
                }
                else
                {
                    if ((playerActor.PkPoint + questActionInfo.nParam1) > 10000)
                    {
                        playerActor.PkPoint = 10000;
                    }
                    else
                    {
                        playerActor.PkPoint += questActionInfo.nParam1;
                    }
                }
            }
            playerActor.RefNameColor();
        }

        private void ActionOfBreakTimereCall(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.IsTimeRecall = false;
        }

        private void ActionOfBreak(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            Success = false;
        }

        private void ActionOfSetRandomNo(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            while (true)
            {
                int n2C = SystemShare.RandomNumber.Random(999999);
                if ((n2C >= 1000) && (n2C.ToString() != playerActor.RandomNo))
                {
                    playerActor.RandomNo = n2C.ToString();
                    break;
                }
            }
        }

        private void ActionOfClearDelayGoto(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int clearType = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 0), 0);
            if (clearType == 1)
            {
                ClearCenterMsgGoto(playerActor);
                Success = true;
                return;
            }

            playerActor.IsTimeGoto = false;
            playerActor.TimeGotoLable = "";
            playerActor.TimeGotoNpc = null;
            playerActor.TimeGotoClearOnMapChange = false;
            playerActor.TimeGotoMapName = "";
            Success = true;
        }

        private void ActionOfTimereCall(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.IsTimeRecall = true;
            playerActor.TimeRecallMoveMap = playerActor.MapName;
            playerActor.TimeRecallMoveX = playerActor.CurrX;
            playerActor.TimeRecallMoveY = playerActor.CurrY;
            playerActor.TimeRecallTick = HUtil32.GetTickCount() + (questActionInfo.nParam1 * 60 * 1000);
        }

        private void ActionOfMonGen(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string monName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int count = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), 1);
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            string mapName = normNpc?.MapName;
            int x = normNpc?.CurrX ?? 0;
            int y = normNpc?.CurrY ?? 0;
            if (string.IsNullOrWhiteSpace(mapName))
            {
                mapName = playerActor.MapName;
                x = playerActor.CurrX;
                y = playerActor.CurrY;
            }

            if (!SpawnScriptMonsters(normNpc, playerActor, questActionInfo, ExecutionCode.MonGen, mapName, x, y, monName, range, count, -1))
            {
                Success = false;
            }
        }

        private void ActionOfMonGenp(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            string monName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3));
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), 0);
            int count = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5)), 1);
            int nameColor = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 6)), -1);

            if (!SpawnScriptMonsters(normNpc, playerActor, questActionInfo, ExecutionCode.MonGenp, mapName, x, y, monName, range, count, nameColor))
            {
                Success = false;
            }
        }

        private bool SpawnScriptMonsters(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode code, string mapName, int centerX, int centerY, string monName, int range, int count, int nameColor)
        {
            count = HUtil32._MIN(500, count);
            range = Math.Max(0, range);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || string.IsNullOrWhiteSpace(monName) || centerX <= 0 || centerY <= 0 || count <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, code);
                return false;
            }

            bool spawned = false;
            for (int i = 0; i < count; i++)
            {
                if (!TryGetScriptMonsterSpawnPoint(envir, centerX, centerY, range, out short x, out short y))
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, code);
                    return false;
                }

                IActor mon = SystemShare.WorldEngine.RegenMonsterByName(mapName, x, y, monName);
                if (mon == null)
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, code);
                    return false;
                }

                if (nameColor >= 0 && nameColor <= byte.MaxValue)
                {
                    mon.NameColor = (byte)nameColor;
                    mon.RefNameColor();
                }
                spawned = true;
            }

            return spawned;
        }

        private static bool TryGetScriptMonsterSpawnPoint(IEnvirnoment envir, int centerX, int centerY, int range, out short x, out short y)
        {
            x = 0;
            y = 0;
            int attempts = Math.Max(1, Math.Min(64, (range * 2 + 1) * (range * 2 + 1)));
            for (int i = 0; i < attempts; i++)
            {
                int tryX = range > 0 ? SystemShare.RandomNumber.Random(range * 2 + 1) + centerX - range : centerX;
                int tryY = range > 0 ? SystemShare.RandomNumber.Random(range * 2 + 1) + centerY - range : centerY;
                if (tryX > 0 && tryY > 0 && tryX < envir.Width && tryY < envir.Height && envir.CanWalk(tryX, tryY, true))
                {
                    x = (short)tryX;
                    y = (short)tryY;
                    return true;
                }
            }

            return false;
        }

        private void ActionOfMonClear(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            List<IActor> list58 = new List<IActor>();
            if (SystemShare.WorldEngine.GetMapMonster(SystemShare.MapMgr.FindMap(questActionInfo.sParam1), list58) > 0)
            {
                for (int k = 0; k < list58.Count; k++)
                {
                    list58[k].NoItem = true;
                    //list58[k].WAbil.HP = 0;
                    list58[k].MakeGhost();
                }
                list58.Clear();
            }
        }

        private void ActionOfMap(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            playerActor.MapRandomMove(questActionInfo.sParam1, 0);
        }

        private void ActionOfMapMove(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            playerActor.SpaceMove(questActionInfo.sParam1, (short)questActionInfo.nParam2, (short)questActionInfo.nParam3, 0);
        }

        private void ActionOfChallengeMapMove(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int nX = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            int nY = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), int.MinValue);
            if (string.IsNullOrWhiteSpace(mapName) || nX < 0 || nY < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChallengeMapMove);
                Success = false;
                return;
            }

            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || !envir.CellMatch(nX, nY) || !envir.CanWalk(nX, nY, true))
            {
                ScriptActionError(normNpc, playerActor, "挑战地图或坐标不可用", questActionInfo, ExecutionCode.ChallengeMapMove);
                Success = false;
                return;
            }

            playerActor.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            playerActor.SpaceMove(envir.MapName, (short)nX, (short)nY, 0);
            Success = true;
        }

        private void ActionOfGotoLabel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int mode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            string label = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1))?.Trim();
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            INormNpc scriptNpc = ResolveGotoLabelNpc(normNpc, 1);

            if (scriptNpc == null || string.IsNullOrWhiteSpace(label) || mode < 0 || mode > 3 || range < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GotoLabel);
                Success = false;
                return;
            }

            IList<IPlayerActor> targets = mode switch
            {
                0 => GetGroupPlayers(playerActor),
                1 => GetOnlineGuildPlayers(playerActor),
                2 => GetCurrentMapPlayers(playerActor),
                3 => GetRangePlayers(playerActor, playerActor?.CurrX ?? 0, playerActor?.CurrY ?? 0, range),
                _ => Array.Empty<IPlayerActor>()
            };

            TriggerGotoLabelTargets(scriptNpc, targets, label);
            Success = true;
        }

        private void ActionOfHCall(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string humanName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string label = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1))?.Trim();
            INormNpc scriptNpc = normNpc ?? SystemShare.FunctionNPC;
            if (scriptNpc == null || string.IsNullOrWhiteSpace(humanName) || string.IsNullOrWhiteSpace(label))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.HCall);
                Success = false;
                return;
            }

            IPlayerActor targetActor = SystemShare.WorldEngine?.GetPlayObject(humanName);
            if (targetActor != null && !targetActor.Death && !targetActor.Ghost)
            {
                scriptNpc.GotoLable(targetActor, label, false);
            }

            Success = true;
        }

        private void ActionOfGotoLabelEx(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int mode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            int x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            int y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), int.MinValue);
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), int.MinValue);
            int scriptType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), int.MinValue);
            string label = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5))?.Trim();
            INormNpc scriptNpc = ResolveGotoLabelNpc(normNpc, scriptType);

            if (scriptNpc == null || string.IsNullOrWhiteSpace(label) || (mode != 0 && mode != 1) || x < 0 || y < 0 || range < 0 || (scriptType != 0 && scriptType != 1))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GotoLabelEx);
                Success = false;
                return;
            }

            IList<IPlayerActor> sourceTargets = mode == 0
                ? GetGroupPlayers(playerActor)
                : GetOnlineGuildPlayers(playerActor);
            IList<IPlayerActor> rangeTargets = FilterGotoLabelTargetsInRange(sourceTargets, playerActor?.Envir, x, y, range);
            TriggerGotoLabelTargets(scriptNpc, rangeTargets, label);
            Success = true;
        }

        private void ActionOfTagMapInfo(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!TryGetTagMapSlot(playerActor, questActionInfo, ExecutionCode.TagMapinfo, normNpc, out int slot))
            {
                Success = false;
                return;
            }

            SetTagMapDynamicValue(playerActor, $"TAGMAPNAME{slot}", playerActor.MapName, VarType.String);
            SetTagMapDynamicValue(playerActor, $"TAGX{slot}", playerActor.CurrX.ToString(), VarType.Integer);
            SetTagMapDynamicValue(playerActor, $"TAGY{slot}", playerActor.CurrY.ToString(), VarType.Integer);
        }

        private void ActionOfTagMapMove(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!TryGetTagMapSlot(playerActor, questActionInfo, ExecutionCode.TagMapMove, normNpc, out int slot))
            {
                Success = false;
                return;
            }

            if (!TryGetTagMapDynamicValue(playerActor, $"TAGMAPNAME{slot}", out string mapName) ||
                !TryGetTagMapDynamicValue(playerActor, $"TAGX{slot}", out string xText) ||
                !TryGetTagMapDynamicValue(playerActor, $"TAGY{slot}", out string yText))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TagMapMove);
                Success = false;
                return;
            }

            short x = HUtil32.StrToInt16(xText, -1);
            short y = HUtil32.StrToInt16(yText, -1);
            if (string.IsNullOrWhiteSpace(mapName) || x < 0 || y < 0 || SystemShare.MapMgr.FindMap(mapName) == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TagMapMove);
                Success = false;
                return;
            }

            playerActor.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            playerActor.SpaceMove(mapName, x, y, 0);
        }

        private void ActionOfClearRemember(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor?.DynamicVarMap == null)
            {
                return;
            }

            string slotArg = GetActionArg(questActionInfo, 0);
            if (string.IsNullOrWhiteSpace(slotArg))
            {
                for (int slot = TagMapSlotMin; slot <= TagMapSlotMax; slot++)
                {
                    ClearTagMapDynamicValue(playerActor, slot);
                }
                return;
            }

            int slotIndex = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, slotArg), -1);
            if (!HUtil32.RangeInDefined(slotIndex, TagMapSlotMin, TagMapSlotMax))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearreMember);
                Success = false;
                return;
            }

            ClearTagMapDynamicValue(playerActor, slotIndex);
        }

        private bool TryGetTagMapSlot(IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode errorCode, INormNpc normNpc, out int slot)
        {
            slot = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), -1);
            if (!HUtil32.RangeInDefined(slot, TagMapSlotMin, TagMapSlotMax))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                return false;
            }

            return true;
        }

        private static void SetTagMapDynamicValue(IPlayerActor playerActor, string name, string value, VarType varType)
        {
            if (!playerActor.DynamicVarMap.TryGetValue(name, out DynamicVar dynamicVar))
            {
                dynamicVar = new DynamicVar
                {
                    Name = name,
                    VarType = varType
                };
                playerActor.DynamicVarMap.Add(name, dynamicVar);
            }

            dynamicVar.VarType = varType;
            if (varType == VarType.Integer)
            {
                dynamicVar.Internet = HUtil32.StrToInt(value, 0);
                dynamicVar.String = string.Empty;
                return;
            }

            dynamicVar.String = value ?? string.Empty;
            dynamicVar.Internet = HUtil32.StrToInt(value, 0);
        }

        private static void ClearTagMapDynamicValue(IPlayerActor playerActor, int slot)
        {
            playerActor.DynamicVarMap.Remove($"TAGMAPNAME{slot}");
            playerActor.DynamicVarMap.Remove($"TAGX{slot}");
            playerActor.DynamicVarMap.Remove($"TAGY{slot}");
        }

        private static bool TryGetTagMapDynamicValue(IPlayerActor playerActor, string name, out string value)
        {
            value = string.Empty;
            if (!playerActor.DynamicVarMap.TryGetValue(name, out DynamicVar dynamicVar))
            {
                return false;
            }

            value = dynamicVar.VarType == VarType.Integer ? dynamicVar.Internet.ToString() : dynamicVar.String;
            return true;
        }

        private void ActionOfClose(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.SendMsg(normNpc, Messages.RM_MERCHANTDLGCLOSE, 0, normNpc.ActorId, 0, 0);
        }

        private void ActionOfReCallMap(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IEnvirnoment recallEnvir = SystemShare.MapMgr.FindMap(questActionInfo.sParam1);
            if (recallEnvir != null)
            {
                IList<IPlayerActor> recallList = new List<IPlayerActor>();
                SystemShare.WorldEngine.GetMapRageHuman(recallEnvir, 0, 0, 1000, ref recallList);
                for (int k = 0; k < recallList.Count; k++)
                {
                    IPlayerActor user = recallList[k];
                    user.MapRandomMove(recallEnvir.MapName, 0);
                    if (k > 20)
                    {
                        break;
                    }
                }
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ReCallMap);
            }
        }

        private void ActionOfExchangeMap(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(questActionInfo.sParam1);
            if (envir != null)
            {
                IList<IPlayerActor> exchangeList = new List<IPlayerActor>();
                SystemShare.WorldEngine.GetMapRageHuman(envir, 0, 0, 1000, ref exchangeList);
                if (exchangeList.Count > 0)
                {
                    IPlayerActor user = exchangeList[0];
                    user.MapRandomMove(normNpc.MapName, 0);
                }
                playerActor.MapRandomMove(questActionInfo.sParam1, 0);
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ExchangeMap);
            }
        }

        private void ActionOfUpgradeDlgItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            UserItem userItem = GetSelectedDlgItem(playerActor);
            if (userItem == null)
            {
                ScriptActionError(normNpc, playerActor, "未找到对话框选中的物品", questActionInfo, ExecutionCode.UpgradeDlgItem);
                Success = false;
                return;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (userItem.Index <= 0 || stdItem == null)
            {
                ScriptActionError(normNpc, playerActor, "对话框选中物品无效", questActionInfo, ExecutionCode.UpgradeDlgItem);
                Success = false;
                return;
            }

            int nValType = ResolveScriptInt(playerActor, questActionInfo.sParam1, -1);
            int nRate = ResolveScriptInt(playerActor, questActionInfo.sParam2, -1);
            int nPoint = ResolveScriptInt(playerActor, questActionInfo.sParam3, -1);
            int nUpgradeItemStatus = ResolveScriptInt(playerActor, questActionInfo.sParam4, 0);
            int nShowMsg = ResolveScriptInt(playerActor, questActionInfo.sParam5, 0);
            if (nValType == 0 && nRate == 0 && nPoint == 0 && nUpgradeItemStatus == 1)
            {
                RemoveSelectedDlgItem(playerActor, userItem);
                return;
            }

            if (nValType < 0 || nValType > 14 || nRate < 0 || nPoint < 0 || nPoint > byte.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.UpgradeDlgItem);
                Success = false;
                return;
            }

            if (SystemShare.RandomNumber.Random(100) >= nRate)
            {
                switch (nUpgradeItemStatus)
                {
                    case 1:
                        RemoveSelectedDlgItem(playerActor, userItem);
                        playerActor.SysMsg("装备破碎!!!", MsgColor.Red, MsgType.Hint);
                        break;
                    case 2:
                        if (nValType != 14)
                        {
                            userItem.Desc[nValType] = 0;
                            playerActor.SendUpdateItem(userItem);
                        }
                        playerActor.SysMsg("装备升级失败，装备属性恢复默认!!!", MsgColor.Red, MsgType.Hint);
                        break;
                    default:
                        playerActor.SysMsg("装备升级未成功!!!", MsgColor.Red, MsgType.Hint);
                        break;
                }
                return;
            }

            int nAddPoint = HUtil32._MAX(1, SystemShare.RandomNumber.Random(nPoint + 1));
            if (nValType == 14)
            {
                nAddPoint *= 1000;
                if (userItem.DuraMax + nAddPoint > ushort.MaxValue)
                {
                    nAddPoint = ushort.MaxValue - userItem.DuraMax;
                }
                userItem.DuraMax = (ushort)(userItem.DuraMax + nAddPoint);
                if (userItem.Dura > userItem.DuraMax)
                {
                    userItem.Dura = userItem.DuraMax;
                }
            }
            else
            {
                if (userItem.Desc[nValType] + nAddPoint > byte.MaxValue)
                {
                    nAddPoint = byte.MaxValue - userItem.Desc[nValType];
                }
                userItem.Desc[nValType] = (byte)(userItem.Desc[nValType] + nAddPoint);
            }

            playerActor.SendUpdateItem(userItem);
            if (nShowMsg == 0)
            {
                playerActor.SysMsg("装备升级成功", MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfQueryItemDlg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ClearDetachedDlgItem(playerActor, true);
            playerActor.OpenItemBoxExMode = false;
            playerActor.OpenItemBoxExTakeItem = false;
            playerActor.TakeDlgItem = questActionInfo.nParam3 != 0;
            playerActor.GotoNpcLabel = questActionInfo.sParam2;
            playerActor.DlgItemIndex = 0;
            playerActor.DlgUserItem = null;
            string sHint = questActionInfo.sParam1;
            if (string.IsNullOrEmpty(sHint))
            {
                sHint = "请输入:";
            }

            playerActor.SendDefMessage(Messages.SM_QUERYITEMDLG, normNpc.ActorId, 0, 0, 0, sHint);
        }

        private void ActionOfOpenUpgradeDlg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (normNpc == null)
            {
                Success = false;
                return;
            }

            ClearDetachedDlgItem(playerActor, true);
            playerActor.OpenItemBoxExMode = false;
            playerActor.OpenItemBoxExTakeItem = false;
            playerActor.TakeDlgItem = false;
            playerActor.GotoNpcLabel = "@UpgradeDlgItem";
            playerActor.DlgItemIndex = 0;
            playerActor.DlgUserItem = null;

            string hint = GetLineVariableText(playerActor, GetJoinedArgs(questActionInfo, 0));
            if (string.IsNullOrWhiteSpace(hint))
            {
                hint = "请输入:";
            }

            playerActor.SendDefMessage(Messages.SM_QUERYITEMDLG, normNpc.ActorId, 0, 0, 0, hint);
        }

        private void ActionOfOpenItemBoxEx(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int boxNo = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), -1);
            if (boxNo < 1 || boxNo > 1000)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.OpenItemBoxEx);
                Success = false;
                return;
            }

            INormNpc targetNpc = SystemShare.FunctionNPC ?? normNpc;
            if (targetNpc == null)
            {
                ScriptActionError(normNpc, playerActor, "缺少QFunction脚本NPC", questActionInfo, ExecutionCode.OpenItemBoxEx);
                Success = false;
                return;
            }

            int takeMode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), 0);
            string hint = GetLineVariableText(playerActor, GetJoinedArgs(questActionInfo, 2));
            if (string.IsNullOrWhiteSpace(hint))
            {
                hint = "请输入:";
            }

            ClearDetachedDlgItem(playerActor, true);
            playerActor.OpenItemBoxExMode = true;
            playerActor.OpenItemBoxExTakeItem = takeMode != 0;
            playerActor.TakeDlgItem = false;
            playerActor.GotoNpcLabel = "@GetBoxItem" + boxNo;
            playerActor.DlgItemIndex = 0;
            playerActor.DlgUserItem = null;

            playerActor.SendDefMessage(Messages.SM_QUERYITEMDLG, targetNpc.ActorId, 0, 0, 0, hint);
        }

        private void ActionOfTakeDlgItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            UserItem userItem = GetSelectedDlgItem(playerActor);
            if (userItem == null)
            {
                ScriptActionError(normNpc, playerActor, "未找到对话框选中的物品", questActionInfo, ExecutionCode.TakeDlgItem);
                Success = false;
                return;
            }

            RemoveSelectedDlgItem(playerActor, userItem);
            playerActor.TakeDlgItem = false;
        }

        private void ActionOfReclaimItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            UserItem userItem = GetSelectedDlgItem(playerActor);
            if (userItem == null)
            {
                playerActor.DlgItemIndex = 0;
                playerActor.DlgUserItem = null;
                playerActor.DlgItemDetached = false;
                playerActor.OpenItemBoxExMode = false;
                playerActor.OpenItemBoxExTakeItem = false;
                playerActor.TakeDlgItem = false;
                Success = true;
                return;
            }

            if (!playerActor.ItemList.Contains(userItem))
            {
                if (playerActor.AddItemToBag(userItem))
                {
                    playerActor.SendAddItem(userItem);
                }
                else
                {
                    playerActor.DropItemDown(userItem, 3, false, playerActor.ActorId, 0);
                }
            }
            else
            {
                playerActor.SendUpdateItem(userItem);
            }

            playerActor.DlgItemIndex = 0;
            playerActor.DlgUserItem = null;
            playerActor.DlgItemDetached = false;
            playerActor.OpenItemBoxExMode = false;
            playerActor.OpenItemBoxExTakeItem = false;
            playerActor.TakeDlgItem = false;
            playerActor.SendDefMessage(Messages.SM_ITEMDLGSELECT, 0, 0, 0, 0);
            Success = true;
        }

        private void ActionOfLinkPickupItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor == null || !playerActor.PickupItemScriptContext)
            {
                ScriptActionError(normNpc, playerActor, "LINKPICKUPITEM只能在捡取物品触发中使用", questActionInfo, ExecutionCode.LinkPickupItem);
                Success = false;
                return;
            }

            UserItem userItem = GetLastPickupItem(playerActor);
            if (userItem == null)
            {
                ScriptActionError(normNpc, playerActor, "未找到刚捡取的物品", questActionInfo, ExecutionCode.LinkPickupItem);
                Success = false;
                return;
            }

            playerActor.CurrItemMakeIndex = userItem.MakeIndex;
            playerActor.DlgItemIndex = userItem.MakeIndex;
            playerActor.DlgUserItem = userItem;
            Success = true;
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

        private static UserItem GetLastPickupItem(IPlayerActor playerActor)
        {
            if (playerActor == null || playerActor.LastPickupItemMakeIndex <= 0)
            {
                return null;
            }

            for (int i = 0; i < playerActor.ItemList.Count; i++)
            {
                UserItem userItem = playerActor.ItemList[i];
                if (userItem != null && userItem.MakeIndex == playerActor.LastPickupItemMakeIndex)
                {
                    return userItem;
                }
            }

            return null;
        }

        private void RemoveSelectedDlgItem(IPlayerActor playerActor, UserItem selectedItem)
        {
            if (selectedItem == null)
            {
                return;
            }

            for (int i = playerActor.ItemList.Count - 1; i >= 0; i--)
            {
                UserItem userItem = playerActor.ItemList[i];
                if (ReferenceEquals(userItem, selectedItem) || userItem.MakeIndex == selectedItem.MakeIndex)
                {
                    int makeIndex = userItem.MakeIndex;
                    playerActor.SendDelItems(userItem);
                    Dispose(userItem);
                    playerActor.ItemList.RemoveAt(i);
                    playerActor.DlgItemIndex = 0;
                    playerActor.DlgUserItem = null;
                    if (playerActor.CurrItemMakeIndex == makeIndex)
                    {
                        playerActor.CurrItemMakeIndex = 0;
                    }
                    if (playerActor.LastPickupItemMakeIndex == makeIndex)
                    {
                        playerActor.LastPickupItemMakeIndex = 0;
                    }
                    return;
                }
            }

            if (playerActor.DlgItemDetached
                && playerActor.DlgUserItem != null
                && (ReferenceEquals(playerActor.DlgUserItem, selectedItem) || playerActor.DlgUserItem.MakeIndex == selectedItem.MakeIndex))
            {
                Dispose(playerActor.DlgUserItem);
                playerActor.DlgItemIndex = 0;
                playerActor.DlgUserItem = null;
                playerActor.DlgItemDetached = false;
            }
        }

        private void ClearDetachedDlgItem(IPlayerActor playerActor, bool disposeItem)
        {
            if (playerActor?.DlgItemDetached == true && playerActor.DlgUserItem != null && !playerActor.ItemList.Contains(playerActor.DlgUserItem))
            {
                if (disposeItem)
                {
                    Dispose(playerActor.DlgUserItem);
                }
                playerActor.DlgUserItem = null;
                playerActor.DlgItemIndex = 0;
                playerActor.DlgItemDetached = false;
            }
        }

        private int ResolveScriptInt(IPlayerActor playerActor, string value, int defaultValue)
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

        private static string GetActionArg(QuestActionInfo questActionInfo, int index)
        {
            if (questActionInfo.Args != null && index >= 0 && index < questActionInfo.Args.Length)
            {
                return questActionInfo.Args[index];
            }

            return index switch
            {
                0 => questActionInfo.sParam1,
                1 => questActionInfo.sParam2,
                2 => questActionInfo.sParam3,
                3 => questActionInfo.sParam4,
                4 => questActionInfo.sParam5,
                5 => questActionInfo.sParam6,
                _ => string.Empty
            };
        }

        private void ActionOfTakeItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool success, ref GotoLabParams gotoLabParams)
        {
            string itemName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            GetVarValue(playerActor, itemName, ref itemName);
            int itemCount = ResolveScriptInt(playerActor, questActionInfo.sParam2, questActionInfo.nParam2);
            if (string.IsNullOrEmpty(itemName) || itemCount <= 0)
            {
                return;
            }

            if (string.Compare(itemName, Grobal2.StringGoldName, StringComparison.OrdinalIgnoreCase) == 0)
            {
                playerActor.DecGold(itemCount);
                playerActor.GoldChanged();
                gotoLabParams.ItemName = Grobal2.StringGoldName;
                return;
            }

            bool removed = false;
            for (int i = playerActor.ItemList.Count - 1; i >= 0 && itemCount > 0; i--)
            {
                UserItem userItem = playerActor.ItemList[i];
                string userItemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
                if (!string.Equals(userItemName, itemName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                playerActor.SendDelItems(userItem);
                gotoLabParams.ItemName = userItemName;
                Dispose(userItem);
                playerActor.ItemList.RemoveAt(i);
                itemCount--;
                removed = true;
            }

            if (!removed)
            {
                return;
            }
        }

        private void ActionOfTakeItemList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string itemNamesText = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0));
            GetVarValue(playerActor, itemNamesText, ref itemNamesText);
            int itemCount = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int gameGoldPerItem = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            int goldPerItem = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 3)), 0);
            int gamePointPerItem = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 4)), 0);
            int expPerItem = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 5)), 0);
            string resultVar = GetActionArg(questActionInfo, 6);
            int jewelExpMode = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 7)), 0);

            if (string.IsNullOrWhiteSpace(itemNamesText)
                || itemCount <= 0
                || gameGoldPerItem < 0
                || goldPerItem < 0
                || gamePointPerItem < 0
                || expPerItem < 0
                || jewelExpMode < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeItemList);
                Success = false;
                return;
            }

            string[] itemNames = itemNamesText.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (itemNames.Length <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeItemList);
                Success = false;
                return;
            }

            HashSet<string> itemNameSet = new HashSet<string>(itemNames, StringComparer.OrdinalIgnoreCase);
            List<int> takeIndexes = new List<int>();
            for (int i = playerActor.ItemList.Count - 1; i >= 0 && takeIndexes.Count < itemCount; i--)
            {
                UserItem userItem = playerActor.ItemList[i];
                string userItemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
                if (itemNameSet.Contains(userItemName))
                {
                    takeIndexes.Add(i);
                }
            }

            int takeCount = takeIndexes.Count;
            if (!string.IsNullOrWhiteSpace(resultVar) && !SetScriptVariable(playerActor, resultVar, takeCount.ToString()))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeItemList);
                Success = false;
                return;
            }

            if (takeCount <= 0)
            {
                Success = true;
                return;
            }

            for (int i = 0; i < takeIndexes.Count; i++)
            {
                int itemIndex = takeIndexes[i];
                UserItem userItem = playerActor.ItemList[itemIndex];
                playerActor.SendDelItems(userItem);
                Dispose(userItem);
                playerActor.ItemList.RemoveAt(itemIndex);
            }

            AddTakeItemListRewards(playerActor, takeCount, gameGoldPerItem, goldPerItem, gamePointPerItem, expPerItem);
            if (jewelExpMode > 0 && expPerItem > 0)
            {
                AddJewelExpToBag(playerActor.ItemList, (long)expPerItem * takeCount, ResolveJewelStdItem, playerActor.SendUpdateItem);
            }
            Success = true;
        }

        private void ActionOfTakeMine(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool success)
        {
            string itemName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int itemCount = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int mineDura = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            if (string.IsNullOrWhiteSpace(itemName) || itemCount <= 0 || mineDura <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeMine);
                success = false;
                return;
            }

            List<int> takeIndexes = new List<int>();
            for (int i = playerActor.ItemList.Count - 1; i >= 0 && takeIndexes.Count < itemCount; i--)
            {
                if (IsMineItem(playerActor.ItemList[i], itemName, mineDura))
                {
                    takeIndexes.Add(i);
                }
            }

            if (takeIndexes.Count < itemCount)
            {
                ScriptActionError(normNpc, playerActor, "矿石数量或纯度不足", questActionInfo, ExecutionCode.TakeMine);
                success = false;
                return;
            }

            for (int i = 0; i < takeIndexes.Count; i++)
            {
                int itemIndex = takeIndexes[i];
                UserItem userItem = playerActor.ItemList[itemIndex];
                playerActor.SendDelItems(userItem);
                Dispose(userItem);
                playerActor.ItemList.RemoveAt(itemIndex);
            }
        }

        internal static int CountMineItems(IPlayerActor playerActor, string itemName, int mineDura)
        {
            if (playerActor == null || string.IsNullOrWhiteSpace(itemName) || mineDura <= 0)
            {
                return 0;
            }

            int count = 0;
            for (int i = 0; i < playerActor.ItemList.Count; i++)
            {
                if (IsMineItem(playerActor.ItemList[i], itemName, mineDura))
                {
                    count++;
                }
            }

            return count;
        }

        private static bool IsMineItem(UserItem userItem, string itemName, int mineDura)
        {
            if (userItem == null || userItem.Index <= 0 || string.IsNullOrWhiteSpace(itemName) || mineDura <= 0)
            {
                return false;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem == null || stdItem.StdMode != 43)
            {
                return false;
            }

            string userItemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
            return string.Equals(userItemName, itemName, StringComparison.OrdinalIgnoreCase)
                && HUtil32.Round(userItem.Dura / 1000.0) == mineDura;
        }

        private static void AddTakeItemListRewards(IPlayerActor playerActor, int takeCount, int gameGoldPerItem, int goldPerItem, int gamePointPerItem, int expPerItem)
        {
            long gameGold = (long)gameGoldPerItem * takeCount;
            if (gameGold > 0)
            {
                playerActor.GameGold = (int)Math.Min(int.MaxValue, playerActor.GameGold + gameGold);
                playerActor.GameGoldChanged();
            }

            long gold = (long)goldPerItem * takeCount;
            if (gold > 0)
            {
                int maxGold = SystemShare.Config.HumanMaxGold > 0 ? SystemShare.Config.HumanMaxGold : int.MaxValue;
                playerActor.Gold = (int)Math.Min(maxGold, playerActor.Gold + gold);
                playerActor.GoldChanged();
            }

            long gamePoint = (long)gamePointPerItem * takeCount;
            if (gamePoint > 0)
            {
                playerActor.GamePoint = (int)Math.Min(int.MaxValue, playerActor.GamePoint + gamePoint);
                playerActor.GameGoldChanged();
            }

            long exp = (long)expPerItem * takeCount;
            if (exp > 0)
            {
                playerActor.WinExp((int)Math.Min(int.MaxValue, exp));
            }
        }

        private static int AddJewelExpToBag(IList<UserItem> itemList, long exp, Func<UserItem, StdItem> resolveStdItem, Action<UserItem> updateItem)
        {
            if (itemList == null || exp <= 0 || resolveStdItem == null)
            {
                return 0;
            }

            long remainingUnits = exp / JewelExpUnit;
            if (remainingUnits <= 0)
            {
                return 0;
            }

            int addedUnits = 0;
            for (int i = 0; i < itemList.Count && remainingUnits > 0; i++)
            {
                UserItem userItem = itemList[i];
                if (userItem == null || userItem.Index <= 0)
                {
                    continue;
                }

                StdItem stdItem = resolveStdItem(userItem);
                if (stdItem == null || stdItem.StdMode != JewelExpStdMode)
                {
                    continue;
                }

                int capacity = GetJewelExpCapacity(userItem, stdItem);
                if (capacity <= 0 || userItem.Dura >= capacity)
                {
                    continue;
                }

                int addUnits = (int)Math.Min(remainingUnits, capacity - userItem.Dura);
                userItem.Dura = (ushort)(userItem.Dura + addUnits);
                addedUnits += addUnits;
                remainingUnits -= addUnits;
                updateItem?.Invoke(userItem);
            }

            return addedUnits;
        }

        private static StdItem ResolveJewelStdItem(UserItem userItem)
        {
            return SystemShare.ItemSystem.GetStdItem(userItem.Index);
        }

        private static int GetJewelExpCapacity(UserItem userItem, StdItem stdItem)
        {
            int capacity = userItem.DuraMax > 0 ? userItem.DuraMax : stdItem?.DuraMax ?? 0;
            return Math.Clamp(capacity, 0, ushort.MaxValue);
        }

        private void ActionOfTakeWItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool success, ref GotoLabParams gotoLabParams)
        {
            string itemName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            GetVarValue(playerActor, itemName, ref itemName);
            int itemCount = ResolveScriptInt(playerActor, questActionInfo.sParam2, questActionInfo.nParam2);
            if (string.IsNullOrEmpty(itemName) || itemCount <= 0)
            {
                return;
            }

            bool removed = TryTakeWItemByToken(playerActor, itemName, ref gotoLabParams);
            if (!removed)
            {
                for (int i = 0; i < playerActor.UseItems.Length && itemCount > 0; i++)
                {
                    UserItem userItem = playerActor.UseItems[i];
                    if (userItem == null || userItem.Index <= 0)
                    {
                        continue;
                    }

                    string userItemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
                    if (!string.Equals(userItemName, itemName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    TakeUseItemAt(playerActor, i, ref gotoLabParams);
                    itemCount--;
                    removed = true;
                }
            }

            if (!removed)
            {
                return;
            }

            RefreshAfterUseItemRemoved(playerActor);
        }

        private void ActionOfTakeCheckItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool success, ref GotoLabParams gotoLabParams)
        {
            UserItem userItem = gotoLabParams.UserItem;
            if (userItem == null || userItem.Index <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakecheckItem);
                return;
            }

            gotoLabParams.ItemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
            if (!playerActor.QuestTakeCheckItem(userItem))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakecheckItem);
                return;
            }

            gotoLabParams.UserItem = null;
            RefreshAfterUseItemRemoved(playerActor);
        }

        private bool TryTakeWItemByToken(IPlayerActor playerActor, string itemName, ref GotoLabParams gotoLabParams)
        {
            if (HUtil32.CompareLStr(itemName, "[NECKLACE]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Necklace, ref gotoLabParams);
            }
            if (itemName.StartsWith("[RINGL]", StringComparison.OrdinalIgnoreCase))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Ringl, ref gotoLabParams);
            }
            if (itemName.StartsWith("[RINGR]", StringComparison.OrdinalIgnoreCase))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Ringr, ref gotoLabParams);
            }
            if (HUtil32.CompareLStr(itemName, "[RING]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Ringl, ref gotoLabParams)
                    || TakeUseItemAt(playerActor, ItemLocation.Ringr, ref gotoLabParams);
            }
            if (itemName.StartsWith("[ARMRINGL]", StringComparison.OrdinalIgnoreCase))
            {
                return TakeUseItemAt(playerActor, ItemLocation.ArmRingl, ref gotoLabParams);
            }
            if (itemName.StartsWith("[ARMRINGR]", StringComparison.OrdinalIgnoreCase))
            {
                return TakeUseItemAt(playerActor, ItemLocation.ArmRingr, ref gotoLabParams);
            }
            if (HUtil32.CompareLStr(itemName, "[ARMRING]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.ArmRingl, ref gotoLabParams)
                    || TakeUseItemAt(playerActor, ItemLocation.ArmRingr, ref gotoLabParams);
            }
            if (HUtil32.CompareLStr(itemName, "[WEAPON]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Weapon, ref gotoLabParams);
            }
            if (HUtil32.CompareLStr(itemName, "[HELMET]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Helmet, ref gotoLabParams);
            }
            if (HUtil32.CompareLStr(itemName, "[DRESS]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Dress, ref gotoLabParams);
            }
            if (itemName.StartsWith("[U_BUJUK]", StringComparison.OrdinalIgnoreCase) || HUtil32.CompareLStr(itemName, "[BUJUK]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Bujuk, ref gotoLabParams);
            }
            if (itemName.StartsWith("[U_BELT]", StringComparison.OrdinalIgnoreCase) || HUtil32.CompareLStr(itemName, "[BELT]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Belt, ref gotoLabParams);
            }
            if (itemName.StartsWith("[U_BOOTS]", StringComparison.OrdinalIgnoreCase) || HUtil32.CompareLStr(itemName, "[BOOTS]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Boots, ref gotoLabParams);
            }
            if (itemName.StartsWith("[U_CHARM]", StringComparison.OrdinalIgnoreCase) || HUtil32.CompareLStr(itemName, "[CHARM]", 4))
            {
                return TakeUseItemAt(playerActor, ItemLocation.Charm, ref gotoLabParams);
            }

            return false;
        }

        private bool TakeUseItemAt(IPlayerActor playerActor, int itemLocation, ref GotoLabParams gotoLabParams)
        {
            if (itemLocation < 0 || itemLocation >= playerActor.UseItems.Length)
            {
                return false;
            }

            UserItem userItem = playerActor.UseItems[itemLocation];
            if (userItem == null || userItem.Index <= 0)
            {
                return false;
            }

            gotoLabParams.ItemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
            playerActor.SendDelItems(userItem);
            userItem.Index = 0;
            return true;
        }

        private static void RefreshAfterUseItemRemoved(IPlayerActor playerActor)
        {
            playerActor.RecalcAbilitys();
            playerActor.SendMsg(Messages.RM_ABILITY, 0, 0, 0, 0);
            playerActor.SendMsg(Messages.RM_SUBABILITY, 0, 0, 0, 0);
            playerActor.FeatureChanged();
        }

        private static bool IsGuildLimitOperator(string value)
        {
            return value is "=" or "+" or "-";
        }

        private void ActionOfKillSlaveName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sSlaveName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            if (string.IsNullOrEmpty(sSlaveName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.KillSlaveName);
                return;
            }
            if (sSlaveName.Equals("*") || string.Compare(sSlaveName, "ALL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                for (int i = playerActor.SlaveList.Count - 1; i >= 0; i--)
                {
                    KillSlaveActor(playerActor.SlaveList[i]);
                }
                Success = true;
                return;
            }
            for (int i = playerActor.SlaveList.Count - 1; i >= 0; i--)
            {
                IMonsterActor baseObject = playerActor.SlaveList[i];
                if (baseObject != null && !baseObject.Death && string.Compare(sSlaveName, baseObject.ChrName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    KillSlaveActor(baseObject);
                }
            }
            Success = true;
        }

        private void ActionOfGetCallMob(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sSlaveName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            if (string.IsNullOrWhiteSpace(sSlaveName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetCallMob);
                return;
            }

            for (int i = playerActor.SlaveList.Count - 1; i >= 0; i--)
            {
                IMonsterActor slave = playerActor.SlaveList[i];
                if (slave != null && !slave.Death && !slave.Ghost && string.Equals(sSlaveName, slave.ChrName, StringComparison.OrdinalIgnoreCase))
                {
                    MutinySlaveActor(playerActor, slave);
                }
            }

            Success = true;
        }

        private void ActionOfSaveSlaves(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SaveSlaves);
                return;
            }

            string fileName = SystemShare.GetEnvirFilePath("PetData", playerActor.ChrName + ".txt");
            EnsureParentDirectory(fileName);
            using StringList saveList = new StringList();
            if (playerActor.SlaveList != null)
            {
                for (int i = 0; i < playerActor.SlaveList.Count; i++)
                {
                    IMonsterActor slave = playerActor.SlaveList[i];
                    if (slave == null || slave.Death || slave.Ghost || !ReferenceEquals(slave.Master, playerActor))
                    {
                        continue;
                    }

                    saveList.Add($"{slave.ChrName}\\{slave.SlaveMakeLevel}\\{slave.SlaveExpLevel}");
                }
            }

            saveList.SaveToFile(fileName);
            Success = true;
        }

        private static bool KillSlaveActor(IMonsterActor slave)
        {
            if (slave == null || slave.Death || slave.Ghost)
            {
                return false;
            }

            slave.Die();
            return true;
        }

        private static bool MutinySlaveActor(IPlayerActor playerActor, IMonsterActor slave)
        {
            if (playerActor?.SlaveList == null || slave == null || slave.Death || slave.Ghost)
            {
                return false;
            }

            for (int i = playerActor.SlaveList.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(playerActor.SlaveList[i], slave))
                {
                    playerActor.SlaveList.RemoveAt(i);
                    break;
                }
            }

            slave.Master = null;
            slave.IsSlave = false;
            if (slave.WAbil.HP > 0)
            {
                ushort mutinyHp = (ushort)(slave.WAbil.HP / 10);
                slave.WAbil.HP = mutinyHp > 0 ? mutinyHp : (ushort)1;
            }
            slave.RefNameColor();
            slave.RefShowName();
            return true;
        }

        private void ActionOfQueryValue(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int btStrLabel = questActionInfo.nParam1;
            if (btStrLabel < 100)
            {
                btStrLabel = 0;
            }
            playerActor.ValLabel = (byte)btStrLabel;
            byte btType = (byte)questActionInfo.nParam2;
            if (btType > 3)
            {
                btType = 0;
            }
            playerActor.ValType = btType;
            int btLen = HUtil32._MAX(1, questActionInfo.nParam3);
            playerActor.GotoNpcLabel = questActionInfo.sParam4;
            string sHint = questActionInfo.sParam5;
            playerActor.ValNpcType = 0;
            if (string.Compare(questActionInfo.sParam6, "QF", StringComparison.OrdinalIgnoreCase) == 0)
            {
                playerActor.ValNpcType = 1;
            }
            else if (string.Compare(questActionInfo.sParam6, "QM", StringComparison.OrdinalIgnoreCase) == 0)
            {
                playerActor.ValNpcType = 2;
            }
            if (string.IsNullOrEmpty(sHint))
            {
                sHint = "请输入：";
            }
            playerActor.SendDefMessage(Messages.SM_QUERYVALUE, 0, HUtil32.MakeWord(btType, (ushort)btLen), 0, 0, sHint);
        }

        private void ActionOfQueryBagItems(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            Success = true;
            if ((HUtil32.GetTickCount() - playerActor.QueryBagItemsTick) > SystemShare.Config.QueryBagItemsTick)
            {
                playerActor.QueryBagItemsTick = HUtil32.GetTickCount();
                playerActor.ClientQueryBagItems();
            }
            else
            {
                playerActor.SysMsg(MessageSettings.QUERYBAGITEMS, MsgColor.Red, MsgType.Hint);
            }
        }

        private void ActionOfSetSendMsgFlag(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            Success = true;
            playerActor.BoSendMsgFlag = true;
        }

        private void ActionOfCreateFile(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string fileName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string filePath = ResolveEnvirFilePath(normNpc, fileName);
            if (string.IsNullOrWhiteSpace(filePath))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CreateFile);
                return;
            }

            try
            {
                EnsureParentDirectory(filePath);
                if (!File.Exists(filePath))
                {
                    using FileStream fileStream = File.Create(filePath);
                }
                Success = true;
            }
            catch (Exception ex)
            {
                LogService.Error("[脚本创建文件失败] " + filePath + " " + ex.Message);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CreateFile);
            }
        }

        private void ActionOfForceDirectories(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string directoryName = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0));
            string directoryPath = ResolveEnvirFilePath(normNpc, directoryName);
            if (string.IsNullOrWhiteSpace(directoryPath))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ForceDirectories);
                return;
            }

            try
            {
                Directory.CreateDirectory(directoryPath);
                Success = true;
            }
            catch (Exception ex)
            {
                LogService.Error("[脚本创建目录失败] " + directoryPath + " " + ex.Message);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ForceDirectories);
            }
        }

        private void ActionOfHorseCall(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            Success = true;
            if (playerActor.OnHorse)
            {
                return;
            }

            if (playerActor.HorseType == 0)
            {
                playerActor.SysMsg("骑马必须先戴上马牌!!!", MsgColor.Red, MsgType.Hint);
                return;
            }

            playerActor.OnHorse = true;
            playerActor.FeatureChanged();
            SystemShare.FunctionNPC?.GotoLable(playerActor, "@OnHorse", false);
        }

        private void ActionOfKillHorse(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            Success = true;
            if (!playerActor.OnHorse)
            {
                return;
            }

            playerActor.OnHorse = false;
            playerActor.FeatureChanged();
            SystemShare.FunctionNPC?.GotoLable(playerActor, "@OffHorse", false);
        }

        private void ActionOfHorseRidingBan(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            Success = true;
            if (!playerActor.OnHorse)
            {
                return;
            }

            playerActor.OnHorse = false;
            playerActor.FeatureChanged();
        }

        private void ActionOfGiveExp(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int exp = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam1), -1);
            if (exp <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveExp);
                Success = false;
                return;
            }

            playerActor.WinExp(exp);
            Success = true;
        }

        private void ActionOfGiveExpMap(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            int exp = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            if (string.IsNullOrEmpty(mapName) || exp <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveExpMap);
                Success = false;
                return;
            }

            IList<IPlayerActor> mapPlayers = string.Equals(mapName, "*", StringComparison.Ordinal)
                ? SystemShare.WorldEngine.GetPlayObjects().ToList()
                : GetMapPlayers(mapName);
            for (int i = 0; i < mapPlayers.Count; i++)
            {
                mapPlayers[i].WinExp(exp);
            }
            Success = true;
        }

        private void ActionOfMapKillMonExpRate(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string rateText = GetLineVariableText(playerActor, questActionInfo.sParam2);
            int rate = HUtil32.StrToInt(rateText, -1);
            if (string.IsNullOrWhiteSpace(mapName) || rate < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.MapKillMonExpRate);
                return;
            }

            if (string.Equals(mapName, "*", StringComparison.Ordinal))
            {
                IList<IEnvirnoment> maps = SystemShare.MapMgr.Maps;
                for (int i = 0; i < maps.Count; i++)
                {
                    SetMapKillMonExpRate(maps[i], rate);
                }
                Success = true;
                return;
            }

            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.MapKillMonExpRate);
                return;
            }

            SetMapKillMonExpRate(envir, rate);
            Success = true;
        }

        private static void SetMapKillMonExpRate(IEnvirnoment envir, int rate)
        {
            envir.Flag.ExpRate = rate;
            envir.Flag.boEXPRATE = rate > 0;
        }

        /// <summary>
        /// 开通元宝交易
        /// </summary>
        private void ActionOfOpenSaleDeal(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nGameGold = 0;
            try
            {
                if (playerActor.SaleDeal)
                {
                    playerActor.SendMsg(normNpc, Messages.RM_MERCHANTSAY, 0, 0, 0, 0, playerActor.ChrName + "/您已开通寄售服务,不需要再开通!!!\\ \\<返回/@main>");
                    return;// 如已开通元宝服务则退出
                }
                if (!GetValValue(playerActor, questActionInfo.sParam1, ref nGameGold))
                {
                    nGameGold = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam1), 0);
                }
                if (playerActor.GameGold >= nGameGold)// 玩家的元宝数大于或等于开通所需的元宝数
                {
                    playerActor.GameGold -= nGameGold;
                    playerActor.SaleDeal = true;
                    playerActor.SendMsg(normNpc, Messages.RM_MERCHANTSAY, 0, 0, 0, 0, playerActor.ChrName + "/开通寄售服务成功!!!\\ \\<返回/@main>");
                }
                else
                {
                    playerActor.SendMsg(normNpc, Messages.RM_MERCHANTSAY, 0, 0, 0, 0, playerActor.ChrName + "/您身上没有" + SystemShare.Config.GameGoldName + ",或" + SystemShare.Config.GameGoldName + "数不够!!!\\ \\<返回/@main>");
                }
            }
            catch
            {
                LogService.Error("{异常} TNormNpc.ActionOfOPENYBDEAL");
            }
        }

        /// <summary>
        /// 查询正在出售的物品
        /// </summary>
        private void ActionOfQuerySaleSell(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            try
            {
                bool bo12 = false;
                if (playerActor.SaleDeal) // 已开通元宝服务
                {
                    if (playerActor.SellOffInTime(0))
                    {
                        if (SystemShare.SellOffItemList.Count > 0)
                        {
                            ClientDealOffInfo sClientDealOffInfo = new ClientDealOffInfo();
                            sClientDealOffInfo.UseItems = new ClientItem[9];
                            for (int i = 0; i < SystemShare.SellOffItemList.Count; i++)
                            {
                                DealOffInfo dealOffInfo = SystemShare.SellOffItemList[i];
                                if (string.Compare(dealOffInfo.sDealChrName, playerActor.ChrName, StringComparison.OrdinalIgnoreCase) == 0 && (dealOffInfo.Flag == 0 || dealOffInfo.Flag == 3))
                                {
                                    for (int j = 0; j < 9; j++)
                                    {
                                        if (dealOffInfo.UseItems[j] == null)
                                        {
                                            continue;
                                        }
                                        StdItem stdItem = SystemShare.ItemSystem.GetStdItem(dealOffInfo.UseItems[j].Index);
                                        if (stdItem == null)
                                        {
                                            // 是金刚石
                                            if (!bo12 && dealOffInfo.UseItems[j].MakeIndex > 0 && dealOffInfo.UseItems[j].Index == ushort.MaxValue && dealOffInfo.UseItems[j].Dura == ushort.MaxValue && dealOffInfo.UseItems[j].DuraMax == ushort.MaxValue)
                                            {
                                                ClientItem wvar1 = sClientDealOffInfo.UseItems[j];// '金刚石'
                                                //_wvar1.S.Name = Settings.Config.sGameDiaMond + '(' + (DealOffInfo.UseItems[K].MakeIndex).ToString() + ')';
                                                //_wvar1.S.Price = DealOffInfo.UseItems[K].MakeIndex;// 金刚石数量
                                                wvar1.Dura = ushort.MaxValue;// 客户端金刚石特征
                                                wvar1.Item.DuraMax = ushort.MaxValue;// 客户端金刚石特征
                                                wvar1.Item.Looks = ushort.MaxValue;// 不显示图片
                                                bo12 = true;
                                            }
                                            else
                                            {
                                                sClientDealOffInfo.UseItems[j].Item.Name = "";
                                            }
                                            continue;
                                        }
                                        //M2Share.ItemUnit.GetItemAddValue(DealOffInfo.UseItems[K], ref StdItem80);
                                        //Move(StdItem80, sClientDealOffInfo.UseItems[K].S, sizeof(TStdItem));
                                        sClientDealOffInfo.UseItems[j] = new ClientItem();
                                        // M2Share.ItemSystem.GetUpgradeStdItem(stdItem, dealOffInfo.UseItems[j], ref sClientDealOffInfo.UseItems[j]);
                                        //sClientDealOffInfo.UseItems[j].S = StdItem80;
                                        // 取自定义物品名称
                                        //var sUserItemName = string.Empty;
                                        //if (dealOffInfo.UseItems[j].Desc[13] == 1)
                                        //{
                                        //    sUserItemName = M2Share.CustomItemMgr.GetCustomItemName(dealOffInfo.UseItems[j].MakeIndex, dealOffInfo.UseItems[j].Index);
                                        //    if (!string.IsNullOrEmpty(sUserItemName))
                                        //    {
                                        //        sClientDealOffInfo.UseItems[j].Item.Name = sUserItemName;
                                        //    }
                                        //}
                                        sClientDealOffInfo.UseItems[j].MakeIndex = dealOffInfo.UseItems[j].MakeIndex;
                                        sClientDealOffInfo.UseItems[j].Dura = dealOffInfo.UseItems[j].Dura;
                                        sClientDealOffInfo.UseItems[j].DuraMax = dealOffInfo.UseItems[j].DuraMax;
                                        switch (stdItem.StdMode)
                                        {
                                            case 15:
                                            case 19:
                                            case 26:
                                                if (dealOffInfo.UseItems[j].Desc[8] != 0)
                                                {
                                                    sClientDealOffInfo.UseItems[j].Item.Shape = 130;
                                                }
                                                break;
                                        }
                                    }
                                    sClientDealOffInfo.DealChrName = dealOffInfo.sDealChrName;
                                    sClientDealOffInfo.BuyChrName = dealOffInfo.sBuyChrName;
                                    sClientDealOffInfo.SellDateTime = HUtil32.DateTimeToDouble(dealOffInfo.dSellDateTime);
                                    sClientDealOffInfo.SellGold = dealOffInfo.nSellGold;
                                    sClientDealOffInfo.N = dealOffInfo.Flag;
                                    string sSendStr = EDCode.EncodeBuffer(sClientDealOffInfo);
                                    playerActor.SendMsg(normNpc, Messages.RM_QUERYYBSELL, 0, 0, 0, 0, sSendStr);
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        normNpc.GotoLable(playerActor, "@AskYBSellFail", false);
                    }
                }
                else
                {
                    playerActor.SendMsg(playerActor, Messages.RM_MENU_OK, 0, playerActor.ActorId, 0, 0, "您未开通寄售服务,请先开通!!!");
                }
            }
            catch
            {
                LogService.Error("{异常} TNormNpc.ActionOfQUERYYBSELL");
            }
        }

        /// <summary>
        /// 查询可以的购买物品
        /// </summary>
        private void ActionOfQueryTrustDeal(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            try
            {
                bool bo12 = false;
                if (playerActor.SaleDeal)  // 已开通元宝服务
                {
                    if (playerActor.SellOffInTime(1))
                    {
                        if (SystemShare.SellOffItemList.Count > 0)
                        {
                            ClientDealOffInfo sClientDealOffInfo = new ClientDealOffInfo();
                            sClientDealOffInfo.UseItems = new ClientItem[9];
                            for (int i = 0; i < SystemShare.SellOffItemList.Count; i++)
                            {
                                DealOffInfo dealOffInfo = SystemShare.SellOffItemList[i];
                                if (string.Compare(dealOffInfo.sBuyChrName, playerActor.ChrName, StringComparison.OrdinalIgnoreCase) == 0 && dealOffInfo.Flag == 0)
                                {
                                    for (int k = 0; k < 9; k++)
                                    {
                                        if (dealOffInfo.UseItems[k] == null)
                                        {
                                            continue;
                                        }
                                        StdItem stdItem = SystemShare.ItemSystem.GetStdItem(dealOffInfo.UseItems[k].Index);
                                        if (stdItem == null)
                                        {
                                            // 是金刚石
                                            if (!bo12 && dealOffInfo.UseItems[k].MakeIndex > 0 && dealOffInfo.UseItems[k].Index == short.MaxValue && dealOffInfo.UseItems[k].Dura == short.MaxValue && dealOffInfo.UseItems[k].DuraMax == short.MaxValue)
                                            {
                                                ClientItem wvar1 = sClientDealOffInfo.UseItems[k];// '金刚石'
                                                //_wvar1.S.Name = Settings.Config.sGameDiaMond + '(' + (DealOffInfo.UseItems[K].MakeIndex).ToString() + ')';
                                                //_wvar1.S.Price = DealOffInfo.UseItems[K].MakeIndex;
                                                //// 金刚石数量
                                                //_wvar1.Dura = UInt16.MaxValue;// 客户端金刚石特征
                                                //_wvar1.S.DuraMax = Int16.MaxValue;// 客户端金刚石特征
                                                //_wvar1.S.Looks = UInt16.MaxValue;// 不显示图片
                                                bo12 = true;
                                            }
                                            else
                                            {
                                                sClientDealOffInfo.UseItems[k].Item.Name = "";
                                            }
                                            continue;
                                        }

                                        //M2Share.ItemUnit.GetItemAddValue(DealOffInfo.UseItems[K], ref StdItem80);
                                        //Move(StdItem80, sClientDealOffInfo.UseItems[K].S);// 取自定义物品名称
                                        //sClientDealOffInfo.UseItems[K].S = StdItem80;
                                        sClientDealOffInfo.UseItems[k] = new ClientItem();
                                        //StdItem80.GetStandardItem(ref sClientDealOffInfo.UseItems[k].Item);
                                        string sUserItemName = string.Empty;
                                        if (dealOffInfo.UseItems[k].Desc[13] == 1)
                                        {
                                            // sUserItemName = M2Share.CustomItemMgr.GetCustomItemName(dealOffInfo.UseItems[k].MakeIndex, dealOffInfo.UseItems[k].Index);
                                        }
                                        if (!string.IsNullOrEmpty(sUserItemName))
                                        {
                                            sClientDealOffInfo.UseItems[k].Item.Name = sUserItemName;
                                        }
                                        sClientDealOffInfo.UseItems[k].MakeIndex = dealOffInfo.UseItems[k].MakeIndex;
                                        sClientDealOffInfo.UseItems[k].Dura = dealOffInfo.UseItems[k].Dura;
                                        sClientDealOffInfo.UseItems[k].DuraMax = dealOffInfo.UseItems[k].DuraMax;
                                        switch (stdItem.StdMode)
                                        {
                                            // Modify the A .. B: 15, 19 .. 24, 26
                                            case 15:
                                            case 19:
                                            case 26:
                                                if (dealOffInfo.UseItems[k].Desc[8] != 0)
                                                {
                                                    sClientDealOffInfo.UseItems[k].Item.Shape = 130;
                                                }
                                                break;
                                        }
                                    }
                                    sClientDealOffInfo.DealChrName = dealOffInfo.sDealChrName;
                                    sClientDealOffInfo.BuyChrName = dealOffInfo.sBuyChrName;
                                    sClientDealOffInfo.SellDateTime = HUtil32.DateTimeToDouble(dealOffInfo.dSellDateTime);
                                    sClientDealOffInfo.SellGold = dealOffInfo.nSellGold;
                                    sClientDealOffInfo.N = dealOffInfo.Flag;
                                    string sSendStr = EDCode.EncodeBuffer(sClientDealOffInfo);
                                    playerActor.SendMsg(normNpc, Messages.RM_QUERYYBDEAL, 0, 0, 0, 0, sSendStr);
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        normNpc.GotoLable(playerActor, "@AskYBDealFail", false);
                    }
                }
                else
                {
                    playerActor.SendMsg(playerActor, Messages.RM_MENU_OK, 0, playerActor.ActorId, 0, 0, "您未开通元宝寄售服务,请先开通!!!");
                }
            }
            catch
            {
                LogService.Error("{异常} TNormNpc.ActionOfQueryTrustDeal");
            }
        }

        private void ActionOfAddNameDateList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfAddDateList(playerActor.ChrName, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
        }

        private void ActionOfAddNameDateTimeList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string fileName = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0)), true);
            int days = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), 0);
            int hours = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            int minutes = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), 0);
            if (days < 0 || hours < 0 || minutes < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddNameDateTimeList);
                Success = false;
                return;
            }

            if (!ActionOfAddDateTimeList(playerActor.ChrName, fileName, days, hours, minutes))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddNameDateTimeList);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfDelNameDateList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfDelDateList(playerActor.ChrName, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
        }

        private void ActionOfAddGuildNameDateList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor.MyGuild != null)
            {
                ActionOfAddDateList(playerActor.MyGuild.GuildName, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
            }
        }

        private void ActionOfDelGuildNameDateList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor.MyGuild != null)
            {
                ActionOfDelDateList(playerActor.MyGuild.GuildName, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
            }
        }

        private void ActionOfAddSkill(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nLevel = HUtil32._MIN(3, HUtil32.StrToInt(questActionInfo.sParam2, 0));
            MagicInfo magic = SystemShare.WorldEngine.FindMagic(questActionInfo.sParam1);
            if (magic != null)
            {
                if (!playerActor.IsTrainingSkill(magic.MagicId))
                {
                    UserMagic userMagic = new UserMagic();
                    userMagic.Magic = magic;
                    userMagic.MagIdx = magic.MagicId;
                    userMagic.Key = (char)0;
                    userMagic.Level = (byte)nLevel;
                    userMagic.TranPoint = 0;
                    playerActor.MagicList.Add(userMagic);
                    playerActor.SendAddMagic(userMagic);
                    playerActor.RecalcAbilitys();
                    if (SystemShare.Config.ShowScriptActionMsg)
                    {
                        playerActor.SysMsg(magic.MagicName + "练习成功。", MsgColor.Green, MsgType.Hint);
                    }
                }
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddSkill);
            }
        }

        private void ActionOfAutoAddGameGold(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nPoint = 0;
            int nTime = 0;
            if (string.Compare(questActionInfo.sParam1, "START", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (nPoint > 0 && nTime > 0)
                {
                    playerActor.IncGameGold = nPoint;
                    playerActor.IncGameGoldTime = nTime * 1000;
                    playerActor.IncGameGoldTick = HUtil32.GetTickCount();
                    playerActor.BoIncGameGold = true;
                    return;
                }
            }
            if (string.Compare(questActionInfo.sParam1, "STOP", StringComparison.OrdinalIgnoreCase) == 0)
            {
                playerActor.BoIncGameGold = false;
                return;
            }
            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AutoAddGameGold);
        }

        // SETAUTOGETEXP 时间 点数 是否安全区 地图号
        private void ActionOfAutoGetExp(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IEnvirnoment envir = null;
            int nTime = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam1), -1);
            int nPoint = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            int safeZoneFlag = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam3), 0);
            bool boIsSafeZone = safeZoneFlag == 1;
            string sMap = GetLineVariableText(playerActor, questActionInfo.sParam4);
            if (!string.IsNullOrEmpty(sMap))
            {
                envir = SystemShare.MapMgr.FindMap(sMap);
            }
            if (nTime <= 0 || nPoint <= 0 || !string.IsNullOrEmpty(sMap) && envir == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetautogetExp);
                return;
            }
            playerActor.AutoGetExpInSafeZone = boIsSafeZone;
            playerActor.AutoGetExpEnvir = envir;
            playerActor.AutoGetExpTime = nTime * 1000;
            playerActor.AutoGetExpPoint = nPoint;
        }

        /// <summary>
        /// 增加挂机
        /// </summary>
        private void ActionOfOffLine(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.ClientMsg = Messages.MakeMessage(Messages.SM_SYSMESSAGE, playerActor.ActorId, HUtil32.MakeWord(SystemShare.Config.CustMsgFColor, SystemShare.Config.CustMsgBColor), 0, 1);
            // playerActor.SendSocket(playerActor.ClientMsg, EDCode.EncodeString(sOffLineStartMsg));
            int nTime = HUtil32.StrToInt(questActionInfo.sParam1, 5);
            int nPoint = HUtil32.StrToInt(questActionInfo.sParam2, 500);
            int nKickOffLine = HUtil32.StrToInt(questActionInfo.sParam3, 1440 * 15);
            playerActor.AutoGetExpInSafeZone = true;
            playerActor.AutoGetExpEnvir = playerActor.Envir;
            playerActor.AutoGetExpTime = nTime * 1000;
            playerActor.AutoGetExpPoint = nPoint;
            playerActor.OffLineFlag = true;
            playerActor.KickOffLineTick = HUtil32.GetTickCount() + nKickOffLine * 60 * 1000;
            //   IdSrvClient.Instance.SendHumanLogOutMsgA(playerActor.UserAccount, playerActor.SessionId);
            playerActor.SendDefMessage(Messages.SM_OUTOFCONNECTION, 0, 0, 0, 0);
        }

        private void ActionOfOffLinePlay(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nKickOffLine = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam1), -1);
            int nPoint = 500;
            if (questActionInfo.Args != null && questActionInfo.Args.Length >= 2)
            {
                nPoint = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            }
            if (nKickOffLine <= 0 || nPoint <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.OffLinePlay);
                Success = false;
                return;
            }

            playerActor.ClientMsg = Messages.MakeMessage(Messages.SM_SYSMESSAGE, playerActor.ActorId, HUtil32.MakeWord(SystemShare.Config.CustMsgFColor, SystemShare.Config.CustMsgBColor), 0, 1);
            playerActor.AutoGetExpInSafeZone = true;
            playerActor.AutoGetExpEnvir = playerActor.Envir;
            playerActor.AutoGetExpTime = 60 * 1000;
            playerActor.AutoGetExpPoint = nPoint;
            playerActor.OffLineFlag = true;
            playerActor.KickOffLineTick = HUtil32.GetTickCount() + nKickOffLine * 60 * 1000;
            playerActor.SendDefMessage(Messages.SM_OUTOFCONNECTION, 0, 0, 0, 0);
            Success = true;
        }

        private void ActionOfAutoSubGameGold(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nPoint = 0;
            int nTime = 0;
            if (string.Compare(questActionInfo.sParam1, "START", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (nPoint > 0 && nTime > 0)
                {
                    playerActor.DecGameGold = nPoint;
                    playerActor.DecGameGoldTime = nTime * 1000;
                    playerActor.DecGameGoldTick = 0;
                    playerActor.BoDecGameGold = true;
                    return;
                }
            }
            if (string.Compare(questActionInfo.sParam1, "STOP", StringComparison.OrdinalIgnoreCase) == 0)
            {
                playerActor.BoDecGameGold = false;
                return;
            }
            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AutoSubGameGold);
        }

        private void ActionOfChangeCreditPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nCreditPoint = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (!TryChangeCreditPoint(playerActor, questActionInfo.sParam1, nCreditPoint))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CreditPoint);
            }
        }

        private void ActionOfIncFame(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ChangeFameByCommand(normNpc, playerActor, questActionInfo, "+", ExecutionCode.IncFame);
        }

        private void ActionOfDecFame(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ChangeFameByCommand(normNpc, playerActor, questActionInfo, "-", ExecutionCode.DecFame);
        }

        private void ActionOfSetFame(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ChangeFameByCommand(normNpc, playerActor, questActionInfo, "=", ExecutionCode.SetFame);
        }

        private void ChangeFameByCommand(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, string method, ExecutionCode command)
        {
            int famePoint = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            if (!TryChangeCreditPoint(playerActor, method, famePoint))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, command);
            }
        }

        private static bool TryChangeCreditPoint(IPlayerActor playerActor, string method, int point)
        {
            if (playerActor == null || point < 0 || string.IsNullOrWhiteSpace(method))
            {
                return false;
            }

            int nextPoint;
            switch (method[0])
            {
                case '=':
                    nextPoint = point;
                    break;
                case '-':
                    nextPoint = playerActor.CreditPoint - point;
                    break;
                case '+':
                    nextPoint = playerActor.CreditPoint + point;
                    break;
                default:
                    return false;
            }

            if (nextPoint < 0)
            {
                nextPoint = 0;
            }
            else if (nextPoint > byte.MaxValue)
            {
                nextPoint = byte.MaxValue;
            }

            playerActor.CreditPoint = (byte)nextPoint;
            return true;
        }

        private void ActionOfChangeExp(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nExp = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            int jewelExpMode = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            if (nExp < 0 || jewelExpMode < 0 || string.IsNullOrEmpty(questActionInfo.sParam1))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, (ExecutionCode)questActionInfo.nCmdCode);
                return;
            }
            char cMethod = questActionInfo.sParam1[0];
            Ability abil = playerActor.Abil;
            long oldExp = abil.Exp;
            switch (cMethod)
            {
                case '=':
                    abil.Exp = nExp;
                    break;
                case '-':
                    if (playerActor.Abil.Exp >= nExp)
                    {
                        abil.Exp -= nExp;
                    }
                    else
                    {
                        abil.Exp = 0;
                    }
                    break;
                case '+':
                {
                    int dwInt = (int)Math.Min(int.MaxValue - (long)abil.Exp, nExp);
                    abil.Exp += Math.Max(0, dwInt);
                    break;
                }
                default:
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, (ExecutionCode)questActionInfo.nCmdCode);
                    Success = false;
                    return;
            }

            playerActor.Abil = abil;
            long changedExp = (long)abil.Exp - oldExp;
            long gainedExp = Math.Max(0, changedExp);
            if (changedExp != 0)
            {
                playerActor.SendMsg(playerActor, Messages.RM_WINEXP, 0, (int)Math.Min(int.MaxValue, gainedExp), 0, 0);
            }
            if (jewelExpMode > 0 && gainedExp > 0)
            {
                AddJewelExpToBag(playerActor.ItemList, gainedExp, ResolveJewelStdItem, playerActor.SendUpdateItem);
            }
        }

        private void ActionOfChangeHairStyle(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nHair = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), -1);
            if (nHair >= 0 && nHair <= sbyte.MaxValue)
            {
                playerActor.Hair = (byte)nHair;
                playerActor.FeatureChanged();
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Hairstyle);
                Success = false;
            }
        }

        private void ActionOfChangeJob(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            PlayerJob nJob = PlayerJob.None;
            if (HUtil32.CompareLStr(questActionInfo.sParam1, ScriptFlagConst.sWarrior))
            {
                nJob = PlayerJob.Warrior;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam1, ScriptFlagConst.sWizard))
            {
                nJob = PlayerJob.Wizard;
            }
            if (HUtil32.CompareLStr(questActionInfo.sParam1, ScriptFlagConst.sTaos))
            {
                nJob = PlayerJob.Taoist;
            }
            if (nJob == PlayerJob.None)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeJob);
                return;
            }
            if (playerActor.Job != nJob)
            {
                playerActor.Job = nJob;
                playerActor.HasLevelUp(playerActor.Abil.Level);
            }
        }

        private void ActionOfChangeLevel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nLv;
            bool boChgOk = false;
            ushort nOldLevel = playerActor.Abil.Level;
            int nLevel = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nLevel < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeLevel);
                return;
            }
            char cMethod = questActionInfo.sParam1[0];
            Ability abil = playerActor.Abil;
            switch (cMethod)
            {
                case '=':
                    if (nLevel > 0 && nLevel <= Grobal2.MaxLevel)
                    {
                        abil.Level = (byte)nLevel;
                        boChgOk = true;
                    }
                    break;
                case '-':
                    nLv = HUtil32._MAX(0, playerActor.Abil.Level - nLevel);
                    nLv = HUtil32._MIN(Grobal2.MaxLevel, nLv);
                    abil.Level = (byte)nLv;
                    boChgOk = true;
                    break;
                case '+':
                    nLv = HUtil32._MAX(0, playerActor.Abil.Level + nLevel);
                    nLv = HUtil32._MIN(Grobal2.MaxLevel, nLv);
                    abil.Level = (byte)nLv;
                    boChgOk = true;
                    break;
            }
            playerActor.Abil = abil;
            if (boChgOk)
            {
                playerActor.HasLevelUp(nOldLevel);
            }
        }

        private void ActionOfChangePkPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nPoint;
            byte nOldPkLevel = playerActor.PvpLevel();
            int nPkPoint = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nPkPoint < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangePkPoint);
                return;
            }
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (nPkPoint >= 0)
                    {
                        playerActor.PkPoint = nPkPoint;
                    }
                    break;
                case '-':
                    nPoint = HUtil32._MAX(0, playerActor.PkPoint - nPkPoint);
                    playerActor.PkPoint = nPoint;
                    break;
                case '+':
                    nPoint = HUtil32._MAX(0, playerActor.PkPoint + nPkPoint);
                    playerActor.PkPoint = nPoint;
                    break;
            }
            if (nOldPkLevel != playerActor.PvpLevel())
            {
                playerActor.RefNameColor();
            }
        }

        private void ActionOfClearMapMon(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IList<IActor> monList = new List<IActor>();
            int monsterCount = SystemShare.WorldEngine.GetMapMonster(SystemShare.MapMgr.FindMap(questActionInfo.sParam1), monList);
            for (int i = 0; i < monsterCount; i++)
            {
                IActor mon = monList[i];
                if (mon.Master != null)
                {
                    continue;
                }
                if (SystemShare.GetNoClearMonList(mon.ChrName))
                {
                    continue;
                }
                mon.NoItem = true;
                //mon.WAbil.HP = 0;
                mon.MakeGhost();
            }
        }

        private void ActionOfChangeMonLevel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string monNamesText = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int level = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), int.MinValue);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || string.IsNullOrWhiteSpace(monNamesText) || level < 0 || level > byte.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangemonLevel);
                Success = false;
                return;
            }

            HashSet<string> monNames = new HashSet<string>(
                monNamesText.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                StringComparer.OrdinalIgnoreCase);
            bool matchAll = monNames.Contains("*") || monNames.Contains("ALL");
            if (!matchAll && monNames.Count <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangemonLevel);
                Success = false;
                return;
            }

            IList<IActor> monList = new List<IActor>();
            int monsterCount = SystemShare.WorldEngine.GetMapMonster(envir, monList);
            int changedCount = 0;
            for (int i = 0; i < monsterCount; i++)
            {
                IActor mon = monList[i];
                if (!IsChangeMonLevelTarget(mon, matchAll, monNames))
                {
                    continue;
                }

                Ability abil = mon.Abil;
                abil.Level = (byte)level;
                mon.Abil = abil;
                mon.RecalcAbilitys();
                mon.RefNameColor();
                changedCount++;
            }
            Dispose(monList);

            Success = changedCount > 0;
            if (!Success)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangemonLevel);
            }
        }

        private static bool IsChangeMonLevelTarget(IActor actor, bool matchAll, HashSet<string> monNames)
        {
            return actor != null
                && !actor.Death
                && !actor.Ghost
                && actor.Master == null
                && actor.Race >= ActorRace.Animal
                && actor.Race != ActorRace.NPC
                && actor.Race != ActorRace.PeaceNpc
                && actor.Race != ActorRace.Guard
                && actor.Race != ActorRace.ArcherGuard
                && (matchAll || monNames.Contains(actor.ChrName));
        }

        private void ActionOfMonPwr(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string monNamesText = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            string abilityName = NormalizeMonPowerAbility(ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)));
            int rate = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), int.MinValue);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || string.IsNullOrWhiteSpace(monNamesText) || string.IsNullOrEmpty(abilityName) || rate < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Monpwr);
                Success = false;
                return;
            }

            HashSet<string> monNames = new HashSet<string>(
                monNamesText.Split(new[] { '|', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
                StringComparer.OrdinalIgnoreCase);
            bool matchAll = monNames.Contains("*") || monNames.Contains("ALL");
            if (!matchAll && monNames.Count <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Monpwr);
                Success = false;
                return;
            }

            IList<IActor> monList = new List<IActor>();
            int monsterCount = SystemShare.WorldEngine.GetMapMonster(envir, monList);
            int changedCount = 0;
            for (int i = 0; i < monsterCount; i++)
            {
                IActor mon = monList[i];
                if (!IsChangeMonLevelTarget(mon, matchAll, monNames))
                {
                    continue;
                }

                if (ApplyMonPowerRate(mon, abilityName, rate))
                {
                    changedCount++;
                }
            }
            Dispose(monList);

            Success = changedCount > 0;
            if (!Success)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Monpwr);
            }
        }

        private static string NormalizeMonPowerAbility(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            value = value.Trim();
            if (value.Length >= 2 && value[0] == '[' && value[^1] == ']')
            {
                value = value[1..^1];
            }

            value = value.Trim().ToUpperInvariant();
            return value is "HP" or "MP" or "AC" or "MAC" or "DC" or "MC" or "SC" ? value : string.Empty;
        }

        private static bool ApplyMonPowerRate(IActor mon, string abilityName, int rate)
        {
            Ability abil = mon.Abil;
            ushort oldHp = mon.WAbil.HP;
            ushort oldMp = mon.WAbil.MP;
            bool changesHealthSpell = false;
            switch (abilityName)
            {
                case "HP":
                    abil.MaxHP = ScaleMonPowerValue(abil.MaxHP, rate);
                    changesHealthSpell = true;
                    break;
                case "MP":
                    abil.MaxMP = ScaleMonPowerValue(abil.MaxMP, rate);
                    changesHealthSpell = true;
                    break;
                case "AC":
                    abil.AC = ScaleMonPowerWord(abil.AC, rate);
                    break;
                case "MAC":
                    abil.MAC = ScaleMonPowerWord(abil.MAC, rate);
                    break;
                case "DC":
                    abil.DC = ScaleMonPowerWord(abil.DC, rate);
                    break;
                case "MC":
                    abil.MC = ScaleMonPowerWord(abil.MC, rate);
                    break;
                case "SC":
                    abil.SC = ScaleMonPowerWord(abil.SC, rate);
                    break;
                default:
                    return false;
            }

            mon.Abil = abil;
            mon.RecalcAbilitys();
            if (abilityName == "HP")
            {
                mon.WAbil.HP = (ushort)HUtil32._MIN(mon.WAbil.MaxHP, ScaleMonPowerValue(oldHp, rate));
            }
            else if (abilityName == "MP")
            {
                mon.WAbil.MP = (ushort)HUtil32._MIN(mon.WAbil.MaxMP, ScaleMonPowerValue(oldMp, rate));
            }

            if (changesHealthSpell)
            {
                mon.HealthSpellChanged();
            }

            return true;
        }

        private static ushort ScaleMonPowerValue(int value, int rate)
        {
            long scaled = (long)value * rate;
            if (scaled <= 0)
            {
                return 0;
            }

            return (ushort)Math.Min(ushort.MaxValue, scaled);
        }

        private static ushort ScaleMonPowerWord(ushort value, int rate)
        {
            ushort low = (ushort)Math.Min(byte.MaxValue, HUtil32.LoByte(value) * rate);
            ushort high = (ushort)Math.Min(byte.MaxValue, HUtil32.HiByte(value) * rate);
            return HUtil32.MakeWord(low, high);
        }

        private void ActionOfChangeRangeMonPos(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string monName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int oldX = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            int oldY = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), -1);
            int newX = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), -1);
            int newY = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5)), -1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (string.IsNullOrWhiteSpace(monName)
                || envir == null
                || !envir.CellMatch(oldX, oldY)
                || !envir.CellMatch(newX, newY))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeRangeMonPos);
                Success = false;
                return;
            }

            IList<IActor> monList = new List<IActor>();
            envir.GetRangeBaseObject(oldX, oldY, 0, true, monList);
            IActor targetMon = null;
            for (int i = 0; i < monList.Count; i++)
            {
                IActor mon = monList[i];
                if (IsMoveMonToPosTarget(mon, monName, oldX, oldY))
                {
                    targetMon = mon;
                    break;
                }
            }
            Dispose(monList);

            if (targetMon == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeRangeMonPos);
                Success = false;
                return;
            }

            targetMon.SpaceMove(envir.MapName, (short)newX, (short)newY, 0);
            Success = true;
        }

        private static bool IsMoveMonToPosTarget(IActor actor, string monName, int oldX, int oldY)
        {
            return actor != null
                && !actor.Death
                && !actor.Ghost
                && actor.Master == null
                && actor.CurrX == oldX
                && actor.CurrY == oldY
                && actor.Race >= ActorRace.Animal
                && actor.Race != ActorRace.ArcherGuard
                && actor.Race != ActorRace.NPC
                && actor.Race != ActorRace.PeaceNpc
                && string.Equals(actor.ChrName, monName, StringComparison.OrdinalIgnoreCase);
        }

        private void ActionOfClearList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sListFileName = SystemShare.GetEnvirFilePath(questActionInfo.sParam1);
            File.WriteAllBytes(sListFileName, Array.Empty<byte>());
        }

        private void ActionOfClearSkill(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            for (int i = playerActor.MagicList.Count - 1; i >= 0; i--)
            {
                UserMagic userMagic = playerActor.MagicList[i];
                playerActor.SendDelMagic(userMagic);
                playerActor.MagicList.RemoveAt(i);
                Dispose(userMagic);
            }
            playerActor.RecalcAbilitys();
        }

        private void ActionOfDelNoJobSkill(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            for (int i = playerActor.MagicList.Count - 1; i >= 0; i--)
            {
                UserMagic userMagic = playerActor.MagicList[i];
                if (userMagic.Magic.Job != (byte)playerActor.Job)
                {
                    playerActor.SendDelMagic(userMagic);
                    playerActor.MagicList.RemoveAt(i);
                    Dispose(userMagic);
                }
            }
        }

        private void ActionOfDelSkill(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            MagicInfo magic = SystemShare.WorldEngine.FindMagic(questActionInfo.sParam1);
            if (magic == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DelSkill);
                return;
            }
            for (int i = 0; i < playerActor.MagicList.Count; i++)
            {
                UserMagic userMagic = playerActor.MagicList[i];
                if (string.CompareOrdinal(userMagic.Magic.MagicName, magic.MagicName) == 0)
                {
                    playerActor.MagicList.RemoveAt(i);
                    playerActor.SendDelMagic(userMagic);
                    Dispose(userMagic);
                    playerActor.RecalcAbilitys();
                    break;
                }
            }
        }

        private void ActionOfGameGold(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nOldGameGold = playerActor.GameGold;
            int nGameGold = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nGameGold < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GameGold);
                return;
            }
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (nGameGold >= 0)
                    {
                        playerActor.GameGold = nGameGold;
                    }
                    break;
                case '-':
                    nGameGold = HUtil32._MAX(0, playerActor.GameGold - nGameGold);
                    playerActor.GameGold = nGameGold;
                    break;
                case '+':
                    nGameGold = HUtil32._MAX(0, playerActor.GameGold + nGameGold);
                    playerActor.GameGold = nGameGold;
                    break;
            }
            if (SystemShare.GameLogGameGold)
            {
                // M2Share.EventSource.AddEventLog(Grobal2.LogGameGold, string.Format(CommandHelp.GameLogMsg1, playerActor.MapName, playerActor.CurrX, playerActor.CurrY, playerActor.ChrName, SystemShare.Config.GameGoldName, nGameGold, cMethod, normNpc.ChrName));
            }
            if (nOldGameGold != playerActor.GameGold)
            {
                playerActor.GameGoldChanged();
            }
        }

        private void ActionOfGamePoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nOldGamePoint = playerActor.GamePoint;
            int nGamePoint = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nGamePoint < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GamePoint);
                return;
            }
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    if (nGamePoint >= 0)
                    {
                        playerActor.GamePoint = nGamePoint;
                    }
                    break;
                case '-':
                    nGamePoint = HUtil32._MAX(0, playerActor.GamePoint - nGamePoint);
                    playerActor.GamePoint = nGamePoint;
                    break;
                case '+':
                    nGamePoint = HUtil32._MAX(0, playerActor.GamePoint + nGamePoint);
                    playerActor.GamePoint = nGamePoint;
                    break;
            }
            if (SystemShare.GameLogGamePoint)
            {
                //  M2Share.EventSource.AddEventLog(Grobal2.LogGamePoint, string.Format(CommandHelp.GameLogMsg1, playerActor.MapName, playerActor.CurrX, playerActor.CurrY, playerActor.ChrName, SystemShare.Config.GamePointName, nGamePoint, cMethod, normNpc.ChrName));
            }
            if (nOldGamePoint != playerActor.GamePoint)
            {
                playerActor.GameGoldChanged();
            }
        }

        private void ActionOfChangeGameGlory(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string method = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int gameGlory = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            if (!TryChangeGameGlory(playerActor, method, gameGlory))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangereCommendGameGold);
            }
        }

        private static bool TryChangeGameGlory(IPlayerActor playerActor, string method, int point)
        {
            if (playerActor == null || point < 0 || string.IsNullOrWhiteSpace(method))
            {
                return false;
            }

            long nextPoint;
            switch (method[0])
            {
                case '=':
                    nextPoint = point;
                    break;
                case '-':
                    nextPoint = (long)playerActor.PayMentPoint - point;
                    break;
                case '+':
                    nextPoint = (long)playerActor.PayMentPoint + point;
                    break;
                default:
                    return false;
            }

            playerActor.PayMentPoint = (int)Math.Clamp(nextPoint, 0, int.MaxValue);
            return true;
        }

        private void ActionOfStartTakeGold(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!TryResolveDealGoldTarget(playerActor, out IPlayerActor targetActor))
            {
                ClearDealGoldContext(normNpc, playerActor);
                GotoDealGoldLabel(normNpc, playerActor, DealGoldPositionLabel);
                Success = true;
                return;
            }

            SetDealGoldContext(normNpc, playerActor, targetActor);
            GotoDealGoldLabel(normNpc, playerActor, DealGoldStartLabel);
            Success = true;
        }

        private void ActionOfTakeOnItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string itemName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            int where = questActionInfo.nParam2;
            if (string.IsNullOrEmpty(itemName) || where < 0 || where >= playerActor.UseItems.Length)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeOnItem);
                return;
            }

            UserItem newItem = new UserItem();
            if (!SystemShare.ItemSystem.CopyToUserItemFromName(itemName, ref newItem))
            {
                Dispose(newItem);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeOnItem);
                return;
            }

            UserItem oldItem = playerActor.UseItems[where];
            if (oldItem != null && oldItem.Index > 0)
            {
                playerActor.SendDelItems(oldItem);
                if (playerActor.AddItemToBag(oldItem))
                {
                    playerActor.SendAddItem(oldItem);
                }
                else
                {
                    playerActor.DropItemDown(oldItem, 3, false, 0, 0);
                }
            }

            playerActor.UseItems[where] = newItem;
            playerActor.SendUpdateItem(newItem);
            playerActor.RecalcAbilitys();
            playerActor.SendMsg(Messages.RM_ABILITY, 0, 0, 0, 0);
            playerActor.SendMsg(Messages.RM_SUBABILITY, 0, 0, 0, 0);
        }

        private void ActionOfGetUserItemName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int where = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), -1);
            string targetArg = GetActionArg(questActionInfo, 1);
            if (where < ItemLocation.Dress
                || where > ItemLocation.Charm
                || !TryNormalizePrivateStringVariable(playerActor, targetArg, out string targetVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetUserItemName);
                Success = false;
                return;
            }

            string itemName = string.Empty;
            UserItem userItem = playerActor.UseItems[where];
            if (userItem != null && userItem.Index > 0)
            {
                itemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
                if (userItem.Desc != null && userItem.Desc.Length > 13 && userItem.Desc[13] == 1 && SystemShare.CustomItemMgr != null)
                {
                    string customName = SystemShare.CustomItemMgr.GetCustomItemName(userItem.MakeIndex, userItem.Index);
                    if (!string.IsNullOrEmpty(customName))
                    {
                        itemName = customName;
                    }
                }
            }

            if (!SetScriptVariable(playerActor, targetVar, itemName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetUserItemName);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfTakeOffItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int where = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam1), -1);
            if (where < 0 || where >= playerActor.UseItems.Length || playerActor.Dealing)
            {
                playerActor.SendDefMessage(Messages.SM_TAKEOFF_FAIL, -1, 0, 0, 0);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeOffItem);
                return;
            }

            UserItem userItem = playerActor.UseItems[where];
            if (userItem == null || userItem.Index <= 0)
            {
                playerActor.SendDefMessage(Messages.SM_TAKEOFF_FAIL, -2, 0, 0, 0);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeOffItem);
                return;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem == null
                || (SystemShare.StdModeMap.Contains(stdItem.StdMode) && !playerActor.UserUnLockDurg && userItem.Desc[7] != 0)
                || (!playerActor.UserUnLockDurg && (stdItem.ItemDesc & 2) != 0)
                || (stdItem.ItemDesc & 4) != 0
                || SystemShare.InDisableTakeOffList(userItem.Index))
            {
                playerActor.SendDefMessage(Messages.SM_TAKEOFF_FAIL, -4, 0, 0, 0);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeOffItem);
                return;
            }

            if (!playerActor.AddItemToBag(userItem))
            {
                playerActor.SendDefMessage(Messages.SM_TAKEOFF_FAIL, -3, 0, 0, 0);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeOffItem);
                return;
            }

            string itemName = SystemShare.ItemSystem.GetStdItemName(userItem.Index);
            playerActor.SendAddItem(userItem);
            playerActor.UseItems[where] = null;
            playerActor.RecalcAbilitys();
            playerActor.SendMsg(Messages.RM_ABILITY, 0, 0, 0, 0);
            playerActor.SendMsg(Messages.RM_SUBABILITY, 0, 0, 0, 0);
            playerActor.SendDefMessage(Messages.SM_TAKEOFF_OK, playerActor.GetFeatureToLong(), playerActor.GetFeatureEx(), 0, 0);
            playerActor.FeatureChanged();
            if (SystemShare.FunctionNPC != null && !string.IsNullOrEmpty(itemName))
            {
                SystemShare.FunctionNPC.GotoLable(playerActor, "@TakeOff" + itemName, false);
            }
        }

        private void ActionOfReadRandomStr(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string fileName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string varName = questActionInfo.sParam2;
            string filePath = ResolveEnvirFilePath(normNpc, fileName);
            if (string.IsNullOrEmpty(varName) || string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ReadrandomStr);
                return;
            }

            using StringList loadList = new StringList();
            loadList.LoadFromFile(filePath);
            List<string> lines = new List<string>();
            for (int i = 0; i < loadList.Count; i++)
            {
                string line = loadList[i].Trim();
                if (!string.IsNullOrEmpty(line))
                {
                    lines.Add(line);
                }
            }

            if (lines.Count <= 0)
            {
                SetMovDataValNameValue(playerActor, varName, string.Empty, 0, 0);
                return;
            }

            string value = lines[SystemShare.RandomNumber.Random(lines.Count)];
            if (!SetMovDataValNameValue(playerActor, varName, value, HUtil32.StrToInt(value, 0), 0))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ReadrandomStr);
            }
        }

        private void ActionOfDelLineList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string fileName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string value = GetLineVariableText(playerActor, questActionInfo.sParam2);
            string filePath = ResolveEnvirFilePath(normNpc, fileName);
            if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return;
            }

            using StringList loadList = new StringList();
            loadList.LoadFromFile(filePath);
            bool deleted = false;
            for (int i = loadList.Count - 1; i >= 0; i--)
            {
                if (string.Equals(loadList[i].Trim(), value, StringComparison.OrdinalIgnoreCase))
                {
                    loadList.RemoveAt(i);
                    deleted = true;
                }
            }

            if (deleted)
            {
                loadList.SaveToFile(filePath);
            }
        }

        private void ActionOfAddTextList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string fileName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string value = GetJoinedArgs(questActionInfo, 1);
            if (string.IsNullOrEmpty(value))
            {
                value = questActionInfo.sParam2;
            }
            value = GetLineVariableText(playerActor, value);
            string filePath = ResolveEnvirFilePath(normNpc, fileName);
            if (string.IsNullOrWhiteSpace(value) || string.IsNullOrEmpty(filePath))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddTextList);
                return;
            }

            EnsureParentDirectory(filePath);
            using StringList loadList = new StringList();
            if (File.Exists(filePath))
            {
                loadList.LoadFromFile(filePath);
            }
            loadList.Add(value);
            loadList.SaveToFile(filePath);
        }

        private void ActionOfDelTextList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string fileName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string value = GetJoinedArgs(questActionInfo, 1);
            if (string.IsNullOrEmpty(value))
            {
                value = questActionInfo.sParam2;
            }
            value = GetLineVariableText(playerActor, value);
            string filePath = ResolveEnvirFilePath(normNpc, fileName);
            if (string.IsNullOrWhiteSpace(value) || string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                return;
            }

            using StringList loadList = new StringList();
            loadList.LoadFromFile(filePath);
            bool deleted = false;
            for (int i = loadList.Count - 1; i >= 0; i--)
            {
                if (string.Equals(loadList[i].Trim(), value, StringComparison.OrdinalIgnoreCase))
                {
                    loadList.RemoveAt(i);
                    deleted = true;
                }
            }

            if (deleted)
            {
                loadList.SaveToFile(filePath);
            }
        }

        private void ActionOfGetListString(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questActionInfo.sParam1));
            int lineIndex = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            string firstVar = questActionInfo.sParam3;
            string secondVar = questActionInfo.sParam4;
            if (lineIndex < 0 || string.IsNullOrEmpty(firstVar) || string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetListString);
                return;
            }

            using StringList loadList = new StringList();
            loadList.LoadFromFile(filePath);
            if (lineIndex >= loadList.Count)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetListString);
                return;
            }

            string value = GetLineVariableText(playerActor, loadList[lineIndex].Trim());
            if (string.IsNullOrEmpty(secondVar))
            {
                if (!SetScriptVariable(playerActor, firstVar, value))
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetListString);
                    return;
                }
                Success = true;
                return;
            }

            string left = value;
            string right = string.Empty;
            int separatorIndex = value.IndexOf(':', StringComparison.Ordinal);
            if (separatorIndex >= 0)
            {
                left = value[..separatorIndex];
                right = value[(separatorIndex + 1)..];
            }
            if (!SetScriptVariable(playerActor, firstVar, left) || !SetScriptVariable(playerActor, secondVar, right))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetListString);
                return;
            }

            Success = true;
        }

        private void ActionOfGetStringPos(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questActionInfo.sParam1));
            string target = GetLineVariableText(playerActor, GetJoinedArgs(questActionInfo, 1));
            if (string.IsNullOrWhiteSpace(target))
            {
                target = GetLineVariableText(playerActor, questActionInfo.sParam2);
            }

            if (string.IsNullOrEmpty(filePath) || string.IsNullOrWhiteSpace(target))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetStringPos);
                return;
            }

            int position = 9999999;
            if (File.Exists(filePath))
            {
                using StringList loadList = new StringList();
                loadList.LoadFromFile(filePath);
                for (int i = 0; i < loadList.Count; i++)
                {
                    if (IsGetStringPosMatch(loadList[i], target))
                    {
                        position = i;
                        break;
                    }
                }
            }

            if (!SetScriptVariable(playerActor, "N0", position.ToString()))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetStringPos);
                return;
            }

            Success = true;
        }

        private static bool IsGetStringPosMatch(string line, string target)
        {
            string normalizedLine = (line ?? string.Empty).Trim();
            string normalizedTarget = (target ?? string.Empty).Trim();
            if (normalizedLine.Length == 0 || normalizedTarget.Length == 0)
            {
                return false;
            }

            if (string.Equals(normalizedLine, normalizedTarget, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            int separatorIndex = normalizedLine.IndexOfAny(new[] { ':', ' ', '\t' });
            if (separatorIndex <= 0)
            {
                return false;
            }

            return string.Equals(normalizedLine[..separatorIndex].Trim(), normalizedTarget, StringComparison.OrdinalIgnoreCase);
        }

        private void ActionOfGetRandomText(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questActionInfo.sParam1));
            string varName = questActionInfo.sParam2;
            if (string.IsNullOrEmpty(varName) || string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetRandomText);
                return;
            }

            using StringList loadList = new StringList();
            loadList.LoadFromFile(filePath);
            if (loadList.Count <= 0)
            {
                SetScriptVariable(playerActor, varName, string.Empty);
                Success = true;
                return;
            }

            int lineIndex = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam3), -1);
            if (lineIndex < 0)
            {
                lineIndex = SystemShare.RandomNumber.Random(loadList.Count);
            }
            if (lineIndex >= loadList.Count)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetRandomText);
                return;
            }

            string value = GetLineVariableText(playerActor, loadList[lineIndex].Trim());
            if (!SetScriptVariable(playerActor, varName, value))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetRandomText);
                return;
            }

            Success = true;
        }

        private void ActionOfAddTextListEx(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string fileName = questActionInfo.sParam1;
            string value = questActionInfo.sParam2;
            string lineText = questActionInfo.sParam3;
            if (questActionInfo.Args != null && questActionInfo.Args.Length >= 3)
            {
                fileName = questActionInfo.Args[0];
                lineText = questActionInfo.Args[^1];
                System.Text.StringBuilder valueBuilder = new System.Text.StringBuilder();
                for (int i = 1; i < questActionInfo.Args.Length - 1; i++)
                {
                    if (valueBuilder.Length > 0)
                    {
                        valueBuilder.Append(' ');
                    }
                    valueBuilder.Append(questActionInfo.Args[i]);
                }
                value = valueBuilder.ToString();
            }

            string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, fileName));
            value = GetLineVariableText(playerActor, value);
            int lineIndex = HUtil32.StrToInt(GetLineVariableText(playerActor, lineText), -1);
            if (lineIndex < 0 || string.IsNullOrEmpty(filePath))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddTextListEx);
                return;
            }

            EnsureParentDirectory(filePath);
            using StringList loadList = new StringList();
            if (File.Exists(filePath))
            {
                loadList.LoadFromFile(filePath);
            }
            while (loadList.Count <= lineIndex)
            {
                loadList.Add(string.Empty);
            }
            loadList[lineIndex] = value;
            loadList.SaveToFile(filePath);
            Success = true;
        }

        private void ActionOfAnsiReplaceText(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string source = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string oldValue = GetLineVariableText(playerActor, questActionInfo.sParam2);
            string newValue = GetLineVariableText(playerActor, questActionInfo.sParam3);
            string resultVar = questActionInfo.sParam4;
            if (string.IsNullOrEmpty(oldValue) || string.IsNullOrEmpty(resultVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AnsirePlaceText);
                return;
            }

            string result = source.Replace(oldValue, newValue ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            if (!SetScriptVariable(playerActor, resultVar, result))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AnsirePlaceText);
            }
        }

        private void ActionOfEncodeText(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string source = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string resultVar = questActionInfo.sParam2;
            if (string.IsNullOrEmpty(resultVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.EncodeText);
                return;
            }

            string encoded = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(source ?? string.Empty));
            if (!SetScriptVariable(playerActor, resultVar, encoded))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.EncodeText);
            }
        }

        private void ActionOfDecodeText(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string source = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string resultVar = questActionInfo.sParam2;
            if (string.IsNullOrEmpty(resultVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DecodeText);
                return;
            }

            string decoded;
            try
            {
                decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(source ?? string.Empty));
            }
            catch
            {
                decoded = string.Empty;
            }
            if (!SetScriptVariable(playerActor, resultVar, decoded))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DecodeText);
            }
        }

        private void ActionOfAddStr(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string left = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string right = GetLineVariableText(playerActor, questActionInfo.sParam2);
            string resultVar = questActionInfo.sParam3;
            if (string.IsNullOrEmpty(resultVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddStr);
                return;
            }

            if (!SetScriptVariable(playerActor, resultVar, (left ?? string.Empty) + (right ?? string.Empty)))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddStr);
            }
        }

        private void ActionOfSetStringBlank(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string varName = GetActionArg(questActionInfo, 0);
            int targetLength = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 1), int.MinValue);
            int appendMode = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 2), 0);
            if (string.IsNullOrWhiteSpace(varName)
                || targetLength < 1
                || targetLength > 100
                || appendMode < 0
                || appendMode > 1)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetStringBlank);
                return;
            }

            string normalizedVar = string.Empty;
            string sourceText = string.Empty;
            int numericValue = 0;
            VarInfo varInfo = GetVarValue(playerActor, varName, ref normalizedVar, ref sourceText, ref numericValue);
            if (varInfo.VarAttr != VarAttr.aFixStr || !IsSetStringBlankVariable(normalizedVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetStringBlank);
                return;
            }

            if (sourceText == null)
            {
                sourceText = string.Empty;
            }

            int currentLength = GetScriptTextLength(sourceText);
            if (currentLength >= targetLength)
            {
                Success = true;
                return;
            }

            string blank = new string(' ', targetLength - currentLength);
            string result = appendMode == 0 ? blank + sourceText : sourceText + blank;
            if (!SetScriptVariable(playerActor, varName, result))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetStringBlank);
                return;
            }

            Success = true;
        }

        private void ActionOfFormatStr(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string format = GetLineVariableText(playerActor, questActionInfo.sParam1);
            string resultVar = questActionInfo.sParam2;
            if (string.IsNullOrEmpty(resultVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.FormatStr);
                return;
            }

            string result = format ?? string.Empty;
            string[] args = questActionInfo.Args ?? Array.Empty<string>();
            for (int i = 2; i < args.Length; i++)
            {
                result = result.Replace("%" + (i - 1), GetLineVariableText(playerActor, args[i]) ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            }
            result = result.Replace("%s", playerActor.ChrName, StringComparison.OrdinalIgnoreCase);
            result = result.Replace("%d", normNpc.ChrName, StringComparison.OrdinalIgnoreCase);

            if (!SetScriptVariable(playerActor, resultVar, result))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.FormatStr);
            }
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

        private static bool IsSetStringBlankVariable(string varName)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return false;
            }

            string name = varName.Trim();
            if (name.StartsWith('<') && name.EndsWith('>'))
            {
                name = name[1..^1];
            }
            if (name.StartsWith("$STR(", StringComparison.OrdinalIgnoreCase) && name.EndsWith(')'))
            {
                name = name[5..^1];
            }
            if (name.StartsWith('$'))
            {
                name = name[1..];
            }
            if (name.Length < 2)
            {
                return false;
            }

            char prefix = char.ToUpperInvariant(name[0]);
            if (prefix != 'S' && prefix != 'A')
            {
                return false;
            }

            for (int i = 1; i < name.Length; i++)
            {
                if (!char.IsDigit(name[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private bool TryNormalizePrivateStringVariable(IPlayerActor playerActor, string value, out string varName)
        {
            if (TryNormalizePrivateStringVariableName(value, out varName))
            {
                return true;
            }

            string resolvedValue = ResolveScriptText(playerActor, value);
            return TryNormalizePrivateStringVariableName(resolvedValue, out varName);
        }

        private static bool TryNormalizePrivateStringVariableName(string value, out string varName)
        {
            varName = string.Empty;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string name = value.Trim();
            if (name.StartsWith('<') && name.EndsWith('>'))
            {
                name = name[1..^1].Trim();
            }
            if (name.StartsWith("$STR(", StringComparison.OrdinalIgnoreCase) && name.EndsWith(')'))
            {
                name = name[5..^1].Trim();
            }
            if (name.StartsWith('$'))
            {
                name = name[1..].Trim();
            }
            if (name.StartsWith("S", StringComparison.OrdinalIgnoreCase))
            {
                name = name[1..].Trim();
            }

            if (!int.TryParse(name, out int index) || index < 0 || index > 99)
            {
                return false;
            }

            varName = "S" + index;
            return true;
        }

        private void ActionOfIntToStr(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int value = ResolveScriptInt(playerActor, questActionInfo.sParam1, 0);
            if (string.IsNullOrEmpty(questActionInfo.sParam2) || !SetScriptVariable(playerActor, questActionInfo.sParam2, value.ToString()))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.IntToStr);
            }
        }

        private void ActionOfStrToInt(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string value = GetLineVariableText(playerActor, questActionInfo.sParam1);
            if (string.IsNullOrEmpty(questActionInfo.sParam2) || !SetScriptVariable(playerActor, questActionInfo.sParam2, HUtil32.StrToInt(value, 0).ToString()))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.StrToInt);
            }
        }

        private void ActionOfLoadValue(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questActionInfo.sParam1));
            string section = GetLineVariableText(playerActor, questActionInfo.sParam2);
            string key = GetLineVariableText(playerActor, questActionInfo.sParam3);
            string resultVar = questActionInfo.sParam4;
            if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key) || string.IsNullOrEmpty(resultVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.LoadValue);
                return;
            }

            using SimpleIniFile iniFile = new SimpleIniFile(filePath);
            string value = iniFile.ReadString(section, key, questActionInfo.sParam5);
            if (!SetScriptVariable(playerActor, resultVar, value))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.LoadValue);
            }
        }

        private void ActionOfSaveValue(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questActionInfo.sParam1));
            string section = GetLineVariableText(playerActor, questActionInfo.sParam2);
            string key = GetLineVariableText(playerActor, questActionInfo.sParam3);
            string value = GetLineVariableText(playerActor, questActionInfo.sParam4);
            if (string.IsNullOrEmpty(filePath) || string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SaveValue);
                return;
            }

            using SimpleIniFile iniFile = new SimpleIniFile(filePath);
            iniFile.WriteString(section, key, value ?? string.Empty);
            iniFile.SaveToFile();
        }

        private void ActionOfSaveLog(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string filePath = ResolveEnvirFilePath(normNpc, GetLineVariableText(playerActor, questActionInfo.sParam1));
            string message = GetJoinedArgs(questActionInfo, 1);
            if (string.IsNullOrEmpty(message))
            {
                message = questActionInfo.sParam2;
            }
            message = GetLineVariableText(playerActor, message);
            if (string.IsNullOrEmpty(filePath))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SaveLog);
                return;
            }

            EnsureParentDirectory(filePath);
            File.AppendAllText(filePath, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{playerActor.ChrName}\t{message}{Environment.NewLine}", System.Text.Encoding.GetEncoding("GB2312"));
        }

        private void ActionOfReadValueSql(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfReadSql(normNpc, playerActor, questActionInfo, ref Success, false, ExecutionCode.ReadValueSql);
        }

        private void ActionOfReadStringSql(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfReadSql(normNpc, playerActor, questActionInfo, ref Success, true, ExecutionCode.ReadStringSql);
        }

        private void ActionOfReadSql(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success, bool keepString, ExecutionCode command)
        {
            if (SystemShare.ScriptSqlExecutor == null)
            {
                ScriptActionError(normNpc, playerActor, "SQL执行器未初始化", questActionInfo, command);
                Success = false;
                return;
            }

            if (!TryGetSqlReadArguments(playerActor, questActionInfo, out string targetVar, out string sql))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, command);
                Success = false;
                return;
            }

            if (!SystemShare.ScriptSqlExecutor.TryQueryScalar(sql, out object value))
            {
                ScriptActionError(normNpc, playerActor, "SQL读取失败或无结果", questActionInfo, command);
                Success = false;
                return;
            }

            string result = value?.ToString() ?? string.Empty;
            if (!keepString)
            {
                result = HUtil32.StrToInt(result, 0).ToString();
            }

            if (!SetScriptVariable(playerActor, targetVar, result))
            {
                ScriptActionError(normNpc, playerActor, "SQL结果变量写入失败", questActionInfo, command);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfWriteValueSql(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfExecuteSql(normNpc, playerActor, questActionInfo, ref Success, (ExecutionCode)questActionInfo.nCmdCode);
        }

        private void ActionOfExecuteValueSql(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfExecuteSql(normNpc, playerActor, questActionInfo, ref Success, (ExecutionCode)questActionInfo.nCmdCode);
        }

        private void ActionOfExecuteSql(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success, ExecutionCode command)
        {
            if (SystemShare.ScriptSqlExecutor == null)
            {
                ScriptActionError(normNpc, playerActor, "SQL执行器未初始化", questActionInfo, command);
                Success = false;
                return;
            }

            string sql = ResolveSqlText(playerActor, GetJoinedArgs(questActionInfo, 0));
            if (string.IsNullOrWhiteSpace(sql))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, command);
                Success = false;
                return;
            }

            if (!SystemShare.ScriptSqlExecutor.ExecuteNonQuery(sql, out _))
            {
                ScriptActionError(normNpc, playerActor, "SQL执行失败", questActionInfo, command);
                Success = false;
                return;
            }

            Success = true;
        }

        private bool TryGetSqlReadArguments(IPlayerActor playerActor, QuestActionInfo questActionInfo, out string targetVar, out string sql)
        {
            targetVar = string.Empty;
            sql = string.Empty;
            if (questActionInfo.Args == null || questActionInfo.Args.Length < 2)
            {
                return false;
            }

            int lastIndex = questActionInfo.Args.Length - 1;
            string firstArg = GetActionArg(questActionInfo, 0);
            string lastArg = GetActionArg(questActionInfo, lastIndex);
            if (!IsSqlStatementStart(firstArg) && IsScriptVariableTargetToken(firstArg))
            {
                targetVar = firstArg;
                sql = ResolveSqlText(playerActor, GetJoinedArgs(questActionInfo, 1));
                return !string.IsNullOrWhiteSpace(sql);
            }

            if (IsScriptVariableTargetToken(lastArg))
            {
                targetVar = lastArg;
                sql = ResolveSqlText(playerActor, GetJoinedArgs(questActionInfo, 0, lastIndex));
                return !string.IsNullOrWhiteSpace(sql);
            }

            return false;
        }

        private string ResolveSqlText(IPlayerActor playerActor, string sql)
        {
            string resolved = ResolveScriptText(playerActor, sql);
            if (resolved.Length >= 2
                && ((resolved[0] == '"' && resolved[^1] == '"')
                    || (resolved[0] == '\'' && resolved[^1] == '\'')))
            {
                resolved = resolved[1..^1];
            }
            return resolved;
        }

        private static bool IsScriptVariableTargetToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string token = value.Trim();
            if ((token.StartsWith("<", StringComparison.Ordinal) && token.EndsWith(">", StringComparison.Ordinal))
                || token.StartsWith("$", StringComparison.Ordinal))
            {
                return true;
            }

            if (SystemShare.GetValNameNo(token) >= 0)
            {
                return true;
            }

            return token.Length > 1
                && (char.ToUpperInvariant(token[0]) == 'S' || char.ToUpperInvariant(token[0]) == 'N')
                && char.IsDigit(token[1]);
        }

        private static bool IsSqlStatementStart(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string token = value.Trim().TrimStart('(').ToUpperInvariant();
            return token is "SELECT" or "WITH" or "UPDATE" or "INSERT" or "DELETE" or "REPLACE" or "CALL" or "EXEC" or "EXECUTE" or "SET";
        }

        private void ActionOfMapMover(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            MoveMapPlayersByScript(normNpc, playerActor, questActionInfo, ExecutionCode.MapMover, ref Success);
        }

        private void MoveMapPlayersByScript(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode errorCode, ref bool Success)
        {
            string mapName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            if (string.IsNullOrEmpty(mapName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                Success = false;
                return;
            }

            IList<IPlayerActor> mapPlayers = GetMapPlayers(mapName);
            for (int i = 0; i < mapPlayers.Count; i++)
            {
                MoveActorByScript(mapPlayers[i], questActionInfo.sParam2, questActionInfo.sParam3, questActionInfo.sParam4);
            }

            Success = true;
        }

        private void ActionOfAddRandomMapGate(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int argCount = GetActionArgCount(questActionInfo);
            if (argCount < 7)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddRandomMapGate);
                Success = false;
                return;
            }

            string firstArg = ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, 0));
            bool firstArgIsSourceMap = SystemShare.MapMgr.FindMap(firstArg) != null && TryResolveScriptInt(playerActor, GetActionArg(questActionInfo, 1), out _);
            int offset = argCount >= 8 && !firstArgIsSourceMap ? 1 : 0;
            string gateName = offset == 1 ? firstArg : string.Empty;
            if (argCount - offset < 7)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddRandomMapGate);
                Success = false;
                return;
            }

            string sourceMap = ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, offset));
            string destMap = ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, offset + 3));
            IEnvirnoment sourceEnvir = SystemShare.MapMgr.FindMap(sourceMap);
            IEnvirnoment destEnvir = SystemShare.MapMgr.FindMap(destMap);
            if (sourceEnvir == null || destEnvir == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddRandomMapGate);
                Success = false;
                return;
            }

            if (!ResolveScriptGatePosition(playerActor, sourceEnvir, GetActionArg(questActionInfo, offset + 1), GetActionArg(questActionInfo, offset + 2), out short sourceX, out short sourceY)
                || !ResolveScriptGatePosition(playerActor, destEnvir, GetActionArg(questActionInfo, offset + 4), GetActionArg(questActionInfo, offset + 5), out short destX, out short destY))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddRandomMapGate);
                Success = false;
                return;
            }

            int mutual = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, offset + 6)), 0);
            string gateKey = GetScriptRandomMapGateKey(gateName, sourceEnvir.MapName, sourceX, sourceY);
            lock (ScriptRandomMapGateLock)
            {
                RemoveScriptRandomMapGates(gateKey);
                List<ScriptRandomMapGate> gates = new List<ScriptRandomMapGate>
                {
                    AddScriptRandomMapGate(gateName, sourceEnvir, sourceX, sourceY, destEnvir, destX, destY)
                };
                if (mutual != 0)
                {
                    gates.Add(AddScriptRandomMapGate(gateName, destEnvir, destX, destY, sourceEnvir, sourceX, sourceY));
                }
                ScriptRandomMapGates[gateKey] = gates;
            }

            Success = true;
        }

        private void ActionOfDelRandomMapGate(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int argCount = GetActionArgCount(questActionInfo);
            if (argCount <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DelRandomMapGate);
                Success = false;
                return;
            }

            string firstArg = ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, 0));
            int removedCount;
            lock (ScriptRandomMapGateLock)
            {
                if (argCount >= 3
                    && SystemShare.MapMgr.FindMap(firstArg) != null
                    && TryResolveScriptInt(playerActor, GetActionArg(questActionInfo, 1), out int sourceX)
                    && TryResolveScriptInt(playerActor, GetActionArg(questActionInfo, 2), out int sourceY))
                {
                    removedCount = RemoveScriptRandomMapGates(firstArg, sourceX, sourceY);
                }
                else
                {
                    string mapName = argCount >= 2 ? ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, 1)) : string.Empty;
                    removedCount = RemoveScriptRandomMapGates(firstArg, mapName);
                }
            }

            Success = removedCount > 0;
            if (!Success)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DelRandomMapGate);
            }
        }

        private void ActionOfGetRandomMapGate(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int argCount = GetActionArgCount(questActionInfo);
            if (argCount < 7)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetRandommApGate);
                Success = false;
                return;
            }

            string gateName = ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, 0));
            string sourceMap = ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, 1));
            ScriptRandomMapGate gate;
            lock (ScriptRandomMapGateLock)
            {
                gate = FindScriptRandomMapGate(gateName, sourceMap);
            }

            if (gate == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetRandommApGate);
                Success = false;
                return;
            }

            bool setOk = SetScriptVariable(playerActor, GetActionArg(questActionInfo, 2), gate.SourceX.ToString())
                & SetScriptVariable(playerActor, GetActionArg(questActionInfo, 3), gate.SourceY.ToString())
                & SetScriptVariable(playerActor, GetActionArg(questActionInfo, 4), gate.DestMap)
                & SetScriptVariable(playerActor, GetActionArg(questActionInfo, 5), gate.DestX.ToString())
                & SetScriptVariable(playerActor, GetActionArg(questActionInfo, 6), gate.DestY.ToString());
            Success = setOk;
            if (!Success)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetRandommApGate);
            }
        }

        private void ActionOfAddPath(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int argCount = GetActionArgCount(questActionInfo);
            if (argCount < 4
                || !TryResolveScriptMapRouteId(normNpc, playerActor, questActionInfo, ExecutionCode.AddPath, out int routeId)
                || !TryResolveScriptMapRoutePoint(normNpc, playerActor, questActionInfo, ExecutionCode.AddPath, 1, out IEnvirnoment sourceEnvir, out string sourceMap, out short sourceX, out short sourceY))
            {
                Success = false;
                return;
            }

            lock (ScriptMapRouteLock)
            {
                ScriptMapRoute route = GetOrCreateScriptMapRoute(routeId);
                RemoveScriptMapRouteFromMap(route);
                route.SourceEnvir = sourceEnvir;
                route.SourceMap = sourceMap;
                route.SourceX = sourceX;
                route.SourceY = sourceY;
                route.HasSource = true;
                if (route.HasDest && !ApplyScriptMapRoute(route))
                {
                    Success = false;
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddPath);
                    return;
                }
            }

            Success = true;
        }

        private void ActionOfApplyPath(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int argCount = GetActionArgCount(questActionInfo);
            if (argCount < 4
                || !TryResolveScriptMapRouteId(normNpc, playerActor, questActionInfo, ExecutionCode.ApplyPath, out int routeId)
                || !TryResolveScriptMapRoutePoint(normNpc, playerActor, questActionInfo, ExecutionCode.ApplyPath, 1, out IEnvirnoment destEnvir, out string destMap, out short destX, out short destY))
            {
                Success = false;
                return;
            }

            lock (ScriptMapRouteLock)
            {
                ScriptMapRoute route = GetOrCreateScriptMapRoute(routeId);
                RemoveScriptMapRouteFromMap(route);
                route.DestEnvir = destEnvir;
                route.DestMap = destMap;
                route.DestX = destX;
                route.DestY = destY;
                route.HasDest = true;
                if (route.HasSource && !ApplyScriptMapRoute(route))
                {
                    Success = false;
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ApplyPath);
                    return;
                }
            }

            Success = true;
        }

        private void ActionOfClearPath(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (GetActionArgCount(questActionInfo) < 1
                || !TryResolveScriptMapRouteId(normNpc, playerActor, questActionInfo, ExecutionCode.ClearPath, out int routeId))
            {
                Success = false;
                return;
            }

            lock (ScriptMapRouteLock)
            {
                if (!ScriptMapRoutes.TryGetValue(routeId, out ScriptMapRoute route))
                {
                    Success = false;
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearPath);
                    return;
                }

                RemoveScriptMapRouteFromMap(route);
                ScriptMapRoutes.Remove(routeId);
            }

            Success = true;
        }

        private void ActionOfGetMapRouteInfo(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int argCount = GetActionArgCount(questActionInfo);
            if (argCount < 5
                || !TryResolveScriptMapRouteId(normNpc, playerActor, questActionInfo, ExecutionCode.GetMapRouteInfo, out int routeId))
            {
                Success = false;
                return;
            }

            int viewMode = ResolveScriptInt(playerActor, ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            if (viewMode != 0 && viewMode != 1)
            {
                Success = false;
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetMapRouteInfo);
                return;
            }

            string mapName;
            short x;
            short y;
            lock (ScriptMapRouteLock)
            {
                if (!ScriptMapRoutes.TryGetValue(routeId, out ScriptMapRoute route)
                    || (viewMode == 0 && !route.HasSource)
                    || (viewMode == 1 && !route.HasDest))
                {
                    Success = false;
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetMapRouteInfo);
                    return;
                }

                if (viewMode == 0)
                {
                    mapName = route.SourceMap;
                    x = route.SourceX;
                    y = route.SourceY;
                }
                else
                {
                    mapName = route.DestMap;
                    x = route.DestX;
                    y = route.DestY;
                }
            }

            bool setOk = SetScriptVariable(playerActor, GetActionArg(questActionInfo, 2), x.ToString())
                & SetScriptVariable(playerActor, GetActionArg(questActionInfo, 3), y.ToString())
                & SetScriptVariable(playerActor, GetActionArg(questActionInfo, 4), mapName);
            Success = setOk;
            if (!Success)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetMapRouteInfo);
            }
        }

        private bool TryResolveScriptMapRouteId(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode executionCode, out int routeId)
        {
            routeId = ResolveScriptInt(playerActor, ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            if (routeId < 1 || routeId > 65535)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, executionCode);
                return false;
            }

            return true;
        }

        private bool TryResolveScriptMapRoutePoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode executionCode, int mapArgIndex, out IEnvirnoment envir, out string mapName, out short x, out short y)
        {
            mapName = ResolveScriptGateText(playerActor, GetActionArg(questActionInfo, mapArgIndex));
            x = 0;
            y = 0;
            envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || !ResolveScriptMapRoutePosition(playerActor, envir, GetActionArg(questActionInfo, mapArgIndex + 1), GetActionArg(questActionInfo, mapArgIndex + 2), out x, out y))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, executionCode);
                return false;
            }

            mapName = envir.MapName;
            return true;
        }

        private bool ResolveScriptMapRoutePosition(IPlayerActor playerActor, IEnvirnoment envir, string xArg, string yArg, out short x, out short y)
        {
            x = 0;
            y = 0;
            if (envir == null || !TryResolveScriptInt(playerActor, xArg, out int mapX) || !TryResolveScriptInt(playerActor, yArg, out int mapY))
            {
                return false;
            }

            if (!envir.CellMatch(mapX, mapY))
            {
                return false;
            }

            x = (short)mapX;
            y = (short)mapY;
            return true;
        }

        private static ScriptMapRoute GetOrCreateScriptMapRoute(int routeId)
        {
            if (!ScriptMapRoutes.TryGetValue(routeId, out ScriptMapRoute route))
            {
                route = new ScriptMapRoute
                {
                    RouteId = routeId
                };
                ScriptMapRoutes.Add(routeId, route);
            }

            return route;
        }

        private static void RemoveScriptMapRouteFromMap(ScriptMapRoute route)
        {
            if (route?.SourceEnvir != null && route.HasSource)
            {
                route.SourceEnvir.DeleteFromMap(route.SourceX, route.SourceY, CellType.MapRoute, route.RouteId, null);
            }
        }

        private static bool ApplyScriptMapRoute(ScriptMapRoute route)
        {
            if (route == null || !route.HasSource || !route.HasDest || route.SourceEnvir == null || route.DestEnvir == null)
            {
                return false;
            }

            MapRouteItem mapRoute = new MapRouteItem
            {
                RouteId = route.RouteId,
                Flag = false,
                Envir = route.DestEnvir,
                X = route.DestX,
                Y = route.DestY
            };
            route.SourceEnvir.AddMapRoute(route.SourceX, route.SourceY, mapRoute);
            return true;
        }

        private string ResolveScriptGateText(IPlayerActor playerActor, string value)
        {
            string result = GetLineVariableText(playerActor, value ?? string.Empty);
            GetVarValue(playerActor, result, ref result);
            return result?.Trim() ?? string.Empty;
        }

        private bool TryResolveScriptInt(IPlayerActor playerActor, string value, out int result)
        {
            string text = GetLineVariableText(playerActor, value ?? string.Empty);
            GetVarValue(playerActor, text, ref text);
            if (int.TryParse(text, out result))
            {
                return true;
            }

            result = 0;
            return false;
        }

        private bool ResolveScriptGatePosition(IPlayerActor playerActor, IEnvirnoment envir, string xArg, string yArg, out short x, out short y)
        {
            x = 0;
            y = 0;
            if (envir == null || !TryResolveScriptInt(playerActor, xArg, out int mapX) || !TryResolveScriptInt(playerActor, yArg, out int mapY))
            {
                return false;
            }

            if (mapX >= 0 && mapY >= 0)
            {
                if (!envir.CellMatch(mapX, mapY))
                {
                    return false;
                }

                x = (short)mapX;
                y = (short)mapY;
                return true;
            }

            return TryGetRandomGatePosition(envir, out x, out y);
        }

        private static bool TryGetRandomGatePosition(IEnvirnoment envir, out short x, out short y)
        {
            x = 0;
            y = 0;
            if (envir == null || envir.Width <= 0 || envir.Height <= 0)
            {
                return false;
            }

            for (int i = 0; i < 1000; i++)
            {
                int tryX = SystemShare.RandomNumber.Random(envir.Width);
                int tryY = SystemShare.RandomNumber.Random(envir.Height);
                if (envir.CellMatch(tryX, tryY) && envir.CanWalk(tryX, tryY, true))
                {
                    x = (short)tryX;
                    y = (short)tryY;
                    return true;
                }
            }

            return false;
        }

        private static ScriptRandomMapGate AddScriptRandomMapGate(string gateName, IEnvirnoment sourceEnvir, short sourceX, short sourceY, IEnvirnoment destEnvir, short destX, short destY)
        {
            int routeId = SystemShare.ActorMgr.GetNextIdentity();
            MapRouteItem mapRoute = new MapRouteItem
            {
                RouteId = routeId,
                Flag = false,
                Envir = destEnvir,
                X = destX,
                Y = destY
            };
            sourceEnvir.AddMapRoute(sourceX, sourceY, mapRoute);
            return new ScriptRandomMapGate
            {
                Name = gateName,
                SourceEnvir = sourceEnvir,
                SourceMap = sourceEnvir.MapName,
                SourceX = sourceX,
                SourceY = sourceY,
                DestMap = destEnvir.MapName,
                DestX = destX,
                DestY = destY,
                RouteId = routeId
            };
        }

        private static string GetScriptRandomMapGateKey(string gateName, string sourceMap, short sourceX, short sourceY)
        {
            return string.IsNullOrWhiteSpace(gateName)
                ? string.Concat(sourceMap, "@", sourceX, ",", sourceY)
                : string.Concat(gateName.Trim(), "@", sourceMap);
        }

        private static int RemoveScriptRandomMapGates(string gateKey)
        {
            if (!ScriptRandomMapGates.TryGetValue(gateKey, out List<ScriptRandomMapGate> gates))
            {
                return 0;
            }

            int removed = RemoveScriptRandomMapGates(gates);
            ScriptRandomMapGates.Remove(gateKey);
            return removed;
        }

        private static int RemoveScriptRandomMapGates(string gateName, string sourceMap)
        {
            List<string> removeKeys = new List<string>();
            foreach (KeyValuePair<string, List<ScriptRandomMapGate>> item in ScriptRandomMapGates)
            {
                if (item.Value.Count <= 0)
                {
                    continue;
                }

                bool nameMatch = string.Equals(item.Value[0].Name, gateName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.Key, gateName, StringComparison.OrdinalIgnoreCase);
                bool mapMatch = string.IsNullOrWhiteSpace(sourceMap)
                    || item.Value.Any(x => string.Equals(x.SourceMap, sourceMap, StringComparison.OrdinalIgnoreCase));
                if (nameMatch && mapMatch)
                {
                    removeKeys.Add(item.Key);
                }
            }

            int removed = 0;
            for (int i = 0; i < removeKeys.Count; i++)
            {
                removed += RemoveScriptRandomMapGates(removeKeys[i]);
            }
            return removed;
        }

        private static int RemoveScriptRandomMapGates(string sourceMap, int sourceX, int sourceY)
        {
            List<string> removeKeys = new List<string>();
            foreach (KeyValuePair<string, List<ScriptRandomMapGate>> item in ScriptRandomMapGates)
            {
                if (item.Value.Any(x => string.Equals(x.SourceMap, sourceMap, StringComparison.OrdinalIgnoreCase) && x.SourceX == sourceX && x.SourceY == sourceY))
                {
                    removeKeys.Add(item.Key);
                }
            }

            int removed = 0;
            for (int i = 0; i < removeKeys.Count; i++)
            {
                removed += RemoveScriptRandomMapGates(removeKeys[i]);
            }
            return removed;
        }

        private static int RemoveScriptRandomMapGates(List<ScriptRandomMapGate> gates)
        {
            int removed = 0;
            for (int i = 0; i < gates.Count; i++)
            {
                ScriptRandomMapGate gate = gates[i];
                if (gate.SourceEnvir != null && gate.SourceEnvir.DeleteFromMap(gate.SourceX, gate.SourceY, CellType.MapRoute, gate.RouteId, null) == 1)
                {
                    removed++;
                }
            }
            return removed;
        }

        private static ScriptRandomMapGate FindScriptRandomMapGate(string gateName, string sourceMap)
        {
            foreach (KeyValuePair<string, List<ScriptRandomMapGate>> item in ScriptRandomMapGates)
            {
                for (int i = 0; i < item.Value.Count; i++)
                {
                    ScriptRandomMapGate gate = item.Value[i];
                    if ((string.Equals(gate.Name, gateName, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(item.Key, gateName, StringComparison.OrdinalIgnoreCase))
                        && (string.IsNullOrWhiteSpace(sourceMap)
                            || string.Equals(gate.SourceMap, sourceMap, StringComparison.OrdinalIgnoreCase)))
                    {
                        return gate;
                    }
                }
            }

            return null;
        }

        private void ActionOfGroupMove(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!IsGroupMaster(playerActor))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GroupMove);
                Success = false;
                return;
            }

            string mapName = GetActionArg(questActionInfo, 0);
            int minLevel = GetMoveMinLevel(playerActor, GetActionArg(questActionInfo, 1));
            string label = GetMoveLabel(playerActor, GetActionArg(questActionInfo, 2));
            IList<IPlayerActor> groupPlayers = GetGroupPlayers(playerActor);
            if (groupPlayers.Count == 0)
            {
                MoveActorByScript(normNpc, playerActor, mapName, null, null, minLevel, label);
                return;
            }

            for (int i = 0; i < groupPlayers.Count; i++)
            {
                MoveActorByScript(normNpc, groupPlayers[i], mapName, null, null, minLevel, label);
            }
        }

        private void ActionOfGroupMapMove(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!IsGroupMaster(playerActor))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GroupMoveMap);
                Success = false;
                return;
            }

            string mapName = GetActionArg(questActionInfo, 0);
            string x = GetActionArg(questActionInfo, 1);
            string y = GetActionArg(questActionInfo, 2);
            int minLevel = GetMoveMinLevel(playerActor, GetActionArg(questActionInfo, 3));
            string label = GetMoveLabel(playerActor, GetActionArg(questActionInfo, 4));
            IList<IPlayerActor> groupPlayers = GetGroupPlayers(playerActor);
            if (groupPlayers.Count == 0)
            {
                MoveActorByScript(normNpc, playerActor, mapName, x, y, minLevel, label);
                return;
            }

            for (int i = 0; i < groupPlayers.Count; i++)
            {
                MoveActorByScript(normNpc, groupPlayers[i], mapName, x, y, minLevel, label);
            }
        }

        private void ActionOfGuildMove(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!IsGuildChief(playerActor))
            {
                Success = false;
                return;
            }

            string mapName = GetActionArg(questActionInfo, 0);
            int minLevel = GetMoveMinLevel(playerActor, GetActionArg(questActionInfo, 1));
            IList<IPlayerActor> guildPlayers = GetOnlineGuildPlayers(playerActor);
            for (int i = 0; i < guildPlayers.Count; i++)
            {
                MoveActorByScript(normNpc, guildPlayers[i], mapName, null, null, minLevel, null);
            }
        }

        private void ActionOfGuildMapMove(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!IsGuildChief(playerActor))
            {
                Success = false;
                return;
            }

            string mapName = GetActionArg(questActionInfo, 0);
            string x = GetActionArg(questActionInfo, 1);
            string y = GetActionArg(questActionInfo, 2);
            int minLevel = GetMoveMinLevel(playerActor, GetActionArg(questActionInfo, 3));
            IList<IPlayerActor> guildPlayers = GetOnlineGuildPlayers(playerActor);
            for (int i = 0; i < guildPlayers.Count; i++)
            {
                MoveActorByScript(normNpc, guildPlayers[i], mapName, x, y, minLevel, null);
            }
        }

        private void ActionOfRecallHuman(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string humanName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            if (string.IsNullOrEmpty(humanName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ReCallHuman);
                Success = false;
                return;
            }

            playerActor.RecallHuman(humanName);
            Success = true;
        }

        private void ActionOfRegoto(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string humanName = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0));
            if (string.IsNullOrEmpty(humanName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Regoto);
                Success = false;
                return;
            }

            IPlayerActor targetActor = SystemShare.WorldEngine.GetPlayObject(humanName);
            if (targetActor == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Regoto);
                Success = false;
                return;
            }

            playerActor.SpaceMove(targetActor.Envir.MapName, targetActor.CurrX, targetActor.CurrY, 0);
            Success = true;
        }

        private void ActionOfGoHome(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string homeMap = string.IsNullOrEmpty(playerActor.HomeMap) ? SystemShare.Config.HomeMap : playerActor.HomeMap;
            short homeX = playerActor.HomeX > 0 ? playerActor.HomeX : SystemShare.Config.HomeX;
            short homeY = playerActor.HomeY > 0 ? playerActor.HomeY : SystemShare.Config.HomeY;
            if (string.IsNullOrEmpty(homeMap))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GoHome);
                Success = false;
                return;
            }

            playerActor.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            if (homeX > 0 && homeY > 0)
            {
                playerActor.SpaceMove(homeMap, homeX, homeY, 0);
            }
            else
            {
                playerActor.MapRandomMove(homeMap, 0);
            }
        }

        private void ActionOfLock(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!SystemShare.Config.PasswordLockSystem)
            {
                playerActor.SysMsg(MessageSettings.NoPasswordLockSystemMsg, MsgColor.Red, MsgType.Hint);
                Success = true;
                return;
            }

            if (playerActor.IsPasswordLocked)
            {
                playerActor.SysMsg(MessageSettings.StorageAlreadyLockMsg, MsgColor.Red, MsgType.Hint);
                Success = true;
                return;
            }

            if (string.IsNullOrEmpty(playerActor.StoragePwd))
            {
                playerActor.SysMsg(MessageSettings.StorageNoPasswordMsg, MsgColor.Green, MsgType.Hint);
                Success = true;
                return;
            }

            playerActor.IsPasswordLocked = true;
            playerActor.IsCanGetBackItem = false;
            playerActor.SysMsg(MessageSettings.LockStorageSuccessMsg, MsgColor.Green, MsgType.Hint);
            Success = true;
        }

        private void ActionOfUnlock(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!SystemShare.Config.PasswordLockSystem)
            {
                playerActor.SysMsg(MessageSettings.NoPasswordLockSystemMsg, MsgColor.Red, MsgType.Hint);
                Success = true;
                return;
            }

            if (playerActor.PwdFailCount > SystemShare.Config.PasswordErrorCountLock)
            {
                playerActor.SysMsg(MessageSettings.StoragePasswordLockedMsg, MsgColor.Red, MsgType.Hint);
                playerActor.IsPasswordLocked = true;
                Success = true;
                return;
            }

            if (string.IsNullOrEmpty(playerActor.StoragePwd))
            {
                playerActor.SysMsg(MessageSettings.StorageNoPasswordMsg, MsgColor.Red, MsgType.Hint);
                Success = true;
                return;
            }

            if (!playerActor.IsUnLockPwd)
            {
                playerActor.SendMsg(Messages.RM_PASSWORD, 0, 0, 0, 0);
                playerActor.SysMsg(MessageSettings.PleaseInputUnLockPasswordMsg, MsgColor.Green, MsgType.Hint);
                playerActor.IsUnLockPwd = true;
            }
            else
            {
                playerActor.SysMsg(MessageSettings.StorageAlreadyUnLockMsg, MsgColor.Red, MsgType.Hint);
            }

            Success = true;
        }

        private void ActionOfSendScrollMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (TryResolveMoveMessageArgs(normNpc, playerActor, questActionInfo, ExecutionCode.SendScrollMsg, false,
                    out int sendType, out int fColor, out int bColor, out int y, out int repeatCount, out string moveMessage))
            {
                SendMoveMessage(normNpc, playerActor, sendType, fColor, bColor, y, repeatCount, moveMessage);
                Success = true;
                return;
            }

            string message = GetScriptMessageText(normNpc, playerActor, questActionInfo, 0);
            if (string.IsNullOrEmpty(message))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendScrollMsg);
                Success = false;
                return;
            }

            if (!IsNoticeStyleMessage(message))
            {
                message = $"[{SystemShare.Config.RedMsgFColor},{SystemShare.Config.RedMsgBColor}]{message}";
            }

            SystemShare.WorldEngine.SendBroadCastMsg(message, MsgType.Notice);
            Success = true;
        }

        private void ActionOfSendMoveMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!TryResolveMoveMessageArgs(normNpc, playerActor, questActionInfo, ExecutionCode.SendMoveMsg, true,
                    out int sendType, out int fColor, out int bColor, out int y, out int repeatCount, out string message))
            {
                Success = false;
                return;
            }

            SendMoveMessage(normNpc, playerActor, sendType, fColor, bColor, y, repeatCount, message);
            Success = true;
        }

        private bool TryResolveMoveMessageArgs(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode executionCode, bool reportError,
            out int sendType, out int fColor, out int bColor, out int y, out int repeatCount, out string message)
        {
            sendType = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 0), -1);
            fColor = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 1), -1);
            bColor = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 2), -1);
            y = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 3), -1);
            repeatCount = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 4), -1);
            message = GetLineVariableText(playerActor, GetJoinedArgs(questActionInfo, 5));
            bool valid = (sendType == 0 || sendType == 1)
                && fColor >= 0
                && bColor >= 0
                && y >= 0
                && repeatCount >= 0
                && !string.IsNullOrEmpty(message);

            if (!valid && reportError)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, executionCode);
            }

            return valid;
        }

        private static void SendMoveMessage(INormNpc normNpc, IPlayerActor playerActor, int sendType, int fColor, int bColor, int y, int repeatCount, string message)
        {
            fColor = Math.Clamp(fColor, 0, byte.MaxValue);
            bColor = Math.Clamp(bColor, 0, byte.MaxValue);
            y = Math.Clamp(y, 0, ushort.MaxValue);
            repeatCount = Math.Clamp(repeatCount, 0, ushort.MaxValue);
            if (sendType == 0)
            {
                foreach (IPlayerActor target in SystemShare.WorldEngine.GetPlayObjects())
                {
                    target.SendMsg(normNpc, Messages.RM_MOVEMESSAGE, repeatCount, fColor, bColor, y, message);
                }
            }
            else
            {
                playerActor.SendMsg(normNpc, Messages.RM_MOVEMESSAGE, repeatCount, fColor, bColor, y, message);
            }
        }

        private void ActionOfSysMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            MsgColor msgColor = MsgColor.Red;
            int startIndex = 0;
            if (TryParseScriptMsgColor(playerActor, GetActionArg(questActionInfo, 0), out MsgColor parsedColor)
                && !string.IsNullOrEmpty(GetActionArg(questActionInfo, 1)))
            {
                msgColor = parsedColor;
                startIndex = 1;
            }

            string message = GetScriptMessageText(normNpc, playerActor, questActionInfo, startIndex);
            if (string.IsNullOrEmpty(message))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SysMsg);
                Success = false;
                return;
            }

            MsgType msgType = IsNoticeStyleMessage(message) ? MsgType.Notice : MsgType.Hint;
            playerActor.SysMsg(message, msgColor, msgType);
            Success = true;
        }

        private void ActionOfEventMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int fColor = -1;
            int bColor = -1;
            int startIndex = 0;
            if (TryResolveByteArg(playerActor, GetActionArg(questActionInfo, 0), out int parsedFColor)
                && TryResolveByteArg(playerActor, GetActionArg(questActionInfo, 1), out int parsedBColor)
                && !string.IsNullOrEmpty(GetActionArg(questActionInfo, 2)))
            {
                fColor = parsedFColor;
                bColor = parsedBColor;
                startIndex = 2;
            }

            string message = GetScriptMessageText(normNpc, playerActor, questActionInfo, startIndex);
            if (string.IsNullOrEmpty(message))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.EventMsg);
                Success = false;
                return;
            }

            SendScriptBroadcastMsg(message, MsgType.System, fColor >= 0 ? fColor : null, bColor >= 0 ? bColor : null);
            Success = true;
        }

        private void ActionOfSendColorMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string[] args = questActionInfo.Args ?? Array.Empty<string>();
            if (playerActor == null
                || args.Length < 3
                || !TryResolveByteArg(playerActor, args[0], out int fColor)
                || !TryResolveByteArg(playerActor, args[1], out int bColor))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendColorMsg);
                Success = false;
                return;
            }

            int endExclusive = args.Length;
            string scope = string.Empty;
            if (args.Length >= 4 && TryResolveSendColorMsgScope(playerActor, args[^1], out string parsedScope))
            {
                scope = parsedScope;
                endExclusive--;
            }

            string message = GetScriptMessageText(normNpc, playerActor, questActionInfo, 2, endExclusive);
            if (string.IsNullOrWhiteSpace(message))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendColorMsg);
                Success = false;
                return;
            }

            SendColorMsgByScope(normNpc, playerActor, scope, fColor, bColor, message);
            Success = true;
        }

        private bool TryResolveSendColorMsgScope(IPlayerActor playerActor, string value, out string scope)
        {
            scope = ResolveScriptText(playerActor, value);
            if (string.Equals(scope, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                scope = "SELF";
                return true;
            }
            if (string.Equals(scope, "GROUP", StringComparison.OrdinalIgnoreCase))
            {
                scope = "GROUP";
                return true;
            }
            if (string.Equals(scope, "NATIONAL", StringComparison.OrdinalIgnoreCase))
            {
                scope = "NATIONAL";
                return true;
            }
            if (string.Equals(scope, "MAP", StringComparison.OrdinalIgnoreCase))
            {
                scope = "MAP";
                return true;
            }

            scope = string.Empty;
            return false;
        }

        private void SendColorMsgByScope(INormNpc normNpc, IPlayerActor playerActor, string scope, int fColor, int bColor, string message)
        {
            switch (scope)
            {
                case "SELF":
                    SendColorMsgToPlayer(normNpc, playerActor, playerActor, fColor, bColor, message);
                    break;
                case "GROUP":
                    SendColorMsgToGroup(normNpc, playerActor, fColor, bColor, message);
                    break;
                case "MAP":
                    SendColorMsgToMap(normNpc, playerActor, fColor, bColor, message);
                    break;
                default:
                    SendColorMsgToAll(normNpc, playerActor, fColor, bColor, message);
                    break;
            }
        }

        private void SendColorMsgToAll(INormNpc normNpc, IPlayerActor sourceActor, int fColor, int bColor, string message)
        {
            foreach (IPlayerActor targetActor in SystemShare.WorldEngine.GetPlayObjects())
            {
                SendColorMsgToPlayer(normNpc, sourceActor, targetActor, fColor, bColor, message);
            }
        }

        private void SendColorMsgToGroup(INormNpc normNpc, IPlayerActor sourceActor, int fColor, int bColor, string message)
        {
            if (sourceActor.GroupOwner == 0)
            {
                return;
            }

            IPlayerActor groupOwner = sourceActor.GroupOwner == sourceActor.ActorId
                ? sourceActor
                : SystemShare.ActorMgr.Get(sourceActor.GroupOwner) as IPlayerActor;
            if (groupOwner?.GroupMembers == null)
            {
                return;
            }

            for (int i = 0; i < groupOwner.GroupMembers.Count; i++)
            {
                SendColorMsgToPlayer(normNpc, sourceActor, groupOwner.GroupMembers[i], fColor, bColor, message);
            }
        }

        private void SendColorMsgToMap(INormNpc normNpc, IPlayerActor sourceActor, int fColor, int bColor, string message)
        {
            foreach (IPlayerActor targetActor in SystemShare.WorldEngine.GetPlayObjects())
            {
                if (targetActor == null)
                {
                    continue;
                }

                bool sameMap = sourceActor.Envir != null
                    ? targetActor.Envir == sourceActor.Envir
                    : string.Equals(targetActor.MapName, sourceActor.MapName, StringComparison.OrdinalIgnoreCase);
                if (sameMap)
                {
                    SendColorMsgToPlayer(normNpc, sourceActor, targetActor, fColor, bColor, message);
                }
            }
        }

        private static void SendColorMsgToPlayer(INormNpc normNpc, IPlayerActor sourceActor, IPlayerActor targetActor, int fColor, int bColor, string message)
        {
            if (targetActor == null)
            {
                return;
            }

            IActor sender = normNpc as IActor ?? sourceActor;
            targetActor.SendMsg(sender, Messages.RM_SYSMESSAGE, 0, fColor, bColor, 0, message);
        }

        private void ActionOfWebBrowser(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string url = GetScriptClientUiPayload(playerActor, questActionInfo);
            if (string.IsNullOrWhiteSpace(url))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.WebBrowser);
                Success = false;
                return;
            }

            playerActor.LastScriptWebBrowserUrl = url;
            SendScriptClientUiNotice(playerActor, GetScriptCommandName(questActionInfo, ExecutionCode.WebBrowser), url);
            Success = true;
        }

        private void ActionOfOpenHomePage(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string url = GetScriptClientUiPayload(playerActor, questActionInfo);
            playerActor.LastScriptHomePageUrl = url;
            SendScriptClientUiNotice(playerActor, GetScriptCommandName(questActionInfo, ExecutionCode.OpenHomePage), url);
            Success = true;
        }

        private void ActionOfOpenBook(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string bookName = GetScriptClientUiPayload(playerActor, questActionInfo);
            playerActor.LastScriptBookName = bookName;
            SendScriptClientUiNotice(playerActor, GetScriptCommandName(questActionInfo, ExecutionCode.OpenBook), bookName);
            Success = true;
        }

        private void ActionOfOpenBox(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string boxName = GetScriptClientUiPayload(playerActor, questActionInfo);
            playerActor.LastScriptBoxName = boxName;
            SendScriptClientUiNotice(playerActor, GetScriptCommandName(questActionInfo, ExecutionCode.OpenBox), boxName);
            Success = true;
        }

        private void ActionOfOpenBigDialogBox(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string dialogPayload = GetScriptClientUiPayload(playerActor, questActionInfo);
            playerActor.ScriptBigDialogBoxOpen = true;
            playerActor.ScriptBigDialogBoxName = dialogPayload;
            playerActor.ScriptBigDialogBoxFaceId = ResolveBigDialogBoxFaceId(dialogPayload);
            SendScriptClientUiNotice(playerActor, GetScriptCommandName(questActionInfo, ExecutionCode.OpenbigDialogBox), dialogPayload);
            Success = true;
        }

        private void ActionOfCloseBigDialogBox(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.ScriptBigDialogBoxOpen = false;
            playerActor.ScriptBigDialogBoxName = string.Empty;
            playerActor.ScriptBigDialogBoxFaceId = -1;
            if (normNpc != null)
            {
                playerActor.SendPriorityMsg(normNpc, Messages.RM_MERCHANTDLGCLOSE, 0, normNpc.ActorId, 0, 0, string.Empty, MessagePriority.Lowest);
            }
            else
            {
                playerActor.SendPriorityMsg(Messages.RM_MERCHANTDLGCLOSE, 0, 0, 0, 0, string.Empty, MessagePriority.Lowest);
            }
            SendScriptClientUiNotice(playerActor, GetScriptCommandName(questActionInfo, ExecutionCode.CloseBigDialogBox), string.Empty);
            Success = true;
        }

        private string GetScriptClientUiPayload(IPlayerActor playerActor, QuestActionInfo questActionInfo)
        {
            string payload = !string.IsNullOrWhiteSpace(questActionInfo.RawParamText)
                ? questActionInfo.RawParamText
                : questActionInfo.Args != null && questActionInfo.Args.Length > 0
                    ? GetJoinedArgs(questActionInfo, 0)
                    : questActionInfo.sParam1;
            return ResolveScriptText(playerActor, payload);
        }

        private static string GetScriptCommandName(QuestActionInfo questActionInfo, ExecutionCode fallback)
        {
            return string.IsNullOrEmpty(questActionInfo.CommandName)
                ? fallback.ToString()
                : questActionInfo.CommandName;
        }

        public static int ResolveBigDialogBoxFaceId(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload))
            {
                return -1;
            }

            string faceText = string.Empty;
            HUtil32.GetValidStr3(payload.Trim(), ref faceText, HUtil32.Separator);
            return int.TryParse(faceText, out int faceId) ? faceId : -1;
        }

        internal static bool TrySendBigDialogMessage(IActor baseObject, IPlayerActor playerActor, string message, bool highPriority = false)
        {
            if (playerActor == null || !playerActor.ScriptBigDialogBoxOpen || string.IsNullOrEmpty(message))
            {
                return false;
            }

            IActor sendActor = baseObject ?? playerActor;
            MessagePriority priority = highPriority ? MessagePriority.High : MessagePriority.Normal;
            playerActor.SendPriorityMsg(sendActor, Messages.RM_DLGMSG, 0, playerActor.ScriptBigDialogBoxFaceId, 0, 0, message, priority);
            return true;
        }

        private static void SendScriptClientUiNotice(IPlayerActor playerActor, string commandName, string payload)
        {
            if (playerActor == null || !SystemShare.Config.ShowScriptActionMsg)
            {
                return;
            }

            string message = string.IsNullOrEmpty(payload)
                ? $"脚本客户端命令[{commandName}]已记录。"
                : $"脚本客户端命令[{commandName}]已记录: {payload}";
            playerActor.SysMsg(message, MsgColor.Green, MsgType.Hint);
        }

        private void ActionOfSoundMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string soundArg = GetActionArg(questActionInfo, 0);
            string message = GetScriptMessageText(normNpc, playerActor, questActionInfo, 1);
            if (!string.IsNullOrEmpty(message))
            {
                playerActor.SysMsg(message, MsgColor.Red, MsgType.Hint);
            }

            string command = string.IsNullOrEmpty(questActionInfo.CommandName)
                ? ExecutionCode.SoundMsg.ToString()
                : questActionInfo.CommandName;
            LogService.Debug($"GOM兼容命令[{command}]音效参数[{soundArg}]当前无客户端音效协议，已降级为文本消息/安全忽略。");
            Success = true;
        }

        private void ActionOfSpeak(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string message = GetScriptMessageText(normNpc, playerActor, questActionInfo, 0);
            if (string.IsNullOrEmpty(message))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Speak);
                Success = false;
                return;
            }

            if (TrySendBigDialogMessage(normNpc, playerActor, message))
            {
                Success = true;
                return;
            }

            normNpc.SendSayMsg(message);
            Success = true;
        }

        private void ActionOfCaptureSaying(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor == null)
            {
                Success = false;
                return;
            }

            playerActor.FilterSendMsg = true;
            Success = true;
        }

        private void ActionOfSetOnTimer(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int index = questActionInfo.nParam1;
            int seconds = questActionInfo.nParam2;
            if (index < 0 || index >= playerActor.AutoTimerStatus.Length || seconds <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetOnTimer);
                return;
            }

            playerActor.AutoTimerStatus[index] = seconds * 1000;
            playerActor.AutoTimerTick[index] = HUtil32.GetTickCount();
        }

        private void ActionOfKillScTimer(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int index = questActionInfo.nParam1;
            if (index < 0 || index >= playerActor.AutoTimerStatus.Length)
            {
                return;
            }

            playerActor.AutoTimerStatus[index] = 0;
            playerActor.AutoTimerTick[index] = 0;
        }

        private void ActionOfChangeAttackMode(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int mode = questActionInfo.nParam1;
            if (mode < (int)AttackMode.HAM_ALL || mode > (int)AttackMode.HAM_PKATTACK)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeAttatckMode);
                return;
            }

            playerActor.AttatckMode = (AttackMode)mode;
        }

        private void ActionOfSetOfflinePlay(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mode = questActionInfo.sParam1;
            if (string.IsNullOrWhiteSpace(mode))
            {
                mode = "ON";
            }

            if (string.Equals(mode, "ON", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "TRUE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "1", StringComparison.OrdinalIgnoreCase))
            {
                playerActor.OffLineFlag = true;
                return;
            }

            if (string.Equals(mode, "OFF", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "FALSE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "0", StringComparison.OrdinalIgnoreCase))
            {
                playerActor.OffLineFlag = false;
                playerActor.KickOffLineTick = 0;
                return;
            }

            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetOffLinePlay);
        }

        private void ActionOfCanUseItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (string.IsNullOrWhiteSpace(questActionInfo.sParam1))
            {
                playerActor.BoCanUseItem = true;
                return;
            }

            if (TryResolveScriptBool(playerActor, questActionInfo.sParam1, out bool canUseItem))
            {
                playerActor.BoCanUseItem = canUseItem;
                return;
            }

            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CanUseItem);
        }

        private void ActionOfSetShowItemMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (string.IsNullOrWhiteSpace(questActionInfo.sParam1))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetShowItemMsg);
                Success = false;
                return;
            }

            if (TryResolveScriptBool(playerActor, questActionInfo.sParam1, out bool showItemMsg))
            {
                SystemShare.Config.ShowScriptItemMsg = showItemMsg;
                Success = true;
                return;
            }

            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetShowItemMsg);
            Success = false;
        }

        private void ActionOfOpenUserMarket(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string marketTypeArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int marketType = string.IsNullOrWhiteSpace(marketTypeArg) ? 0 : ResolveScriptInt(playerActor, marketTypeArg, -1);
            string label = marketType switch
            {
                0 => "market_0",
                1 => "market_1",
                _ => string.Empty
            };

            if (string.IsNullOrEmpty(label) || SystemShare.Mediator == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.OpenUserMarket);
                Success = false;
                return;
            }

            _ = SystemShare.Mediator.Publish(new UserSelectMessageEvent
            {
                Actor = playerActor,
                NormNpc = normNpc,
                Lable = label
            });
            Success = true;
        }

        private void ActionOfCheckSoldItemsUserMarket(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (SystemShare.Mediator == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CheckSoldItemsUserMarket);
                Success = false;
                return;
            }

            _ = SystemShare.Mediator.Publish(new UserSelectMessageEvent
            {
                Actor = playerActor,
                NormNpc = normNpc,
                Lable = "market_inquiry"
            });
            Success = true;
        }

        private void ActionOfSetTypeUserMarket(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string typeArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            short itemType;
            if (!TryResolveUserMarketItemType(playerActor, typeArg, out itemType))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SettypeUserMarket);
                Success = false;
                return;
            }

            MarketUser marketUser = playerActor.MarketUser ?? new MarketUser();
            marketUser.MaxPage = 0;
            marketUser.CurrPage = 0;
            marketUser.Loadedpage = 0;
            marketUser.SelectedIndex = -1;
            marketUser.ItemType = itemType;
            playerActor.MarketUser = marketUser;
            Success = true;
        }

        private void ActionOfSetShopItemPriceRate(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int priceRate = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            if (priceRate < 1 || priceRate > 100)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetShopItemPriceRate);
                Success = false;
                return;
            }

            playerActor.ShopItemPriceRate = priceRate;
            Success = true;
        }

        private bool TryResolveUserMarketItemType(IPlayerActor playerActor, string value, out short itemType)
        {
            itemType = -1;
            if (string.IsNullOrWhiteSpace(value))
            {
                itemType = 0;
                return true;
            }

            int numericType = ResolveScriptInt(playerActor, value, int.MinValue);
            if (numericType != int.MinValue)
            {
                itemType = (short)numericType;
                return IsSupportedUserMarketItemType(itemType);
            }

            itemType = value.Trim().ToUpperInvariant() switch
            {
                "ALL" => 0,
                "WEAPON" => 1,
                "NECKLACE" => 2,
                "RING" => 3,
                "BRACELET" or "ARMRING" => 4,
                "CHARM" or "STONE" => 5,
                "HELMET" => 6,
                "BELT" => 7,
                "SHOES" or "BOOTS" => 8,
                "ARMOR" or "DRESS" => 9,
                "DRINK" => 10,
                "JEWEL" => 11,
                "BOOK" => 12,
                "MINERAL" => 13,
                "QUEST" => 14,
                "ETC" or "OTHER" => 15,
                "ITEMNAME" => 16,
                "SET" => 100,
                "MINE" => 200,
                _ => (short)-1
            };
            return IsSupportedUserMarketItemType(itemType);
        }

        private void ActionOfShowEffect(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int effectType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), -1);
            if (effectType is < 79 or > 86 || playerActor?.Envir == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ShowEffect);
                Success = false;
                return;
            }

            int duration = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), 4000);
            if (duration <= 0)
            {
                duration = 4000;
            }
            else if (duration < 1000)
            {
                duration *= 1000;
            }

            duration = Math.Clamp(duration, 100, 10 * 60 * 1000);
            MapEvent showEvent = new MapEvent(playerActor.Envir, playerActor.CurrX, playerActor.CurrY, (byte)effectType, duration, true);
            SystemShare.EventMgr.AddEvent(showEvent);
        }

        private static bool IsSupportedUserMarketItemType(short itemType)
        {
            return itemType is >= 0 and <= 16 or 100 or 200 or 300;
        }

        private void ActionOfNoOp(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string command = string.IsNullOrEmpty(questActionInfo.CommandName)
                ? ((ExecutionCode)questActionInfo.nCmdCode).ToString()
                : questActionInfo.CommandName;
            LogService.Debug($"GOM兼容命令[{command}]当前无服务端实现，已安全忽略。");
        }

        private void ActionOfPrefixedTargetNoOp(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            LogService.Debug($"GOM兼容前缀目标命令[{questActionInfo.RawLine}]未找到可用服务端目标，已安全忽略。");
            Success = true;
        }

        private static string ResolveEnvirFilePath(INormNpc normNpc, string fileName, bool preferNpcPath = false)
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
            string[] candidates = preferNpcPath
                ? [npcPath, rootPath, fileName]
                : [rootPath, npcPath, fileName];

            for (int i = 0; i < candidates.Length; i++)
            {
                string candidate = candidates[i];
                if (!string.IsNullOrEmpty(candidate) && File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return string.IsNullOrEmpty(candidates[0]) ? rootPath : candidates[0];
        }

        private static string NormalizeScriptFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return string.Empty;
            }

            string normalized = fileName.Trim();
            if (normalized.Length >= 2 && char.IsLetter(normalized[0]) && normalized[1] == ':')
            {
                return normalized;
            }

            while (normalized.Length > 0 && (normalized[0] == '\\' || normalized[0] == '/'))
            {
                normalized = normalized[1..];
            }
            return normalized;
        }

        private static void EnsureParentDirectory(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        private void ActionOfGetMarry(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman != null && poseHuman.Race == ActorRace.Play && (poseHuman).Gender != playerActor.Gender)
            {
                playerActor.DearName = poseHuman.ChrName;
                playerActor.RefShowName();
                poseHuman.RefShowName();
            }
            else
            {
                normNpc.GotoLable(playerActor, "@MarryError", false);
            }
        }

        private void ActionOfGetMaster(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman != null && poseHuman.Race == ActorRace.Play && (poseHuman).Gender != playerActor.Gender)
            {
                playerActor.MasterName = poseHuman.ChrName;
                playerActor.RefShowName();
                poseHuman.RefShowName();
            }
            else
            {
                normNpc.GotoLable(playerActor, "@MasterError", false);
            }
        }

        private void ActionOfLineMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sMsg = GetScriptSendMessage(playerActor, questActionInfo, out int? fColor, out int? bColor);
            sMsg = sMsg.Replace("%s", playerActor.ChrName);
            sMsg = sMsg.Replace("%d", normNpc.ChrName);
            switch (questActionInfo.nParam1)
            {
                case 0:
                    SendScriptBroadcastMsg(sMsg, MsgType.System, fColor, bColor);
                    break;
                case 1:
                    SendScriptBroadcastMsg("(*) " + sMsg, MsgType.System, fColor, bColor);
                    break;
                case 2:
                    SendScriptBroadcastMsg('[' + normNpc.ChrName + ']' + sMsg, MsgType.System, fColor, bColor);
                    break;
                case 3:
                    SendScriptBroadcastMsg('[' + playerActor.ChrName + ']' + sMsg, MsgType.System, fColor, bColor);
                    break;
                case 4:
                    if (!TrySendBigDialogMessage(normNpc, playerActor, sMsg))
                    {
                        normNpc.SendSayMsg(sMsg);
                    }
                    break;
                case 5:
                    SendScriptPlayerMsg(playerActor, sMsg, MsgColor.Red, fColor, bColor);
                    break;
                case 6:
                    SendScriptPlayerMsg(playerActor, sMsg, MsgColor.Green, fColor, bColor);
                    break;
                case 7:
                    SendScriptPlayerMsg(playerActor, sMsg, MsgColor.Blue, fColor, bColor);
                    break;
                case 8:
                    playerActor.SendGroupText(sMsg);
                    break;
                case 9:
                    if (playerActor.MyGuild != null)
                    {
                        playerActor.MyGuild.SendGuildMsg(sMsg);
                        //WorldServer.SendServerGroupMsg(Messages.SS_208, M2Share.ServerIndex, playerActor.MyGuild.GuildName + "/" + playerActor.ChrName + "/" + sMsg);
                    }
                    break;
                default:
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendMsg);
                    break;
            }
        }

        private string GetScriptSendMessage(IPlayerActor playerActor, QuestActionInfo questActionInfo, out int? fColor, out int? bColor)
        {
            fColor = null;
            bColor = null;
            string[] args = questActionInfo.Args;
            if (args == null || args.Length <= 1)
            {
                return GetLineVariableText(playerActor, questActionInfo.sParam2);
            }

            int startIndex = 1;
            int endIndex = args.Length - 1;
            if (args.Length >= 4 && TryResolveByteArg(playerActor, args[1], out int firstColor) && TryResolveByteArg(playerActor, args[2], out int firstBackColor))
            {
                fColor = firstColor;
                bColor = firstBackColor;
                startIndex = 3;
            }
            else if (args.Length >= 4 && TryResolveByteArg(playerActor, args[^2], out int lastColor) && TryResolveByteArg(playerActor, args[^1], out int lastBackColor))
            {
                fColor = lastColor;
                bColor = lastBackColor;
                endIndex = args.Length - 3;
            }

            if (startIndex > endIndex)
            {
                return string.Empty;
            }

            return GetLineVariableText(playerActor, string.Join(' ', args[startIndex..(endIndex + 1)]));
        }

        private bool TryResolveByteArg(IPlayerActor playerActor, string value, out int result)
        {
            result = ResolveScriptInt(playerActor, value, int.MinValue);
            return result >= byte.MinValue && result <= byte.MaxValue;
        }

        private string GetScriptMessageText(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, int startIndex)
        {
            string message = GetJoinedArgs(questActionInfo, startIndex);
            return ResolveScriptMessageText(normNpc, playerActor, message);
        }

        private string GetScriptMessageText(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, int startIndex, int endExclusive)
        {
            string message = GetJoinedArgs(questActionInfo, startIndex, endExclusive);
            return ResolveScriptMessageText(normNpc, playerActor, message);
        }

        private string ResolveScriptMessageText(INormNpc normNpc, IPlayerActor playerActor, string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return string.Empty;
            }

            message = GetLineVariableText(playerActor, message);
            message = message.Replace("%s", GetPercentNameValue(playerActor));
            message = message.Replace("%d", normNpc?.ChrName ?? string.Empty);
            message = message.Replace("%m", GetPercentMapValue(playerActor));
            message = message.Replace("%x", GetPercentXValue(playerActor));
            message = message.Replace("%y", GetPercentYValue(playerActor));
            return message;
        }

        private static bool HasScatterItemContext(IPlayerActor playerActor)
        {
            return playerActor != null
                && (!string.IsNullOrEmpty(playerActor.ScatterItemName)
                    || !string.IsNullOrEmpty(playerActor.ScatterItemMapName)
                    || !string.IsNullOrEmpty(playerActor.ScatterItemMapDesc));
        }

        private static string GetPercentNameValue(IPlayerActor playerActor)
        {
            return HasScatterItemContext(playerActor) ? playerActor.ScatterItemName ?? string.Empty : playerActor?.ChrName ?? string.Empty;
        }

        private static string GetPercentMapValue(IPlayerActor playerActor)
        {
            if (!HasScatterItemContext(playerActor))
            {
                return playerActor?.MapName ?? string.Empty;
            }

            return !string.IsNullOrEmpty(playerActor.ScatterItemMapDesc) ? playerActor.ScatterItemMapDesc : playerActor.ScatterItemMapName ?? string.Empty;
        }

        private static string GetPercentXValue(IPlayerActor playerActor)
        {
            return HasScatterItemContext(playerActor) ? playerActor.ScatterItemX.ToString() : playerActor?.CurrX.ToString() ?? string.Empty;
        }

        private static string GetPercentYValue(IPlayerActor playerActor)
        {
            return HasScatterItemContext(playerActor) ? playerActor.ScatterItemY.ToString() : playerActor?.CurrY.ToString() ?? string.Empty;
        }

        private bool TryParseScriptMsgColor(IPlayerActor playerActor, string value, out MsgColor msgColor)
        {
            msgColor = MsgColor.Red;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string resolvedValue = GetLineVariableText(playerActor, value);
            int color = ResolveScriptInt(playerActor, resolvedValue, int.MinValue);
            if (color >= (int)MsgColor.Red && color <= (int)MsgColor.White)
            {
                msgColor = (MsgColor)color;
                return true;
            }

            if (Enum.TryParse(value, true, out MsgColor parsedColor))
            {
                msgColor = parsedColor;
                return true;
            }

            return false;
        }

        private static bool IsNoticeStyleMessage(string message)
        {
            return !string.IsNullOrEmpty(message) && (message[0] == '[' || message[0] == '<' || message[0] == '{');
        }

        private void SendScriptBroadcastMsg(string message, MsgType msgType, int? fColor, int? bColor)
        {
            if (fColor.HasValue && bColor.HasValue)
            {
                SystemShare.WorldEngine.SendBroadCastMsg($"<{fColor.Value},{bColor.Value}>{message}", MsgType.Notice);
                return;
            }

            SystemShare.WorldEngine.SendBroadCastMsg(message, msgType);
        }

        private void SendScriptPlayerMsg(IPlayerActor playerActor, string message, MsgColor msgColor, int? fColor, int? bColor)
        {
            if (fColor.HasValue && bColor.HasValue)
            {
                playerActor.SendMsg(Messages.RM_SYSMESSAGE, 0, fColor.Value, bColor.Value, 0, message);
                return;
            }

            playerActor.SysMsg(message, msgColor, MsgType.Say);
        }

        private void ActionOfMapTing(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            MoveMapPlayersByScript(normNpc, playerActor, questActionInfo, ExecutionCode.Mapting, ref Success);
        }

        private void ActionOfMarry(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sSayMsg;
            if (!string.IsNullOrEmpty(playerActor.DearName))
            {
                return;
            }
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman == null)
            {
                normNpc.GotoLable(playerActor, "@MarryCheckDir", false);
                return;
            }
            if (string.IsNullOrEmpty(questActionInfo.sParam1))
            {
                if (poseHuman.Race != ActorRace.Play)
                {
                    normNpc.GotoLable(playerActor, "@HumanTypeErr", false);
                    return;
                }
                if (poseHuman.GetPoseCreate() == playerActor)
                {
                    if (playerActor.Gender != poseHuman.Gender)
                    {
                        normNpc.GotoLable(playerActor, "@StartMarry", false);
                        normNpc.GotoLable(poseHuman, "@StartMarry", false);
                        if (playerActor.Gender == PlayerGender.Man && poseHuman.Gender == PlayerGender.WoMan)
                        {
                            sSayMsg = string.Format(MessageSettings.StartMarryManMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                            sSayMsg = string.Format(MessageSettings.StartMarryManAskQuestionMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                        }
                        else if (playerActor.Gender == PlayerGender.WoMan && poseHuman.Gender == PlayerGender.Man)
                        {
                            sSayMsg = string.Format(MessageSettings.StartMarryWoManMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                            sSayMsg = string.Format(MessageSettings.StartMarryWoManAskQuestionMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                        }
                        playerActor.IsStartMarry = true;
                        poseHuman.IsStartMarry = true;
                    }
                    else
                    {
                        normNpc.GotoLable(poseHuman, "@MarrySexErr", false);
                        normNpc.GotoLable(playerActor, "@MarrySexErr", false);
                    }
                }
                else
                {
                    normNpc.GotoLable(playerActor, "@MarryDirErr", false);
                    normNpc.GotoLable(poseHuman, "@MarryCheckDir", false);
                }
                return;
            }
            // sREQUESTMARRY
            if (string.Compare(questActionInfo.sParam1, "REQUESTMARRY", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (playerActor.IsStartMarry && poseHuman.IsStartMarry)
                {
                    if (playerActor.Gender == PlayerGender.Man && poseHuman.Gender == PlayerGender.WoMan)
                    {
                        sSayMsg = MessageSettings.MarryManAnswerQuestionMsg.Replace("%n", normNpc.ChrName);
                        sSayMsg = sSayMsg.Replace("%s", playerActor.ChrName);
                        sSayMsg = sSayMsg.Replace("%d", poseHuman.ChrName);
                        SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                        sSayMsg = MessageSettings.MarryManAskQuestionMsg.Replace("%n", normNpc.ChrName);
                        sSayMsg = sSayMsg.Replace("%s", playerActor.ChrName);
                        sSayMsg = sSayMsg.Replace("%d", poseHuman.ChrName);
                        SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                        normNpc.GotoLable(playerActor, "@WateMarry", false);
                        normNpc.GotoLable(poseHuman, "@RevMarry", false);
                    }
                }
                return;
            }
            // sRESPONSEMARRY
            if (string.Compare(questActionInfo.sParam1, "RESPONSEMARRY", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (playerActor.Gender == PlayerGender.WoMan && poseHuman.Gender == PlayerGender.Man)
                {
                    if (string.Compare(questActionInfo.sParam2, "OK", StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        if (playerActor.IsStartMarry && poseHuman.IsStartMarry)
                        {
                            sSayMsg = string.Format(MessageSettings.MarryWoManAnswerQuestionMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                            sSayMsg = string.Format(MessageSettings.MarryWoManGetMarryMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                            normNpc.GotoLable(playerActor, "@EndMarry", false);
                            normNpc.GotoLable(poseHuman, "@EndMarry", false);
                            playerActor.IsStartMarry = false;
                            poseHuman.IsStartMarry = false;
                            playerActor.DearName = poseHuman.ChrName;
                            playerActor.DearHuman = poseHuman;
                            poseHuman.DearName = playerActor.ChrName;
                            poseHuman.DearHuman = playerActor;
                            playerActor.RefShowName();
                            poseHuman.RefShowName();
                        }
                    }
                    else
                    {
                        if (playerActor.IsStartMarry && poseHuman.IsStartMarry)
                        {
                            normNpc.GotoLable(playerActor, "@EndMarryFail", false);
                            normNpc.GotoLable(poseHuman, "@EndMarryFail", false);
                            playerActor.IsStartMarry = false;
                            poseHuman.IsStartMarry = false;
                            sSayMsg = string.Format(MessageSettings.MarryWoManDenyMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                            sSayMsg = string.Format(MessageSettings.MarryWoManCancelMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sSayMsg, MsgType.Say);
                        }
                    }
                }
            }
        }

        private void ActionOfMaster(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!string.IsNullOrEmpty(playerActor.MasterName))
            {
                return;
            }
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman == null)
            {
                normNpc.GotoLable(playerActor, "@MasterCheckDir", false);
                return;
            }
            if ((string.IsNullOrEmpty(questActionInfo.sParam1)))
            {
                if (poseHuman.Race != ActorRace.Play)
                {
                    normNpc.GotoLable(playerActor, "@HumanTypeErr", false);
                    return;
                }
                if (poseHuman.GetPoseCreate() == playerActor)
                {
                    normNpc.GotoLable(playerActor, "@StartGetMaster", false);
                    normNpc.GotoLable(poseHuman, "@StartMaster", false);
                    playerActor.IsStartMaster = true;
                    poseHuman.IsStartMaster = true;
                }
                else
                {
                    normNpc.GotoLable(playerActor, "@MasterDirErr", false);
                    normNpc.GotoLable(poseHuman, "@MasterCheckDir", false);
                }
                return;
            }
            if (string.Compare(questActionInfo.sParam1, "REQUESTMASTER", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (playerActor.IsStartMaster && poseHuman.IsStartMaster)
                {
                    playerActor.PoseBaseObject = poseHuman.ActorId;
                    poseHuman.PoseBaseObject = playerActor.ActorId;
                    normNpc.GotoLable(playerActor, "@WateMaster", false);
                    normNpc.GotoLable(poseHuman, "@RevMaster", false);
                }
                return;
            }
            if (string.Compare(questActionInfo.sParam1, "RESPONSEMASTER", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (string.Compare(questActionInfo.sParam2, "OK", StringComparison.OrdinalIgnoreCase) == 0)
                {
                    if (playerActor.PoseBaseObject == poseHuman.ActorId && poseHuman.PoseBaseObject == playerActor.ActorId)
                    {
                        if (playerActor.IsStartMaster && poseHuman.IsStartMaster)
                        {
                            normNpc.GotoLable(playerActor, "@EndMaster", false);
                            normNpc.GotoLable(poseHuman, "@EndMaster", false);
                            playerActor.IsStartMaster = false;
                            poseHuman.IsStartMaster = false;
                            if (string.IsNullOrEmpty(playerActor.MasterName))
                            {
                                playerActor.MasterName = poseHuman.ChrName;
                                playerActor.IsMaster = true;
                            }
                            playerActor.MasterList.Add(poseHuman);
                            poseHuman.MasterName = playerActor.ChrName;
                            poseHuman.IsMaster = false;
                            playerActor.RefShowName();
                            poseHuman.RefShowName();
                        }
                    }
                }
                else
                {
                    if (playerActor.IsStartMaster && poseHuman.IsStartMaster)
                    {
                        normNpc.GotoLable(playerActor, "@EndMasterFail", false);
                        normNpc.GotoLable(poseHuman, "@EndMasterFail", false);
                        playerActor.IsStartMaster = false;
                        poseHuman.IsStartMaster = false;
                    }
                }
            }
        }

        private void ActionOfMessageBox(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string message = BuildMessageBoxText(playerActor, questActionInfo, out List<string> labels);
            if (labels.Count > 0)
            {
                RegisterMessageBoxLabels(playerActor, labels);
            }

            int recog = labels.Count > 0 ? normNpc.ActorId : playerActor.ActorId;
            playerActor.SendMsg(normNpc, Messages.RM_MENU_OK, 0, recog, 0, 0, message);
        }

        private string BuildMessageBoxText(IPlayerActor playerActor, QuestActionInfo questActionInfo, out List<string> labels)
        {
            labels = new List<string>();
            string[] args = questActionInfo.Args ?? Array.Empty<string>();
            if (args.Length <= 0)
            {
                return GetLineVariableText(playerActor, questActionInfo.sParam1);
            }

            int textArgEnd = args.Length;
            for (int i = args.Length - 1; i >= 0 && labels.Count < 2; i--)
            {
                string label = GetLineVariableText(playerActor, args[i]).Trim();
                if (!IsMessageBoxLabel(label))
                {
                    break;
                }

                labels.Insert(0, label);
                textArgEnd = i;
            }

            string message = GetLineVariableText(playerActor, GetJoinedArgs(questActionInfo, 0, textArgEnd));
            if (string.IsNullOrEmpty(message) && textArgEnd == args.Length)
            {
                message = GetLineVariableText(playerActor, questActionInfo.sParam1);
            }

            if (labels.Count <= 0)
            {
                return message;
            }

            System.Text.StringBuilder stringBuilder = new System.Text.StringBuilder(message);
            for (int i = 0; i < labels.Count; i++)
            {
                if (stringBuilder.Length > 0)
                {
                    stringBuilder.Append(' ');
                }
                stringBuilder.Append(labels[i]);
            }
            return stringBuilder.ToString();
        }

        private static bool IsMessageBoxLabel(string label)
        {
            return !string.IsNullOrWhiteSpace(label) && label[0] == '@' && label.Length > 1;
        }

        private static void RegisterMessageBoxLabels(IPlayerActor playerActor, List<string> labels)
        {
            if (playerActor == null || labels == null || labels.Count <= 0)
            {
                return;
            }

            playerActor.CanJmpScriptLableMap.Clear();
            for (int i = 0; i < labels.Count; i++)
            {
                string label = labels[i];
                if (!playerActor.CanJmpScriptLableMap.ContainsKey(label))
                {
                    playerActor.CanJmpScriptLableMap.Add(label, label);
                }
            }
        }

        private void ActionOfMission(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            short nX = HUtil32.StrToInt16(GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            short nY = HUtil32.StrToInt16(GetLineVariableText(playerActor, questActionInfo.sParam3), -1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (!string.IsNullOrEmpty(mapName) && envir != null && nX > 0 && nY > 0 && nX < envir.Width && nY < envir.Height)
            {
                SystemShare.BoMission = true;
                SystemShare.MissionMap = mapName;
                SystemShare.MissionX = nX;
                SystemShare.MissionY = nY;
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Mission);
                Success = false;
            }
        }

        private void ActionOfClearMission(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!string.IsNullOrEmpty(SystemShare.MissionMap))
            {
                IEnvirnoment envir = SystemShare.MapMgr.FindMap(SystemShare.MissionMap);
                if (envir != null)
                {
                    IList<IActor> monList = new List<IActor>();
                    int monsterCount = SystemShare.WorldEngine.GetMapMonster(envir, monList);
                    for (int i = 0; i < monsterCount; i++)
                    {
                        IActor mon = monList[i];
                        if (mon == null || !mon.Mission)
                        {
                            continue;
                        }

                        mon.Mission = false;
                        mon.MissionX = 0;
                        mon.MissionY = 0;
                    }
                }
            }

            SystemShare.BoMission = false;
            SystemShare.MissionMap = string.Empty;
            SystemShare.MissionX = 0;
            SystemShare.MissionY = 0;
            Success = true;
        }

        // MOBFIREBURN MAP X Y TYPE TIME POINT
        private void ActionOfMobFireBurn(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            short nX = (short)ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            short nY = (short)ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            int type = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), -1);
            int seconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), -1);
            int damage = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5)), 1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || !envir.CellMatch(nX, nY) || type < 0 || type > byte.MaxValue || seconds <= 0 || damage < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.MobFireburn);
                Success = false;
                return;
            }

            IEnvirnoment oldEnvir = playerActor.Envir;
            try
            {
                playerActor.Envir = envir;
                FireBurnEvent fireBurnEvent = new FireBurnEvent(playerActor, nX, nY, (byte)type, seconds * 1000, damage);
                SystemShare.EventMgr.AddEvent(fireBurnEvent);
                Success = true;
            }
            finally
            {
                playerActor.Envir = oldEnvir;
            }
        }

        // SPELL/MAPSPELL MAP X Y RANGE MAGIC POWER
        private void ActionOfMapSpell(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), -1);
            int magicType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), -1);
            int power = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5)), -1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            ExecutionCode errorCode = (ExecutionCode)questActionInfo.nCmdCode == ExecutionCode.MapSpell ? ExecutionCode.MapSpell : ExecutionCode.Spell;
            if (!ValidateScriptMapMagicArgs(envir, x, y, range, magicType, power))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                Success = false;
                return;
            }

            IActor owner = normNpc != null ? normNpc : playerActor;
            IList<IActor> targets = new List<IActor>();
            envir.GetRangeBaseObject(x, y, range, true, targets);
            BroadcastScriptMapMagicEffect(owner, envir, (short)x, (short)y, magicType, 0, targets);
            for (int i = 0; i < targets.Count; i++)
            {
                IActor target = targets[i];
                if (target == null || target.Death || target.Ghost || owner == null || !owner.IsProperTarget(target))
                {
                    continue;
                }

                target.SendMsg(owner, Messages.RM_MAGSTRUCK_MINE, 0, power, 0, 0, "", magicType);
            }
            Success = true;
        }

        // ADDMAPMAGICEVENT MAP X Y RANGE MAGIC POWER LIMITMODE LIMITVALUE
        private void ActionOfAddMapMagicEvent(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), -1);
            int magicType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), -1);
            int power = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5)), -1);
            int limitMode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 6)), -1);
            int limitValue = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 7)), -1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (!ValidateScriptMapMagicArgs(envir, x, y, range, magicType, power)
                || !ValidateScriptMapMagicLimit(limitMode, limitValue))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddMapMagicEvent);
                Success = false;
                return;
            }

            AddScriptMapMagicEvent(normNpc != null ? normNpc : playerActor, envir, (short)x, (short)y, range, magicType, power, limitMode, limitValue);
            Success = true;
        }

        // RANDOMADDMAPMAGICEVENT MAP RANGE MAGIC POWER LIMITMODE LIMITVALUE COUNT
        private void ActionOfRandomAddMapMagicEvent(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int magicType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            int power = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), -1);
            int limitMode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), -1);
            int limitValue = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5)), -1);
            int count = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 6)), -1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null || range < 0 || magicType < 0 || magicType > ushort.MaxValue || power < 0 || count <= 0
                || !ValidateScriptMapMagicLimit(limitMode, limitValue))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.RandomAddMapMagicEvent);
                Success = false;
                return;
            }

            IActor owner = normNpc != null ? normNpc : playerActor;
            for (int i = 0; i < count; i++)
            {
                short x = (short)SystemShare.RandomNumber.Random(envir.Width);
                short y = (short)SystemShare.RandomNumber.Random(envir.Height);
                AddScriptMapMagicEvent(owner, envir, x, y, range, magicType, power, limitMode, limitValue);
            }
            Success = true;
        }

        private void ActionOfMakeHealZone(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfMakeScriptZone(normNpc, playerActor, questActionInfo, ExecutionCode.MakeHealZone, true, ref Success);
        }

        private void ActionOfMakeDamageZone(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfMakeScriptZone(normNpc, playerActor, questActionInfo, ExecutionCode.MakeDamageZone, false, ref Success);
        }

        private void ActionOfMakeScriptZone(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode errorCode, bool heal, ref bool Success)
        {
            if (!TryResolveScriptZoneArgs(normNpc, playerActor, questActionInfo, out IEnvirnoment envir, out int x, out int y, out int range, out int seconds, out int point))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                Success = false;
                return;
            }

            ScriptZoneEvent zoneEvent = new ScriptZoneEvent(playerActor, envir, (short)x, (short)y, range, seconds, point, heal);
            SystemShare.EventMgr.AddEvent(zoneEvent);
            Success = true;
        }

        private void ActionOfClearZone(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!TryResolveScriptZoneClearArgs(normNpc, playerActor, questActionInfo, out IEnvirnoment envir, out int x, out int y, out int range))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearZone);
                Success = false;
                return;
            }

            IList<MapEvent> events = SystemShare.EventMgr.Events;
            for (int i = events.Count - 1; i >= 0; i--)
            {
                MapEvent mapEvent = events[i];
                if (!IsScriptZoneEvent(mapEvent) || mapEvent.Envirnoment != envir)
                {
                    continue;
                }

                if (Math.Abs(mapEvent.nX - x) > range || Math.Abs(mapEvent.nY - y) > range)
                {
                    continue;
                }

                mapEvent.Closed = true;
                mapEvent.Close();
            }

            Success = true;
        }

        private static void AddScriptMapMagicEvent(IActor owner, IEnvirnoment envir, short x, short y, int range, int magicType, int power, int limitMode, int limitValue)
        {
            ScriptMapMagicEvent mapMagicEvent = new ScriptMapMagicEvent(owner, envir, x, y, range, magicType, power, limitMode, limitValue);
            SystemShare.EventMgr.AddEvent(mapMagicEvent);
        }

        private bool TryResolveScriptZoneArgs(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, out IEnvirnoment envir, out int x, out int y, out int range, out int seconds, out int point)
        {
            envir = null;
            x = -1;
            y = -1;
            range = -1;
            seconds = -1;
            point = -1;

            int offset = ResolveScriptZoneMapArg(normNpc, playerActor, questActionInfo, 6, out envir);
            if (envir == null || GetActionArgCount(questActionInfo) - offset < 5)
            {
                return false;
            }

            x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, offset)), -1);
            y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, offset + 1)), -1);
            range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, offset + 2)), -1);
            seconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, offset + 3)), -1);
            point = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, offset + 4)), -1);
            return ValidateScriptZoneArgs(envir, x, y, range, seconds, point);
        }

        private bool TryResolveScriptZoneClearArgs(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, out IEnvirnoment envir, out int x, out int y, out int range)
        {
            envir = null;
            x = -1;
            y = -1;
            range = -1;

            int offset = ResolveScriptZoneMapArg(normNpc, playerActor, questActionInfo, 4, out envir);
            if (envir == null || GetActionArgCount(questActionInfo) - offset < 3)
            {
                return false;
            }

            x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, offset)), -1);
            y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, offset + 1)), -1);
            range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, offset + 2)), -1);
            return envir.CellMatch(x, y) && range >= 0;
        }

        private int ResolveScriptZoneMapArg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, int mapSyntaxArgCount, out IEnvirnoment envir)
        {
            envir = null;
            int argCount = GetActionArgCount(questActionInfo);
            if (argCount >= mapSyntaxArgCount)
            {
                string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
                envir = SystemShare.MapMgr.FindMap(mapName);
                if (envir != null)
                {
                    return 1;
                }
            }

            envir = normNpc?.Envir ?? playerActor?.Envir;
            return 0;
        }

        private static bool ValidateScriptZoneArgs(IEnvirnoment envir, int x, int y, int range, int seconds, int point)
        {
            return envir != null
                && x >= 0
                && y >= 0
                && x <= short.MaxValue
                && y <= short.MaxValue
                && envir.CellMatch(x, y)
                && range >= 0
                && seconds > 0
                && point > 0;
        }

        private static bool IsScriptZoneEvent(MapEvent mapEvent)
        {
            return mapEvent is ScriptZoneEvent
                || mapEvent?.EventType == ScriptZoneEvent.HealZoneType
                || mapEvent?.EventType == ScriptZoneEvent.DamageZoneType;
        }

        private static bool ValidateScriptMapMagicArgs(IEnvirnoment envir, int x, int y, int range, int magicType, int power)
        {
            return envir != null
                && x >= 0
                && y >= 0
                && x <= short.MaxValue
                && y <= short.MaxValue
                && envir.CellMatch(x, y)
                && range >= 0
                && magicType >= 0
                && magicType <= ushort.MaxValue
                && power >= 0;
        }

        private static bool ValidateScriptMapMagicLimit(int limitMode, int limitValue)
        {
            return (limitMode == 0 || limitMode == 1) && limitValue > 0;
        }

        private static void BroadcastScriptMapMagicEffect(IActor owner, IEnvirnoment envir, short x, short y, int magicType, int targetId, IList<IActor> nearbyActors)
        {
            IActor broadcaster = owner != null && owner.Envir == envir ? owner : null;
            if (broadcaster == null)
            {
                for (int i = 0; i < nearbyActors.Count; i++)
                {
                    IActor actor = nearbyActors[i];
                    if (actor != null && actor.Envir == envir && !actor.Death && !actor.Ghost)
                    {
                        broadcaster = actor;
                        break;
                    }
                }
            }
            if (broadcaster == null)
            {
                return;
            }

            broadcaster.SendRefMsg(Messages.RM_SPELL, magicType, x, y, magicType, "");
            broadcaster.SendRefMsg(Messages.RM_MAGICFIRE, 0, HUtil32.MakeWord((ushort)2, (ushort)magicType), HUtil32.MakeLong(x, y), targetId, "");
        }

        private void ActionOfMobPlace(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            GotoLabParams gotoLabParams = default;
            ActionOfMobPlace(normNpc, playerActor, questActionInfo, ref Success, ref gotoLabParams);
        }

        private void ActionOfMobPlace(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success, ref GotoLabParams gotoLabParams)
        {
            int nX = 0;
            int nY = 0;
            int nCount = 0;
            int nRange = 0;
            nX = gotoLabParams.MissionSpawnX;
            nY = gotoLabParams.MissionSpawnY;
            nCount = HUtil32._MIN(500, gotoLabParams.MissionSpawnCount);
            nRange = Math.Max(0, gotoLabParams.MissionSpawnRange);
            string monName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(SystemShare.MissionMap);
            if (!SystemShare.BoMission || envir == null || string.IsNullOrEmpty(monName) || nX <= 0 || nY <= 0 || nCount <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.MobPlace);
                Success = false;
                return;
            }

            for (int i = 0; i < nCount; i++)
            {
                if (!TryGetMissionSpawnPoint(envir, nX, nY, nRange, out short nRandX, out short nRandY))
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.MobPlace);
                    Success = false;
                    return;
                }

                IActor mon = SystemShare.WorldEngine.RegenMonsterByName(SystemShare.MissionMap, nRandX, nRandY, monName);
                if (mon != null)
                {
                    mon.Mission = true;
                    mon.MissionX = SystemShare.MissionX;
                    mon.MissionY = SystemShare.MissionY;
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.MobPlace);
                    Success = false;
                    return;
                }
            }
        }

        private static bool TryGetMissionSpawnPoint(IEnvirnoment envir, int centerX, int centerY, int range, out short x, out short y)
        {
            x = 0;
            y = 0;
            int attempts = Math.Max(1, Math.Min(64, (range * 2 + 1) * (range * 2 + 1)));
            for (int i = 0; i < attempts; i++)
            {
                int nX = range > 0 ? SystemShare.RandomNumber.Random(range * 2 + 1) + centerX - range : centerX;
                int nY = range > 0 ? SystemShare.RandomNumber.Random(range * 2 + 1) + centerY - range : centerY;
                if (nX > 0 && nY > 0 && nX < envir.Width && nY < envir.Height && envir.CanWalk(nX, nY, true))
                {
                    x = (short)nX;
                    y = (short)nY;
                    return true;
                }
            }

            return false;
        }

        private void ActionOfRecallGroupMembers(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            RecallGroupMembersToCurrent(normNpc, playerActor, questActionInfo, ExecutionCode.ReCallgroupMembers, ref Success);
        }

        private void RecallGroupMembersToCurrent(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode errorCode, ref bool Success)
        {
            IList<IPlayerActor> groupPlayers = GetGroupPlayers(playerActor);
            int recalledCount = 0;
            for (int i = 0; i < groupPlayers.Count; i++)
            {
                IPlayerActor member = groupPlayers[i];
                if (member == null || member.ActorId == playerActor.ActorId || member.Death || member.Ghost)
                {
                    continue;
                }

                member.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
                member.SpaceMove(playerActor.MapName, playerActor.CurrX, playerActor.CurrY, 0);
                recalledCount++;
            }

            if (recalledCount <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfSetRankLevelName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sRankLevelName = ResolveScriptText(playerActor, GetJoinedArgs(questActionInfo, 0));
            if (string.IsNullOrEmpty(sRankLevelName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetRankLevelName);
                Success = false;
                return;
            }
            playerActor.RankLevelName = NormalizeRankLevelNameFormat(sRankLevelName);
            playerActor.RefShowName();
        }

        private void ActionOfShowRankLevelName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!TryResolveScriptBool(playerActor, GetActionArg(questActionInfo, 0), out bool showRankLevelName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ShowRankLevlName);
                Success = false;
                return;
            }

            SystemShare.Config.ShowRankLevelName = showRankLevelName;
            foreach (IPlayerActor playObject in SystemShare.WorldEngine.GetPlayObjects())
            {
                playObject.RefShowName();
            }
        }

        private static string NormalizeRankLevelNameFormat(string rankLevelName)
        {
            return rankLevelName.Replace("%s", "{0}", StringComparison.OrdinalIgnoreCase);
        }

        private void ActionOfSetScriptFlag(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nWhere = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 0), -1);
            if (!TryResolveScriptBool(playerActor, GetActionArg(questActionInfo, 1), out bool boFlag))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetscriptFlag);
                Success = false;
                return;
            }

            switch (nWhere)
            {
                case 0:
                    playerActor.BoSendMsgFlag = boFlag;
                    break;
                case 1:
                    playerActor.BoChangeItemNameFlag = boFlag;
                    break;
                default:
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetscriptFlag);
                    Success = false;
                    return;
            }

            Success = true;
        }

        private void ActionOfSkillLevel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nLevel = HUtil32.StrToInt(questActionInfo.sParam3, 0);
            if (nLevel < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SkillLevel);
                return;
            }
            char cMethod = questActionInfo.sParam2[0];
            MagicInfo magic = SystemShare.WorldEngine.FindMagic(questActionInfo.sParam1);
            if (magic != null)
            {
                for (int i = 0; i < playerActor.MagicList.Count; i++)
                {
                    UserMagic userMagic = playerActor.MagicList[i];
                    if (userMagic.Magic == magic)
                    {
                        switch (cMethod)
                        {
                            case '=':
                                if (nLevel >= 0)
                                {
                                    nLevel = HUtil32._MAX(3, nLevel);
                                    userMagic.Level = (byte)nLevel;
                                }
                                break;
                            case '-':
                                if (userMagic.Level >= nLevel)
                                {
                                    userMagic.Level -= (byte)nLevel;
                                }
                                else
                                {
                                    userMagic.Level = 0;
                                }
                                break;
                            case '+':
                                if (userMagic.Level + nLevel <= 3)
                                {
                                    userMagic.Level += (byte)nLevel;
                                }
                                else
                                {
                                    userMagic.Level = 3;
                                }
                                break;
                        }
                        playerActor.SendSelfDelayMsg(Messages.RM_MAGIC_LVEXP, 0, userMagic.Magic.MagicId, userMagic.Level, userMagic.TranPoint, "", 100);
                        break;
                    }
                }
            }
        }

        private void ActionOfTakeCastleGold(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nGold = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            if (nGold < 0 || normNpc.Castle == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TakeCastleGold);
                return;
            }
            if (nGold <= normNpc.Castle.TotalGold)
            {
                normNpc.Castle.TotalGold -= nGold;
                normNpc.Castle.Save();
            }
            else
            {
                normNpc.Castle.TotalGold = 0;
                normNpc.Castle.Save();
            }
        }

        private void ActionOfGetBackCastleGold(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nGold = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), -1);
            IUserCastle castle = ResolveCastleForAction(normNpc, playerActor, GetActionArg(questActionInfo, 1));
            if (nGold <= 0 || castle == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetBackCastleGold);
                return;
            }

            int result = castle.WithDrawalGolds(playerActor, nGold);
            switch (result)
            {
                case 1:
                    Success = true;
                    break;
                case -4:
                    playerActor.SysMsg("输入的金币数不正确!!!", MsgColor.Red, MsgType.Hint);
                    ScriptActionError(normNpc, playerActor, "输入的金币数不正确", questActionInfo, ExecutionCode.GetBackCastleGold);
                    break;
                case -3:
                    playerActor.SysMsg("您无法携带更多的东西了。", MsgColor.Red, MsgType.Hint);
                    ScriptActionError(normNpc, playerActor, "玩家金币达到上限", questActionInfo, ExecutionCode.GetBackCastleGold);
                    break;
                case -2:
                    playerActor.SysMsg("该城内没有这么多金币.", MsgColor.Red, MsgType.Hint);
                    ScriptActionError(normNpc, playerActor, "城堡资金不足", questActionInfo, ExecutionCode.GetBackCastleGold);
                    break;
                default:
                    playerActor.SysMsg("只有城堡所属行会的掌门人才能使用!!!", MsgColor.Red, MsgType.Hint);
                    ScriptActionError(normNpc, playerActor, "玩家不是城堡所属行会掌门", questActionInfo, ExecutionCode.GetBackCastleGold);
                    break;
            }
        }

        private void ActionOfProposeCastleWar(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string commandName = questActionInfo.CommandName ?? string.Empty;
            bool addAttackSabukAll = string.Equals(commandName, "ADDATTACKSABUKALL", StringComparison.OrdinalIgnoreCase);
            bool addToCastleWarList = string.Equals(commandName, "ADDTOCASTLEWARLIST", StringComparison.OrdinalIgnoreCase);
            IUserCastle castle = ResolveCastleForAction(normNpc, playerActor, GetActionArg(questActionInfo, 0));
            if (castle == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Proposecastlewar);
                Success = false;
                return;
            }

            string guildArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            string daysArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2));
            int startDays = ResolveCastleWarStartDays(daysArg, SystemShare.Config.StartCastleWarDays);
            bool allGuilds = addAttackSabukAll;
            IGuild targetGuild = null;

            if (addAttackSabukAll)
            {
                startDays = 0;
            }
            else
            {
                allGuilds = addToCastleWarList && (string.IsNullOrWhiteSpace(guildArg) || guildArg == "*");
                if (!allGuilds)
                {
                    targetGuild = string.IsNullOrWhiteSpace(guildArg)
                        ? playerActor.MyGuild
                        : SystemShare.GuildMgr.FindGuild(guildArg);
                }
            }

            if (allGuilds)
            {
                int addCount = 0;
                foreach (IGuild guild in SystemShare.GuildMgr.GetGuilds())
                {
                    if (castle.AddAttackerInfo(guild, startDays))
                    {
                        addCount++;
                    }
                }
                Success = true;
                LogService.Debug($"[脚本兼容] {commandName} 已加入攻城列表 城堡:{castle.sName} 行会数:{addCount} 天数:{startDays}");
                return;
            }

            if (targetGuild == null || !castle.AddAttackerInfo(targetGuild, startDays))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Proposecastlewar);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfFinishCastleWar(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ExecutionCode errorCode = (ExecutionCode)questActionInfo.nCmdCode == ExecutionCode.TingWar
                ? ExecutionCode.TingWar
                : ExecutionCode.Finishcastlewar;
            IUserCastle castle = ResolveCastleForAction(normNpc, playerActor, GetActionArg(questActionInfo, 0));
            if (castle == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                Success = false;
                return;
            }

            if (castle.UnderWar)
            {
                castle.StopWallconquestWar();
            }
            Success = true;
        }

        private void ActionOfTingCastleVisitor(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IUserCastle castle = ResolveCastleForAction(normNpc, playerActor, GetActionArg(questActionInfo, 0));
            if (castle == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.TingCastleVisitor);
                Success = false;
                return;
            }

            IList<IPlayerActor> playObjectList = new List<IPlayerActor>();
            HashSet<int> movedActorIds = new HashSet<int>();
            CollectCastleVisitorActors(castle.CastleEnvir, castle.HomeX, castle.HomeY, Math.Max(Math.Max(castle.WarRangeX, castle.WarRangeY), 100), playObjectList, movedActorIds);
            CollectWholeCastleVisitorMap(castle.PalaceEnvir, playObjectList, movedActorIds);
            CollectWholeCastleVisitorMap(castle.SecretEnvir, playObjectList, movedActorIds);
            if (castle.EnvirList != null)
            {
                for (int i = 0; i < castle.EnvirList.Count; i++)
                {
                    IEnvirnoment envir = SystemShare.MapMgr.FindMap(castle.EnvirList[i]);
                    CollectWholeCastleVisitorMap(envir, playObjectList, movedActorIds);
                }
            }

            for (int i = 0; i < playObjectList.Count; i++)
            {
                IPlayerActor movePlayer = playObjectList[i];
                if (movePlayer == null || castle.IsMasterGuild(movePlayer.MyGuild))
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(movePlayer.HomeMap))
                {
                    movePlayer.MapRandomMove(movePlayer.HomeMap, 0);
                }
            }
            Success = true;
        }

        private void ActionOfClearCastleOwner(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IUserCastle castle = ResolveCastleForAction(normNpc, playerActor, GetActionArg(questActionInfo, 0));
            if (castle == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearCastleOwner);
                Success = false;
                return;
            }

            castle.ClearCastleOwner();
            Success = true;
        }

        private static void CollectCastleVisitorActors(IEnvirnoment envir, int rageX, int rageY, int rage, IList<IPlayerActor> playObjectList, ISet<int> movedActorIds)
        {
            if (envir == null || playObjectList == null || movedActorIds == null)
            {
                return;
            }

            IList<IPlayerActor> mapPlayerList = new List<IPlayerActor>();
            SystemShare.WorldEngine.GetMapRageHuman(envir, rageX, rageY, rage, ref mapPlayerList);
            for (int i = 0; i < mapPlayerList.Count; i++)
            {
                IPlayerActor mapPlayer = mapPlayerList[i];
                if (mapPlayer != null && movedActorIds.Add(mapPlayer.ActorId))
                {
                    playObjectList.Add(mapPlayer);
                }
            }
        }

        private static void CollectWholeCastleVisitorMap(IEnvirnoment envir, IList<IPlayerActor> playObjectList, ISet<int> movedActorIds)
        {
            if (envir == null)
            {
                return;
            }

            CollectCastleVisitorActors(envir, envir.Width / 2, envir.Height / 2, Math.Max(envir.Width, envir.Height), playObjectList, movedActorIds);
        }

        private void ActionOfGuildWar(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string guildName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            IGuild targetGuild = string.IsNullOrWhiteSpace(guildName) ? null : SystemShare.GuildMgr.FindGuild(guildName);
            if (targetGuild == null)
            {
                playerActor.SysMsg("行会不存在!!!", MsgColor.Red, MsgType.Hint);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Guildwar);
                return;
            }

            if (playerActor.MyGuild == null || !playerActor.IsGuildMaster())
            {
                playerActor.SysMsg("只有行会掌门人才能申请!!!", MsgColor.Red, MsgType.Hint);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Guildwar);
                return;
            }

            if (SystemShare.ServerIndex != 0)
            {
                playerActor.SysMsg("这个命令不能在本服务器上使用!!!", MsgColor.Red, MsgType.Hint);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Guildwar);
                return;
            }

            if (targetGuild == playerActor.MyGuild)
            {
                playerActor.SysMsg("不能向本行会申请行会战争!!!", MsgColor.Red, MsgType.Hint);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Guildwar);
                return;
            }

            if (playerActor.MyGuild.IsAllyGuild(targetGuild) || targetGuild.IsAllyGuild(playerActor.MyGuild))
            {
                playerActor.SysMsg("联盟行会不能申请行会战争!!!", MsgColor.Red, MsgType.Hint);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Guildwar);
                return;
            }

            if (playerActor.Gold < SystemShare.Config.GuildWarPrice)
            {
                playerActor.SysMsg("你没有足够的金币!!!", MsgColor.Red, MsgType.Hint);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Guildwar);
                return;
            }

            playerActor.DecGold(SystemShare.Config.GuildWarPrice);
            playerActor.GoldChanged();
            playerActor.ReQuestGuildWar(targetGuild.GuildName);
            Success = true;
        }

        private void ActionOfCreateNpc(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string chrName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            string xText = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2));
            string yText = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3));
            string apprText = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4));
            string scriptName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5));
            string mapModeText = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 6));

            int x = HUtil32.StrToInt(xText, int.MinValue);
            int y = HUtil32.StrToInt(yText, int.MinValue);
            int appr = HUtil32.StrToInt(apprText, int.MinValue);
            bool scriptNameWithoutMap = HUtil32.StrToInt(mapModeText, 0) != 0;

            if (string.IsNullOrWhiteSpace(chrName)
                || string.IsNullOrWhiteSpace(mapName)
                || x == int.MinValue
                || y == int.MinValue
                || appr == int.MinValue
                || string.IsNullOrWhiteSpace(scriptName)
                || SystemShare.WorldEngine == null
                || !SystemShare.WorldEngine.CreateScriptNpc(chrName, mapName, x, y, appr, scriptName, scriptNameWithoutMap))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CreateNpc);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfDelNpc(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string chrName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));

            if (string.IsNullOrWhiteSpace(chrName)
                || SystemShare.WorldEngine == null
                || SystemShare.WorldEngine.DeleteScriptNpc(chrName, mapName) <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DelNpc);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfMoveNpc(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string chrName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), int.MinValue);
            int y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), int.MinValue);

            if (string.IsNullOrWhiteSpace(chrName)
                || string.IsNullOrWhiteSpace(mapName)
                || x == int.MinValue
                || y == int.MinValue
                || SystemShare.WorldEngine == null
                || SystemShare.WorldEngine.MoveScriptNpc(chrName, mapName, x, y) <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.MoveNpc);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfCaptureCastleFlag(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IUserCastle castle = ResolveCastleForAction(normNpc, playerActor, GetActionArg(questActionInfo, 0));
            if (castle == null || playerActor.MyGuild == null || playerActor.Envir != castle.PalaceEnvir)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CapturecastleFlag);
                Success = false;
                return;
            }

            if (!castle.UnderWar || !castle.IsAttackGuild(playerActor.MyGuild) || !castle.CanGetCastle(playerActor.MyGuild))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CapturecastleFlag);
                Success = false;
                return;
            }

            castle.GetCastle(playerActor.MyGuild);
            SystemShare.WorldEngine.SendServerGroupMsg(Messages.SS_211, SystemShare.ServerIndex, castle.sName + '\\' + playerActor.MyGuild.GuildName);
            if (castle.InPalaceGuildCount() <= 1)
            {
                castle.StopWallconquestWar();
            }
            Success = true;
        }

        private void ActionOfMakeCastleDoor(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IUserCastle castle = ResolveCastleForAction(normNpc, playerActor, GetActionArg(questActionInfo, 0));
            if (castle == null || !castle.MakeCastleDoor())
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.MakeCastleDoor);
                Success = false;
                return;
            }

            Success = true;
        }

        private static int ResolveCastleWarStartDays(string value, int defaultDays)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Math.Max(0, defaultDays);
            }

            return int.TryParse(value, out int startDays) ? Math.Max(0, startDays) : Math.Max(0, defaultDays);
        }

        private void ActionOfRepairCastleDoor(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            IUserCastle castle = ResolveCastleForAction(normNpc, playerActor, GetActionArg(questActionInfo, 0));
            if (castle == null)
            {
                playerActor.SysMsg("NPC不属于城堡!!!", MsgColor.Red, MsgType.Hint);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.RepairCastleDoor);
                return;
            }

            if (castle.TotalGold < SystemShare.Config.RepairDoorPrice)
            {
                playerActor.SysMsg("城内资金不足!!!", MsgColor.Red, MsgType.Hint);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.RepairCastleDoor);
                return;
            }

            if (!castle.RepairDoor())
            {
                playerActor.SysMsg("城门不需要修理!!!", MsgColor.Green, MsgType.Hint);
                return;
            }

            castle.TotalGold -= SystemShare.Config.RepairDoorPrice;
            castle.Save();
            playerActor.SysMsg("修理成功。", MsgColor.Green, MsgType.Hint);
            Success = true;
        }

        private IUserCastle ResolveCastleForAction(INormNpc normNpc, IPlayerActor playerActor, string castleArg)
        {
            castleArg = ResolveScriptText(playerActor, castleArg);
            if (string.IsNullOrWhiteSpace(castleArg) || string.Equals(castleArg, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                return normNpc?.Castle
                    ?? playerActor?.Castle
                    ?? SystemShare.CastleMgr.InCastleWarArea(playerActor);
            }

            return int.TryParse(castleArg, out int castleIndex)
                ? SystemShare.CastleMgr.GetCastle(castleIndex)
                : SystemShare.CastleMgr.Find(castleArg);
        }

        private void ActionOfUnMarry(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (string.IsNullOrEmpty(playerActor.DearName))
            {
                normNpc.GotoLable(playerActor, "@ExeMarryFail", false);
                return;
            }
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman == null)
            {
                normNpc.GotoLable(playerActor, "@UnMarryCheckDir", false);
            }
            if (poseHuman != null)
            {
                if (string.IsNullOrEmpty(questActionInfo.sParam1))
                {
                    if (poseHuman.Race != ActorRace.Play)
                    {
                        normNpc.GotoLable(playerActor, "@UnMarryTypeErr", false);
                        return;
                    }
                    if (poseHuman.GetPoseCreate() == playerActor)
                    {
                        if (playerActor.DearName == poseHuman.ChrName)
                        {
                            normNpc.GotoLable(playerActor, "@StartUnMarry", false);
                            normNpc.GotoLable(poseHuman, "@StartUnMarry", false);
                            return;
                        }
                    }
                }
            }
            // sREQUESTUNMARRY
            if (string.Compare(questActionInfo.sParam1, "REQUESTUNMARRY", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (string.IsNullOrEmpty(questActionInfo.sParam2))
                {
                    if (poseHuman != null)
                    {
                        playerActor.IsStartUnMarry = true;
                        if (playerActor.IsStartUnMarry && poseHuman.IsStartUnMarry)
                        {
                            // sUnMarryMsg8
                            // sMarryMsg0
                            // sUnMarryMsg9
                            SystemShare.WorldEngine.SendBroadCastMsg('[' + normNpc.ChrName + "]: " + "我宣布" + poseHuman.ChrName + ' ' + '与' + playerActor.ChrName + ' ' + ' ' + "正式脱离夫妻关系。", MsgType.Say);
                            playerActor.DearName = "";
                            poseHuman.DearName = "";
                            playerActor.MarryCount++;
                            poseHuman.MarryCount++;
                            playerActor.IsStartUnMarry = false;
                            poseHuman.IsStartUnMarry = false;
                            playerActor.RefShowName();
                            poseHuman.RefShowName();
                            normNpc.GotoLable(playerActor, "@UnMarryEnd", false);
                            normNpc.GotoLable(poseHuman, "@UnMarryEnd", false);
                        }
                        else
                        {
                            normNpc.GotoLable(playerActor, "@WateUnMarry", false);
                            // GotoLable(PoseHuman,'@RevUnMarry',False);
                        }
                    }
                }
                else
                {
                    // 强行离婚
                    if (string.Compare(questActionInfo.sParam2, "FORCE", StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        SystemShare.WorldEngine.SendBroadCastMsg('[' + normNpc.ChrName + "]: " + "我宣布" + playerActor.ChrName + ' ' + '与' + playerActor.DearName + ' ' + ' ' + "已经正式脱离夫妻关系!!!", MsgType.Say);
                        poseHuman = SystemShare.WorldEngine.GetPlayObject(playerActor.DearName);
                        if (poseHuman != null)
                        {
                            poseHuman.DearName = string.Empty;
                            poseHuman.MarryCount++;
                            poseHuman.RefShowName();
                        }
                        else
                        {
                            //sUnMarryFileName = Settings.Config.sEnvirDir + "UnMarry.txt";
                            //LoadList = new StringList();
                            //if (File.Exists(sUnMarryFileName))
                            //{
                            //    LoadList.LoadFromFile(sUnMarryFileName);
                            //}
                            //LoadList.Add(playerActor.m_sDearName);
                            //LoadList.SaveToFile(sUnMarryFileName);
                            //LoadList.Free;
                        }
                        playerActor.DearName = string.Empty;
                        playerActor.MarryCount++;
                        normNpc.GotoLable(playerActor, "@UnMarryEnd", false);
                        playerActor.RefShowName();
                    }
                }
            }
        }

        private void ActionOfGetMarried(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string firstName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string secondName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            IPlayerActor firstActor = ResolveOnlinePlayerActor(playerActor, firstName);
            IPlayerActor secondActor = ResolveOnlinePlayerActor(playerActor, secondName);
            if (firstActor == null
                || secondActor == null
                || firstActor.ActorId == secondActor.ActorId
                || firstActor.Gender == secondActor.Gender
                || !CanSetMarriage(firstActor, secondActor.ChrName)
                || !CanSetMarriage(secondActor, firstActor.ChrName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetMarried);
                Success = false;
                return;
            }

            firstActor.DearName = secondActor.ChrName;
            firstActor.DearHuman = secondActor;
            firstActor.IsStartMarry = false;
            firstActor.IsStartUnMarry = false;
            secondActor.DearName = firstActor.ChrName;
            secondActor.DearHuman = firstActor;
            secondActor.IsStartMarry = false;
            secondActor.IsStartUnMarry = false;
            firstActor.RefShowName();
            secondActor.RefShowName();
            RemoveOfflineDivorceNotice(firstActor.ChrName);
            RemoveOfflineDivorceNotice(secondActor.ChrName);

            if (normNpc != null)
            {
                string manName = firstActor.Gender == PlayerGender.Man ? firstActor.ChrName : secondActor.ChrName;
                string womanName = firstActor.Gender == PlayerGender.WoMan ? firstActor.ChrName : secondActor.ChrName;
                SystemShare.WorldEngine.SendBroadCastMsg(string.Format(MessageSettings.MarryWoManGetMarryMsg, normNpc.ChrName, manName, womanName), MsgType.Say);
            }

            Success = true;
        }

        private void ActionOfDivorce(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string humanName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            IPlayerActor targetActor = ResolveOnlinePlayerActor(playerActor, humanName);
            if (targetActor == null || string.IsNullOrEmpty(targetActor.DearName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Divorce);
                Success = false;
                return;
            }

            string spouseName = targetActor.DearName;
            string targetName = targetActor.ChrName;
            IPlayerActor spouseActor = SystemShare.WorldEngine.GetPlayObject(spouseName);
            ClearMarriageState(targetActor, true);
            if (spouseActor != null)
            {
                if (string.Equals(spouseActor.DearName, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    ClearMarriageState(spouseActor, true);
                }
            }
            else
            {
                AddOfflineDivorceNotice(spouseName);
            }

            string npcName = normNpc?.ChrName ?? string.Empty;
            if (!string.IsNullOrEmpty(npcName))
            {
                SystemShare.WorldEngine.SendBroadCastMsg('[' + npcName + "]: " + "我宣布" + targetName + ' ' + '与' + spouseName + ' ' + ' ' + "已经正式脱离夫妻关系!!!", MsgType.Say);
            }

            Success = true;
        }

        private static IPlayerActor ResolveOnlinePlayerActor(IPlayerActor currentActor, string humanName)
        {
            return string.IsNullOrWhiteSpace(humanName) || string.Equals(humanName, "SELF", StringComparison.OrdinalIgnoreCase)
                ? currentActor
                : SystemShare.WorldEngine.GetPlayObject(humanName);
        }

        private static bool CanSetMarriage(IPlayerActor playerActor, string spouseName)
        {
            return playerActor != null
                && (string.IsNullOrEmpty(playerActor.DearName) || string.Equals(playerActor.DearName, spouseName, StringComparison.OrdinalIgnoreCase));
        }

        private static void ClearMarriageState(IPlayerActor playerActor, bool addMarryCount)
        {
            if (playerActor == null)
            {
                return;
            }

            playerActor.DearName = string.Empty;
            playerActor.DearHuman = null;
            playerActor.IsStartMarry = false;
            playerActor.IsStartUnMarry = false;
            if (addMarryCount && playerActor.MarryCount < byte.MaxValue)
            {
                playerActor.MarryCount++;
            }
            playerActor.RefShowName();
        }

        private static void AddOfflineDivorceNotice(string chrName)
        {
            if (string.IsNullOrWhiteSpace(chrName))
            {
                return;
            }

            string fileName = SystemShare.GetEnvirFilePath("UnMarry.txt");
            EnsureParentDirectory(fileName);
            using StringList loadList = new StringList();
            if (File.Exists(fileName))
            {
                loadList.LoadFromFile(fileName);
            }

            for (int i = 0; i < loadList.Count; i++)
            {
                if (string.Equals(loadList[i], chrName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            loadList.Add(chrName);
            loadList.SaveToFile(fileName);
        }

        private static void RemoveOfflineDivorceNotice(string chrName)
        {
            if (string.IsNullOrWhiteSpace(chrName))
            {
                return;
            }

            string fileName = SystemShare.GetEnvirFilePath("UnMarry.txt");
            if (!File.Exists(fileName))
            {
                return;
            }

            using StringList loadList = new StringList();
            loadList.LoadFromFile(fileName);
            bool changed = false;
            for (int i = loadList.Count - 1; i >= 0; i--)
            {
                if (string.Equals(loadList[i], chrName, StringComparison.OrdinalIgnoreCase))
                {
                    loadList.RemoveAt(i);
                    changed = true;
                }
            }

            if (changed)
            {
                loadList.SaveToFile(fileName);
            }
        }

        /// <summary>
        /// 保存变量值
        /// SAVEVAR 变量类型 变量名 文件名
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questActionInfo"></param>
        private void ActionOfSaveVar(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sName = string.Empty;
            DynamicVar dynamicVar = null;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            const string sVarTypeError = "变量类型错误，错误类型:{0} 当前支持类型(HUMAN、GUILD、GLOBAL)";
            string sType = questActionInfo.sParam1;
            string sVarName = questActionInfo.sParam2;
            string sFileName = ResolveEnvirFilePath(normNpc, NormalizeScriptFileName(GetLineVariableText(playerActor, questActionInfo.sParam3)));
            if (string.IsNullOrEmpty(sType) || string.IsNullOrEmpty(sVarName) || string.IsNullOrEmpty(sFileName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SaveVar);
                return;
            }
            bool boFoundVar = false;
            Dictionary<string, DynamicVar> dynamicVarList = GetDynamicVarMap(playerActor, sType, ref sName);
            if (dynamicVarList == null)
            {
                Dispose(dynamicVar);
                ScriptActionError(normNpc, playerActor, string.Format(sVarTypeError, sType), questActionInfo, ExecutionCode.Var);
                return;
            }
            if (dynamicVarList.TryGetValue(sVarName, out dynamicVar))
            {
                EnsureParentDirectory(sFileName);
                ConfFile iniFile = new ConfFile(sFileName);
                iniFile.Load();
                if (dynamicVar.VarType == VarType.Integer)
                {
                    iniFile.WriteInteger(sName, dynamicVar.Name, dynamicVar.Internet);
                }
                else
                {
                    iniFile.WriteString(sName, dynamicVar.Name, dynamicVar.String);
                }
                iniFile.SaveToFile();
                boFoundVar = true;
            }
            if (!boFoundVar)
            {
                ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sVarName, sType), questActionInfo, ExecutionCode.SaveVar);
            }
        }

        private void ActionOfDelayCall(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int delayMilliseconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), questActionInfo.nParam1);
            string label = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            if (normNpc == null || delayMilliseconds <= 0 || string.IsNullOrWhiteSpace(label))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DelayCall);
                Success = false;
                return;
            }

            playerActor.DelayCall = HUtil32._MAX(1, delayMilliseconds);
            playerActor.DelayCallLabel = label;
            playerActor.DelayCallTick = HUtil32.GetTickCount();
            playerActor.IsDelayCall = true;
            playerActor.DelayCallNpc = normNpc.ActorId;
            Success = true;
        }

        private void ActionOfDelayGoto(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (normNpc == null || !TryGetDelayGotoArgs(playerActor, questActionInfo, out int delayMilliseconds, out string label, out bool clearOnMapChange))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DelayGoto);
                Success = false;
                return;
            }

            StartTimeGoto(normNpc, playerActor, delayMilliseconds, label, clearOnMapChange);
            Success = true;
        }

        private void ActionOfSendDelayMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (normNpc == null || questActionInfo.Args == null || questActionInfo.Args.Length < 5)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendDelayMsg);
                Success = false;
                return;
            }

            int argCount = questActionInfo.Args.Length;
            string message = ResolveScriptText(playerActor, GetJoinedArgs(questActionInfo, 0, argCount - 4));
            int delaySeconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, questActionInfo.Args[argCount - 4]), -1);
            int fontColor = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, questActionInfo.Args[argCount - 3]), -1);
            bool clearOnMapChange = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, questActionInfo.Args[argCount - 2]), 0) != 0;
            string label = ResolveScriptText(playerActor, questActionInfo.Args[argCount - 1]);
            if (string.IsNullOrWhiteSpace(message) || delaySeconds <= 0 || fontColor < 0 || string.IsNullOrWhiteSpace(label))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendDelayMsg);
                Success = false;
                return;
            }

            fontColor = Math.Clamp(fontColor, 0, byte.MaxValue);
            string showMessage = message.Replace("%s", delaySeconds + "秒");
            playerActor.SendMsg(Messages.RM_SYSMESSAGE, 0, fontColor, 0, 0, showMessage);
            int delayMilliseconds = delaySeconds >= int.MaxValue / 1000 ? int.MaxValue : delaySeconds * 1000;
            StartTimeGoto(normNpc, playerActor, delayMilliseconds, label, clearOnMapChange);
            Success = true;
        }

        private void ActionOfSendCenterMsg(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!TryResolveSendCenterMsgArgs(playerActor, questActionInfo, out int fColor, out int bColor, out int sendMode, out int displaySeconds, out string label, out string message))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendCenterMsg);
                Success = false;
                return;
            }

            if (!string.IsNullOrWhiteSpace(label) && (normNpc == null || displaySeconds <= 0))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendCenterMsg);
                Success = false;
                return;
            }

            string showMessage = ResolveSendCenterMsgText(normNpc, playerActor, message, displaySeconds);
            if (string.IsNullOrWhiteSpace(showMessage))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SendCenterMsg);
                Success = false;
                return;
            }

            SendCenterMsgByMode(normNpc, playerActor, sendMode, fColor, bColor, showMessage, displaySeconds, label);
            Success = true;
        }

        private bool TryResolveSendCenterMsgArgs(IPlayerActor playerActor, QuestActionInfo questActionInfo, out int fColor, out int bColor, out int sendMode, out int displaySeconds, out string label, out string message)
        {
            fColor = 0;
            bColor = 0;
            sendMode = 0;
            displaySeconds = 0;
            label = string.Empty;
            message = string.Empty;
            string[] args = questActionInfo.Args ?? Array.Empty<string>();
            if (args.Length < 4 || !TryResolveByteArg(playerActor, args[0], out fColor) || !TryResolveByteArg(playerActor, args[1], out bColor))
            {
                return false;
            }

            int endExclusive = args.Length;
            bool hasLabel = TryResolveSendCenterMsgLabel(playerActor, args[^1], out label);
            if (hasLabel)
            {
                endExclusive--;
            }

            if (TryResolveSendCenterMsgTail(playerActor, questActionInfo, endExclusive, true, out sendMode, out displaySeconds, out message))
            {
                return true;
            }

            if (hasLabel)
            {
                return false;
            }

            displaySeconds = 0;
            return TryResolveSendCenterMsgTail(playerActor, questActionInfo, endExclusive, false, out sendMode, out _, out message);
        }

        private bool TryResolveSendCenterMsgTail(IPlayerActor playerActor, QuestActionInfo questActionInfo, int endExclusive, bool withDisplaySeconds, out int sendMode, out int displaySeconds, out string message)
        {
            sendMode = 0;
            displaySeconds = 0;
            message = string.Empty;
            string[] args = questActionInfo.Args ?? Array.Empty<string>();
            int modeIndex = endExclusive - (withDisplaySeconds ? 2 : 1);
            if (modeIndex <= 2 || modeIndex >= args.Length)
            {
                return false;
            }

            if (withDisplaySeconds)
            {
                int displayIndex = endExclusive - 1;
                if (displayIndex < 0 || displayIndex >= args.Length || !TryResolveScriptInt(playerActor, args[displayIndex], out displaySeconds) || displaySeconds < 0)
                {
                    return false;
                }
            }

            if (!TryResolveScriptInt(playerActor, args[modeIndex], out sendMode) || sendMode < 0 || sendMode > 5)
            {
                return false;
            }

            message = GetJoinedArgs(questActionInfo, 2, modeIndex);
            return !string.IsNullOrWhiteSpace(message);
        }

        private bool TryResolveSendCenterMsgLabel(IPlayerActor playerActor, string value, out string label)
        {
            label = GetLineVariableText(playerActor, value ?? string.Empty)?.Trim() ?? string.Empty;
            return label.StartsWith("@", StringComparison.Ordinal);
        }

        private string ResolveSendCenterMsgText(INormNpc normNpc, IPlayerActor playerActor, string message, int displaySeconds)
        {
            string result = GetLineVariableText(playerActor, message ?? string.Empty);
            result = result.Replace("%s", GetPercentNameValue(playerActor));
            result = result.Replace("%m", GetPercentMapValue(playerActor));
            result = result.Replace("%x", GetPercentXValue(playerActor));
            result = result.Replace("%y", GetPercentYValue(playerActor));
            result = displaySeconds > 0 ? result.Replace("%d", displaySeconds.ToString()) : result.Replace("%d", normNpc?.ChrName ?? string.Empty);
            return result;
        }

        private void SendCenterMsgByMode(INormNpc normNpc, IPlayerActor playerActor, int sendMode, int fColor, int bColor, string message, int displaySeconds, string label)
        {
            switch (sendMode)
            {
                case 1:
                case 3:
                    foreach (IPlayerActor target in SystemShare.WorldEngine.GetPlayObjects())
                    {
                        SendCenterMsgToPlayer(target, fColor, bColor, message);
                        if (!string.IsNullOrWhiteSpace(label))
                        {
                            StartCenterMsgGoto(normNpc, target, displaySeconds, label);
                        }
                    }
                    break;
                case 2:
                    foreach (IPlayerActor target in GetOnlineGuildPlayers(playerActor))
                    {
                        SendCenterMsgToPlayer(target, fColor, bColor, message);
                        if (!string.IsNullOrWhiteSpace(label))
                        {
                            StartCenterMsgGoto(normNpc, target, displaySeconds, label);
                        }
                    }
                    break;
                case 4:
                    foreach (IPlayerActor target in GetMapPlayers(playerActor?.MapName))
                    {
                        SendCenterMsgToPlayer(target, fColor, bColor, message);
                        if (!string.IsNullOrWhiteSpace(label))
                        {
                            StartCenterMsgGoto(normNpc, target, displaySeconds, label);
                        }
                    }
                    break;
                default:
                    SendCenterMsgToPlayer(playerActor, fColor, bColor, message);
                    if (!string.IsNullOrWhiteSpace(label))
                    {
                        StartCenterMsgGoto(normNpc, playerActor, displaySeconds, label);
                    }
                    break;
            }
        }

        private static void SendCenterMsgToPlayer(IPlayerActor target, int fColor, int bColor, string message)
        {
            target?.SendMsg(Messages.RM_SYSMESSAGE, 0, fColor, bColor, 0, message);
        }

        private bool TryGetDelayGotoArgs(IPlayerActor playerActor, QuestActionInfo questActionInfo, out int delayMilliseconds, out string label, out bool clearOnMapChange)
        {
            string firstArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string secondArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            string thirdArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2));
            if (!string.IsNullOrWhiteSpace(firstArg) && firstArg[0] == '@')
            {
                label = firstArg;
                delayMilliseconds = ResolveScriptDelayMilliseconds(playerActor, secondArg, 0);
            }
            else
            {
                delayMilliseconds = ResolveScriptDelayMilliseconds(playerActor, firstArg, questActionInfo.nParam1);
                label = secondArg;
            }

            clearOnMapChange = ResolveScriptInt(playerActor, thirdArg, 0) != 0;
            return delayMilliseconds > 0 && !string.IsNullOrWhiteSpace(label);
        }

        private int ResolveScriptDelayMilliseconds(IPlayerActor playerActor, string value, int defaultValue)
        {
            int delayMilliseconds = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, value), defaultValue);
            if (delayMilliseconds <= 0)
            {
                int delayCount = 0;
                GetValValue(playerActor, value, ref delayCount);
                delayMilliseconds = delayCount;
            }

            return delayMilliseconds;
        }

        private static void StartTimeGoto(INormNpc normNpc, IPlayerActor playerActor, int delayMilliseconds, string label, bool clearOnMapChange)
        {
            playerActor.IsTimeGoto = true;
            playerActor.TimeGotoTick = HUtil32.GetTickCount() + delayMilliseconds;
            playerActor.TimeGotoLable = label;
            playerActor.TimeGotoNpc = normNpc;
            playerActor.TimeGotoClearOnMapChange = clearOnMapChange;
            playerActor.TimeGotoMapName = playerActor.MapName;
        }

        private static void StartCenterMsgGoto(INormNpc normNpc, IPlayerActor playerActor, int delaySeconds, string label)
        {
            int delayMilliseconds = delaySeconds >= int.MaxValue / 1000 ? int.MaxValue : delaySeconds * 1000;
            playerActor.IsCenterMsgGoto = true;
            playerActor.CenterMsgGotoTick = HUtil32.GetTickCount() + delayMilliseconds;
            playerActor.CenterMsgGotoLabel = label;
            playerActor.CenterMsgGotoNpc = normNpc;
        }

        private static void ClearCenterMsgGoto(IPlayerActor playerActor)
        {
            playerActor.IsCenterMsgGoto = false;
            playerActor.CenterMsgGotoTick = HUtil32.GetTickCount();
            playerActor.CenterMsgGotoLabel = "";
            playerActor.CenterMsgGotoNpc = null;
        }

        /// <summary>
        /// 对变量进行运算(+、-、*、/)
        /// </summary>
        /// <param name="IPlayerActor"></param>
        /// <param name="questActionInfo"></param>
        private void ActionOfCalcVar(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sName = string.Empty;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            const string sVarTypeError = "变量类型错误，错误类型:{0} 当前支持类型(HUMAN、GUILD、GLOBAL)";
            string sType = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string sVarName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            string sMethod = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2));
            string sVarValue = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3));
            int nVarValue = HUtil32.StrToInt(sVarValue, 0);
            if (string.IsNullOrEmpty(sType) || string.IsNullOrEmpty(sVarName) || string.IsNullOrEmpty(sMethod))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CalcVar);
                Success = false;
                return;
            }

            char cMethod = sMethod[0];
            Dictionary<string, DynamicVar> dynamicVarList = GetDynamicVarMap(playerActor, sType, ref sName);
            if (dynamicVarList == null)
            {
                ScriptActionError(normNpc, playerActor, string.Format(sVarTypeError, sType), questActionInfo, ExecutionCode.CalcVar);
                Success = false;
                return;
            }

            if (!dynamicVarList.TryGetValue(sVarName, out DynamicVar dynamicVar))
            {
                ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sVarName, sType), questActionInfo, ExecutionCode.CalcVar);
                Success = false;
                return;
            }

            switch (dynamicVar.VarType)
            {
                case VarType.Integer:
                    switch (cMethod)
                    {
                        case '=':
                            dynamicVar.Internet = nVarValue;
                            break;
                        case '+':
                            dynamicVar.Internet += nVarValue;
                            break;
                        case '-':
                            dynamicVar.Internet -= nVarValue;
                            break;
                        case '*':
                            dynamicVar.Internet *= nVarValue;
                            break;
                        case '/':
                            if (nVarValue == 0)
                            {
                                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CalcVar);
                                Success = false;
                                return;
                            }
                            dynamicVar.Internet /= nVarValue;
                            break;
                        default:
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CalcVar);
                            Success = false;
                            return;
                    }
                    dynamicVar.String = dynamicVar.Internet.ToString();
                    break;
                case VarType.String:
                    switch (cMethod)
                    {
                        case '=':
                            dynamicVar.String = sVarValue;
                            break;
                        case '+':
                            dynamicVar.String = (dynamicVar.String ?? string.Empty) + sVarValue;
                            break;
                        case '-':
                            if (!string.IsNullOrEmpty(sVarValue))
                            {
                                string currentValue = dynamicVar.String ?? string.Empty;
                                int removeIndex = currentValue.IndexOf(sVarValue, StringComparison.CurrentCultureIgnoreCase);
                                if (removeIndex >= 0)
                                {
                                    dynamicVar.String = currentValue.Remove(removeIndex, sVarValue.Length);
                                }
                            }
                            break;
                        default:
                            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CalcVar);
                            Success = false;
                            return;
                    }
                    dynamicVar.Internet = HUtil32.StrToInt(dynamicVar.String, 0);
                    break;
                default:
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.CalcVar);
                    Success = false;
                    return;
            }

            Success = true;
        }

        private void ActionOfGuildRecall(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!IsGuildChief(playerActor))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GuildReCall);
                Success = false;
                return;
            }

            IList<IPlayerActor> guildPlayers = GetOnlineGuildPlayers(playerActor);
            int recalledCount = 0;
            for (int i = 0; i < guildPlayers.Count; i++)
            {
                IPlayerActor guildPlayer = guildPlayers[i];
                if (guildPlayer == null || guildPlayer.ActorId == playerActor.ActorId || guildPlayer.Death || guildPlayer.Ghost)
                {
                    continue;
                }

                guildPlayer.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
                guildPlayer.SpaceMove(playerActor.MapName, playerActor.CurrX, playerActor.CurrY, 0);
                recalledCount++;
            }

            if (recalledCount <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GuildReCall);
                Success = false;
                return;
            }

            Success = true;
        }

        private void ActionOfGroupAddList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string ffile = questActionInfo.sParam1;
            if (playerActor.GroupOwner != 0)
            {
                for (int i = 0; i < playerActor.GroupMembers.Count; i++)
                {
                    IPlayerActor memberActor = playerActor.GroupMembers[i];
                    // AddListEx(playerActor.m_sChrName,ffile);
                }
            }
        }

        private void ActionOfCreateGroupFail(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.GroupCreateFail = true;
            Success = true;
        }

        private void ActionOfGroupRecall(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            RecallGroupMembersToCurrent(normNpc, playerActor, questActionInfo, ExecutionCode.GroupReCall, ref Success);
        }

        /// <summary>
        /// 特修身上所有装备
        /// </summary>
        private void ActionOfRepairAllItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            bool boIsHasItem = false;
            for (int i = 0; i < playerActor.UseItems.Length; i++)
            {
                if (playerActor.UseItems[i].Index <= 0)
                {
                    continue;
                }
                string sUserItemName = SystemShare.ItemSystem.GetStdItemName(playerActor.UseItems[i].Index);
                if (!(i != ItemLocation.Charm))
                {
                    playerActor.SysMsg(sUserItemName + " 禁止修理...", MsgColor.Red, MsgType.Hint);
                    continue;
                }
                playerActor.UseItems[i].Dura = playerActor.UseItems[i].DuraMax;
                playerActor.SendMsg(normNpc, Messages.RM_DURACHANGE, (short)i, playerActor.UseItems[i].Dura, playerActor.UseItems[i].DuraMax, 0);
                boIsHasItem = true;
            }
            if (boIsHasItem)
            {
                playerActor.SysMsg("您身上的的装备修复成功了...", MsgColor.Blue, MsgType.Hint);
            }
        }

        private void ActionOfRepairItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string itemSelector = GetActionArg(questActionInfo, 0);
            if (!TryGetRepairTargetItem(playerActor, itemSelector, out UserItem userItem, out int useItemIndex))
            {
                ScriptActionError(normNpc, playerActor, "未找到可修理物品", questActionInfo, ExecutionCode.RepairItem);
                playerActor.SendMsg(Messages.RM_USERREPAIRITEM_FAIL, 0, 0, 0, 0);
                Success = false;
                return;
            }

            bool superRepair = false;
            string superRepairArg = GetActionArg(questActionInfo, 1);
            if (!string.IsNullOrWhiteSpace(superRepairArg))
            {
                superRepair = string.Equals(superRepairArg, "SUPER", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(superRepairArg, "SUP", StringComparison.OrdinalIgnoreCase)
                    || (TryResolveScriptBool(playerActor, superRepairArg, out bool parsedSuperRepair) && parsedSuperRepair);
            }

            int repairPrice = GetScriptRepairCost(normNpc, playerActor, userItem, superRepair);
            if (repairPrice < 0 || !playerActor.DecGold(repairPrice))
            {
                playerActor.SendMsg(Messages.RM_USERREPAIRITEM_FAIL, 0, 0, 0, 0);
                Success = false;
                return;
            }

            playerActor.GoldChanged();
            if (superRepair)
            {
                userItem.Dura = userItem.DuraMax;
            }
            else
            {
                int decDuraRate = Math.Max(1, SystemShare.Config.RepairItemDecDura);
                userItem.DuraMax -= (ushort)((userItem.DuraMax - userItem.Dura) / decDuraRate);
                userItem.Dura = userItem.DuraMax;
            }

            playerActor.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                playerActor.SendMsg(normNpc, Messages.RM_DURACHANGE, (short)useItemIndex, userItem.Dura, userItem.DuraMax, 0);
                RefreshAfterUseItemChanged(playerActor);
            }
            playerActor.SendMsg(Messages.RM_USERREPAIRITEM_OK, 0, playerActor.Gold, userItem.Dura, userItem.DuraMax);
            Success = true;
        }

        private void ActionOfGetRepairCost(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string firstArg = GetActionArg(questActionInfo, 0);
            string secondArg = GetActionArg(questActionInfo, 1);
            string resultVar = string.Empty;
            string itemSelector = firstArg;

            if (!string.IsNullOrWhiteSpace(firstArg) && !IsDirectRepairSelectorArg(firstArg))
            {
                resultVar = firstArg;
                itemSelector = secondArg;
            }

            int repairPrice = -1;
            if (TryGetRepairTargetItem(playerActor, itemSelector, out UserItem userItem, out _))
            {
                repairPrice = GetScriptRepairCost(normNpc, playerActor, userItem, false);
            }

            if (!string.IsNullOrWhiteSpace(resultVar))
            {
                if (!SetScriptVariable(playerActor, resultVar, repairPrice.ToString()))
                {
                    ScriptActionError(normNpc, playerActor, "无法保存修理费用变量", questActionInfo, ExecutionCode.GetrepairCost);
                    Success = false;
                    return;
                }
            }
            else
            {
                playerActor.SendMsg(Messages.RM_SENDREPAIRCOST, 0, repairPrice, 0, 0);
            }
            Success = true;
        }

        private void ActionOfGroupMoveMap(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfGroupMapMove(normNpc, playerActor, questActionInfo, ref Success);
        }

        private void ActionOfUpgradeItems(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nAddPoint;
            int nWhere = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            int nRate = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            int nPoint = HUtil32.StrToInt(questActionInfo.sParam3, -1);
            if (nWhere < 0 || nWhere > playerActor.UseItems.Length || nRate < 0 || nPoint < 0 || nPoint > 255)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.UpgradeItems);
                return;
            }
            UserItem userItem = playerActor.UseItems[nWhere];
            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (userItem.Index <= 0 || stdItem == null)
            {
                if (SystemShare.Config.ShowScriptItemMsg)
                {
                    playerActor.SysMsg("你身上没有戴指定物品!!!", MsgColor.Red, MsgType.Hint);
                }
                return;
            }
            nRate = SystemShare.RandomNumber.Random(nRate);
            nPoint = SystemShare.RandomNumber.Random(nPoint);
            int nValType = SystemShare.RandomNumber.Random(14);
            if (nRate != 0)
            {
                playerActor.SysMsg("装备升级失败!!!", MsgColor.Red, MsgType.Hint);
                return;
            }
            if (nValType == 14)
            {
                nAddPoint = nPoint * 1000;
                if (userItem.DuraMax + nAddPoint > ushort.MaxValue)
                {
                    nAddPoint = ushort.MaxValue - userItem.DuraMax;
                }
                userItem.DuraMax = (ushort)(userItem.DuraMax + nAddPoint);
            }
            else
            {
                nAddPoint = nPoint;
                if (userItem.Desc[nValType] + nAddPoint > byte.MaxValue)
                {
                    nAddPoint = byte.MaxValue - userItem.Desc[nValType];
                }
                userItem.Desc[nValType] = (byte)(userItem.Desc[nValType] + nAddPoint);
            }
            playerActor.SendUpdateItem(userItem);
            playerActor.SysMsg("装备升级成功", MsgColor.Green, MsgType.Hint);
            playerActor.SysMsg(stdItem.Name + ": " + userItem.Dura + '/' + userItem.DuraMax + '/' + userItem.Desc[0] + '/' + userItem.Desc[1] + '/' + userItem.Desc[2] + '/' + userItem.Desc[3] + '/' + userItem.Desc[4] + '/' + userItem.Desc[5] + '/' + userItem.Desc[6] + '/' + userItem.Desc[7] + '/' + userItem.Desc[8] + '/' + userItem.Desc[9] + '/' + userItem.Desc[ItemAttr.WeaponUpgrade] + '/' + userItem.Desc[11] + '/' + userItem.Desc[12] + '/' + userItem.Desc[13], MsgColor.Blue, MsgType.Hint);
        }

        private void ActionOfRefineWeapon(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int dc = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), 0);
            int mc = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), 0);
            int sc = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            int hit = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), 0);
            if (!IsRefineWeaponValue(dc) || !IsRefineWeaponValue(mc) || !IsRefineWeaponValue(sc) || !IsRefineWeaponValue(hit) || dc + mc + sc > 10)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.RefineWeapon);
                Success = false;
                return;
            }

            UserItem weapon = playerActor.UseItems[ItemLocation.Weapon];
            if (weapon == null || weapon.Index <= 0)
            {
                ScriptActionError(normNpc, playerActor, "当前未佩戴武器", questActionInfo, ExecutionCode.RefineWeapon);
                Success = false;
                return;
            }

            weapon.Desc[0] = (byte)dc;
            weapon.Desc[1] = (byte)mc;
            weapon.Desc[2] = (byte)sc;
            weapon.Desc[5] = (byte)hit;
            playerActor.SendUpdateItem(weapon);
            RefreshAfterUseItemChanged(playerActor);
            LogService.Warn("[脚本武器调整]" + playerActor.ChrName + " DC:" + dc + " MC:" + mc + " SC:" + sc + " HIT:" + hit);
            Success = true;
        }

        private void ActionOfResetRefineWeapon(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            UserItem weapon = playerActor.UseItems[ItemLocation.Weapon];
            if (weapon == null || weapon.Index <= 0)
            {
                ScriptActionError(normNpc, playerActor, "当前未佩戴武器", questActionInfo, ExecutionCode.ResetrefineWeapon);
                Success = false;
                return;
            }

            weapon.Desc[0] = 0;
            weapon.Desc[1] = 0;
            weapon.Desc[2] = 0;
            weapon.Desc[5] = 0;
            playerActor.SendUpdateItem(weapon);
            RefreshAfterUseItemChanged(playerActor);
            Success = true;
        }

        private void ActionOfRandomUpgradeItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string itemSelector = GetActionArg(questActionInfo, 0);
            if (!TryGetRepairTargetItem(playerActor, itemSelector, out UserItem userItem, out int useItemIndex))
            {
                ScriptActionError(normNpc, playerActor, "未找到可随机升级的物品", questActionInfo, ExecutionCode.RandoMupgradeItem);
                Success = false;
                return;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.RandoMupgradeItem);
                Success = false;
                return;
            }

            SystemShare.ItemSystem.RandomUpgradeItem(stdItem, userItem);
            playerActor.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                RefreshAfterUseItemChanged(playerActor);
            }

            Success = true;
        }

        private void ActionOfGetBackUpgItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (normNpc is not IMerchant merchant)
            {
                ScriptActionError(normNpc, playerActor, "当前NPC不是商人，无法取回升级武器", questActionInfo, ExecutionCode.GetBackUpgItem);
                Success = false;
                return;
            }

            merchant.GetBackupgWeapon(playerActor);
            Success = true;
        }

        private void ActionOfWriteWeaponName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (SystemShare.CustomItemMgr == null)
            {
                ScriptActionError(normNpc, playerActor, "自定义装备名称系统未初始化", questActionInfo, ExecutionCode.WriteWeaponName);
                Success = false;
                return;
            }

            int argCount = GetActionArgCount(questActionInfo);
            string firstArg = GetActionArg(questActionInfo, 0);
            string selectorArg = string.Empty;
            int nameStartIndex = 0;
            if (argCount > 0 && IsDirectRepairSelectorArg(firstArg))
            {
                selectorArg = firstArg;
                nameStartIndex = 1;
            }

            if (!TryGetUseOrSelectedItem(playerActor, selectorArg, ItemLocation.Weapon, out UserItem userItem, out int useItemIndex))
            {
                ScriptActionError(normNpc, playerActor, "未找到可自定义名称的装备", questActionInfo, ExecutionCode.WriteWeaponName);
                Success = false;
                return;
            }

            string itemName = ResolveScriptText(playerActor, GetJoinedArgs(questActionInfo, nameStartIndex)).Trim();
            SystemShare.CustomItemMgr.DelCustomItemName(userItem.MakeIndex, userItem.Index);
            if (!string.IsNullOrEmpty(itemName))
            {
                SystemShare.CustomItemMgr.AddCustomItemName(userItem.MakeIndex, userItem.Index, itemName);
                userItem.Desc[13] = 1;
            }
            else
            {
                userItem.Desc[13] = 0;
            }

            SystemShare.CustomItemMgr.SaveCustomItemName();
            playerActor.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                playerActor.SendMsg(Messages.RM_SENDUSEITEMS, 0, 0, 0, 0);
            }

            Success = true;
        }

        private void ActionOfChangeItemNameColor(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string selectorArg = GetActionArg(questActionInfo, 0);
            int colorIndex = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            if (!TryGetUseOrSelectedItem(playerActor, selectorArg, -2, out UserItem userItem, out int useItemIndex)
                || colorIndex < 0
                || colorIndex > byte.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeItems);
                Success = false;
                return;
            }

            if (colorIndex == 0)
            {
                userItem.ColorR = 0;
                userItem.ColorG = 0;
                userItem.ColorB = 0;
            }
            else
            {
                SetUserItemNameColor(userItem, colorIndex);
            }

            playerActor.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                playerActor.SendMsg(Messages.RM_SENDUSEITEMS, 0, 0, 0, 0);
            }

            Success = true;
        }

        private static void SetUserItemNameColor(UserItem userItem, int colorIndex)
        {
            int rgb = ItemNameColorPalette[colorIndex];
            userItem.ColorR = (byte)((rgb >> 16) & 0xFF);
            userItem.ColorG = (byte)((rgb >> 8) & 0xFF);
            userItem.ColorB = (byte)(rgb & 0xFF);
        }

        private void ActionOfBindBagItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string selectorArg = GetActionArg(questActionInfo, 0);
            int bindState = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            if (!TryGetUseOrSelectedItem(playerActor, selectorArg, -2, out UserItem userItem, out int useItemIndex)
                || (bindState != 0 && bindState != 1))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.BindbagItem);
                Success = false;
                return;
            }

            RemoveItemBind(SystemShare.ItemBindAccount, userItem);
            RemoveItemBind(SystemShare.ItemBindIPaddr, userItem);
            if (bindState == 1)
            {
                SetItemBind(SystemShare.ItemBindChrName, userItem, playerActor.ChrName);
            }
            else
            {
                RemoveItemBind(SystemShare.ItemBindChrName, userItem);
            }

            SystemShare.SaveItemBindAccount();
            SystemShare.SaveItemBindIPaddr();
            SystemShare.SaveItemBindChrName();
            playerActor.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                playerActor.SendMsg(Messages.RM_SENDUSEITEMS, 0, 0, 0, 0);
            }

            Success = true;
        }

        private void ActionOfSetItemState(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string selectorArg = GetActionArg(questActionInfo, 0);
            string stateArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            if (!TryGetUseOrSelectedItem(playerActor, selectorArg, -2, out UserItem userItem, out int useItemIndex))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetItemState);
                Success = false;
                return;
            }

            int stateMask;
            if (string.IsNullOrWhiteSpace(stateArg))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetItemState);
                Success = false;
                return;
            }

            if (IsClearItemStateArg(stateArg))
            {
                stateMask = 0;
            }
            else
            {
                int stateType = ResolveScriptInt(playerActor, stateArg, int.MinValue);
                if (!SystemShare.TryGetItemStateFlag(stateType, out int stateFlag))
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetItemState);
                    Success = false;
                    return;
                }

                string enabledArg = GetActionArg(questActionInfo, 2);
                if (string.IsNullOrWhiteSpace(enabledArg))
                {
                    stateMask = SystemShare.GetItemState(userItem) | stateFlag;
                }
                else if (TryResolveScriptBool(playerActor, enabledArg, out bool enabled))
                {
                    int currentState = SystemShare.GetItemState(userItem);
                    stateMask = enabled ? currentState | stateFlag : currentState & ~stateFlag;
                }
                else
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetItemState);
                    Success = false;
                    return;
                }
            }

            SystemShare.SetItemState(userItem, stateMask);
            SystemShare.SaveItemStateList();
            playerActor.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                playerActor.SendMsg(Messages.RM_SENDUSEITEMS, 0, 0, 0, 0);
            }

            Success = true;
        }

        private void ActionOfGiveStateItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string[] args = questActionInfo.Args ?? Array.Empty<string>();
            string itemName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int itemCount = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 8)), 1);
            if (string.IsNullOrWhiteSpace(itemName)
                || itemCount <= 0
                || !TryBuildItemStateMask(playerActor, questActionInfo, out int stateMask))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveStateItem);
                Success = false;
                return;
            }

            itemCount = Math.Min(itemCount, Grobal2.MaxBagItem - playerActor.ItemList.Count);
            if (itemCount <= 0)
            {
                ScriptActionError(normNpc, playerActor, "背包空间不足", questActionInfo, ExecutionCode.GiveStateItem);
                Success = false;
                return;
            }

            for (int i = 0; i < itemCount; i++)
            {
                UserItem userItem = null;
                if (!SystemShare.ItemSystem.CopyToUserItemFromName(itemName, ref userItem) || userItem == null || userItem.Index <= 0)
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveStateItem);
                    Success = false;
                    return;
                }

                SystemShare.SetItemState(userItem, stateMask);
                if (playerActor.AddItemToBag(userItem))
                {
                    playerActor.SendAddItem(userItem);
                }
                else
                {
                    SystemShare.SetItemState(userItem, 0);
                    Success = false;
                    return;
                }
            }

            SystemShare.SaveItemStateList();
            Success = true;
        }

        private static bool IsClearItemStateArg(string stateArg)
        {
            return string.Equals(stateArg, "CLEAR", StringComparison.OrdinalIgnoreCase)
                || string.Equals(stateArg, "ALL", StringComparison.OrdinalIgnoreCase)
                || string.Equals(stateArg, "NONE", StringComparison.OrdinalIgnoreCase);
        }

        private bool TryBuildItemStateMask(IPlayerActor playerActor, QuestActionInfo questActionInfo, out int stateMask)
        {
            stateMask = 0;
            bool hasState = false;
            for (int stateType = 0; stateType <= 6; stateType++)
            {
                string stateArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, stateType + 1));
                if (string.IsNullOrWhiteSpace(stateArg))
                {
                    continue;
                }

                int enabled = ResolveScriptInt(playerActor, stateArg, int.MinValue);
                if (enabled == int.MinValue)
                {
                    return false;
                }

                if (enabled == 0)
                {
                    hasState = true;
                    continue;
                }

                if (enabled != 1 || !SystemShare.TryGetItemStateFlag(stateType, out int stateFlag))
                {
                    return false;
                }

                stateMask |= stateFlag;
                hasState = true;
            }

            return hasState;
        }

        private static void SetItemBind(IList<ItemBind> itemBindList, UserItem userItem, string bindName)
        {
            if (itemBindList == null || userItem == null || string.IsNullOrEmpty(bindName))
            {
                return;
            }

            HUtil32.EnterCriticalSection(itemBindList);
            try
            {
                for (int i = 0; i < itemBindList.Count; i++)
                {
                    ItemBind itemBind = itemBindList[i];
                    if (itemBind != null && itemBind.nItemIdx == userItem.Index && itemBind.nMakeIdex == userItem.MakeIndex)
                    {
                        itemBind.sBindName = bindName;
                        return;
                    }
                }

                itemBindList.Insert(0, new ItemBind
                {
                    nItemIdx = userItem.Index,
                    nMakeIdex = userItem.MakeIndex,
                    sBindName = bindName
                });
            }
            finally
            {
                HUtil32.LeaveCriticalSection(itemBindList);
            }
        }

        private static int RemoveItemBind(IList<ItemBind> itemBindList, UserItem userItem)
        {
            if (itemBindList == null || userItem == null)
            {
                return 0;
            }

            int removeCount = 0;
            HUtil32.EnterCriticalSection(itemBindList);
            try
            {
                for (int i = itemBindList.Count - 1; i >= 0; i--)
                {
                    ItemBind itemBind = itemBindList[i];
                    if (itemBind != null && itemBind.nItemIdx == userItem.Index && itemBind.nMakeIdex == userItem.MakeIndex)
                    {
                        itemBindList.RemoveAt(i);
                        removeCount++;
                    }
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSection(itemBindList);
            }

            return removeCount;
        }

        private static bool IsRefineWeaponValue(int value)
        {
            return value >= 0 && value <= byte.MaxValue;
        }

        private void ActionOfChangeItemValue(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nWhere = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            int nValType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            string method = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2));
            int nPoint = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), int.MinValue);
            if (nWhere < -1 || nWhere >= playerActor.UseItems.Length || nValType < 0 || nValType > 14 || nPoint < 0 || !IsChangeItemValueOperator(method))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeItemvalue);
                Success = false;
                return;
            }

            bool useItem = nWhere >= 0;
            UserItem userItem = useItem ? playerActor.UseItems[nWhere] : GetSelectedDlgItem(playerActor);
            if (userItem == null || userItem.Index <= 0)
            {
                ScriptActionError(normNpc, playerActor, "未找到指定装备", questActionInfo, ExecutionCode.ChangeItemvalue);
                Success = false;
                return;
            }

            if (nValType == 14)
            {
                long changeValue = (long)nPoint * 1000;
                long newValue = CalculateChangedItemValue(userItem.DuraMax, method, changeValue);
                userItem.DuraMax = (ushort)ClampChangedItemValue(newValue, ushort.MaxValue);
                if (userItem.Dura > userItem.DuraMax)
                {
                    userItem.Dura = userItem.DuraMax;
                }
            }
            else
            {
                if (userItem.Desc == null || nValType >= userItem.Desc.Length)
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeItemvalue);
                    Success = false;
                    return;
                }

                long newValue = CalculateChangedItemValue(userItem.Desc[nValType], method, nPoint);
                userItem.Desc[nValType] = (byte)ClampChangedItemValue(newValue, byte.MaxValue);
            }

            playerActor.SendUpdateItem(userItem);
            if (useItem)
            {
                RefreshAfterUseItemChanged(playerActor);
            }
        }

        private void ActionOfClearStoneUpgrade(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nWhere = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            if (nWhere < -1 || nWhere >= playerActor.UseItems.Length)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearStoneUpgrade);
                Success = false;
                return;
            }

            UserItem userItem = nWhere == -1 ? GetSelectedDlgItem(playerActor) : playerActor.UseItems[nWhere];
            if (userItem == null || userItem.Index <= 0 || userItem.Desc == null || userItem.Desc.Length <= 0)
            {
                ScriptActionError(normNpc, playerActor, "未找到指定装备", questActionInfo, ExecutionCode.ClearStoneUpgrade);
                Success = false;
                return;
            }

            Array.Clear(userItem.Desc, 0, userItem.Desc.Length);
            playerActor.SendUpdateItem(userItem);
            if (nWhere >= 0)
            {
                RefreshAfterUseItemChanged(playerActor);
            }

            Success = true;
        }

        private void ActionOfSetItemsLight(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ExecutionCode commandCode = (ExecutionCode)questActionInfo.nCmdCode;
            int nWhere = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            int nLight = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            if (nWhere < 0 || nWhere >= playerActor.UseItems.Length || nLight < 0 || nLight > 2)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, commandCode);
                Success = false;
                return;
            }

            if (nWhere == ItemLocation.Dress || nWhere == ItemLocation.Weapon || nWhere == ItemLocation.Helmet)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, commandCode);
                Success = false;
                return;
            }

            UserItem userItem = playerActor.UseItems[nWhere];
            if (userItem == null || userItem.Index <= 0)
            {
                ScriptActionError(normNpc, playerActor, "未找到指定装备", questActionInfo, commandCode);
                Success = false;
                return;
            }

            playerActor.DressEffType = (byte)nLight;
            playerActor.FeatureChanged();
            Success = true;
        }

        private void ActionOfChangeItemDura(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string selectorArg = GetActionArg(questActionInfo, 0);
            string method = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int changeValue = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), int.MinValue);
            bool syncCurrent = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), 0) != 0;
            if (!IsChangeItemValueOperator(method) || changeValue < 0 || changeValue > 65000)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeItemDura);
                Success = false;
                return;
            }

            if (!TryGetUseOrSelectedItem(playerActor, selectorArg, -2, out UserItem userItem, out int useItemIndex))
            {
                ScriptActionError(normNpc, playerActor, "未找到指定装备", questActionInfo, ExecutionCode.ChangeItemDura);
                Success = false;
                return;
            }

            long newMaxDura = CalculateChangedItemValue(userItem.DuraMax, method, changeValue);
            userItem.DuraMax = (ushort)ClampChangedItemValue(newMaxDura, 65000);
            if (syncCurrent && userItem.Dura > userItem.DuraMax)
            {
                userItem.Dura = userItem.DuraMax;
            }

            playerActor.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                playerActor.SendMsg(normNpc, Messages.RM_DURACHANGE, (short)useItemIndex, userItem.Dura, userItem.DuraMax, 0);
                RefreshAfterUseItemChanged(playerActor);
            }

            Success = true;
        }

        private void ActionOfGetDlgItemValue(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nWhere = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            int nValType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            string resultVar = GetActionArg(questActionInfo, 2);
            if (nWhere < -1 || nWhere >= playerActor.UseItems.Length || nValType < 0 || nValType > 14 || string.IsNullOrWhiteSpace(resultVar))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetDlgItemValue);
                Success = false;
                return;
            }

            UserItem userItem = nWhere == -1 ? GetSelectedDlgItem(playerActor) : playerActor.UseItems[nWhere];
            if (userItem == null || userItem.Index <= 0)
            {
                ScriptActionError(normNpc, playerActor, "未找到指定装备", questActionInfo, ExecutionCode.GetDlgItemValue);
                Success = false;
                return;
            }

            int value;
            if (nValType == 14)
            {
                value = HUtil32.Round(userItem.DuraMax / 1000.0);
            }
            else if (userItem.Desc != null && nValType < userItem.Desc.Length)
            {
                value = userItem.Desc[nValType];
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GetDlgItemValue);
                Success = false;
                return;
            }

            if (!SetScriptVariable(playerActor, resultVar, value.ToString()))
            {
                ScriptActionError(normNpc, playerActor, "无法保存物品属性变量", questActionInfo, ExecutionCode.GetDlgItemValue);
                Success = false;
            }
        }

        private void ActionOfAddFunItemDura(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string addArg = GetActionArg(questActionInfo, 0);
            int addCount = string.IsNullOrWhiteSpace(addArg)
                ? 1
                : ResolveScriptInt(playerActor, ResolveScriptText(playerActor, addArg), -1);
            UserItem userItem = playerActor.StdModeFunItem;
            StdItem stdItem = userItem == null ? null : SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (addCount <= 0 || userItem == null || userItem.Index <= 0 || !playerActor.ItemList.Contains(userItem) || !IsAddFunItemDuraTarget(stdItem))
            {
                ScriptActionError(normNpc, playerActor, "未找到刚使用的限次函数物品", questActionInfo, ExecutionCode.AddFunItemDura);
                Success = false;
                return;
            }

            long addDura = (long)addCount * 1000;
            long maxDura = userItem.DuraMax > 0 ? userItem.DuraMax : ushort.MaxValue;
            userItem.Dura = (ushort)Math.Min(maxDura, userItem.Dura + addDura);
        }

        private static bool IsAddFunItemDuraTarget(StdItem stdItem)
        {
            if (stdItem == null)
            {
                return false;
            }

            return (stdItem.StdMode == 31 && stdItem.SpecialPwr == 1)
                || (stdItem.StdMode == 2 && (stdItem.Shape == 1 || stdItem.Shape == 3 || stdItem.Shape == 5 || stdItem.Shape == 9));
        }

        private void ActionOfChangeUseItemStarsLevel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nWhere = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            string method = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int nPoint = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), int.MinValue);
            if (!IsChangeItemValueOperator(method) || nPoint < 0 || nPoint > byte.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeUseItemStarsLevel);
                Success = false;
                return;
            }

            if (!TryGetUseOrSelectedUpgradeCountItem(playerActor, nWhere, out UserItem userItem, out int useItemIndex)
                || !ChangeItemUpgradeCount(userItem, method, nPoint))
            {
                ScriptActionError(normNpc, playerActor, "未找到可调整升级次数的物品", questActionInfo, ExecutionCode.ChangeUseItemStarsLevel);
                Success = false;
                return;
            }

            playerActor.SendUpdateItem(userItem);
            if (useItemIndex >= 0)
            {
                RefreshAfterUseItemChanged(playerActor);
            }
        }

        private void ActionOfChangeBagItemStarsLevel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string selector = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string method = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int nPoint = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), int.MinValue);
            if (!IsChangeItemValueOperator(method) || nPoint < 0 || nPoint > byte.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeBagItemStarsLevel);
                Success = false;
                return;
            }

            if (!TryGetBagUpgradeCountItem(playerActor, selector, out UserItem userItem)
                || !ChangeItemUpgradeCount(userItem, method, nPoint))
            {
                ScriptActionError(normNpc, playerActor, "未找到可调整升级次数的背包物品", questActionInfo, ExecutionCode.ChangeBagItemStarsLevel);
                Success = false;
                return;
            }

            playerActor.SendUpdateItem(userItem);
        }

        private bool TryGetUseOrSelectedUpgradeCountItem(IPlayerActor playerActor, int nWhere, out UserItem userItem, out int useItemIndex)
        {
            userItem = null;
            useItemIndex = -1;
            if (nWhere == -1)
            {
                userItem = GetSelectedDlgItem(playerActor);
                return userItem != null && userItem.Index > 0;
            }

            if (nWhere >= 0 && nWhere < playerActor.UseItems.Length)
            {
                userItem = playerActor.UseItems[nWhere];
                useItemIndex = nWhere;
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
                || string.Equals(selector, "SELECTED", StringComparison.OrdinalIgnoreCase))
            {
                userItem = GetSelectedDlgItem(playerActor);
                return userItem != null && userItem.Index > 0;
            }

            int itemSelector = ResolveScriptInt(playerActor, selector, int.MinValue);
            if (itemSelector == -1)
            {
                userItem = GetSelectedDlgItem(playerActor);
                return userItem != null && userItem.Index > 0;
            }

            if (itemSelector >= 0)
            {
                if (itemSelector < playerActor.ItemList.Count)
                {
                    userItem = playerActor.ItemList[itemSelector];
                    return userItem != null && userItem.Index > 0;
                }

                for (int i = 0; i < playerActor.ItemList.Count; i++)
                {
                    UserItem bagItem = playerActor.ItemList[i];
                    if (bagItem != null && bagItem.MakeIndex == itemSelector)
                    {
                        userItem = bagItem;
                        return userItem.Index > 0;
                    }
                }

                return false;
            }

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

        private static bool ChangeItemUpgradeCount(UserItem userItem, string method, int nPoint)
        {
            if (userItem?.Desc == null || userItem.Desc.Length <= ItemUpgradeCountDescIndex)
            {
                return false;
            }

            long newValue = CalculateChangedItemValue(userItem.Desc[ItemUpgradeCountDescIndex], method, nPoint);
            userItem.Desc[ItemUpgradeCountDescIndex] = (byte)ClampChangedItemValue(newValue, byte.MaxValue);
            return true;
        }

        private static bool IsChangeItemValueOperator(string value)
        {
            return value is "+" or "-" or "=";
        }

        private static long CalculateChangedItemValue(long currentValue, string method, long changeValue)
        {
            return method switch
            {
                "+" => currentValue + changeValue,
                "-" => currentValue - changeValue,
                "=" => changeValue,
                _ => currentValue
            };
        }

        private static long ClampChangedItemValue(long value, long maxValue)
        {
            if (value < 0)
            {
                return 0;
            }

            if (value > maxValue)
            {
                return maxValue;
            }

            return value;
        }

        private static void RefreshAfterUseItemChanged(IPlayerActor playerActor)
        {
            playerActor.RecalcAbilitys();
            playerActor.SendMsg(Messages.RM_ABILITY, 0, 0, 0, 0);
            playerActor.SendMsg(Messages.RM_SUBABILITY, 0, 0, 0, 0);
        }

        private bool TryGetRepairTargetItem(IPlayerActor playerActor, string selectorArg, out UserItem userItem, out int useItemIndex)
        {
            userItem = null;
            useItemIndex = -1;
            if (TryResolveRepairItemSelector(playerActor, selectorArg, out int selector))
            {
                if (selector == -1)
                {
                    userItem = GetSelectedDlgItem(playerActor);
                    return userItem != null && userItem.Index > 0;
                }

                if (selector >= 0 && selector < playerActor.UseItems.Length)
                {
                    userItem = playerActor.UseItems[selector];
                    useItemIndex = selector;
                    return userItem != null && userItem.Index > 0;
                }

                return false;
            }

            userItem = GetSelectedDlgItem(playerActor);
            return userItem != null && userItem.Index > 0;
        }

        private bool TryGetUseOrSelectedItem(IPlayerActor playerActor, string selectorArg, int defaultUseItemIndex, out UserItem userItem, out int useItemIndex)
        {
            userItem = null;
            useItemIndex = -1;
            if (TryResolveRepairItemSelector(playerActor, selectorArg, out int selector))
            {
                if (selector == -1)
                {
                    userItem = GetSelectedDlgItem(playerActor);
                    return userItem != null && userItem.Index > 0;
                }

                if (selector >= 0 && selector < playerActor.UseItems.Length)
                {
                    userItem = playerActor.UseItems[selector];
                    useItemIndex = selector;
                    return userItem != null && userItem.Index > 0;
                }

                return false;
            }

            if (defaultUseItemIndex >= 0 && defaultUseItemIndex < playerActor.UseItems.Length)
            {
                userItem = playerActor.UseItems[defaultUseItemIndex];
                useItemIndex = defaultUseItemIndex;
                return userItem != null && userItem.Index > 0;
            }

            return false;
        }

        private bool TryResolveRepairItemSelector(IPlayerActor playerActor, string value, out int selector)
        {
            selector = -1;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string resolvedValue = GetLineVariableText(playerActor, value);
            if (string.IsNullOrWhiteSpace(resolvedValue))
            {
                resolvedValue = value;
            }
            resolvedValue = resolvedValue.Trim();

            if (string.Equals(resolvedValue, "OK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolvedValue, "DLG", StringComparison.OrdinalIgnoreCase)
                || string.Equals(resolvedValue, "SELECTED", StringComparison.OrdinalIgnoreCase))
            {
                selector = -1;
                return true;
            }

            selector = ResolveScriptInt(playerActor, resolvedValue, int.MinValue);
            return selector != int.MinValue;
        }

        private static bool IsDirectRepairSelectorArg(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            value = value.Trim();
            return HUtil32.IsStringNumber(value)
                || string.Equals(value, "OK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "DLG", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "SELECTED", StringComparison.OrdinalIgnoreCase);
        }

        private static int GetActionArgCount(QuestActionInfo questActionInfo)
        {
            if (questActionInfo.Args != null)
            {
                return questActionInfo.Args.Length;
            }

            int count = 0;
            if (!string.IsNullOrEmpty(questActionInfo.sParam1))
            {
                count = 1;
            }
            if (!string.IsNullOrEmpty(questActionInfo.sParam2))
            {
                count = 2;
            }
            if (!string.IsNullOrEmpty(questActionInfo.sParam3))
            {
                count = 3;
            }
            if (!string.IsNullOrEmpty(questActionInfo.sParam4))
            {
                count = 4;
            }
            if (!string.IsNullOrEmpty(questActionInfo.sParam5))
            {
                count = 5;
            }
            if (!string.IsNullOrEmpty(questActionInfo.sParam6))
            {
                count = 6;
            }

            return count;
        }

        private int GetScriptRepairCost(INormNpc normNpc, IPlayerActor playerActor, UserItem userItem, bool superRepair)
        {
            if (userItem == null || userItem.Index <= 0 || userItem.DuraMax <= userItem.Dura)
            {
                return -1;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem == null || stdItem.StdMode == 43)
            {
                return -1;
            }

            IMerchant merchant = normNpc as IMerchant;
            if (merchant != null)
            {
                if (superRepair && !merchant.IsSupRepair)
                {
                    return -1;
                }

                if (!superRepair && !merchant.IsRepair)
                {
                    return -1;
                }
            }

            int userPrice = GetScriptUserPrice(normNpc, playerActor, GetScriptUserItemPrice(merchant, userItem));
            if (superRepair)
            {
                userPrice *= Math.Max(1, SystemShare.Config.SuperRepairPriceRate);
            }

            if (userPrice <= 0)
            {
                return -1;
            }

            if (userItem.DuraMax > 0)
            {
                return HUtil32.Round(userPrice / 3.0 / userItem.DuraMax * (userItem.DuraMax - userItem.Dura));
            }

            return userPrice;
        }

        private int GetScriptUserPrice(INormNpc normNpc, IPlayerActor playerActor, double itemPrice)
        {
            IMerchant merchant = normNpc as IMerchant;
            int priceRate = merchant?.PriceRate ?? 100;
            if (merchant?.CastleMerchant == true && normNpc.Castle != null && normNpc.Castle.IsMasterGuild(playerActor.MyGuild))
            {
                int castleMemberPriceRate = Math.Max(60, HUtil32.Round(priceRate * (SystemShare.Config.CastleMemberPriceRate / 100.0)));
                return HUtil32.Round(itemPrice / 100.0 * castleMemberPriceRate);
            }

            return HUtil32.Round(itemPrice / 100.0 * priceRate);
        }

        private double GetScriptUserItemPrice(IMerchant merchant, UserItem userItem)
        {
            double itemPrice = GetScriptItemBasePrice(merchant, userItem.Index);
            if (itemPrice <= 0)
            {
                return itemPrice;
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (stdItem == null || stdItem.StdMode <= 4 || stdItem.DuraMax <= 0 || userItem.DuraMax <= 0)
            {
                return itemPrice;
            }

            double duraPrice;
            switch (stdItem.StdMode)
            {
                case 40:
                    if (userItem.Dura <= userItem.DuraMax)
                    {
                        duraPrice = itemPrice / 2.0 / userItem.DuraMax * (userItem.DuraMax - userItem.Dura);
                        return Math.Max(2, HUtil32.Round(itemPrice - duraPrice));
                    }

                    return itemPrice + HUtil32.Round(itemPrice / userItem.DuraMax * 2.0 * (userItem.DuraMax - userItem.Dura));
                case 43:
                    int duraMax = Math.Max((int)userItem.DuraMax, 10000);
                    if (userItem.Dura <= duraMax)
                    {
                        duraPrice = itemPrice / 2.0 / duraMax * (duraMax - userItem.Dura);
                        return Math.Max(2, HUtil32.Round(itemPrice - duraPrice));
                    }

                    return itemPrice + HUtil32.Round(itemPrice / duraMax * 1.3 * (duraMax - userItem.Dura));
                default:
                    int addValue = 0;
                    for (int i = 0; i < 8; i++)
                    {
                        if (stdItem.StdMode == 5 || stdItem.StdMode == 6)
                        {
                            if (i == 6 && GetUserItemDesc(userItem, i) > 10)
                            {
                                addValue += (GetUserItemDesc(userItem, i) - 10) * 2;
                            }
                            else
                            {
                                addValue += GetUserItemDesc(userItem, i);
                            }
                        }
                        else
                        {
                            addValue += GetUserItemDesc(userItem, i);
                        }
                    }

                    if (addValue > 0)
                    {
                        itemPrice = itemPrice / 5 * addValue;
                    }

                    itemPrice = HUtil32.Round(itemPrice / stdItem.DuraMax * userItem.DuraMax);
                    duraPrice = itemPrice / 2.0 / userItem.DuraMax * (userItem.DuraMax - userItem.Dura);
                    return Math.Max(2, HUtil32.Round(itemPrice - duraPrice));
            }
        }

        private static double GetScriptItemBasePrice(IMerchant merchant, ushort itemIndex)
        {
            if (merchant?.ItemPriceList != null)
            {
                for (int i = 0; i < merchant.ItemPriceList.Count; i++)
                {
                    ItemPrice itemPrice = merchant.ItemPriceList[i];
                    if (itemPrice.wIndex == itemIndex)
                    {
                        return itemPrice.nPrice;
                    }
                }
            }

            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(itemIndex);
            return stdItem?.Price ?? 0;
        }

        private static int GetUserItemDesc(UserItem userItem, int index)
        {
            if (userItem?.Desc == null || index < 0 || index >= userItem.Desc.Length)
            {
                return 0;
            }

            return userItem.Desc[index];
        }

        private void ActionOfUpgradeItemsEx(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nAddPoint;
            int nWhere = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            int nValType = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            int nRate = HUtil32.StrToInt(questActionInfo.sParam3, -1);
            int nPoint = HUtil32.StrToInt(questActionInfo.sParam4, -1);
            int nUpgradeItemStatus = HUtil32.StrToInt(questActionInfo.sParam5, -1);
            if (nValType < 0 || nValType > 14 || nWhere < 0 || nWhere > playerActor.UseItems.Length || nRate < 0 || nPoint < 0 || nPoint > 255)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.UpgradeItemSex);
                return;
            }
            UserItem userItem = playerActor.UseItems[nWhere];
            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
            if (userItem.Index <= 0 || stdItem == null)
            {
                if (SystemShare.Config.ShowScriptItemMsg)
                {
                    playerActor.SysMsg("你身上没有戴指定物品!!!", MsgColor.Red, MsgType.Hint);
                }
                return;
            }
            int nRatePoint = SystemShare.RandomNumber.Random(nRate * 10);
            nPoint = HUtil32._MAX(1, SystemShare.RandomNumber.Random(nPoint));
            if (!(nRatePoint >= 0 && nRatePoint <= 10))
            {
                switch (nUpgradeItemStatus)
                {
                    case 0:
                        playerActor.SysMsg("装备升级未成功!!!", MsgColor.Red, MsgType.Hint);
                        break;
                    case 1:
                        playerActor.SendDelItems(userItem);
                        userItem.Index = 0;
                        playerActor.SysMsg("装备破碎!!!", MsgColor.Red, MsgType.Hint);
                        break;
                    case 2:
                        playerActor.SysMsg("装备升级失败，装备属性恢复默认!!!", MsgColor.Red, MsgType.Hint);
                        if (nValType != 14)
                        {
                            userItem.Desc[nValType] = 0;
                        }
                        break;
                }
                return;
            }
            if (nValType == 14)
            {
                nAddPoint = nPoint * 1000;
                if (userItem.DuraMax + nAddPoint > ushort.MaxValue)
                {
                    nAddPoint = ushort.MaxValue - userItem.DuraMax;
                }
                userItem.DuraMax = (ushort)(userItem.DuraMax + nAddPoint);
            }
            else
            {
                nAddPoint = nPoint;
                if (userItem.Desc[nValType] + nAddPoint > byte.MaxValue)
                {
                    nAddPoint = byte.MaxValue - userItem.Desc[nValType];
                }
                userItem.Desc[nValType] = (byte)(userItem.Desc[nValType] + nAddPoint);
            }
            playerActor.SendUpdateItem(userItem);
            playerActor.SysMsg("装备升级成功", MsgColor.Green, MsgType.Hint);
            playerActor.SysMsg(stdItem.Name + ": " + userItem.Dura + '/' + userItem.DuraMax + '-' + userItem.Desc[0] + '/' + userItem.Desc[1] + '/' + userItem.Desc[2] + '/' + userItem.Desc[3] + '/' + userItem.Desc[4] + '/' + userItem.Desc[5] + '/' + userItem.Desc[6] + '/' + userItem.Desc[7] + '/' + userItem.Desc[8] + '/' + userItem.Desc[9] + '/' + userItem.Desc[ItemAttr.WeaponUpgrade] + '/' + userItem.Desc[11] + '/' + userItem.Desc[12] + '/' + userItem.Desc[13], MsgColor.Blue, MsgType.Hint);
        }

        /// <summary>
        /// 声明变量
        /// VAR 数据类型(Integer String) 类型(HUMAN GUILD GLOBAL) 变量值
        /// </summary>
        private void ActionOfVar(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sName = string.Empty;
            const string sVarFound = "变量{0}已存在，变量类型:{1}";
            const string sVarTypeError = "变量类型错误，错误类型:{0} 当前支持类型(HUMAN、GUILD、GLOBAL)";
            string sType = questActionInfo.sParam2;
            string sVarName = questActionInfo.sParam3;
            string sVarValue = questActionInfo.sParam4;
            int nVarValue = HUtil32.StrToInt(questActionInfo.sParam4, 0);
            VarType varType = VarType.None;
            if (string.Compare(questActionInfo.sParam1, "Integer", StringComparison.OrdinalIgnoreCase) == 0)
            {
                varType = VarType.Integer;
            }
            if (string.Compare(questActionInfo.sParam1, "String", StringComparison.OrdinalIgnoreCase) == 0)
            {
                varType = VarType.String;
            }
            if (string.IsNullOrEmpty(sType) || string.IsNullOrEmpty(sVarName) || varType == VarType.None)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Var);
                return;
            }
            if (string.Compare(questActionInfo.sParam1, "Integer", StringComparison.OrdinalIgnoreCase) == 0)
            {
                varType = VarType.Integer;
            }
            if (string.Compare(questActionInfo.sParam1, "String", StringComparison.OrdinalIgnoreCase) == 0)
            {
                varType = VarType.String;
            }
            if (string.IsNullOrEmpty(sType) || string.IsNullOrEmpty(sVarName) || varType == VarType.None)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Var);
                return;
            }
            DynamicVar dynamicVar = new DynamicVar();
            dynamicVar.Name = sVarName;
            dynamicVar.VarType = varType;
            dynamicVar.Internet = nVarValue;
            dynamicVar.String = sVarValue;
            bool boFoundVar = false;
            Dictionary<string, DynamicVar> dynamicVarList = GetDynamicVarMap(playerActor, sType, ref sName);
            if (dynamicVarList == null)
            {
                Dispose(dynamicVar);
                ScriptActionError(normNpc, playerActor, string.Format(sVarTypeError, sType), questActionInfo, ExecutionCode.Var);
                return;
            }
            if (dynamicVarList.ContainsKey(sVarName))
            {
                boFoundVar = true;
            }
            if (!boFoundVar)
            {
                dynamicVarList.Add(sVarName, dynamicVar);
            }
            else
            {
                ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sVarName, sType), questActionInfo, ExecutionCode.Var);
            }
        }

        /// <summary>
        /// 读取变量值
        /// LOADVAR 变量类型 变量名 文件名
        /// </summary>
        private void ActionOfLoadVar(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sName = string.Empty;
            const string sVarFound = "变量{0}不存在，变量类型:{1}";
            const string sVarTypeError = "变量类型错误，错误类型:{0} 当前支持类型(HUMAN、GUILD、GLOBAL)";
            string sType = questActionInfo.sParam1;
            string sVarName = questActionInfo.sParam2;
            string sFileName = ResolveEnvirFilePath(normNpc, NormalizeScriptFileName(GetLineVariableText(playerActor, questActionInfo.sParam3)));
            if (string.IsNullOrEmpty(sType) || string.IsNullOrEmpty(sVarName) || string.IsNullOrEmpty(sFileName) || !File.Exists(sFileName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.LoadVar);
                return;
            }
            bool boFoundVar = false;
            Dictionary<string, DynamicVar> dynamicVarList = GetDynamicVarMap(playerActor, sType, ref sName);
            if (dynamicVarList == null)
            {
                ScriptActionError(normNpc, playerActor, string.Format(sVarTypeError, sType), questActionInfo, ExecutionCode.Var);
                return;
            }
            ConfFile iniFile = new ConfFile(sFileName);
            iniFile.Load();
            if (dynamicVarList.TryGetValue(sVarName, out DynamicVar dynamicVar))
            {
                if (dynamicVar.VarType == VarType.Integer)
                {
                    if (iniFile.TryReadInteger(sName, sVarName, out int intValue))
                    {
                        dynamicVar.Internet = intValue;
                        dynamicVar.String = intValue.ToString();
                        boFoundVar = true;
                    }
                }
                else if (iniFile.TryReadString(sName, sVarName, out string strValue))
                {
                    dynamicVar.String = strValue;
                    dynamicVar.Internet = HUtil32.StrToInt(strValue, 0);
                    boFoundVar = true;
                }
            }
            else
            {
                if (iniFile.TryReadInteger(sName, sVarName, out int intValue))
                {
                    dynamicVarList.Add(sVarName, new DynamicVar()
                    {
                        Name = sVarName,
                        Internet = intValue,
                        String = intValue.ToString(),
                        VarType = VarType.Integer
                    });
                    boFoundVar = true;
                }
                else if (iniFile.TryReadString(sName, sVarName, out string strValue))
                {
                    dynamicVarList.Add(sVarName, new DynamicVar()
                    {
                        Name = sVarName,
                        String = strValue,
                        Internet = HUtil32.StrToInt(strValue, 0),
                        VarType = VarType.String
                    });
                    boFoundVar = true;
                }
            }
            if (!boFoundVar)
            {
                ScriptActionError(normNpc, playerActor, string.Format(sVarFound, sVarName, sType), questActionInfo, ExecutionCode.LoadVar);
            }
        }

        private sealed class SortVarListEntry
        {
            public string Name { get; set; }

            public int Value { get; set; }

            public int Order { get; set; }
        }

        /// <summary>
        /// 自定义变量按变量值大小排序
        /// SortVarToList 自定义变量名 自定义变量文件路径 排序后列表路径 降序或升序(0-1) 保存格式(0-1)
        /// </summary>
        private void ActionOfActVarList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string varName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string sourceFile = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            string targetFile = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2));
            int sortMode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), 0);
            int saveMode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), 0);
            if (string.IsNullOrEmpty(varName) || string.IsNullOrEmpty(sourceFile) || string.IsNullOrEmpty(targetFile))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ActvarList);
                return;
            }

            string sourcePath = ResolveEnvirFilePath(normNpc, sourceFile);
            if (!File.Exists(sourcePath))
            {
                ScriptActionError(normNpc, playerActor, "变量文件不存在", questActionInfo, ExecutionCode.ActvarList);
                return;
            }

            List<SortVarListEntry> entries = LoadSortVarListEntries(sourcePath, varName);
            entries.Sort((left, right) =>
            {
                int result = sortMode == 0
                    ? right.Value.CompareTo(left.Value)
                    : left.Value.CompareTo(right.Value);
                return result != 0 ? result : left.Order.CompareTo(right.Order);
            });

            string targetPath = ResolveEnvirFilePath(normNpc, targetFile);
            EnsureParentDirectory(targetPath);
            using StringList saveList = new StringList(entries.Count <= 0 ? 10 : entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                SortVarListEntry entry = entries[i];
                saveList.AppendText(saveMode == 1 ? $"{entry.Name} {entry.Value}" : entry.Name);
            }
            saveList.SaveToFile(targetPath);
            Success = true;
        }

        /// <summary>
        /// SortHumVarToList 变量名 保存路径 排序模式(0=升序,1=降序) [名字路径]
        /// </summary>
        private void ActionOfSortHumVarToList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string varName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string targetFile = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int sortMode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            string nameFile = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3));
            if (string.IsNullOrEmpty(varName) || string.IsNullOrEmpty(targetFile))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SortHumVarToList);
                return;
            }

            List<SortVarListEntry> entries = LoadOnlineHumVarListEntries(varName);
            SortHumVarListEntries(entries, sortMode);
            SaveSortVarListEntries(ResolveEnvirFilePath(normNpc, targetFile), entries, true);
            if (!string.IsNullOrEmpty(nameFile))
            {
                SaveSortVarListEntries(ResolveEnvirFilePath(normNpc, nameFile), entries, false);
            }
            Success = true;
        }

        /// <summary>
        /// SortHumVarToListEx 变量名 变量路径 排序模式(0=升序,1=降序) 保存路径 保存模式(0=名字和值,1=只保存名字)
        /// </summary>
        private void ActionOfSortHumVarToListEx(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string varName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string sourceFile = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int sortMode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            string targetFile = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3));
            int saveMode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), 0);
            if (string.IsNullOrEmpty(varName) || string.IsNullOrEmpty(sourceFile) || string.IsNullOrEmpty(targetFile))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SortHumVarToListEx);
                return;
            }

            string sourcePath = ResolveEnvirFilePath(normNpc, sourceFile);
            if (!File.Exists(sourcePath))
            {
                ScriptActionError(normNpc, playerActor, "变量文件不存在", questActionInfo, ExecutionCode.SortHumVarToListEx);
                return;
            }

            List<SortVarListEntry> entries = LoadSortVarListEntries(sourcePath, varName);
            SortHumVarListEntries(entries, sortMode);
            SaveSortVarListEntries(ResolveEnvirFilePath(normNpc, targetFile), entries, saveMode != 1);
            Success = true;
        }

        private static List<SortVarListEntry> LoadOnlineHumVarListEntries(string varName)
        {
            List<SortVarListEntry> entries = new List<SortVarListEntry>();
            Dictionary<string, int> nameIndexMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (SystemShare.WorldEngine == null)
            {
                return entries;
            }

            foreach (IPlayerActor playObject in SystemShare.WorldEngine.GetPlayObjects())
            {
                if (playObject?.DynamicVarMap == null || string.IsNullOrWhiteSpace(playObject.ChrName))
                {
                    continue;
                }

                if (!playObject.DynamicVarMap.TryGetValue(varName, out DynamicVar dynamicVar) || dynamicVar == null)
                {
                    continue;
                }

                if (TryReadSortDynamicVarInt(dynamicVar, out int value))
                {
                    AddSortVarListEntry(entries, nameIndexMap, playObject.ChrName, value);
                }
            }

            return entries;
        }

        private static bool TryReadSortDynamicVarInt(DynamicVar dynamicVar, out int value)
        {
            value = 0;
            if (dynamicVar.VarType == VarType.Integer)
            {
                value = dynamicVar.Internet;
                return true;
            }

            if (dynamicVar.VarType == VarType.String)
            {
                return TryReadSortVarInt(dynamicVar.String, out value);
            }

            return false;
        }

        private static void SortHumVarListEntries(List<SortVarListEntry> entries, int sortMode)
        {
            bool descending = sortMode == 1;
            entries.Sort((left, right) =>
            {
                int result = descending
                    ? right.Value.CompareTo(left.Value)
                    : left.Value.CompareTo(right.Value);
                return result != 0 ? result : left.Order.CompareTo(right.Order);
            });
        }

        private static void SaveSortVarListEntries(string targetPath, List<SortVarListEntry> entries, bool includeValue)
        {
            EnsureParentDirectory(targetPath);
            using StringList saveList = new StringList(entries.Count <= 0 ? 10 : entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                SortVarListEntry entry = entries[i];
                saveList.AppendText(includeValue ? $"{entry.Name} {entry.Value}" : entry.Name);
            }
            saveList.SaveToFile(targetPath);
        }

        private static List<SortVarListEntry> LoadSortVarListEntries(string filePath, string varName)
        {
            using StringList loadList = new StringList();
            loadList.LoadFromFile(filePath);

            List<SortVarListEntry> entries = new List<SortVarListEntry>();
            Dictionary<string, int> nameIndexMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            string currentSection = string.Empty;
            for (int i = 0; i < loadList.Count; i++)
            {
                string line = RemoveSortVarComment(loadList[i]).Trim();
                if (string.IsNullOrEmpty(line))
                {
                    continue;
                }

                if (line[0] == '[')
                {
                    int sectionEnd = line.IndexOf(']');
                    if (sectionEnd > 0)
                    {
                        currentSection = line[1..sectionEnd].Trim();
                    }
                    continue;
                }

                if (TryReadSortVarIniLine(line, currentSection, varName, out string iniName, out int iniValue))
                {
                    AddSortVarListEntry(entries, nameIndexMap, iniName, iniValue);
                    continue;
                }

                if (TryReadSortVarPlainLine(line, out string plainName, out int plainValue))
                {
                    AddSortVarListEntry(entries, nameIndexMap, plainName, plainValue);
                }
            }

            return entries;
        }

        private static bool TryReadSortVarIniLine(string line, string currentSection, string varName, out string name, out int value)
        {
            name = string.Empty;
            value = 0;
            int equalIndex = line.IndexOf('=');
            if (equalIndex <= 0)
            {
                return false;
            }

            string key = line[..equalIndex].Trim();
            string rawValue = line[(equalIndex + 1)..].Trim();
            if (!TryReadSortVarInt(rawValue, out value))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(currentSection) && string.Equals(key, varName, StringComparison.OrdinalIgnoreCase))
            {
                name = currentSection;
                return true;
            }

            if (string.Equals(currentSection, varName, StringComparison.OrdinalIgnoreCase))
            {
                name = key;
                return !string.IsNullOrEmpty(name);
            }

            if (string.IsNullOrEmpty(currentSection))
            {
                name = key;
                return !string.IsNullOrEmpty(name);
            }

            return false;
        }

        private static bool TryReadSortVarPlainLine(string line, out string name, out int value)
        {
            name = string.Empty;
            value = 0;
            int splitIndex = line.IndexOf(':');
            if (splitIndex < 0)
            {
                splitIndex = line.IndexOf('\t');
            }
            if (splitIndex < 0)
            {
                splitIndex = line.IndexOf(' ');
            }
            if (splitIndex <= 0)
            {
                return false;
            }

            name = line[..splitIndex].Trim();
            string rawValue = line[(splitIndex + 1)..].Trim();
            return !string.IsNullOrEmpty(name) && TryReadSortVarInt(rawValue, out value);
        }

        private static bool TryReadSortVarInt(string text, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string numberText = text.Trim();
            int splitIndex = numberText.IndexOfAny([' ', '\t']);
            if (splitIndex > 0)
            {
                numberText = numberText[..splitIndex];
            }
            return int.TryParse(numberText, out value);
        }

        private static string RemoveSortVarComment(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return string.Empty;
            }

            int commentIndex = line.IndexOf(";;", StringComparison.Ordinal);
            if (commentIndex >= 0)
            {
                return line[..commentIndex];
            }
            return line;
        }

        private static void AddSortVarListEntry(List<SortVarListEntry> entries, Dictionary<string, int> nameIndexMap, string name, int value)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            if (nameIndexMap.TryGetValue(name, out int index))
            {
                entries[index].Value = value;
                return;
            }

            nameIndexMap[name] = entries.Count;
            entries.Add(new SortVarListEntry
            {
                Name = name.Trim(),
                Value = value,
                Order = entries.Count
            });
        }

        private void ActionOfClearNeedItems(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nNeed = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            if (nNeed < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearNeedItems);
                return;
            }
            StdItem stdItem;
            UserItem userItem;
            for (int i = playerActor.ItemList.Count - 1; i >= 0; i--)
            {
                userItem = playerActor.ItemList[i];
                stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
                if (stdItem != null && stdItem.Need == nNeed)
                {
                    playerActor.SendDelItems(userItem);
                    Dispose(userItem);
                    playerActor.ItemList.RemoveAt(i);
                }
            }
            for (int i = playerActor.StorageItemList.Count - 1; i >= 0; i--)
            {
                userItem = playerActor.StorageItemList[i];
                stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
                if (stdItem != null && stdItem.Need == nNeed)
                {
                    Dispose(userItem);
                    playerActor.StorageItemList.RemoveAt(i);
                }
            }
        }

        private void ActionOfClearMakeItems(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            UserItem userItem;
            string sItemName = questActionInfo.sParam1;
            int nMakeIndex = questActionInfo.nParam2;
            bool boMatchName = questActionInfo.sParam3 == "1";
            if (string.IsNullOrEmpty(sItemName) || nMakeIndex <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearMakeItems);
                return;
            }
            StdItem stdItem;
            for (int i = playerActor.ItemList.Count - 1; i >= 0; i--)
            {
                userItem = playerActor.ItemList[i];
                if (userItem.MakeIndex != nMakeIndex)
                {
                    continue;
                }
                stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
                if (!boMatchName || stdItem != null && string.Compare(stdItem.Name, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    playerActor.SendDelItems(userItem);
                    Dispose(userItem);
                    playerActor.ItemList.RemoveAt(i);
                }
            }
            for (int i = playerActor.StorageItemList.Count - 1; i >= 0; i--)
            {
                userItem = playerActor.ItemList[i];
                if (userItem.MakeIndex != nMakeIndex)
                {
                    continue;
                }
                stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
                if (!boMatchName || stdItem != null && string.Compare(stdItem.Name, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    Dispose(userItem);
                    playerActor.StorageItemList.RemoveAt(i);
                }
            }
            for (int i = 0; i < playerActor.UseItems.Length; i++)
            {
                userItem = playerActor.UseItems[i];
                if (userItem.MakeIndex != nMakeIndex)
                {
                    continue;
                }
                stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
                if (!boMatchName || stdItem != null && string.Compare(stdItem.Name, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    userItem.Index = 0;
                }
            }
        }

        private void ActionOfUnMaster(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (string.IsNullOrEmpty(playerActor.MasterName))
            {
                normNpc.GotoLable(playerActor, "@ExeMasterFail", false);
                return;
            }
            IPlayerActor poseHuman = (IPlayerActor)playerActor.GetPoseCreate();
            if (poseHuman == null)
            {
                normNpc.GotoLable(playerActor, "@UnMasterCheckDir", false);
            }
            if (poseHuman != null)
            {
                if ((string.IsNullOrEmpty(questActionInfo.sParam1)))
                {
                    if (poseHuman.Race != ActorRace.Play)
                    {
                        normNpc.GotoLable(playerActor, "@UnMasterTypeErr", false);
                        return;
                    }
                    if (poseHuman.GetPoseCreate() == playerActor)
                    {
                        if (playerActor.MasterName == poseHuman.ChrName)
                        {
                            if (playerActor.IsMaster)
                            {
                                normNpc.GotoLable(playerActor, "@UnIsMaster", false);
                                return;
                            }
                            if (playerActor.MasterName != poseHuman.ChrName)
                            {
                                normNpc.GotoLable(playerActor, "@UnMasterError", false);
                                return;
                            }
                            normNpc.GotoLable(playerActor, "@StartUnMaster", false);
                            normNpc.GotoLable(poseHuman, "@WateUnMaster", false);
                            return;
                        }
                    }
                }
            }
            // sREQUESTUNMARRY
            if (string.Compare(questActionInfo.sParam1, "REQUESTUNMASTER", StringComparison.OrdinalIgnoreCase) == 0)
            {
                string sMsg;
                if (string.IsNullOrEmpty(questActionInfo.sParam2))
                {
                    if (poseHuman != null)
                    {
                        playerActor.IsStartUnMaster = true;
                        if (playerActor.IsStartUnMaster && poseHuman.IsStartUnMaster)
                        {
                            sMsg = string.Format(MessageSettings.NPCSayUnMasterOKMsg, normNpc.ChrName, playerActor.ChrName, poseHuman.ChrName);
                            SystemShare.WorldEngine.SendBroadCastMsg(sMsg, MsgType.Say);
                            playerActor.MasterName = "";
                            poseHuman.MasterName = "";
                            playerActor.IsStartUnMaster = false;
                            poseHuman.IsStartUnMaster = false;
                            playerActor.RefShowName();
                            poseHuman.RefShowName();
                            normNpc.GotoLable(playerActor, "@UnMasterEnd", false);
                            normNpc.GotoLable(poseHuman, "@UnMasterEnd", false);
                        }
                        else
                        {
                            normNpc.GotoLable(playerActor, "@WateUnMaster", false);
                            normNpc.GotoLable(poseHuman, "@RevUnMaster", false);
                        }
                    }
                    return;
                }
                // 强行出师
                if (string.Compare(questActionInfo.sParam2, "FORCE", StringComparison.OrdinalIgnoreCase) == 0)
                {
                    sMsg = string.Format(MessageSettings.NPCSayForceUnMasterMsg, normNpc.ChrName, playerActor.ChrName, playerActor.MasterName);
                    SystemShare.WorldEngine.SendBroadCastMsg(sMsg, MsgType.Say);
                    poseHuman = SystemShare.WorldEngine.GetPlayObject(playerActor.MasterName);
                    if (poseHuman != null)
                    {
                        poseHuman.MasterName = "";
                        poseHuman.RefShowName();
                    }
                    else
                    {
                        //M2Share.UnForceMasterList.Add(playerActor.MasterName);
                        //M2Share.SaveUnForceMasterList();
                    }
                    playerActor.MasterName = "";
                    normNpc.GotoLable(playerActor, "@UnMasterEnd", false);
                    playerActor.RefShowName();
                }
            }
        }

        private void ActionOfSetMapMode(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sMapName = questActionInfo.sParam1;
            string sMapMode = questActionInfo.sParam2;
            string sParam1 = questActionInfo.sParam3;
            string sParam2 = questActionInfo.sParam4;
            IEnvirnoment envir = SystemShare.MapMgr.FindMap(sMapName);
            bool dayChanging = false;
            if (envir == null || string.IsNullOrEmpty(sMapMode))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetMapMode);
                return;
            }
            if (string.Compare(sMapMode, "SAFE", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.SafeArea = true;
                }
                else
                {
                    envir.Flag.SafeArea = false;
                }
            }
            else if (string.Compare(sMapMode, "DARK", StringComparison.OrdinalIgnoreCase) == 0)
            {
                bool enabled = !string.IsNullOrEmpty(sParam1);
                dayChanging = envir.Flag.boDarkness != enabled;
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boDarkness = true;
                }
                else
                {
                    envir.Flag.boDarkness = false;
                }
            }
            else if (string.Compare(sMapMode, "FIGHT", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.FightZone = true;
                }
                else
                {
                    envir.Flag.FightZone = false;
                }
            }
            else if (string.Compare(sMapMode, "FIGHT3", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.Fight3Zone = true;
                }
                else
                {
                    envir.Flag.Fight3Zone = false;
                }
            }
            else if (string.Compare(sMapMode, "DAY", StringComparison.OrdinalIgnoreCase) == 0)
            {
                bool enabled = !string.IsNullOrEmpty(sParam1);
                dayChanging = envir.Flag.DayLight != enabled;
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.DayLight = true;
                }
                else
                {
                    envir.Flag.DayLight = false;
                }
            }
            else if (string.Compare(sMapMode, "QUIZ", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boQUIZ = true;
                }
                else
                {
                    envir.Flag.boQUIZ = false;
                }
            }
            else if (string.Compare(sMapMode, "NORECONNECT", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boNORECONNECT = true;
                    envir.Flag.sNoReConnectMap = sParam1;
                }
                else
                {
                    envir.Flag.boNORECONNECT = false;
                }
            }
            else if (string.Compare(sMapMode, "MUSIC", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.Music = true;
                    envir.Flag.MusicId = HUtil32.StrToInt(sParam1, -1);
                }
                else
                {
                    envir.Flag.Music = false;
                }
            }
            else if (string.Compare(sMapMode, "EXPRATE", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boEXPRATE = true;
                    envir.Flag.ExpRate = HUtil32.StrToInt(sParam1, -1);
                }
                else
                {
                    envir.Flag.boEXPRATE = false;
                }
            }
            else if (string.Compare(sMapMode, "PKWINLEVEL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boPKWINLEVEL = true;
                    envir.Flag.nPKWINLEVEL = HUtil32.StrToInt(sParam1, -1);
                }
                else
                {
                    envir.Flag.boPKWINLEVEL = false;
                }
            }
            else if (string.Compare(sMapMode, "PKWINEXP", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boPKWINEXP = true;
                    envir.Flag.nPKWINEXP = HUtil32.StrToInt(sParam1, -1);
                }
                else
                {
                    envir.Flag.boPKWINEXP = false;
                }
            }
            else if (string.Compare(sMapMode, "PKLOSTLEVEL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boPKLOSTLEVEL = true;
                    envir.Flag.nPKLOSTLEVEL = HUtil32.StrToInt(sParam1, -1);
                }
                else
                {
                    envir.Flag.boPKLOSTLEVEL = false;
                }
            }
            else if (string.Compare(sMapMode, "PKLOSTEXP", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boPKLOSTEXP = true;
                    envir.Flag.nPKLOSTEXP = HUtil32.StrToInt(sParam1, -1);
                }
                else
                {
                    envir.Flag.boPKLOSTEXP = false;
                }
            }
            else if (string.Compare(sMapMode, "DECHP", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if ((!string.IsNullOrEmpty(sParam1)) && (!string.IsNullOrEmpty(sParam2)))
                {
                    envir.Flag.boDECHP = true;
                    envir.Flag.nDECHPTIME = HUtil32.StrToInt(sParam1, -1);
                    envir.Flag.nDECHPPOINT = HUtil32.StrToInt(sParam2, -1);
                }
                else
                {
                    envir.Flag.boDECHP = false;
                }
            }
            else if (string.Compare(sMapMode, "DECGAMEGOLD", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if ((!string.IsNullOrEmpty(sParam1)) && (!string.IsNullOrEmpty(sParam2)))
                {
                    envir.Flag.boDECGAMEGOLD = true;
                    envir.Flag.nDECGAMEGOLDTIME = HUtil32.StrToInt(sParam1, -1);
                    envir.Flag.nDECGAMEGOLD = HUtil32.StrToInt(sParam2, -1);
                }
                else
                {
                    envir.Flag.boDECGAMEGOLD = false;
                }
            }
            else if (string.Compare(sMapMode, "RUNHUMAN", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.RunHuman = true;
                }
                else
                {
                    envir.Flag.RunHuman = false;
                }
            }
            else if (string.Compare(sMapMode, "RUNMON", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.RunMon = true;
                }
                else
                {
                    envir.Flag.RunMon = false;
                }
            }
            else if (string.Compare(sMapMode, "NEEDHOLE", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boNEEDHOLE = true;
                }
                else
                {
                    envir.Flag.boNEEDHOLE = false;
                }
            }
            else if (string.Compare(sMapMode, "NORECALL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.NoReCall = true;
                }
                else
                {
                    envir.Flag.NoReCall = false;
                }
            }
            else if (string.Compare(sMapMode, "NOGUILDRECALL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.NoGuildReCall = true;
                }
                else
                {
                    envir.Flag.NoGuildReCall = false;
                }
            }
            else if (string.Compare(sMapMode, "NODEARRECALL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boNODEARRECALL = true;
                }
                else
                {
                    envir.Flag.boNODEARRECALL = false;
                }
            }
            else if (string.Compare(sMapMode, "NOMASTERRECALL", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.MasterReCall = true;
                }
                else
                {
                    envir.Flag.MasterReCall = false;
                }
            }
            else if (string.Compare(sMapMode, "NORANDOMMOVE", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boNORANDOMMOVE = true;
                }
                else
                {
                    envir.Flag.boNORANDOMMOVE = false;
                }
            }
            else if (string.Compare(sMapMode, "NODRUG", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boNODRUG = true;
                }
                else
                {
                    envir.Flag.boNODRUG = false;
                }
            }
            else if (string.Compare(sMapMode, "MINE", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.Mine = true;
                }
                else
                {
                    envir.Flag.Mine = false;
                }
            }
            else if (string.Compare(sMapMode, "MINE2", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boMINE2 = true;
                }
                else
                {
                    envir.Flag.boMINE2 = false;
                }
            }
            else if (string.Compare(sMapMode, "NOTHROWITEM", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.NoThrowItem = true;
                }
                else
                {
                    envir.Flag.NoThrowItem = false;
                }
            }
            else if (string.Compare(sMapMode, "NODROPITEM", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.NoDropItem = true;
                }
                else
                {
                    envir.Flag.NoDropItem = false;
                }
            }
            else if (string.Compare(sMapMode, "NOPOSITIONMOVE", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boNOPOSITIONMOVE = true;
                }
                else
                {
                    envir.Flag.boNOPOSITIONMOVE = false;
                }
            }
            else if (string.Compare(sMapMode, "NOHORSE", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.NoHorse = true;
                }
                else
                {
                    envir.Flag.NoHorse = false;
                }
            }
            else if (string.Compare(sMapMode, "NOCHAT", StringComparison.OrdinalIgnoreCase) == 0)
            {
                if (!string.IsNullOrEmpty(sParam1))
                {
                    envir.Flag.boNOCHAT = true;
                }
                else
                {
                    envir.Flag.boNOCHAT = false;
                }
            }

            if (dayChanging)
            {
                NotifyMapDayChanging(envir);
            }
        }

        private void ActionOfChangeWeather(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string firstArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string secondArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            string thirdArg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2));

            if (string.IsNullOrWhiteSpace(firstArg))
            {
                LogService.Debug("GOM兼容命令[CHANGEWEATHER]缺少天气模式，已安全忽略。");
                Success = true;
                return;
            }

            IEnvirnoment explicitMap = SystemShare.MapMgr.FindMap(firstArg);
            IEnvirnoment envir;
            string modeArg;
            string enabledArg;
            if (explicitMap != null)
            {
                envir = explicitMap;
                modeArg = secondArg;
                enabledArg = thirdArg;
            }
            else
            {
                envir = playerActor?.Envir ?? SystemShare.MapMgr.FindMap(playerActor?.MapName);
                modeArg = firstArg;
                enabledArg = secondArg;
            }

            if (envir == null || string.IsNullOrWhiteSpace(modeArg))
            {
                LogService.Debug($"GOM兼容命令[CHANGEWEATHER]未找到可用地图或天气模式[{questActionInfo.RawLine}]，已安全忽略。");
                Success = true;
                return;
            }

            if (!TryApplyChangeWeatherMode(envir, modeArg, enabledArg))
            {
                LogService.Debug($"GOM兼容命令[CHANGEWEATHER]暂不支持天气模式[{modeArg}]，已安全忽略。");
                Success = true;
                return;
            }

            NotifyMapDayChanging(envir);
            Success = true;
        }

        private static bool TryApplyChangeWeatherMode(IEnvirnoment envir, string modeArg, string enabledArg)
        {
            if (envir == null || string.IsNullOrWhiteSpace(modeArg))
            {
                return false;
            }

            bool enabled = true;
            if (!string.IsNullOrWhiteSpace(enabledArg) && !TryResolveScriptBool(enabledArg, out enabled))
            {
                return false;
            }

            string mode = modeArg.Trim();
            if (string.Equals(mode, "DAY", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "LIGHT", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "BRIGHT", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "2", StringComparison.OrdinalIgnoreCase))
            {
                envir.Flag.DayLight = enabled;
                if (enabled)
                {
                    envir.Flag.boDarkness = false;
                }
                return true;
            }

            if (string.Equals(mode, "DARK", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "NIGHT", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "1", StringComparison.OrdinalIgnoreCase))
            {
                envir.Flag.boDarkness = enabled;
                if (enabled)
                {
                    envir.Flag.DayLight = false;
                }
                return true;
            }

            if (string.Equals(mode, "NORMAL", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "AUTO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "CLEAR", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "CLOSE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "OFF", StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "0", StringComparison.OrdinalIgnoreCase))
            {
                envir.Flag.DayLight = false;
                envir.Flag.boDarkness = false;
                return true;
            }

            return false;
        }

        private void ActionOfChangeMapDesc(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapDesc = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0));
            int saveFlag = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, GetActionArg(questActionInfo, 1)), 0);
            if (string.IsNullOrWhiteSpace(mapDesc))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.PasteMap);
                Success = false;
                return;
            }

            IEnvirnoment envir = playerActor.Envir ?? SystemShare.MapMgr.FindMap(playerActor.MapName);
            if (envir == null)
            {
                ScriptActionError(normNpc, playerActor, "当前地图不存在", questActionInfo, ExecutionCode.PasteMap);
                Success = false;
                return;
            }

            if (saveFlag != 0 && !TrySaveMapDescription(envir.MapName, mapDesc))
            {
                ScriptActionError(normNpc, playerActor, "保存地图显示名失败", questActionInfo, ExecutionCode.PasteMap);
                Success = false;
                return;
            }

            envir.MapDesc = mapDesc;
            NotifyMapDescriptionChanged(envir);

            Success = true;
        }

        private void NotifyMapDescriptionChanged(IEnvirnoment envir)
        {
            if (envir == null)
            {
                return;
            }

            int nMusicid = envir.Flag.Music ? envir.Flag.MusicId : -1;
            IList<IPlayerActor> mapPlayers = GetMapPlayers(envir.MapName);
            for (int i = 0; i < mapPlayers.Count; i++)
            {
                IPlayerActor mapPlayer = mapPlayers[i];
                if (mapPlayer == null || mapPlayer.Death)
                {
                    continue;
                }

                mapPlayer.SendDefMessage(Messages.SM_MAPDESCRIPTION, nMusicid, 0, 0, 0, envir.MapDesc);
            }
        }

        private void NotifyMapDayChanging(IEnvirnoment envir)
        {
            if (envir == null)
            {
                return;
            }

            IList<IPlayerActor> mapPlayers = GetMapPlayers(envir.MapName);
            for (int i = 0; i < mapPlayers.Count; i++)
            {
                IPlayerActor mapPlayer = mapPlayers[i];
                if (mapPlayer == null || mapPlayer.Death)
                {
                    continue;
                }

                mapPlayer.SendMsg(Messages.RM_DAYCHANGING, 0, 0, 0, 0);
            }
        }

        private bool TrySaveMapDescription(string mapName, string mapDesc)
        {
            if (string.IsNullOrWhiteSpace(mapName))
            {
                return false;
            }

            string mapInfoPath = SystemShare.GetEnvirFilePath("MapInfo.txt");
            return TrySaveMapDescription(mapInfoPath, mapName, mapDesc, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        private bool TrySaveMapDescription(string filePath, string mapName, string mapDesc, HashSet<string> visitedFiles)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return false;
            }

            string fullPath = Path.GetFullPath(filePath);
            if (!visitedFiles.Add(fullPath))
            {
                return false;
            }

            using StringList loadList = new StringList();
            loadList.LoadFromFile(fullPath);
            bool changed = false;
            bool childChanged = false;

            for (int i = 0; i < loadList.Count; i++)
            {
                string line = loadList[i];
                if (TryRewriteMapInfoLine(line, mapName, mapDesc, out string newLine))
                {
                    loadList[i] = newLine;
                    changed = true;
                    continue;
                }

                string subMapInfoPath = ResolveSubMapInfoPath(line);
                if (!string.IsNullOrEmpty(subMapInfoPath) && TrySaveMapDescription(subMapInfoPath, mapName, mapDesc, visitedFiles))
                {
                    childChanged = true;
                }
            }

            if (changed)
            {
                loadList.SaveToFile(fullPath);
            }

            if (changed || childChanged)
            {
                return true;
            }

            return false;
        }

        private static string ResolveSubMapInfoPath(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return string.Empty;
            }

            string text = line.Trim();
            if (!text.StartsWith("ConnectMapInfo", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            string command = string.Empty;
            string fileName = HUtil32.GetValidStr3(text, ref command, new[] { ' ', '\t' }).Trim();
            if (string.IsNullOrEmpty(fileName))
            {
                return string.Empty;
            }

            return SystemShare.GetEnvirFilePath("MapInfo", fileName);
        }

        private static bool TryRewriteMapInfoLine(string line, string mapName, string mapDesc, out string newLine)
        {
            newLine = line;
            if (string.IsNullOrWhiteSpace(line))
            {
                return false;
            }

            int openIndex = line.IndexOf('[');
            if (openIndex < 0 || line[..openIndex].Trim().Length > 0)
            {
                return false;
            }

            int closeIndex = line.IndexOf(']', openIndex + 1);
            if (closeIndex < 0)
            {
                return false;
            }

            string content = line.Substring(openIndex + 1, closeIndex - openIndex - 1);
            if (!TryReadMapInfoToken(content, 0, out string mapSpec, out _, out _, out int descSearchStart))
            {
                return false;
            }

            if (!string.Equals(GetRuntimeMapName(mapSpec), mapName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!TryReadMapInfoToken(content, descSearchStart, out _, out int descStart, out int descEnd, out _))
            {
                return false;
            }

            if (!TryFormatMapDescription(mapDesc, out string formattedDesc))
            {
                return false;
            }

            string newContent = content[..descStart] + formattedDesc + content[descEnd..];
            newLine = line[..(openIndex + 1)] + newContent + line[closeIndex..];
            return true;
        }

        private static bool TryReadMapInfoToken(string text, int startIndex, out string token, out int tokenStart, out int tokenEnd, out int nextIndex)
        {
            token = string.Empty;
            tokenStart = -1;
            tokenEnd = -1;
            nextIndex = startIndex;

            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            int index = Math.Max(0, startIndex);
            while (index < text.Length && IsMapInfoSeparator(text[index]))
            {
                index++;
            }

            if (index >= text.Length)
            {
                nextIndex = index;
                return false;
            }

            tokenStart = index;
            if (text[index] == '"')
            {
                index++;
                System.Text.StringBuilder stringBuilder = new System.Text.StringBuilder();
                while (index < text.Length)
                {
                    char current = text[index];
                    if (current == '"' && (index == 0 || text[index - 1] != '\\'))
                    {
                        index++;
                        tokenEnd = index;
                        token = stringBuilder.ToString();
                        nextIndex = index;
                        return true;
                    }

                    if (current == '\\' && index + 1 < text.Length && text[index + 1] == '"')
                    {
                        stringBuilder.Append('"');
                        index += 2;
                        continue;
                    }

                    stringBuilder.Append(current);
                    index++;
                }

                tokenEnd = text.Length;
                token = stringBuilder.ToString();
                nextIndex = text.Length;
                return true;
            }

            while (index < text.Length && !IsMapInfoSeparator(text[index]))
            {
                index++;
            }

            tokenEnd = index;
            token = text[tokenStart..tokenEnd];
            nextIndex = index;
            return !string.IsNullOrEmpty(token);
        }

        private static bool IsMapInfoSeparator(char value)
        {
            return value == ' ' || value == ',' || value == '\t';
        }

        private static string GetRuntimeMapName(string mapSpec)
        {
            if (string.IsNullOrEmpty(mapSpec))
            {
                return string.Empty;
            }

            int splitIndex = mapSpec.IndexOf('|');
            if (splitIndex >= 0)
            {
                return mapSpec[..splitIndex];
            }

            int fileStart = mapSpec.IndexOf('<');
            if (fileStart >= 0)
            {
                return mapSpec[..fileStart];
            }

            return mapSpec;
        }

        private static bool TryFormatMapDescription(string mapDesc, out string formattedDesc)
        {
            mapDesc ??= string.Empty;
            formattedDesc = string.Empty;
            if (mapDesc.Contains('"'))
            {
                return false;
            }

            if (mapDesc.IndexOfAny(HUtil32.Separator) < 0)
            {
                formattedDesc = mapDesc;
                return true;
            }

            formattedDesc = "\"" + mapDesc + "\"";
            return true;
        }

        private void ActionOfChangeMapAttr(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfSetMapMode(normNpc, playerActor, questActionInfo, ref Success);
        }

        private void ActionOfResetMapAttr(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            QuestActionInfo resetQuestActionInfo = questActionInfo;
            resetQuestActionInfo.sParam3 = string.Empty;
            resetQuestActionInfo.sParam4 = string.Empty;
            ActionOfSetMapMode(normNpc, playerActor, resetQuestActionInfo, ref Success);
        }

        private void ActionOfSetMemberLevel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string method = GetActionArg(questActionInfo, 0);
            int nLevel = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            if (string.IsNullOrWhiteSpace(method) || nLevel < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetMemberLevel);
                return;
            }
            nLevel = Math.Min(nLevel, 65535);
            char cMethod = method[0];
            switch (cMethod)
            {
                case '=':
                    playerActor.MemberLevel = nLevel;
                    break;
                case '-':
                    playerActor.MemberLevel = Math.Max(0, playerActor.MemberLevel - nLevel);
                    break;
                case '+':
                    playerActor.MemberLevel = Math.Min(65535, playerActor.MemberLevel + nLevel);
                    break;
                default:
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetMemberLevel);
                    return;
            }
            if (playerActor.MemberLevel > 65535)
            {
                playerActor.MemberLevel = 65535;
            }
            else if (playerActor.MemberLevel < 0)
            {
                playerActor.MemberLevel = 0;
            }
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ChangeMemberLevelMsg, playerActor.MemberLevel), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfSetMemberType(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string method = GetActionArg(questActionInfo, 0);
            int nType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            if (string.IsNullOrWhiteSpace(method) || nType < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetMemberType);
                return;
            }
            nType = Math.Min(nType, 65535);
            char cMethod = method[0];
            switch (cMethod)
            {
                case '=':
                    playerActor.MemberType = nType;
                    break;
                case '-':
                    playerActor.MemberType = Math.Max(0, playerActor.MemberType - nType);
                    break;
                case '+':
                    playerActor.MemberType = Math.Min(65535, playerActor.MemberType + nType);
                    break;
                default:
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetMemberType);
                    return;
            }
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ChangeMemberTypeMsg, playerActor.MemberType), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfShowFoundryItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string itemName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            FoundryItemHelper.SetFoundryContext(playerActor, itemName);
            if (string.IsNullOrWhiteSpace(itemName) || !FoundryItemHelper.TryGetRecipe(itemName, out IList<MakeItem> recipe))
            {
                FoundryItemHelper.SetShowItemText(playerActor, string.Empty);
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ShowFoundryItem);
                Success = false;
                return;
            }

            FoundryItemHelper.SetShowItemText(playerActor, FoundryItemHelper.BuildShowItemText(recipe));
            Success = true;
        }

        private void ActionOfGiveFoundryItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string itemName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            FoundryItemHelper.SetFoundryContext(playerActor, itemName);
            if (string.IsNullOrWhiteSpace(itemName)
                || !FoundryItemHelper.TryGetRecipe(itemName, out IList<MakeItem> recipe)
                || SystemShare.ItemSystem.GetStdItemIdx(itemName) <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveFoundryItem);
                Success = false;
                return;
            }

            if (!FoundryItemHelper.HasEnoughMaterials(playerActor, recipe, out _))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveFoundryItem);
                Success = false;
                return;
            }

            int resultCount = FoundryItemHelper.GetResultCount(recipe);
            if (!FoundryItemHelper.HasEnoughBagSpaceForResult(playerActor, recipe, resultCount))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveFoundryItem);
                Success = false;
                return;
            }

            if (!FoundryItemHelper.RollSuccess(recipe))
            {
                if (!FoundryItemHelper.ConsumeFailureMaterials(playerActor, recipe))
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveFoundryItem);
                    Success = false;
                    return;
                }

                normNpc?.GotoLable(playerActor, "@FoundryFail", false);
                Success = false;
                return;
            }

            List<UserItem> resultItemList = new List<UserItem>();
            for (int i = 0; i < resultCount; i++)
            {
                UserItem userItem = new UserItem();
                if (!SystemShare.ItemSystem.CopyToUserItemFromName(itemName, ref userItem))
                {
                    for (int j = 0; j < resultItemList.Count; j++)
                    {
                        Dispose(resultItemList[j]);
                    }
                    Dispose(userItem);
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveFoundryItem);
                    Success = false;
                    return;
                }

                resultItemList.Add(userItem);
            }

            if (!FoundryItemHelper.ConsumeMaterials(playerActor, recipe))
            {
                for (int i = 0; i < resultItemList.Count; i++)
                {
                    Dispose(resultItemList[i]);
                }
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GiveFoundryItem);
                Success = false;
                return;
            }

            for (int i = 0; i < resultItemList.Count; i++)
            {
                UserItem userItem = resultItemList[i];
                if (playerActor.AddItemToBag(userItem))
                {
                    playerActor.SendAddItem(userItem);
                }
                else
                {
                    playerActor.DropItemDown(userItem, 3, false, playerActor.ActorId, 0);
                }
            }

            Success = true;
        }

        private void ActionOfGiveItem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string sItemName = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0));
            GetVarValue(playerActor, sItemName, ref sItemName);
            int nItemCount = ResolveScriptInt(playerActor, GetActionArg(questActionInfo, 1), questActionInfo.nParam2);
            string addValueArg = GetActionArg(questActionInfo, 2);
            byte[] addValues = null;
            if (!TryParseGiveItemAddValues(playerActor, addValueArg, out addValues))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, (ExecutionCode)questActionInfo.nCmdCode);
                return;
            }
            if (string.IsNullOrEmpty(sItemName) || nItemCount <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, (ExecutionCode)questActionInfo.nCmdCode);
                return;
            }
            if (string.Compare(sItemName, Grobal2.StringGoldName, StringComparison.OrdinalIgnoreCase) == 0)
            {
                playerActor.IncGold(nItemCount);
                playerActor.GoldChanged();
                if (SystemShare.GameLogGold)
                {
                    // M2Share.EventSource.AddEventLog(9, playerActor.MapName + "\t" + playerActor.CurrX + "\t" + playerActor.CurrY + "\t" + playerActor.ChrName + "\t" + Grobal2.StringGoldName + "\t" + nItemCount + "\t" + '1' + "\t" + normNpc.ChrName);
                }
                return;
            }
            if (SystemShare.ItemSystem.GetStdItemIdx(sItemName) > 0)
            {
                if (!(nItemCount >= 1 && nItemCount <= 50))
                {
                    nItemCount = 1;
                }
                for (int i = 0; i < nItemCount; i++)
                {
                    StdItem stdItem;
                    // nItemCount 为0时出死循环
                    UserItem userItem;
                    if (playerActor.IsEnoughBag())
                    {
                        userItem = new UserItem();
                        if (SystemShare.ItemSystem.CopyToUserItemFromName(sItemName, ref userItem))
                        {
                            ApplyGiveItemAddValues(userItem, addValues);
                            playerActor.ItemList.Add(userItem);
                            playerActor.SendAddItem(userItem);
                            stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
                            if (stdItem.NeedIdentify == 1)
                            {
                                // M2Share.EventSource.AddEventLog(9, playerActor.MapName + "\t" + playerActor.CurrX + "\t" + playerActor.CurrY + "\t" + playerActor.ChrName + "\t" + sItemName + "\t" + userItem.MakeIndex + "\t" + '1' + "\t" + normNpc.ChrName);
                            }
                        }
                        else
                        {
                            Dispose(userItem);
                        }
                    }
                    else
                    {
                        userItem = new UserItem();
                        if (SystemShare.ItemSystem.CopyToUserItemFromName(sItemName, ref userItem))
                        {
                            ApplyGiveItemAddValues(userItem, addValues);
                            stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
                            if (stdItem.NeedIdentify == 1)
                            {
                                // M2Share.EventSource.AddEventLog(9, playerActor.MapName + "\t" + playerActor.CurrX + "\t" + playerActor.CurrY + "\t" + playerActor.ChrName + "\t" + sItemName + "\t" + userItem.MakeIndex + "\t" + '1' + "\t" + normNpc.ChrName);
                            }
                            playerActor.DropItemDown(userItem, 3, false, playerActor.ActorId, 0);
                        }
                        Dispose(userItem);
                    }
                }
            }
        }

        private bool TryParseGiveItemAddValues(IPlayerActor playerActor, string value, out byte[] addValues)
        {
            addValues = null;
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            string resolvedValue = GetLineVariableText(playerActor, value);
            GetVarValue(playerActor, resolvedValue, ref resolvedValue);
            if (string.IsNullOrWhiteSpace(resolvedValue))
            {
                return true;
            }

            string[] valueParts = resolvedValue.Split('|');
            const int maxAddValueCount = 13;
            if (valueParts.Length > maxAddValueCount)
            {
                return false;
            }

            addValues = new byte[maxAddValueCount];
            for (int i = 0; i < valueParts.Length; i++)
            {
                string valuePart = valueParts[i].Trim();
                if (string.IsNullOrEmpty(valuePart))
                {
                    continue;
                }

                int addValue = ResolveScriptInt(playerActor, valuePart, int.MinValue);
                if (addValue < 0 || addValue > byte.MaxValue)
                {
                    return false;
                }
                addValues[i] = (byte)addValue;
            }
            return true;
        }

        private static void ApplyGiveItemAddValues(UserItem userItem, byte[] addValues)
        {
            if (userItem?.Desc == null || addValues == null)
            {
                return;
            }

            int copyCount = Math.Min(addValues.Length, Math.Min(13, userItem.Desc.Length));
            for (int i = 0; i < copyCount; i++)
            {
                userItem.Desc[i] = addValues[i];
            }
        }

        private void ActionOfGmExecute(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string commandName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)).TrimStart('@');
            if (string.IsNullOrWhiteSpace(commandName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, (ExecutionCode)questActionInfo.nCmdCode);
                return;
            }

            System.Text.StringBuilder commandBuilder = new System.Text.StringBuilder("@");
            commandBuilder.Append(commandName);
            int argCount = GetActionArgCount(questActionInfo);
            for (int i = 1; i < argCount; i++)
            {
                string arg = ResolveScriptText(playerActor, GetActionArg(questActionInfo, i));
                if (i == 1 && string.Compare(arg, "Self", StringComparison.OrdinalIgnoreCase) == 0)
                {
                    arg = playerActor.ChrName;
                }

                if (string.IsNullOrWhiteSpace(arg))
                {
                    continue;
                }

                commandBuilder.Append(' ');
                commandBuilder.Append(arg);
            }
            byte btOldPermission = playerActor.Permission;
            try
            {
                playerActor.Permission = 10;
                playerActor.ProcessUserLineMsg(commandBuilder.ToString());
            }
            finally
            {
                playerActor.Permission = btOldPermission;
            }
            Success = true;
        }

        private void ActionOfGuildAuraePoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nAuraePoint = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nAuraePoint < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AuraePoint);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                playerActor.SysMsg(MessageSettings.ScriptGuildAuraePointNoGuild, MsgColor.Red, MsgType.Hint);
                return;
            }
            SystemModule.Castles.IGuild guild = playerActor.MyGuild;
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    guild.Aurae = nAuraePoint;
                    break;
                case '-':
                    if (guild.Aurae >= nAuraePoint)
                    {
                        guild.Aurae = guild.Aurae - nAuraePoint;
                    }
                    else
                    {
                        guild.Aurae = 0;
                    }
                    break;
                case '+':
                    if (int.MaxValue - guild.Aurae >= nAuraePoint)
                    {
                        guild.Aurae = guild.Aurae + nAuraePoint;
                    }
                    else
                    {
                        guild.Aurae = int.MaxValue;
                    }
                    break;
            }
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ScriptGuildAuraePointMsg, new[] { guild.Aurae }), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfGuildBuildPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nBuildPoint = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nBuildPoint < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.BuildPoint);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                playerActor.SysMsg(MessageSettings.ScriptGuildBuildPointNoGuild, MsgColor.Red, MsgType.Hint);
                return;
            }
            SystemModule.Castles.IGuild guild = playerActor.MyGuild;
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    guild.BuildPoint = nBuildPoint;
                    break;
                case '-':
                    if (guild.BuildPoint >= nBuildPoint)
                    {
                        guild.BuildPoint = guild.BuildPoint - nBuildPoint;
                    }
                    else
                    {
                        guild.BuildPoint = 0;
                    }
                    break;
                case '+':
                    if (int.MaxValue - guild.BuildPoint >= nBuildPoint)
                    {
                        guild.BuildPoint = guild.BuildPoint + nBuildPoint;
                    }
                    else
                    {
                        guild.BuildPoint = int.MaxValue;
                    }
                    break;
            }
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ScriptGuildBuildPointMsg, guild.BuildPoint), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfGuildChiefItemCount(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nItemCount = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nItemCount < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GuildChiefItemCount);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                playerActor.SysMsg(MessageSettings.ScriptGuildFlourishPointNoGuild, MsgColor.Red, MsgType.Hint);
                return;
            }
            SystemModule.Castles.IGuild guild = playerActor.MyGuild;
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    guild.ChiefItemCount = nItemCount;
                    break;
                case '-':
                    if (guild.ChiefItemCount >= nItemCount)
                    {
                        guild.ChiefItemCount = guild.ChiefItemCount - nItemCount;
                    }
                    else
                    {
                        guild.ChiefItemCount = 0;
                    }
                    break;
                case '+':
                    if (int.MaxValue - guild.ChiefItemCount >= nItemCount)
                    {
                        guild.ChiefItemCount = guild.ChiefItemCount + nItemCount;
                    }
                    else
                    {
                        guild.ChiefItemCount = int.MaxValue;
                    }
                    break;
            }
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ScriptChiefItemCountMsg, guild.ChiefItemCount), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfGuildFlourishPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nFlourishPoint = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nFlourishPoint < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.FlourishPoint);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                playerActor.SysMsg(MessageSettings.ScriptGuildFlourishPointNoGuild, MsgColor.Red, MsgType.Hint);
                return;
            }
            SystemModule.Castles.IGuild guild = playerActor.MyGuild;
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    guild.Flourishing = nFlourishPoint;
                    break;
                case '-':
                    if (guild.Flourishing >= nFlourishPoint)
                    {
                        guild.Flourishing = guild.Flourishing - nFlourishPoint;
                    }
                    else
                    {
                        guild.Flourishing = 0;
                    }
                    break;
                case '+':
                    if (int.MaxValue - guild.Flourishing >= nFlourishPoint)
                    {
                        guild.Flourishing = guild.Flourishing + nFlourishPoint;
                    }
                    else
                    {
                        guild.Flourishing = int.MaxValue;
                    }
                    break;
            }
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ScriptGuildFlourishPointMsg, guild.Flourishing), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfGuildMemberMaxLimit(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int argOffset = 0;
            string guildArg = GetActionArg(questActionInfo, 0);
            if (!IsGuildLimitOperator(guildArg))
            {
                argOffset = 1;
            }

            string method = GetActionArg(questActionInfo, argOffset);
            string countArg = GetActionArg(questActionInfo, argOffset + 1);
            int count = ResolveScriptInt(playerActor, countArg, -1);
            if (!IsGuildLimitOperator(method) || count < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.GuildMemberMaxLimit);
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

            long nextValue = method[0] switch
            {
                '=' => count,
                '+' => (long)SystemShare.Config.GuildMemberMaxLimit + count,
                '-' => (long)SystemShare.Config.GuildMemberMaxLimit - count,
                _ => SystemShare.Config.GuildMemberMaxLimit
            };
            SystemShare.Config.GuildMemberMaxLimit = (int)Math.Clamp(nextValue, 0, int.MaxValue);
        }

        private void ActionOfBuildGuild(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string guildName = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0));
            string chiefName = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 1));
            if (string.Equals(chiefName, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                chiefName = playerActor.ChrName;
            }
            GetVarValue(playerActor, guildName, ref guildName);
            GetVarValue(playerActor, chiefName, ref chiefName);

            if (string.IsNullOrWhiteSpace(guildName) || string.IsNullOrWhiteSpace(chiefName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.BuildGuild);
                return;
            }

            IPlayerActor chiefActor = SystemShare.WorldEngine.GetPlayObject(chiefName);
            if (chiefActor == null || chiefActor.MyGuild != null || !SystemShare.GuildMgr.AddGuild(guildName, chiefActor.ChrName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.BuildGuild);
                return;
            }

            SystemShare.WorldEngine.SendServerGroupMsg(Messages.SS_205, SystemShare.ServerIndex, guildName + '/' + chiefActor.ChrName);
            RefreshScriptGuildChief(chiefActor);
            Success = true;
        }

        private void ActionOfDissolutionGuild(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string guildName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            if (string.Equals(guildName, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                guildName = playerActor.MyGuild?.GuildName ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(guildName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DissolutionGuild);
                return;
            }

            if (SystemShare.GuildMgr.DelGuild(guildName))
            {
                SystemShare.WorldEngine.SendServerGroupMsg(Messages.SS_206, SystemShare.ServerIndex, guildName);
                Success = true;
                return;
            }

            ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DissolutionGuild);
        }

        private void ActionOfAddGuildMember(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string guildName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string memberName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            if (string.IsNullOrWhiteSpace(memberName) || string.Equals(memberName, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                memberName = playerActor.ChrName;
            }

            if (string.IsNullOrWhiteSpace(guildName) || string.IsNullOrWhiteSpace(memberName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddGuildMember);
                return;
            }

            SystemModule.Castles.IGuild guild = SystemShare.GuildMgr.FindGuild(guildName);
            IPlayerActor memberActor = SystemShare.WorldEngine.GetPlayObject(memberName);
            if (guild == null || memberActor == null || memberActor.MyGuild != null || guild.IsFull || guild.IsMember(memberActor.ChrName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.AddGuildMember);
                return;
            }

            guild.AddMember(memberActor);
            SystemShare.WorldEngine.SendServerGroupMsg(Messages.SS_207, SystemShare.ServerIndex, guild.GuildName);
            RefreshScriptGuildMember(memberActor, guild);
            Success = true;
        }

        private void ActionOfDelGuildMember(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string guildName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string memberName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            if (string.IsNullOrWhiteSpace(memberName) || string.Equals(memberName, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                memberName = playerActor.ChrName;
            }

            if (string.IsNullOrWhiteSpace(guildName) || string.IsNullOrWhiteSpace(memberName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DelGuildMember);
                return;
            }

            SystemModule.Castles.IGuild guild = SystemShare.GuildMgr.FindGuild(guildName);
            if (guild == null || IsGuildChief(guild, memberName) || !guild.DelMember(memberName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.DelGuildMember);
                return;
            }

            IPlayerActor memberActor = SystemShare.WorldEngine.GetPlayObject(memberName);
            if (memberActor != null)
            {
                ClearScriptGuildMember(memberActor);
            }

            SystemShare.WorldEngine.SendServerGroupMsg(Messages.SS_207, SystemShare.ServerIndex, guild.GuildName);
            Success = true;
        }

        private void ActionOfChangeGuildMaster(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string guildName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            if (string.Equals(guildName, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                guildName = playerActor.MyGuild?.GuildName ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(guildName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeGuildMaster);
                return;
            }

            IGuild targetGuild = FindGuildByName(guildName);
            if (targetGuild == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeGuildMaster);
                return;
            }

            string memberName = playerActor.ChrName;
            List<GuildMember> originalChiefMembers = SnapshotGuildMembers(FindGuildRank(targetGuild, 1));
            List<IGuild> guildSnapshot = new List<IGuild>(SystemShare.GuildMgr.GetGuilds());

            for (int i = 0; i < guildSnapshot.Count; i++)
            {
                IGuild guild = guildSnapshot[i];
                if (guild == null)
                {
                    continue;
                }

                if (!RemoveGuildMemberFromGuild(guild, memberName))
                {
                    continue;
                }

                if (!ReferenceEquals(guild, targetGuild))
                {
                    if (!HasAnyGuildMembers(guild))
                    {
                        CollapseGuildToEmptyChief(guild);
                        if (SystemShare.GuildMgr.DelGuild(guild.GuildName))
                        {
                            SystemShare.WorldEngine.SendServerGroupMsg(Messages.SS_206, SystemShare.ServerIndex, guild.GuildName);
                        }
                        continue;
                    }

                    PromoteFirstMemberToChief(guild);
                    RefreshOnlineGuildRoster(guild);
                    guild.UpdateGuildFile();
                    SystemShare.WorldEngine.SendServerGroupMsg(Messages.SS_207, SystemShare.ServerIndex, guild.GuildName);
                }
            }

            GuildRank targetChiefRank = EnsureGuildRank(targetGuild, 1, SystemShare.Config.GuildChief, true);
            targetChiefRank.MemberList.Clear();
            targetChiefRank.MemberList.Add(new GuildMember()
            {
                MemberName = memberName,
                PlayObject = playerActor
            });

            GuildMember? retainedSecondaryChief = null;
            if (originalChiefMembers.Count > 1)
            {
                GuildMember secondaryChief = originalChiefMembers[1];
                if (!string.Equals(secondaryChief.MemberName, memberName, StringComparison.OrdinalIgnoreCase))
                {
                    retainedSecondaryChief = secondaryChief;
                }
            }

            if (retainedSecondaryChief.HasValue && !string.IsNullOrWhiteSpace(retainedSecondaryChief.Value.MemberName))
            {
                GuildMember secondaryChief = retainedSecondaryChief.Value;
                RemoveGuildMemberFromGuild(targetGuild, secondaryChief.MemberName);
                secondaryChief.PlayObject = secondaryChief.PlayObject ?? SystemShare.WorldEngine.GetPlayObject(secondaryChief.MemberName);
                targetChiefRank.MemberList.Add(secondaryChief);
            }

            List<GuildMember> demotedChiefMembers = new List<GuildMember>();
            for (int i = 0; i < originalChiefMembers.Count; i++)
            {
                GuildMember chiefMember = originalChiefMembers[i];
                if (string.Equals(chiefMember.MemberName, memberName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (retainedSecondaryChief.HasValue && string.Equals(chiefMember.MemberName, retainedSecondaryChief.Value.MemberName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (!string.IsNullOrWhiteSpace(chiefMember.MemberName))
                {
                    demotedChiefMembers.Add(chiefMember);
                }
            }

            if (demotedChiefMembers.Count > 0)
            {
                GuildRank normalRank = EnsureGuildRank(targetGuild, 99, SystemShare.Config.GuildMemberRank, false);
                for (int i = 0; i < demotedChiefMembers.Count; i++)
                {
                    GuildMember chiefMember = demotedChiefMembers[i];
                    RemoveGuildMemberFromGuild(targetGuild, chiefMember.MemberName);
                    chiefMember.PlayObject = chiefMember.PlayObject ?? SystemShare.WorldEngine.GetPlayObject(chiefMember.MemberName);
                    normalRank.MemberList.Add(chiefMember);
                }
            }

            RefreshOnlineGuildRoster(targetGuild);
            targetGuild.UpdateGuildFile();
            SystemShare.WorldEngine.SendServerGroupMsg(Messages.SS_207, SystemShare.ServerIndex, targetGuild.GuildName);
            Success = true;
        }

        private string ResolveScriptText(IPlayerActor playerActor, string value)
        {
            string result = GetLineVariableText(playerActor, value ?? string.Empty);
            GetVarValue(playerActor, result, ref result);
            result = FoundryItemHelper.ResolveFoundryArgument(playerActor, result);
            return result?.Trim() ?? string.Empty;
        }

        private static IGuild FindGuildByName(string guildName)
        {
            if (string.IsNullOrWhiteSpace(guildName))
            {
                return null;
            }

            IGuild guild = SystemShare.GuildMgr.FindGuild(guildName);
            if (guild != null)
            {
                return guild;
            }

            foreach (IGuild item in SystemShare.GuildMgr.GetGuilds())
            {
                if (item != null && string.Equals(item.GuildName, guildName, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }
            return null;
        }

        private static GuildRank FindGuildRank(IGuild guild, short rankNo)
        {
            if (guild?.RankList == null)
            {
                return null;
            }

            for (int i = 0; i < guild.RankList.Count; i++)
            {
                GuildRank guildRank = guild.RankList[i];
                if (guildRank != null && guildRank.RankNo == rankNo)
                {
                    return guildRank;
                }
            }
            return null;
        }

        private static GuildRank EnsureGuildRank(IGuild guild, short rankNo, string rankName, bool insertAtStart)
        {
            if (guild == null)
            {
                return null;
            }

            if (guild.RankList == null)
            {
                guild.RankList = new List<GuildRank>();
            }

            GuildRank guildRank = FindGuildRank(guild, rankNo);
            if (guildRank == null)
            {
                guildRank = new GuildRank
                {
                    RankNo = rankNo,
                    RankName = rankName,
                    MemberList = new List<GuildMember>()
                };
                if (insertAtStart)
                {
                    guild.RankList.Insert(0, guildRank);
                }
                else
                {
                    guild.RankList.Add(guildRank);
                }
            }
            else
            {
                int index = guild.RankList.IndexOf(guildRank);
                if (insertAtStart && index > 0)
                {
                    guild.RankList.RemoveAt(index);
                    guild.RankList.Insert(0, guildRank);
                }
                if (string.IsNullOrWhiteSpace(guildRank.RankName) || rankNo == 1)
                {
                    guildRank.RankName = rankName;
                }
            }

            if (guildRank.MemberList == null)
            {
                guildRank.MemberList = new List<GuildMember>();
            }
            return guildRank;
        }

        private static List<GuildMember> SnapshotGuildMembers(GuildRank guildRank)
        {
            if (guildRank?.MemberList == null)
            {
                return new List<GuildMember>();
            }

            return new List<GuildMember>(guildRank.MemberList);
        }

        private static bool RemoveGuildMemberFromGuild(IGuild guild, string memberName)
        {
            if (guild?.RankList == null || string.IsNullOrWhiteSpace(memberName))
            {
                return false;
            }

            bool result = false;
            for (int i = 0; i < guild.RankList.Count; i++)
            {
                GuildRank guildRank = guild.RankList[i];
                if (guildRank?.MemberList == null)
                {
                    continue;
                }

                for (int j = guildRank.MemberList.Count - 1; j >= 0; j--)
                {
                    GuildMember guildMember = guildRank.MemberList[j];
                    if (string.Equals(guildMember.MemberName, memberName, StringComparison.OrdinalIgnoreCase))
                    {
                        guildRank.MemberList.RemoveAt(j);
                        result = true;
                    }
                }
            }
            return result;
        }

        private static bool HasAnyGuildMembers(IGuild guild)
        {
            if (guild?.RankList == null)
            {
                return false;
            }

            for (int i = 0; i < guild.RankList.Count; i++)
            {
                GuildRank guildRank = guild.RankList[i];
                if (guildRank?.MemberList != null && guildRank.MemberList.Count > 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasGuildChief(IGuild guild)
        {
            GuildRank guildRank = FindGuildRank(guild, 1);
            return guildRank?.MemberList != null && guildRank.MemberList.Count > 0;
        }

        private static void CollapseGuildToEmptyChief(IGuild guild)
        {
            if (guild == null)
            {
                return;
            }

            if (guild.RankList == null)
            {
                guild.RankList = new List<GuildRank>();
            }

            GuildRank chiefRank = FindGuildRank(guild, 1);
            if (chiefRank == null)
            {
                chiefRank = new GuildRank
                {
                    RankNo = 1,
                    RankName = SystemShare.Config.GuildChief,
                    MemberList = new List<GuildMember>()
                };
            }
            else
            {
                chiefRank.RankNo = 1;
                chiefRank.RankName = SystemShare.Config.GuildChief;
                if (chiefRank.MemberList == null)
                {
                    chiefRank.MemberList = new List<GuildMember>();
                }
                chiefRank.MemberList.Clear();
            }

            guild.RankList.Clear();
            guild.RankList.Add(chiefRank);
        }

        private static bool PromoteFirstMemberToChief(IGuild guild)
        {
            if (guild == null || HasGuildChief(guild))
            {
                return false;
            }

            GuildRank chiefRank = EnsureGuildRank(guild, 1, SystemShare.Config.GuildChief, true);
            for (int i = 0; i < guild.RankList.Count; i++)
            {
                GuildRank guildRank = guild.RankList[i];
                if (guildRank == null || guildRank.RankNo == 1 || guildRank.MemberList == null || guildRank.MemberList.Count == 0)
                {
                    continue;
                }

                GuildMember promotedMember = guildRank.MemberList[0];
                guildRank.MemberList.RemoveAt(0);
                promotedMember.PlayObject = promotedMember.PlayObject ?? SystemShare.WorldEngine.GetPlayObject(promotedMember.MemberName);
                chiefRank.MemberList.Add(promotedMember);
                return true;
            }
            return false;
        }

        private static void RefreshOnlineGuildRoster(IGuild guild)
        {
            if (guild?.RankList == null)
            {
                return;
            }

            for (int i = 0; i < guild.RankList.Count; i++)
            {
                GuildRank guildRank = guild.RankList[i];
                if (guildRank?.MemberList == null)
                {
                    continue;
                }

                for (int j = 0; j < guildRank.MemberList.Count; j++)
                {
                    GuildMember guildMember = guildRank.MemberList[j];
                    if (string.IsNullOrWhiteSpace(guildMember.MemberName))
                    {
                        continue;
                    }

                    IPlayerActor memberActor = guildMember.PlayObject ?? SystemShare.WorldEngine.GetPlayObject(guildMember.MemberName);
                    if (memberActor == null)
                    {
                        continue;
                    }

                    guildMember.PlayObject = memberActor;
                    guildRank.MemberList[j] = guildMember;
                    RefreshScriptGuildMember(memberActor, guild);
                }
            }
        }

        private static bool IsGuildChief(SystemModule.Castles.IGuild guild, string memberName)
        {
            return guild?.RankList != null
                && guild.RankList.Count > 0
                && guild.RankList[0].MemberList != null
                && guild.RankList[0].MemberList.Count > 0
                && string.Equals(guild.RankList[0].MemberList[0].MemberName, memberName, StringComparison.OrdinalIgnoreCase);
        }

        private static void RefreshScriptGuildChief(IPlayerActor chiefActor)
        {
            chiefActor.MyGuild = SystemShare.GuildMgr.MemberOfGuild(chiefActor.ChrName);
            if (chiefActor.MyGuild == null)
            {
                return;
            }

            RefreshScriptGuildMember(chiefActor, chiefActor.MyGuild);
        }

        private static void RefreshScriptGuildMember(IPlayerActor memberActor, SystemModule.Castles.IGuild guild)
        {
            memberActor.MyGuild = guild;
            short rankNo = 0;
            memberActor.GuildRankName = guild.GetRankName(memberActor, ref rankNo);
            memberActor.GuildRankNo = rankNo;
            memberActor.RefShowName();
            memberActor.SendDefMessage(Messages.SM_CHANGEGUILDNAME, 0, 0, 0, 0, guild.GuildName + '/' + memberActor.GuildRankName);
        }

        private static void ClearScriptGuildMember(IPlayerActor memberActor)
        {
            memberActor.MyGuild = null;
            memberActor.RefRankInfo(0, "");
            memberActor.RefShowName();
            memberActor.SendDefMessage(Messages.SM_CHANGEGUILDNAME, 0, 0, 0, 0);
        }

        private void ActionOfGuildstabilityPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nStabilityPoint = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nStabilityPoint < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.StabilityPoint);
                return;
            }
            if (playerActor.MyGuild == null)
            {
                playerActor.SysMsg(MessageSettings.ScriptGuildStabilityPointNoGuild, MsgColor.Red, MsgType.Hint);
                return;
            }
            SystemModule.Castles.IGuild guild = playerActor.MyGuild;
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    guild.Stability = nStabilityPoint;
                    break;
                case '-':
                    if (guild.Stability >= nStabilityPoint)
                    {
                        guild.Stability = guild.Stability - nStabilityPoint;
                    }
                    else
                    {
                        guild.Stability = 0;
                    }
                    break;
                case '+':
                    if (int.MaxValue - guild.Stability >= nStabilityPoint)
                    {
                        guild.Stability = guild.Stability + nStabilityPoint;
                    }
                    else
                    {
                        guild.Stability = int.MaxValue;
                    }
                    break;
            }
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ScriptGuildStabilityPointMsg, guild.Stability), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfHumanHp(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nHp = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nHp < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.HumanHp);
                return;
            }
            char cMethod = questActionInfo.sParam1[0];
            Ability abil = playerActor.Abil;
            switch (cMethod)
            {
                case '=':
                    abil.HP = (ushort)nHp;
                    break;
                case '-':
                    if (playerActor.WAbil.HP >= nHp)
                    {
                        abil.HP -= (ushort)nHp;
                    }
                    else
                    {
                        abil.HP = 0;
                    }
                    break;
                case '+':
                    abil.HP += (ushort)nHp;
                    if (playerActor.WAbil.HP > playerActor.WAbil.MaxHP)
                    {
                        abil.HP = playerActor.WAbil.MaxHP;
                    }
                    break;
            }
            playerActor.Abil = abil;
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ScriptChangeHumanHPMsg, playerActor.WAbil.MaxHP), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfHumanMp(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nMp = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nMp < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.HumanMp);
                return;
            }
            char cMethod = questActionInfo.sParam1[0];
            Ability abil = playerActor.Abil;
            switch (cMethod)
            {
                case '=':
                    abil.MP = (ushort)nMp;
                    break;
                case '-':
                    if (playerActor.WAbil.MP >= nMp)
                    {
                        abil.MP -= (ushort)nMp;
                    }
                    else
                    {
                        abil.MP = 0;
                    }
                    break;
                case '+':
                    abil.MP += (ushort)nMp;
                    if (playerActor.WAbil.MP > playerActor.WAbil.MaxMP)
                    {
                        abil.MP = playerActor.WAbil.MaxMP;
                    }
                    break;
            }
            playerActor.Abil = abil;
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ScriptChangeHumanMPMsg, new[] { playerActor.WAbil.MaxMP }), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfKick(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            KickPlayerActor(playerActor);
        }

        private void ActionOfUserEmergencyClose(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            SoftClosePlayerActor(playerActor);
        }

        private void ActionOfKickAll(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            foreach (IPlayerActor playObject in SystemShare.WorldEngine.GetPlayObjects())
            {
                if (playObject == null || playObject.IsRobot)
                {
                    continue;
                }
                KickPlayerActor(playObject);
            }
        }

        private void ActionOfKickOffline(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            foreach (IPlayerActor playObject in SystemShare.WorldEngine.GetPlayObjects())
            {
                if (playObject == null || playObject.IsRobot || !playObject.OffLineFlag)
                {
                    continue;
                }
                KickPlayerActor(playObject);
            }
        }

        private static void KickPlayerActor(IPlayerActor playerActor)
        {
            if (playerActor == null)
            {
                return;
            }
            playerActor.OffLineFlag = false;
            playerActor.KickOffLineTick = 0;
            playerActor.BoKickFlag = true;
            playerActor.BoReconnection = true;
            playerActor.BoSoftClose = true;
        }

        private static void SoftClosePlayerActor(IPlayerActor playerActor)
        {
            if (playerActor == null)
            {
                return;
            }
            playerActor.OffLineFlag = false;
            playerActor.KickOffLineTick = 0;
            playerActor.BoEmergencyClose = true;
            playerActor.BoReconnection = true;
            playerActor.BoSoftClose = true;
        }

        private void ActionOfChangeIpAddress(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string ipAddr = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            string portText = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1));
            int port = ResolveScriptInt(playerActor, portText, -1);
            if (string.IsNullOrWhiteSpace(ipAddr) || port <= 0 || port > ushort.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeIpAddress);
                Success = false;
                return;
            }

            playerActor.SendMsg(playerActor, Messages.RM_RECONNECTION, 0, 0, 0, 0, ipAddr + '/' + port);
        }

        private void ActionOfKill(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nMode = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            if (nMode >= 0 && nMode <= 3)
            {
                switch (nMode)
                {
                    case 1:
                        playerActor.NoItem = true;
                        playerActor.Die();
                        break;
                    case 2:
                        playerActor.SetLastHiter(normNpc);
                        playerActor.Die();
                        break;
                    case 3:
                        playerActor.NoItem = true;
                        playerActor.SetLastHiter(normNpc);
                        playerActor.Die();
                        break;
                    default:
                        playerActor.Die();
                        break;
                }
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Kill);
            }
        }

        private void ActionOfBonusPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nBonusPoint = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            if (nBonusPoint < 0 || nBonusPoint > 10000)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.BonusPoint);
                return;
            }
            char cMethod = questActionInfo.sParam1[0];
            switch (cMethod)
            {
                case '=':
                    playerActor.HasLevelUp(playerActor.Abil.Level);
                    playerActor.BonusPoint = nBonusPoint;
                    playerActor.SendMsg(Messages.RM_ADJUST_BONUS, 0, 0, 0, 0);
                    break;
                case '-':
                    break;
                case '+':
                    playerActor.BonusPoint += nBonusPoint;
                    playerActor.SendMsg(Messages.RM_ADJUST_BONUS, 0, 0, 0, 0);
                    break;
            }
        }

        private void ActionOfUseBonusPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfUseBonusPointCore(normNpc, playerActor, questActionInfo, ExecutionCode.UseBonusPoint);
        }

        private void ActionOfAbilityAdd(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfUseBonusPointCore(normNpc, playerActor, questActionInfo, ExecutionCode.AbilityAdd);
        }

        private void ActionOfUseBonusPointCore(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ExecutionCode errorCode)
        {
            int abilityPosition = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam1), -1);
            int abilityPoint = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam3), -1);
            if (abilityPosition < 1 || abilityPosition > 14 || abilityPoint < 0 || string.IsNullOrEmpty(questActionInfo.sParam2))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                return;
            }

            char method = questActionInfo.sParam2[0];
            if (method != '+' && method != '-' && method != '=')
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                return;
            }

            NakedAbility bonusTick = GetBonusTick(playerActor);
            playerActor.BonusAbil ??= new NakedAbility();
            int tick = GetUseBonusPointTick(bonusTick, abilityPosition);
            if (tick <= 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                return;
            }

            int targetUsePoint;
            try
            {
                targetUsePoint = checked(abilityPoint * tick);
            }
            catch (OverflowException)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                return;
            }

            if (!TryApplyUseBonusPoint(playerActor.BonusAbil, abilityPosition, method, targetUsePoint))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                return;
            }

            playerActor.RecalcAbilitys();
            playerActor.SendMsg(Messages.RM_ABILITY, 0, 0, 0, 0);
            playerActor.SendMsg(Messages.RM_SUBABILITY, 0, 0, 0, 0);
            playerActor.SendMsg(Messages.RM_ADJUST_BONUS, 0, 0, 0, 0);
        }

        private void ActionOfChangeHumAbility(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int abilityPosition = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam1), -1);
            string methodText = GetLineVariableText(playerActor, questActionInfo.sParam2);
            int abilityValue = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam3), -1);
            int durationSeconds = 0;
            if (!string.IsNullOrWhiteSpace(questActionInfo.sParam4))
            {
                durationSeconds = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam4), -1);
            }

            if (abilityPosition < 1
                || abilityPosition > ChangeHumAbilityCount
                || string.IsNullOrEmpty(methodText)
                || abilityValue < 0
                || abilityValue > ChangeHumAbilityMaxValue
                || durationSeconds < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeHumAbility);
                Success = false;
                return;
            }

            char method = methodText[0];
            if (method != '+' && method != '-' && method != '=')
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeHumAbility);
                Success = false;
                return;
            }

            EnsureChangeHumAbilityArrays(playerActor);
            int index = abilityPosition - 1;
            int updatedValue = CalculateChangeHumAbilityValue(playerActor.ScriptTemporaryHumAbilityValues[index], method, abilityValue);
            playerActor.ScriptTemporaryHumAbilityValues[index] = updatedValue;
            playerActor.ScriptTemporaryHumAbilityTimes[index] = updatedValue == 0 ? 0 : GetChangeHumAbilityExpireTick(durationSeconds);
            playerActor.RecalcAbilitys();
            playerActor.SendMsg(Messages.RM_ABILITY, 0, 0, 0, 0);
            playerActor.SendMsg(Messages.RM_SUBABILITY, 0, 0, 0, 0);
            playerActor.HealthSpellChanged();
            Success = true;
        }

        private static void EnsureChangeHumAbilityArrays(IPlayerActor playerActor)
        {
            playerActor.ScriptTemporaryHumAbilityValues = EnsureIntArray(playerActor.ScriptTemporaryHumAbilityValues, ChangeHumAbilityCount);
            playerActor.ScriptTemporaryHumAbilityTimes = EnsureIntArray(playerActor.ScriptTemporaryHumAbilityTimes, ChangeHumAbilityCount);
        }

        private static int[] EnsureIntArray(int[] source, int length)
        {
            if (source != null && source.Length >= length)
            {
                return source;
            }

            int[] target = new int[length];
            if (source != null)
            {
                Array.Copy(source, target, Math.Min(source.Length, target.Length));
            }
            return target;
        }

        private static int CalculateChangeHumAbilityValue(int current, char method, int abilityValue)
        {
            long result = method switch
            {
                '=' => abilityValue,
                '+' => (long)current + abilityValue,
                '-' => (long)current - abilityValue,
                _ => current
            };
            return (int)Math.Clamp(result, -ChangeHumAbilityMaxValue, ChangeHumAbilityMaxValue);
        }

        private static int GetChangeHumAbilityExpireTick(int durationSeconds)
        {
            if (durationSeconds <= 0)
            {
                return 0;
            }

            int durationMilliseconds = durationSeconds > int.MaxValue / 1000 ? int.MaxValue : durationSeconds * 1000;
            return HUtil32.GetTickCount() + durationMilliseconds;
        }

        private static NakedAbility GetBonusTick(IPlayerActor playerActor)
        {
            return playerActor.Job switch
            {
                PlayerJob.Warrior => SystemShare.Config.BonusAbilofWarr,
                PlayerJob.Wizard => SystemShare.Config.BonusAbilofWizard,
                PlayerJob.Taoist => SystemShare.Config.BonusAbilofTaos,
                _ => SystemShare.Config.BonusAbilofWarr
            };
        }

        private static int GetUseBonusPointTick(NakedAbility bonusTick, int abilityPosition)
        {
            return abilityPosition switch
            {
                1 => bonusTick.DC,
                2 => bonusTick.MC,
                3 => bonusTick.SC,
                4 => bonusTick.AC,
                5 => bonusTick.MAC,
                6 => bonusTick.HP,
                7 => bonusTick.MP,
                8 => bonusTick.Hit,
                9 => bonusTick.Speed,
                10 => bonusTick.AC,
                11 => bonusTick.AC,
                12 => bonusTick.MAC,
                13 => bonusTick.MAC,
                14 => 1,
                _ => 0
            };
        }

        private static bool TryApplyUseBonusPoint(NakedAbility bonusAbil, int abilityPosition, char method, int targetUsePoint)
        {
            switch (abilityPosition)
            {
                case 1:
                    ushort dc = bonusAbil.DC;
                    if (!TryApplyUshortBonusValue(ref dc, method, targetUsePoint)) return false;
                    bonusAbil.DC = dc;
                    return true;
                case 2:
                    ushort mc = bonusAbil.MC;
                    if (!TryApplyUshortBonusValue(ref mc, method, targetUsePoint)) return false;
                    bonusAbil.MC = mc;
                    return true;
                case 3:
                    ushort sc = bonusAbil.SC;
                    if (!TryApplyUshortBonusValue(ref sc, method, targetUsePoint)) return false;
                    bonusAbil.SC = sc;
                    return true;
                case 4:
                    ushort ac = bonusAbil.AC;
                    if (!TryApplyUshortBonusValue(ref ac, method, targetUsePoint)) return false;
                    bonusAbil.AC = ac;
                    return true;
                case 5:
                    ushort mac = bonusAbil.MAC;
                    if (!TryApplyUshortBonusValue(ref mac, method, targetUsePoint)) return false;
                    bonusAbil.MAC = mac;
                    return true;
                case 6:
                    ushort hp = bonusAbil.HP;
                    if (!TryApplyUshortBonusValue(ref hp, method, targetUsePoint)) return false;
                    bonusAbil.HP = hp;
                    return true;
                case 7:
                    ushort mp = bonusAbil.MP;
                    if (!TryApplyUshortBonusValue(ref mp, method, targetUsePoint)) return false;
                    bonusAbil.MP = mp;
                    return true;
                case 8:
                    int hit = bonusAbil.Hit;
                    if (!TryApplyIntBonusValue(ref hit, method, targetUsePoint)) return false;
                    bonusAbil.Hit = hit;
                    return true;
                case 9:
                    int speed = bonusAbil.Speed;
                    if (!TryApplyIntBonusValue(ref speed, method, targetUsePoint)) return false;
                    bonusAbil.Speed = speed;
                    return true;
                case 10:
                    ushort acLow = bonusAbil.ACLow;
                    if (!TryApplyUshortBonusValue(ref acLow, method, targetUsePoint)) return false;
                    bonusAbil.ACLow = acLow;
                    return true;
                case 11:
                    ushort acHigh = bonusAbil.ACHigh;
                    if (!TryApplyUshortBonusValue(ref acHigh, method, targetUsePoint)) return false;
                    bonusAbil.ACHigh = acHigh;
                    return true;
                case 12:
                    ushort macLow = bonusAbil.MACLow;
                    if (!TryApplyUshortBonusValue(ref macLow, method, targetUsePoint)) return false;
                    bonusAbil.MACLow = macLow;
                    return true;
                case 13:
                    ushort macHigh = bonusAbil.MACHigh;
                    if (!TryApplyUshortBonusValue(ref macHigh, method, targetUsePoint)) return false;
                    bonusAbil.MACHigh = macHigh;
                    return true;
                case 14:
                    byte reserved = bonusAbil.Reserved;
                    if (!TryApplyByteBonusValue(ref reserved, method, targetUsePoint)) return false;
                    bonusAbil.Reserved = reserved;
                    return true;
                default:
                    return false;
            }
        }

        private static bool TryApplyUshortBonusValue(ref ushort value, char method, int targetUsePoint)
        {
            if (!TryCalculateBonusValue(value, method, targetUsePoint, ushort.MaxValue, out int result))
            {
                return false;
            }

            value = (ushort)result;
            return true;
        }

        private static bool TryApplyByteBonusValue(ref byte value, char method, int targetUsePoint)
        {
            if (!TryCalculateBonusValue(value, method, targetUsePoint, byte.MaxValue, out int result))
            {
                return false;
            }

            value = (byte)result;
            return true;
        }

        private static bool TryApplyIntBonusValue(ref int value, char method, int targetUsePoint)
        {
            if (!TryCalculateBonusValue(value, method, targetUsePoint, int.MaxValue, out int result))
            {
                return false;
            }

            value = result;
            return true;
        }

        private static bool TryCalculateBonusValue(int current, char method, int targetUsePoint, int maxValue, out int result)
        {
            result = current;
            try
            {
                result = method switch
                {
                    '=' => targetUsePoint,
                    '+' => checked(current + targetUsePoint),
                    '-' => current >= targetUsePoint ? current - targetUsePoint : 0,
                    _ => -1
                };
            }
            catch (OverflowException)
            {
                return false;
            }

            return result >= 0 && result <= maxValue;
        }

        private void ActionOfDelMarry(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.DearName = "";
            playerActor.RefShowName();
        }

        private void ActionOfDelMaster(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.MasterName = "";
            playerActor.RefShowName();
        }

        private void ActionOfRestBonusPoint(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nTotleUsePoint = playerActor.BonusAbil?.GetTotalUsePoint() ?? 0;
            playerActor.BonusPoint += nTotleUsePoint;
            playerActor.BonusAbil ??= new NakedAbility();
            playerActor.BonusAbil.ClearUsePoint();
            playerActor.SendMsg(Messages.RM_ADJUST_BONUS, 0, 0, 0, 0);
            playerActor.HasLevelUp(playerActor.Abil.Level);
            playerActor.SysMsg("分配点数已复位!!!", MsgColor.Red, MsgType.Hint);
        }

        private void ActionOfRestReNewLevel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.ReLevel = 0;
            playerActor.HasLevelUp(playerActor.Abil.Level);
        }

        private void ActionOfChangeNameColor(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nColor = questActionInfo.nParam1;
            if (nColor < 0 || nColor > 255)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeNameColor);
                return;
            }
            playerActor.NameColor = (byte)nColor;
            playerActor.RefNameColor();
        }

        private void ActionOfChangeSlaveNameColor(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string slaveName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int color = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            if (string.IsNullOrWhiteSpace(slaveName) || color < 0 || color > byte.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeSlaveNameColor);
                Success = false;
                return;
            }

            for (int i = 0; i < playerActor.SlaveList.Count; i++)
            {
                IMonsterActor slave = playerActor.SlaveList[i];
                if (slave == null || slave.Death || slave.Ghost || !string.Equals(slave.ChrName, slaveName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                slave.NameColor = (byte)color;
                slave.RefNameColor();
            }

            Success = true;
        }

        private void ActionOfClearPassword(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.StoragePwd = "";
            playerActor.MSTempPwd = "";
            playerActor.IsSetStoragePwd = false;
            playerActor.IsReConfigPwd = false;
            playerActor.IsCheckOldPwd = false;
            playerActor.IsUnLockPwd = false;
            playerActor.IsUnLockStoragePwd = false;
            playerActor.IsPasswordLocked = false;
            playerActor.IsCanGetBackItem = true;
            Success = true;
        }

        private void ActionOfSavePasswd(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!SystemShare.Config.PasswordLockSystem)
            {
                playerActor.SysMsg(MessageSettings.NoPasswordLockSystemMsg, MsgColor.Red, MsgType.Hint);
                Success = true;
                return;
            }

            string password = GetLineVariableText(playerActor, questActionInfo.sParam1);
            if (string.IsNullOrEmpty(password))
            {
                playerActor.MSTempPwd = "";
                playerActor.IsReConfigPwd = false;
                playerActor.IsCheckOldPwd = false;
                playerActor.IsUnLockPwd = false;
                playerActor.IsUnLockStoragePwd = false;
                playerActor.SendMsg(Messages.RM_PASSWORD, 0, 0, 0, 0);
                playerActor.IsSetStoragePwd = true;
                playerActor.SysMsg(MessageSettings.SetPasswordMsg, MsgColor.Green, MsgType.Hint);
                Success = true;
                return;
            }

            if (password.Length <= 3 || password.Length >= 8)
            {
                playerActor.SysMsg(MessageSettings.PasswordOverLongMsg, MsgColor.Red, MsgType.Hint);
                Success = true;
                return;
            }

            playerActor.StoragePwd = password;
            playerActor.MSTempPwd = "";
            playerActor.IsSetStoragePwd = false;
            playerActor.IsReConfigPwd = false;
            playerActor.IsCheckOldPwd = false;
            playerActor.IsUnLockPwd = false;
            playerActor.IsUnLockStoragePwd = false;
            playerActor.IsPasswordLocked = true;
            playerActor.IsCanGetBackItem = false;
            playerActor.SysMsg(MessageSettings.ReSetPasswordOKMsg, MsgColor.Blue, MsgType.Hint);
            Success = true;
        }

        private void ActionOfEnableSendSay(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            playerActor.DisableSayMsg = false;
            playerActor.DisableSayMsgTick = HUtil32.GetTickCount();
            playerActor.FilterSendMsg = false;

            string chrName = playerActor.ChrName;
            SystemShare.DenySayMsgList?.TryRemove(chrName, out _);

            IList<string> disableSendMsgList = SystemShare.DisableSendMsgList;
            if (disableSendMsgList == null)
            {
                Success = true;
                return;
            }

            bool removed = false;
            for (int i = disableSendMsgList.Count - 1; i >= 0; i--)
            {
                if (string.Equals(disableSendMsgList[i], chrName, StringComparison.OrdinalIgnoreCase))
                {
                    disableSendMsgList.RemoveAt(i);
                    removed = true;
                }
            }

            if (removed)
            {
                SystemShare.SaveDisableSendMsgList();
            }
            Success = true;
        }

        private void ActionOfChangeHearMsgColor(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int minutes = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), -1);
            int color = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int maxMinutes = int.MaxValue / (60 * 1000);
            if (minutes < 0 || minutes > maxMinutes || color < 0 || color > byte.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeHearMsgColor);
                Success = false;
                return;
            }

            playerActor.SetTemporaryHearMsgColor((byte)color, minutes);
            Success = true;
        }

        private void ActionOfGetPoseName(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string resultVar = GetActionArg(questActionInfo, 0);
            if (string.IsNullOrWhiteSpace(resultVar) || playerActor == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, (ExecutionCode)questActionInfo.nCmdCode);
                Success = false;
                return;
            }

            string poseName = playerActor.GetPoseCreate()?.ChrName ?? "????";
            if (!SetScriptVariable(playerActor, resultVar, poseName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, (ExecutionCode)questActionInfo.nCmdCode);
                Success = false;
                return;
            }

            Success = true;
        }

        // RECALLMOB 怪物名称 等级 叛变时间 变色(0,1) 固定颜色(1 - 7)
        // 变色为0 时固定颜色才起作用
        private void ActionOfRecallmob(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string monName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            GetVarValue(playerActor, monName, ref monName);
            int level = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam2), 0);
            int rebelMinutes = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam3), 0);
            int autoChangeColor = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam4), 0);
            int fixColor = ResolveScriptInt(playerActor, GetLineVariableText(playerActor, questActionInfo.sParam5), 0);
            if (string.IsNullOrWhiteSpace(monName) || level < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ReCallMob);
                Success = false;
                return;
            }

            int rebelSeconds = rebelMinutes <= 1 ? 10 * 24 * 60 * 60 : rebelMinutes * 60;
            IActor mon = playerActor.MakeSlave(monName, 3, level, 100, rebelSeconds);
            if (mon != null)
            {
                if (autoChangeColor == 1)
                {
                    mon.AutoChangeColor = true;
                }
                else if (fixColor > 0)
                {
                    mon.FixColor = true;
                    mon.FixColorIdx = (byte)(fixColor - 1);
                }
                mon.RecalcAbilitys();
                mon.RefNameColor();
            }
        }

        private void ActionOfReNewLevel(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            byte nReLevel = (byte)HUtil32.StrToInt(questActionInfo.sParam1, -1);
            byte nLevel = (byte)HUtil32.StrToInt(questActionInfo.sParam2, -1);
            int nBounsuPoint = HUtil32.StrToInt(questActionInfo.sParam3, -1);
            if (nReLevel < 0 || nLevel < 0 || nBounsuPoint < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.Renewlevel);
                return;
            }
            if (playerActor.ReLevel + nReLevel <= 255)
            {
                playerActor.ReLevel += nReLevel;
                if (nLevel > 0)
                {
                    // playerActor.Abil.Level = nLevel;
                }
                if (SystemShare.Config.ReNewLevelClearExp)
                {
                    //  playerActor.Abil.Exp = 0;
                }
                playerActor.BonusPoint += nBounsuPoint;
                playerActor.SendMsg(Messages.RM_ADJUST_BONUS, 0, 0, 0, 0);
                playerActor.HasLevelUp(playerActor.Abil.Level);
                playerActor.RefShowName();
            }
        }

        private void ActionOfChangeGender(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nGender = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            if (nGender > 1)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeGender);
                return;
            }
            playerActor.Gender = Enum.Parse<PlayerGender>(nGender.ToString());
            playerActor.FeatureChanged();
        }

        private void ActionOfKillSlave(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            for (int i = playerActor.SlaveList.Count - 1; i >= 0; i--)
            {
                KillSlaveActor(playerActor.SlaveList[i]);
            }
            Success = true;
        }

        private void ActionOfKillMonExpRate(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nRate = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            int nTime = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nRate < 0 || nTime < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.KillMonExpRate);
                return;
            }
            playerActor.KillMonExpRate = nRate;
            playerActor.KillMonExpRateTime = nTime;
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ChangeKillMonExpRateMsg, playerActor.KillMonExpRate / 100, playerActor.KillMonExpRateTime), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfMonGenEx(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0));
            int x = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int y = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            string monName = ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3));
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 4)), 0);
            int count = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 5)), 1);
            int nameColor = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 7)), -1);
            ExecutionCode errorCode = (ExecutionCode)questActionInfo.nCmdCode == ExecutionCode.ApplyMonex
                ? ExecutionCode.ApplyMonex
                : ExecutionCode.MonGenex;

            if (!SpawnScriptMonsters(normNpc, playerActor, questActionInfo, errorCode, mapName, x, y, monName, range, count, nameColor))
            {
                Success = false;
            }
        }

        private void ActionOfOpenMagicBox(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            short nX = 0;
            short nY = 0;
            string sMonName = questActionInfo.sParam1;
            if (string.IsNullOrEmpty(sMonName))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.OpenMagicbox);
                return;
            }
            playerActor.GetFrontPosition(ref nX, ref nY);
            IActor monster = SystemShare.WorldEngine.RegenMonsterByName(playerActor.Envir.MapName, nX, nY, sMonName);
            if (monster == null)
            {
                return;
            }
            monster.Die();
        }

        private void ActionOfClearItemMap(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = GetLineVariableText(playerActor, questActionInfo.sParam1);
            int nX = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam2), -1);
            int nY = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam3), -1);
            int nRange = HUtil32.StrToInt(GetLineVariableText(playerActor, questActionInfo.sParam4), -1);
            string itemName = GetLineVariableText(playerActor, questActionInfo.sParam5);
            if (string.IsNullOrEmpty(mapName) || nX < 0 || nY < 0 || nRange < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearItemMap);
                Success = false;
                return;
            }

            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ClearItemMap);
                Success = false;
                return;
            }

            bool clearAll = string.IsNullOrEmpty(itemName) || string.Compare(itemName, "ALL", StringComparison.OrdinalIgnoreCase) == 0 || itemName == "*";
            for (int x = nX - nRange; x <= nX + nRange; x++)
            {
                for (int y = nY - nRange; y <= nY + nRange; y++)
                {
                    ClearMapItemsAt(normNpc, envir, x, y, itemName, clearAll);
                }
            }
        }

        private void ClearMapItemsAt(INormNpc normNpc, IEnvirnoment envir, int nX, int nY, string itemName, bool clearAll)
        {
            List<MapItem> mapItems = new();
            envir.GetMapItems(nX, nY, mapItems);

            for (int i = 0; i < mapItems.Count; i++)
            {
                MapItem mapItem = mapItems[i];
                if (!clearAll && string.Compare(mapItem.Name, itemName, StringComparison.OrdinalIgnoreCase) != 0)
                {
                    continue;
                }

                if (envir.DeleteFromMap(nX, nY, CellType.Item, mapItem.ItemId, null) != 1)
                {
                    return;
                }

                normNpc.SendRefMsg(Messages.RM_ITEMHIDE, 0, mapItem.ItemId, nX, nY, "");
            }
        }

        private void ActionOfPkZone(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ExecutionCode errorCode = questActionInfo.nCmdCode == (int)ExecutionCode.PvpZoneEx
                ? ExecutionCode.PvpZoneEx
                : ExecutionCode.PvpZone;
            int range = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), -1);
            int type = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), -1);
            int seconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), -1);
            int damage = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 3)), -1);
            IEnvirnoment envir = normNpc?.Envir ?? playerActor?.Envir;
            if (envir == null || range < 0 || type < 0 || type > byte.MaxValue || seconds < 0 || damage < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, errorCode);
                Success = false;
                return;
            }

            int centerX = normNpc?.CurrX ?? playerActor.CurrX;
            int centerY = normNpc?.CurrY ?? playerActor.CurrY;
            int minX = centerX - range;
            int maxX = centerX + range;
            int minY = centerY - range;
            int maxY = centerY + range;
            IEnvirnoment oldEnvir = playerActor.Envir;
            try
            {
                if (playerActor.Envir != envir)
                {
                    playerActor.Envir = envir;
                }

                for (int x = minX; x <= maxX; x++)
                {
                    for (int y = minY; y <= maxY; y++)
                    {
                        if ((x != minX && x != maxX && y != minY && y != maxY) || !envir.CellMatch(x, y))
                        {
                            continue;
                        }

                        FireBurnEvent fireBurnEvent = new FireBurnEvent(playerActor, (short)x, (short)y, (byte)type, seconds * 1000, damage);
                        SystemShare.EventMgr.AddEvent(fireBurnEvent);
                    }
                }

                Success = true;
            }
            finally
            {
                playerActor.Envir = oldEnvir;
            }
        }

        private void ActionOfPowerRate(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int nRate = HUtil32.StrToInt(questActionInfo.sParam1, -1);
            int nTime = HUtil32.StrToInt(questActionInfo.sParam2, -1);
            if (nRate < 0 || nTime < 0)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.PowerRate);
                return;
            }
            playerActor.PowerRate = nRate;
            playerActor.PowerRateTime = nTime;
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ChangePowerRateMsg, playerActor.PowerRate / 100, playerActor.PowerRateTime), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfChangeMode(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            //switch (questActionInfo.nParam1)
            //{
            //    case 1:
            //        CommandMgr.Execute(playerActor,"ChangeAdminMode");
            //        break;
            //    case 2:
            //        CommandMgr.Execute(playerActor,"ChangeSuperManMode");
            //        break;
            //    case 3:
            //        CommandMgr.Execute(playerActor,"ChangeObMode");
            //        break;
            //    default:
            //        ScriptActionError(normNpc,playerActor,"", questActionInfo, ExecutionCodeDef.CHANGEMODE);
            //        break;
            //}
            int nMode = questActionInfo.nParam1;
            bool boOpen = HUtil32.StrToInt(questActionInfo.sParam2, -1) == 1;
            if (nMode >= 1 && nMode <= 3)
            {
                switch (nMode)
                {
                    case 1:
                        playerActor.AdminMode = boOpen;
                        if (playerActor.AdminMode)
                        {
                            playerActor.SysMsg(MessageSettings.GameMasterMode, MsgColor.Green, MsgType.Hint);
                        }
                        else
                        {
                            playerActor.SysMsg(MessageSettings.ReleaseGameMasterMode, MsgColor.Green, MsgType.Hint);
                        }
                        break;
                    case 2:
                        playerActor.SuperMan = boOpen;
                        if (playerActor.SuperMan)
                        {
                            playerActor.SysMsg(MessageSettings.SupermanMode, MsgColor.Green, MsgType.Hint);
                        }
                        else
                        {
                            playerActor.SysMsg(MessageSettings.ReleaseSupermanMode, MsgColor.Green, MsgType.Hint);
                        }
                        break;
                    case 3:
                        playerActor.ObMode = boOpen;
                        if (playerActor.ObMode)
                        {
                            playerActor.SysMsg(MessageSettings.ObserverMode, MsgColor.Green, MsgType.Hint);
                        }
                        else
                        {
                            playerActor.SysMsg(MessageSettings.ReleaseObserverMode, MsgColor.Green, MsgType.Hint);
                        }
                        break;
                }
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeMode);
            }
        }

        private void ActionOfChangeModeEx(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int mode = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            int seconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            int value = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            if (mode < 1 || mode > 10 || seconds < 1 || seconds > ushort.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeModeEx);
                Success = false;
                return;
            }

            int expireTick = HUtil32.GetTickCount() + seconds * 1000;
            switch (mode)
            {
                case 1:
                    ApplyChangeModeExSuperMan(playerActor, expireTick);
                    break;
                case 2:
                    ApplyChangeModeExHide(playerActor, expireTick);
                    break;
                case 3:
                    if (!ApplyChangeModeExExtraAbil(playerActor, ChangeModeExHpUp, value, expireTick))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeModeEx);
                        Success = false;
                        return;
                    }
                    break;
                case 4:
                    if (!ApplyChangeModeExExtraAbil(playerActor, ChangeModeExMpUp, value, expireTick))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeModeEx);
                        Success = false;
                        return;
                    }
                    break;
                case 5:
                    if (!ApplyChangeModeExExtraAbil(playerActor, ChangeModeExDcUp, value, expireTick))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeModeEx);
                        Success = false;
                        return;
                    }
                    break;
                case 6:
                    if (!ApplyChangeModeExExtraAbil(playerActor, ChangeModeExMcUp, value, expireTick))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeModeEx);
                        Success = false;
                        return;
                    }
                    break;
                case 7:
                    if (!ApplyChangeModeExExtraAbil(playerActor, ChangeModeExScUp, value, expireTick))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeModeEx);
                        Success = false;
                        return;
                    }
                    break;
                case 8:
                    if (!ApplyChangeModeExExtraAbil(playerActor, ChangeModeExHitSpeedUp, value, expireTick))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeModeEx);
                        Success = false;
                        return;
                    }
                    break;
                case 9:
                    ApplyChangeModeExNoAttack(playerActor, expireTick);
                    break;
                case 10:
                    ApplyChangeModeExLock(playerActor, expireTick);
                    break;
            }

            Success = true;
        }

        private static void ApplyChangeModeExSuperMan(IPlayerActor playerActor, int expireTick)
        {
            if (playerActor.ChangeModeExSuperManTick <= 0)
            {
                playerActor.ChangeModeExSuperManRestore = playerActor.SuperMan;
            }

            playerActor.ChangeModeExSuperManTick = HUtil32._MAX(playerActor.ChangeModeExSuperManTick, expireTick);
            playerActor.SuperMan = true;
        }

        private static void ApplyChangeModeExHide(IPlayerActor playerActor, int expireTick)
        {
            if (playerActor.ChangeModeExHideTick <= 0)
            {
                playerActor.ChangeModeExHideModeRestore = playerActor.HideMode;
                playerActor.ChangeModeExTransparentRestore = playerActor.Transparent;
                playerActor.ChangeModeExTransparentTimeRestore = playerActor.StatusTimeArr[PoisonState.STATETRANSPARENT];
            }

            playerActor.ChangeModeExHideTick = HUtil32._MAX(playerActor.ChangeModeExHideTick, expireTick);
            playerActor.Transparent = true;
            playerActor.HideMode = true;
            playerActor.StatusTimeArr[PoisonState.STATETRANSPARENT] = ushort.MaxValue;
            playerActor.CharStatus = playerActor.GetCharStatus();
            playerActor.StatusChanged();
        }

        private static bool ApplyChangeModeExExtraAbil(IPlayerActor playerActor, int index, int value, int expireTick)
        {
            if (value < 1 || value > ushort.MaxValue || index < 0 || index >= playerActor.ExtraAbil.Length)
            {
                return false;
            }

            playerActor.ExtraAbil[index] = (ushort)HUtil32._MAX(playerActor.ExtraAbil[index], value);
            playerActor.ExtraAbilTimes[index] = HUtil32._MAX(playerActor.ExtraAbilTimes[index], expireTick);
            playerActor.ExtraAbilFlag[index] = 0;
            playerActor.RecalcAbilitys();
            playerActor.SendMsg(Messages.RM_ABILITY, 0, 0, 0, 0);
            playerActor.HealthSpellChanged();
            return true;
        }

        private static void CaptureChangeModeExControlRestore(IPlayerActor playerActor)
        {
            if (playerActor.ChangeModeExNoAttackTick > 0 || playerActor.ChangeModeExLockTick > 0)
            {
                return;
            }

            playerActor.ChangeModeExCanWalkRestore = playerActor.IsCanWalk;
            playerActor.ChangeModeExCanRunRestore = playerActor.IsCanRun;
            playerActor.ChangeModeExCanHitRestore = playerActor.IsCanHit;
            playerActor.ChangeModeExCanSpellRestore = playerActor.IsCanSpell;
        }

        private static void ApplyChangeModeExNoAttack(IPlayerActor playerActor, int expireTick)
        {
            CaptureChangeModeExControlRestore(playerActor);
            playerActor.ChangeModeExNoAttackTick = HUtil32._MAX(playerActor.ChangeModeExNoAttackTick, expireTick);
            playerActor.IsCanHit = false;
            playerActor.IsCanSpell = false;
        }

        private static void ApplyChangeModeExLock(IPlayerActor playerActor, int expireTick)
        {
            CaptureChangeModeExControlRestore(playerActor);
            playerActor.ChangeModeExLockTick = HUtil32._MAX(playerActor.ChangeModeExLockTick, expireTick);
            playerActor.IsCanWalk = false;
            playerActor.IsCanRun = false;
            playerActor.IsCanHit = false;
            playerActor.IsCanSpell = false;
        }

        private void ActionOfSetMasked(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (!TryResolveScriptBool(playerActor, GetActionArg(questActionInfo, 0), out bool masked))
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.SetMasked);
                Success = false;
                return;
            }

            SetScriptMaskedMode(playerActor, masked);
            Success = true;
        }

        private static void SetScriptMaskedMode(IPlayerActor playerActor, bool masked)
        {
            if (masked && !playerActor.ObMode)
            {
                playerActor.SendRefMsg(Messages.RM_DISAPPEAR, 0, 0, 0, 0, "");
            }

            playerActor.ObMode = masked;
            playerActor.SysMsg(masked ? MessageSettings.ObserverMode : MessageSettings.ReleaseObserverMode, MsgColor.Green, MsgType.Hint);
        }

        private void ActionOfChangeNewStatus(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int statusType = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 0)), int.MinValue);
            int seconds = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 1)), int.MinValue);
            int power = ResolveScriptInt(playerActor, ResolveScriptText(playerActor, GetActionArg(questActionInfo, 2)), 0);
            if (!TryGetMakePosionStatusType(statusType, out int mappedStatusType) || seconds <= 0 || power < 0 || seconds > ushort.MaxValue)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeNewStatus);
                Success = false;
                return;
            }

            Success = playerActor.MakePosion(mappedStatusType, (ushort)seconds, power);
            if (!Success)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangeNewStatus);
            }
        }

        private static bool TryGetMakePosionStatusType(int statusType, out int mappedStatusType)
        {
            mappedStatusType = statusType;
            switch (statusType)
            {
                case PoisonState.DECHEALTH:
                case PoisonState.DAMAGEARMOR:
                case PoisonState.STONE:
                    return true;
                case 12:
                    mappedStatusType = 7;
                    return true;
                case 13:
                    mappedStatusType = PoisonState.LOCKRUN;
                    return true;
                default:
                    return false;
            }
        }

        private void ActionOfChangePerMission(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            byte nPermission = (byte)HUtil32.StrToInt(questActionInfo.sParam1, -1);
            if (nPermission <= 10)
            {
                playerActor.Permission = nPermission;
            }
            else
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ChangePerMission);
                return;
            }
            if (SystemShare.Config.ShowScriptActionMsg)
            {
                playerActor.SysMsg(string.Format(MessageSettings.ChangePermissionMsg, playerActor.Permission), MsgColor.Green, MsgType.Hint);
            }
        }

        private void ActionOfDropItemMap(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfThrowitem(normNpc, playerActor, questActionInfo, ref Success);
        }

        private void ActionOfThrowitem(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            int dX = 0;
            int dY = 0;
            UserItem userItem = null;
            try
            {
                string sMap = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0));
                string sItemName = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 4));
                bool resolvedX = TryResolveThrowItemNumber(playerActor, GetActionArg(questActionInfo, 1), out int nX);
                bool resolvedY = TryResolveThrowItemNumber(playerActor, GetActionArg(questActionInfo, 2), out int nY);
                bool resolvedRange = TryResolveThrowItemNumber(playerActor, GetActionArg(questActionInfo, 3), out int nRange);
                bool resolvedCount = TryResolveThrowItemCount(playerActor, GetActionArg(questActionInfo, 5), out int nCount, out int keepSeconds);
                if (string.IsNullOrEmpty(sMap) || nX < 0 || nY < 0 || nRange < 0 || string.IsNullOrEmpty(sItemName) || nCount <= 0)
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ThrowItem);
                    return;
                }
                if (!resolvedX || !resolvedY || !resolvedRange || !resolvedCount)
                {
                    ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ThrowItem);
                    return;
                }
                IEnvirnoment envir = SystemShare.MapMgr.FindMap(sMap);
                if (envir == null)
                {
                    return;
                }

                bool isGold = string.Compare(sItemName, Grobal2.StringGoldName, StringComparison.OrdinalIgnoreCase) == 0;
                bool showDropNotice = isGold;
                string showDropArg = GetActionArg(questActionInfo, 6);
                if (!string.IsNullOrWhiteSpace(showDropArg))
                {
                    if (!TryResolveThrowItemNumber(playerActor, showDropArg, out int showDropValue))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ThrowItem);
                        return;
                    }
                    showDropNotice = showDropValue != 0;
                }

                bool immediatePickup = false;
                string immediatePickupArg = GetActionArg(questActionInfo, 7);
                if (!string.IsNullOrWhiteSpace(immediatePickupArg))
                {
                    if (!TryResolveThrowItemNumber(playerActor, immediatePickupArg, out int immediatePickupValue))
                    {
                        ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.ThrowItem);
                        return;
                    }
                    immediatePickup = immediatePickupValue != 0;
                }

                int nowTick = HUtil32.GetTickCount();
                int ownerActorId = immediatePickup ? 0 : playerActor.ActorId;
                int expireTick = GetThrowItemExpireTick(nowTick, keepSeconds);
                MapItem mapItem;
                if (isGold)// 金币
                {
                    if (GetActionOfThrowitemDropPosition(envir, nX, nY, nRange, ref dX, ref dY))
                    {
                        mapItem = new MapItem();
                        mapItem.Name = Grobal2.StringGoldName;
                        mapItem.Count = nCount;
                        mapItem.Looks = SystemShare.GetGoldShape(nCount);
                        ApplyThrowItemOptions(ref mapItem, ownerActorId, nowTick, expireTick);
                        if (envir.AddItemToMap(dX, dY, mapItem))
                        {
                            if (showDropNotice)
                            {
                                normNpc.SendRefMsg(Messages.RM_ITEMSHOW, mapItem.Looks, mapItem.ItemId, dX, dY, mapItem.Name + "@0");
                            }
                        }
                        else
                        {
                            Dispose(mapItem);
                        }
                        return;
                    }
                }
                for (int i = 0; i < nCount; i++)
                {
                    if (GetActionOfThrowitemDropPosition(envir, nX, nY, nRange, ref dX, ref dY)) // 修正出现在一个坐标上
                    {
                        if (SystemShare.ItemSystem.CopyToUserItemFromName(sItemName, ref userItem))
                        {
                            StdItem stdItem = SystemShare.ItemSystem.GetStdItem(userItem.Index);
                            if (stdItem != null)
                            {
                                if (stdItem.StdMode == 40)
                                {
                                    int idura = userItem.Dura - 2000;
                                    if (idura < 0)
                                    {
                                        idura = 0;
                                    }
                                    userItem.Dura = (ushort)idura;
                                }
                                mapItem = new MapItem();
                                mapItem.UserItem = new UserItem(userItem);
                                mapItem.Name = stdItem.Name;
                                //var nameCorlr = "@" + CustomItem.GetItemAddValuePointColor(userItem); // 取自定义物品名称
                                //if (userItem.Desc[13] == 1)
                                //{
                                //    var sUserItemName = M2Share.CustomItemMgr.GetCustomItemName(userItem.MakeIndex, userItem.Index);
                                //    if (!string.IsNullOrEmpty(sUserItemName))
                                //    {
                                //        mapItem.Name = sUserItemName;
                                //    }
                                //}
                                mapItem.Looks = stdItem.Looks;
                                if (stdItem.StdMode == 45)
                                {
                                    mapItem.Looks = (ushort)SystemShare.GetRandomLook(mapItem.Looks, stdItem.Shape);
                                }
                                mapItem.AniCount = stdItem.AniCount;
                                mapItem.Reserved = 0;
                                mapItem.Count = 1;
                                ApplyThrowItemOptions(ref mapItem, ownerActorId, nowTick, expireTick);
                                // GetDropPosition(nX, nY, nRange, dx, dy);//取掉物的位置
                                if (envir.AddItemToMap(dX, dY, mapItem))
                                {
                                    if (showDropNotice)
                                    {
                                        normNpc.SendRefMsg(Messages.RM_ITEMSHOW, mapItem.Looks, mapItem.ItemId, dX, dY, mapItem.Name);
                                    }
                                }
                                else
                                {
                                    Dispose(mapItem);
                                    break;
                                }
                            }
                        }
                        else
                        {
                            Dispose(userItem);
                        }
                    }
                }
            }
            catch
            {
                LogService.Error("{异常} TNormNpc.ActionOfTHROWITEM");
            }
        }

        private bool TryResolveThrowItemCount(IPlayerActor playerActor, string countArg, out int count, out int keepSeconds)
        {
            count = -1;
            keepSeconds = 0;
            string countText = GetLineVariableText(playerActor, countArg);
            if (string.IsNullOrWhiteSpace(countText))
            {
                countText = countArg;
            }

            string[] parts = countText.Split('|', 2, StringSplitOptions.TrimEntries);
            if (parts.Length == 0 || !TryResolveThrowItemNumber(playerActor, parts[0], out count))
            {
                return false;
            }

            if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]))
            {
                return TryResolveThrowItemNumber(playerActor, parts[1], out keepSeconds) && keepSeconds >= 0;
            }

            return true;
        }

        private bool TryResolveThrowItemNumber(IPlayerActor playerActor, string value, out int result)
        {
            result = int.MinValue;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string resolvedValue = GetLineVariableText(playerActor, value);
            result = ResolveScriptInt(playerActor, resolvedValue, int.MinValue);
            if (result != int.MinValue)
            {
                return true;
            }

            result = ResolveScriptInt(playerActor, value, int.MinValue);
            return result != int.MinValue;
        }

        private static int GetThrowItemExpireTick(int nowTick, int keepSeconds)
        {
            if (keepSeconds <= 0)
            {
                return 0;
            }

            long keepMilliseconds = (long)keepSeconds * 1000;
            if (keepMilliseconds > int.MaxValue)
            {
                keepMilliseconds = int.MaxValue;
            }
            return unchecked(nowTick + (int)keepMilliseconds);
        }

        private static void ApplyThrowItemOptions(ref MapItem mapItem, int ownerActorId, int nowTick, int expireTick)
        {
            mapItem.OfBaseObject = ownerActorId;
            mapItem.DropBaseObject = ownerActorId;
            mapItem.CanPickUpTick = nowTick;
            mapItem.ExpireTick = expireTick;
        }

        private static bool GetActionOfThrowitemDropPosition(IEnvirnoment envir, int nOrgX, int nOrgY, int nRange, ref int nDx, ref int nDy)
        {
            int nItemCount = 0;
            int n24 = 999;
            bool result = false;
            int n28 = 0;
            int n2C = 0;
            for (int i = 0; i <= nRange; i++)
            {
                for (int j = -i; j <= i; j++)
                {
                    for (int k = -i; k <= i; k++)
                    {
                        nDx = nOrgX + k;
                        nDy = nOrgY + j;
                        if (envir.GetItemEx(nDx, nDy, ref nItemCount) == 0)
                        {
                            if (envir.ChFlag)
                            {
                                result = true;
                                break;
                            }
                        }
                        else
                        {
                            if (envir.ChFlag && n24 > nItemCount)
                            {
                                n24 = nItemCount;
                                n28 = nDx;
                                n2C = nDy;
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
                    nDx = n28;
                    nDy = n2C;
                    result = true;
                }
                else
                {
                    nDx = nOrgX;
                    nDy = nOrgY;
                }
            }
            return result;
        }

        private void ActionOfRandomMove(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string mapName = string.IsNullOrEmpty(questActionInfo.sParam1) ? string.Empty : GetLineVariableText(playerActor, questActionInfo.sParam1);
            if (string.IsNullOrWhiteSpace(mapName) || mapName == "*")
            {
                mapName = playerActor.MapName;
            }

            if (SystemShare.MapMgr.FindMap(mapName) == null)
            {
                ScriptActionError(normNpc, playerActor, "", questActionInfo, ExecutionCode.RandomMove);
                Success = false;
                return;
            }

            playerActor.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            playerActor.MapRandomMove(mapName, 0);
            Success = true;
        }

        private static void ActionOfAddUseDateList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questConditionInfo, ref bool success)
        {
            ActionOfAddDateList(playerActor.ChrName, ResolveEnvirFilePath(normNpc, questConditionInfo.sParam1, true));
        }

        private void ActionOfAddNameList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questConditionInfo, ref bool success)
        {
            string sListFileName = ResolveEnvirFilePath(normNpc, questConditionInfo.sParam1, true);
            ActionOfAddList(playerActor.ChrName, sListFileName);
        }

        private void ActionOfDelUseDateList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questConditionInfo, ref bool success)
        {
            ActionOfDelDateList(playerActor.ChrName, ResolveEnvirFilePath(normNpc, questConditionInfo.sParam1, true));
        }

        private void ActionOfDelNameList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questConditionInfo, ref bool success)
        {
            string sListFileName = ResolveEnvirFilePath(normNpc, questConditionInfo.sParam1, true);
            ActionOfDelList(playerActor.ChrName, sListFileName);
        }

        private void ActionOfDelAccountList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questConditionInfo, ref bool success)
        {
            string playName = playerActor.UserAccount;
            string sListFileName = ResolveEnvirFilePath(normNpc, questConditionInfo.sParam1, true);
            ActionOfDelList(playerActor.UserAccount, sListFileName);
        }

        private void ActionOfAddAccountList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfAddList(playerActor.UserAccount, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
        }

        private void ActionOfAddIpList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfAddList(playerActor.LoginIpAddr, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
        }

        private void ActionOfAddBlockIpList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            string ipAddr = GetLineVariableText(playerActor, GetActionArg(questActionInfo, 0));
            if (string.IsNullOrWhiteSpace(ipAddr) || string.Equals(ipAddr, "SELF", StringComparison.OrdinalIgnoreCase))
            {
                ipAddr = playerActor.LoginIpAddr;
            }

            if (string.IsNullOrWhiteSpace(ipAddr))
            {
                ScriptActionError(normNpc, playerActor, "IP地址为空", questActionInfo, ExecutionCode.AddBlockIpList);
                Success = false;
                return;
            }

            if (SystemShare.DenyIPAddrList == null)
            {
                SystemShare.DenyIPAddrList = new List<string>();
            }

            bool exists = false;
            for (int i = 0; i < SystemShare.DenyIPAddrList.Count; i++)
            {
                if (string.Equals(SystemShare.DenyIPAddrList[i], ipAddr, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                SystemShare.DenyIPAddrList.Add(ipAddr);
                SaveDenyIpAddrList();
            }
            Success = true;
        }

        private void ActionOfDelIpList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            ActionOfDelList(playerActor.LoginIpAddr, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
        }

        private void ActionOfAddGuildList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor.MyGuild != null)
            {
                ActionOfAddList(playerActor.MyGuild.GuildName, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
            }
        }

        private void ActionOfDelGuildList(INormNpc normNpc, IPlayerActor playerActor, QuestActionInfo questActionInfo, ref bool Success)
        {
            if (playerActor.MyGuild != null)
            {
                ActionOfDelList(playerActor.MyGuild.GuildName, ResolveEnvirFilePath(normNpc, questActionInfo.sParam1, true));
            }
        }

        private static void ActionOfAddDateList(string name, string fileName)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            EnsureParentDirectory(fileName);
            EnsureTextFileExists(fileName);
            using StringList loadList = new StringList();
            if (File.Exists(fileName))
            {
                loadList.LoadFromFile(fileName);
            }

            bool found = false;
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            for (int i = 0; i < loadList.Count; i++)
            {
                string currentName = string.Empty;
                HUtil32.GetValidStr3(loadList[i].Trim(), ref currentName, new[] { ' ', '\t' });
                if (string.Equals(currentName, name, StringComparison.OrdinalIgnoreCase))
                {
                    loadList[i] = name + '\t' + today;
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                loadList.Add(name + '\t' + today);
            }

            loadList.SaveToFile(fileName);
        }

        private static bool ActionOfAddDateTimeList(string name, string fileName, int days, int hours, int minutes)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(fileName))
            {
                return false;
            }

            EnsureParentDirectory(fileName);
            EnsureTextFileExists(fileName);
            using StringList loadList = new StringList();
            if (File.Exists(fileName))
            {
                loadList.LoadFromFile(fileName);
            }

            DateTime now = DateTime.Now;
            bool found = false;
            for (int i = 0; i < loadList.Count; i++)
            {
                string currentName = string.Empty;
                string dateText = HUtil32.GetValidStr3(loadList[i].Trim(), ref currentName, new[] { ' ', '\t' }).Trim();
                if (!string.Equals(currentName, name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!TryAddDateTimeListExpiry(dateText, now, days, hours, minutes, out DateTime expiryTime))
                {
                    return false;
                }

                loadList[i] = name + '\t' + FormatDateTimeListExpiry(expiryTime);
                found = true;
                break;
            }

            if (!found)
            {
                if (!TryAddDateTimeListExpiry(string.Empty, now, days, hours, minutes, out DateTime expiryTime))
                {
                    return false;
                }

                loadList.Add(name + '\t' + FormatDateTimeListExpiry(expiryTime));
            }

            loadList.SaveToFile(fileName);
            return true;
        }

        private static bool TryAddDateTimeListExpiry(string dateText, DateTime now, int days, int hours, int minutes, out DateTime expiryTime)
        {
            DateTime baseTime = TryParseDateTimeListExpiry(dateText, out DateTime currentExpiry) && currentExpiry > now
                ? currentExpiry
                : now;

            try
            {
                expiryTime = baseTime.AddDays(days).AddHours(hours).AddMinutes(minutes);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                expiryTime = default;
                return false;
            }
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

        private static void ActionOfDelDateList(string name, string fileName)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            EnsureParentDirectory(fileName);
            using StringList loadList = new StringList();
            if (File.Exists(fileName))
            {
                loadList.LoadFromFile(fileName);
            }

            bool found = false;
            for (int i = 0; i < loadList.Count; i++)
            {
                string currentName = string.Empty;
                HUtil32.GetValidStr3(loadList[i].Trim(), ref currentName, new[] { ' ', '\t' });
                if (string.Equals(currentName, name, StringComparison.OrdinalIgnoreCase))
                {
                    loadList.RemoveAt(i);
                    found = true;
                    break;
                }
            }

            if (found)
            {
                loadList.SaveToFile(fileName);
            }
        }

        private static void SaveDenyIpAddrList()
        {
            string fileName = SystemShare.GetEnvirFilePath("DenyIPAddrList.txt");
            EnsureParentDirectory(fileName);
            EnsureTextFileExists(fileName);

            HashSet<string> exists = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> merged = new List<string>();
            using StringList loadList = new StringList();
            loadList.LoadFromFile(fileName);
            for (int i = 0; i < loadList.Count; i++)
            {
                string line = loadList[i].Trim();
                if (!string.IsNullOrWhiteSpace(line) && exists.Add(line))
                {
                    merged.Add(line);
                }
            }

            if (SystemShare.DenyIPAddrList != null)
            {
                for (int i = 0; i < SystemShare.DenyIPAddrList.Count; i++)
                {
                    string ipAddr = SystemShare.DenyIPAddrList[i]?.Trim();
                    if (!string.IsNullOrWhiteSpace(ipAddr) && exists.Add(ipAddr))
                    {
                        merged.Add(ipAddr);
                    }
                }
            }

            if (SystemShare.DenyIPAddrList == null)
            {
                SystemShare.DenyIPAddrList = merged;
            }
            else
            {
                SystemShare.DenyIPAddrList.Clear();
                for (int i = 0; i < merged.Count; i++)
                {
                    SystemShare.DenyIPAddrList.Add(merged[i]);
                }
            }
            using StringList saveList = new StringList();
            for (int i = 0; i < merged.Count; i++)
            {
                saveList.Add(merged[i]);
            }
            saveList.SaveToFile(fileName);
        }

        private static void EnsureTextFileExists(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || File.Exists(fileName))
            {
                return;
            }

            EnsureParentDirectory(fileName);
            File.WriteAllText(fileName, string.Empty, System.Text.Encoding.GetEncoding("gb2312"));
        }

        private string GetJoinedArgs(QuestActionInfo questActionInfo, int startIndex)
        {
            if (questActionInfo.Args == null || questActionInfo.Args.Length <= startIndex)
            {
                return string.Empty;
            }

            System.Text.StringBuilder stringBuilder = new System.Text.StringBuilder();
            for (int i = startIndex; i < questActionInfo.Args.Length; i++)
            {
                if (stringBuilder.Length > 0)
                {
                    stringBuilder.Append(' ');
                }
                stringBuilder.Append(questActionInfo.Args[i]);
            }

            return stringBuilder.ToString();
        }

        private string GetJoinedArgs(QuestActionInfo questActionInfo, int startIndex, int endExclusive)
        {
            if (questActionInfo.Args == null || questActionInfo.Args.Length <= startIndex || endExclusive <= startIndex)
            {
                return string.Empty;
            }

            int endIndex = Math.Min(endExclusive, questActionInfo.Args.Length);
            System.Text.StringBuilder stringBuilder = new System.Text.StringBuilder();
            for (int i = startIndex; i < endIndex; i++)
            {
                if (stringBuilder.Length > 0)
                {
                    stringBuilder.Append(' ');
                }
                stringBuilder.Append(questActionInfo.Args[i]);
            }

            return stringBuilder.ToString();
        }

        private bool MoveActorByScript(IPlayerActor actor, string mapParam, string xParam, string yParam)
        {
            if (actor == null || actor.Death)
            {
                return false;
            }

            string mapName = string.IsNullOrEmpty(mapParam) ? string.Empty : GetLineVariableText(actor, mapParam);
            if (string.IsNullOrEmpty(mapName))
            {
                return false;
            }

            short x = string.IsNullOrEmpty(xParam) ? (short)-1 : HUtil32.StrToInt16(GetLineVariableText(actor, xParam), -1);
            short y = string.IsNullOrEmpty(yParam) ? (short)-1 : HUtil32.StrToInt16(GetLineVariableText(actor, yParam), -1);
            actor.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            if (x >= 0 && y >= 0)
            {
                actor.SpaceMove(mapName, x, y, 0);
            }
            else
            {
                actor.MapRandomMove(mapName, 0);
            }
            return true;
        }

        private void MoveActorByScript(INormNpc normNpc, IPlayerActor actor, string mapParam, string xParam, string yParam, int minLevel, string label)
        {
            if (!PassMoveLevel(actor, minLevel))
            {
                return;
            }

            if (MoveActorByScript(actor, mapParam, xParam, yParam))
            {
                RunMoveLabel(normNpc, actor, label);
            }
        }

        private int GetMoveMinLevel(IPlayerActor playerActor, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return 0;
            }

            return ResolveScriptInt(playerActor, GetLineVariableText(playerActor, value), 0);
        }

        private string GetMoveLabel(IPlayerActor playerActor, string value)
        {
            return string.IsNullOrEmpty(value) ? string.Empty : GetLineVariableText(playerActor, value);
        }

        private static bool PassMoveLevel(IPlayerActor actor, int minLevel)
        {
            return actor != null && (minLevel <= 0 || actor.Abil.Level >= minLevel);
        }

        private static bool IsGuildChief(IPlayerActor playerActor)
        {
            return playerActor?.MyGuild != null && playerActor.GuildRankNo == 1;
        }

        private static bool IsGroupMaster(IPlayerActor playerActor)
        {
            return playerActor != null && playerActor.GroupOwner != 0 && playerActor.GroupOwner == playerActor.ActorId;
        }

        private static void RunMoveLabel(INormNpc normNpc, IPlayerActor actor, string label)
        {
            if (normNpc == null || actor == null || string.IsNullOrWhiteSpace(label))
            {
                return;
            }

            normNpc.GotoLable(actor, label.Trim(), false);
        }

        private static INormNpc ResolveGotoLabelNpc(INormNpc normNpc, int scriptType)
        {
            return scriptType == 0 ? SystemShare.FunctionNPC : normNpc ?? SystemShare.FunctionNPC;
        }

        private static IList<IPlayerActor> GetGroupPlayers(IPlayerActor playerActor)
        {
            List<IPlayerActor> result = new List<IPlayerActor>();
            if (playerActor == null || playerActor.GroupOwner == 0)
            {
                return result;
            }

            IPlayerActor groupOwner = playerActor.GroupOwner == playerActor.ActorId
                ? playerActor
                : SystemShare.ActorMgr.Get(playerActor.GroupOwner) as IPlayerActor;
            if (groupOwner?.GroupMembers == null)
            {
                return result;
            }

            for (int i = 0; i < groupOwner.GroupMembers.Count; i++)
            {
                IPlayerActor member = groupOwner.GroupMembers[i];
                if (member != null && !member.Death)
                {
                    result.Add(member);
                }
            }

            return result;
        }

        private static IList<IPlayerActor> GetCurrentMapPlayers(IPlayerActor playerActor)
        {
            List<IPlayerActor> result = new List<IPlayerActor>();
            if (playerActor?.Envir == null)
            {
                return result;
            }

            foreach (IPlayerActor playObject in SystemShare.WorldEngine.GetPlayObjects())
            {
                if (playObject != null && !playObject.Death && !playObject.Ghost && ReferenceEquals(playObject.Envir, playerActor.Envir))
                {
                    result.Add(playObject);
                }
            }

            return result;
        }

        private static IList<IPlayerActor> GetOnlineGuildPlayers(IPlayerActor playerActor)
        {
            List<IPlayerActor> result = new List<IPlayerActor>();
            if (playerActor?.MyGuild?.RankList == null)
            {
                return result;
            }

            HashSet<int> actorIds = new HashSet<int>();
            for (int i = 0; i < playerActor.MyGuild.RankList.Count; i++)
            {
                GuildRank guildRank = playerActor.MyGuild.RankList[i];
                if (guildRank?.MemberList == null)
                {
                    continue;
                }

                for (int j = 0; j < guildRank.MemberList.Count; j++)
                {
                    GuildMember guildMember = guildRank.MemberList[j];
                    IPlayerActor guildPlayer = guildMember.PlayObject ?? SystemShare.WorldEngine.GetPlayObject(guildMember.MemberName);
                    if (guildPlayer != null && !guildPlayer.Death && actorIds.Add(guildPlayer.ActorId))
                    {
                        result.Add(guildPlayer);
                    }
                }
            }

            return result;
        }

        private static IList<IPlayerActor> GetRangePlayers(IPlayerActor playerActor, int centerX, int centerY, int range)
        {
            List<IPlayerActor> result = new List<IPlayerActor>();
            if (playerActor?.Envir == null || range < 0)
            {
                return result;
            }

            foreach (IPlayerActor playObject in GetCurrentMapPlayers(playerActor))
            {
                if (Math.Abs(playObject.CurrX - centerX) <= range && Math.Abs(playObject.CurrY - centerY) <= range)
                {
                    result.Add(playObject);
                }
            }

            return result;
        }

        private static IList<IPlayerActor> FilterGotoLabelTargetsInRange(IList<IPlayerActor> sourceTargets, IEnvirnoment envir, int centerX, int centerY, int range)
        {
            List<IPlayerActor> result = new List<IPlayerActor>();
            if (sourceTargets == null || envir == null || range < 0)
            {
                return result;
            }

            HashSet<int> actorIds = new HashSet<int>();
            for (int i = 0; i < sourceTargets.Count; i++)
            {
                IPlayerActor target = sourceTargets[i];
                if (target == null || target.Death || target.Ghost || !ReferenceEquals(target.Envir, envir))
                {
                    continue;
                }
                if (Math.Abs(target.CurrX - centerX) > range || Math.Abs(target.CurrY - centerY) > range)
                {
                    continue;
                }
                if (actorIds.Add(target.ActorId))
                {
                    result.Add(target);
                }
            }

            return result;
        }

        private static int TriggerGotoLabelTargets(INormNpc scriptNpc, IEnumerable<IPlayerActor> targets, string label)
        {
            if (scriptNpc == null || targets == null || string.IsNullOrWhiteSpace(label))
            {
                return 0;
            }

            HashSet<int> actorIds = new HashSet<int>();
            int count = 0;
            foreach (IPlayerActor target in targets)
            {
                if (target == null || target.Death || target.Ghost || !actorIds.Add(target.ActorId))
                {
                    continue;
                }
                scriptNpc.GotoLable(target, label.Trim(), false);
                count++;
            }

            return count;
        }

        private IList<IPlayerActor> GetMapPlayers(string mapName)
        {
            List<IPlayerActor> result = new List<IPlayerActor>();
            if (string.IsNullOrEmpty(mapName))
            {
                return result;
            }

            IEnvirnoment envir = SystemShare.MapMgr.FindMap(mapName);
            if (envir == null)
            {
                return result;
            }

            IList<IPlayerActor> mapPlayers = result;
            SystemShare.WorldEngine.GetMapRageHuman(envir, 0, 0, 1000, ref mapPlayers);
            return result;
        }

        private bool SetScriptVariable(IPlayerActor playerActor, string varName, string value)
        {
            if (string.IsNullOrWhiteSpace(varName))
            {
                return false;
            }

            string sVar = string.Empty;
            string sValue = string.Empty;
            int nValue = HUtil32.StrToInt(value, 0);
            VarInfo varInfo = GetVarValue(playerActor, varName, ref sVar, ref sValue, ref nValue);
            switch (varInfo.VarAttr)
            {
                case VarAttr.aFixStr:
                    return SetValNameValue(playerActor, sVar, value ?? string.Empty, HUtil32.StrToInt(value, 0));
                case VarAttr.aDynamic:
                    return SetDynamicValue(playerActor, sVar, value ?? string.Empty, HUtil32.StrToInt(value, 0));
                default:
                    return SetMovDataValNameValue(playerActor, varName, value ?? string.Empty, HUtil32.StrToInt(value, 0), HUtil32.IsStringNumber(value) ? 1 : 0);
            }
        }

        private sealed class SimpleIniFile : IDisposable
        {
            private readonly string filePath;
            private readonly Dictionary<string, Dictionary<string, string>> sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            public SimpleIniFile(string filePath)
            {
                this.filePath = filePath;
                Load();
            }

            public string ReadString(string section, string key, string defaultValue)
            {
                if (sections.TryGetValue(section, out Dictionary<string, string> keys) && keys.TryGetValue(key, out string value))
                {
                    return value;
                }

                return defaultValue ?? string.Empty;
            }

            public void WriteString(string section, string key, string value)
            {
                if (!sections.TryGetValue(section, out Dictionary<string, string> keys))
                {
                    keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    sections.Add(section, keys);
                }

                keys[key] = value ?? string.Empty;
            }

            public void SaveToFile()
            {
                EnsureParentDirectory(filePath);
                using StringList saveList = new StringList();
                foreach (KeyValuePair<string, Dictionary<string, string>> section in sections)
                {
                    saveList.Add("[" + section.Key + "]");
                    foreach (KeyValuePair<string, string> keyValue in section.Value)
                    {
                        saveList.Add(keyValue.Key + "=" + keyValue.Value);
                    }
                    saveList.Add(string.Empty);
                }
                saveList.SaveToFile(filePath);
            }

            public void Dispose()
            {
            }

            private void Load()
            {
                if (!File.Exists(filePath))
                {
                    return;
                }

                using StringList loadList = new StringList();
                loadList.LoadFromFile(filePath);
                Dictionary<string, string> current = GetOrCreateSection(string.Empty);
                for (int i = 0; i < loadList.Count; i++)
                {
                    string line = loadList[i].Trim();
                    if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    if (line[0] == '[' && line[^1] == ']')
                    {
                        current = GetOrCreateSection(line[1..^1].Trim());
                        continue;
                    }

                    int index = line.IndexOf('=');
                    if (index <= 0)
                    {
                        continue;
                    }

                    current[line[..index].Trim()] = line[(index + 1)..].Trim();
                }
            }

            private Dictionary<string, string> GetOrCreateSection(string section)
            {
                if (!sections.TryGetValue(section, out Dictionary<string, string> keys))
                {
                    keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    sections.Add(section, keys);
                }

                return keys;
            }
        }

        private void ActionOfAddList(string val, string fileName)
        {
            if (string.IsNullOrWhiteSpace(val) || string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            string sListFileName = fileName;
            EnsureParentDirectory(sListFileName);
            EnsureTextFileExists(sListFileName);
            using StringList loadList = new StringList();
            if (File.Exists(sListFileName))
            {
                loadList.LoadFromFile(sListFileName);
            }
            bool exists = false;
            for (int i = 0; i < loadList.Count; i++)
            {
                string s10 = loadList[i].Trim();
                if (string.Compare(val, s10, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                loadList.Add(val);
                loadList.SaveToFile(sListFileName);
            }
        }

        private void ActionOfDelList(string val, string fileName)
        {
            if (string.IsNullOrWhiteSpace(val) || string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            string sListFileName = fileName;
            EnsureParentDirectory(sListFileName);
            using StringList loadList = new StringList();
            if (File.Exists(sListFileName))
            {
                loadList.LoadFromFile(sListFileName);
            }
            bool bo15 = false;
            for (int i = 0; i < loadList.Count; i++)
            {
                string s10 = loadList[i].Trim();
                if (string.Compare(val, s10, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    loadList.RemoveAt(i);
                    bo15 = true;
                    break;
                }
            }
            if (bo15)
            {
                loadList.SaveToFile(sListFileName);
            }
        }

        private void ScriptActionError(INormNpc normNpc, IPlayerActor playerActor, string sErrMsg, QuestActionInfo questActionInfo, ExecutionCode sCmd)
        {
            const string sOutMessage = "[脚本错误] {0} 脚本命令:{1} NPC名称:{2} 地图:{3}({4}:{5}) 参数1:{6} 参数2:{7} 参数3:{8} 参数4:{9} 参数5:{10} 参数6:{11}";
            string sMsg = string.Format(sOutMessage, sErrMsg, sCmd, normNpc.ChrName, normNpc.MapName, normNpc.CurrX, normNpc.CurrY, questActionInfo.sParam1, questActionInfo.sParam2, questActionInfo.sParam3, questActionInfo.sParam4, questActionInfo.sParam5, questActionInfo.sParam6);
            LogService.Error(sMsg);
        }

        public void Dispose(object obj)
        {
            obj = null;
        }
    }
}
