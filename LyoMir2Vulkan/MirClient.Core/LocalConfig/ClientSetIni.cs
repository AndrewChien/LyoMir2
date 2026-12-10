using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using MirClient.Core.Systems;

namespace MirClient.Core.LocalConfig;

public static class ClientSetIni
{
    private const string SectionBasic = "Basic";
    private const string SectionOptions = "Options";
    private const string SectionProtect = "Protect";
    private const string SectionAssistant = "Ass";
    private const string SectionHotkey = "Hotkey";

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetPrivateProfileString(
        string section,
        string key,
        string defaultValue,
        StringBuilder retVal,
        int size,
        string filePath);

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool WritePrivateProfileString(
        string section,
        string key,
        string? value,
        string filePath);

    public readonly record struct BasicSettings(
        bool ShowActorName,
        bool DuraWarning,
        bool AutoFixItem,
        bool AutoAttack,
        bool ShowDropItems,
        bool ShowDropItemsFilter,
        bool AutoPickUpFilter,
        bool AutoPickUp,
        bool PickUpAllItems,
        bool HideDeathBody,
        bool ShowHumanWing,
        bool ShakeScreen,
        bool StruckShow,
        bool ShowPerfOverlay,
        int HitSpeedRate,
        int MagSpeedRate,
        int MoveSpeedRate)
    {
        public static BasicSettings Defaults => new(
            ShowActorName: true,
            DuraWarning: true,
            AutoFixItem: true,
            AutoAttack: false,
            ShowDropItems: true,
            ShowDropItemsFilter: true,
            AutoPickUpFilter: false,
            AutoPickUp: true,
            PickUpAllItems: false,
            HideDeathBody: false,
            ShowHumanWing: false,
            ShakeScreen: true,
            StruckShow: true,
            ShowPerfOverlay: false,
            HitSpeedRate: 0,
            MagSpeedRate: 0,
            MoveSpeedRate: 0);
    }

    public readonly record struct AssistantSettings(
        bool ReturnTownWhenHpDrugEmpty,
        bool ReturnTownWhenMpDrugEmpty,
        bool ReturnTownWhenBujukEmpty,
        bool ReturnTownWhenBagFull,
        bool CustomItemFilter,
        bool CustomMonsterFilter)
    {
        public static AssistantSettings Defaults => new(
            ReturnTownWhenHpDrugEmpty: false,
            ReturnTownWhenMpDrugEmpty: false,
            ReturnTownWhenBujukEmpty: false,
            ReturnTownWhenBagFull: false,
            CustomItemFilter: false,
            CustomMonsterFilter: false);
    }

    public readonly record struct FloatingBeltSettings(
        bool BeltMode,
        int BeltPositionX,
        int BeltPositionY)
    {
        public static FloatingBeltSettings Defaults => new(
            BeltMode: LegacyFloatingBeltWindowRules.DefaultBeltMode,
            BeltPositionX: LegacyFloatingBeltWindowRules.DefaultBeltPositionX,
            BeltPositionY: LegacyFloatingBeltWindowRules.DefaultBeltPositionY);
    }

    public readonly record struct ProtectSettings(
        bool RenewHPIsAuto,
        bool RenewMPIsAuto,
        bool RenewSpecialIsAuto,
        bool RenewBookIsAuto,
        bool HeroRenewHPIsAuto,
        bool HeroRenewMPIsAuto,
        bool HeroRenewSpecialIsAuto,
        bool HeroSidestep,
        bool RenewSpecialIsAutoMP,
        int RenewHPTime,
        int RenewMPTime,
        int RenewSpecialTime,
        int RenewBookTime,
        int HeroRenewHPTime,
        int HeroRenewMPTime,
        int HeroRenewSpecialTime,
        int RenewHPPercent,
        int RenewMPPercent,
        int RenewSpecialPercent,
        int RenewBookPercent,
        int RenewBookNowBookIndex,
        int HeroRenewHPPercent,
        int HeroRenewMPPercent,
        int HeroRenewSpecialPercent,
        int HeroPerSidestep)
    {
        public static ProtectSettings Defaults => new(
            RenewHPIsAuto: false,
            RenewMPIsAuto: false,
            RenewSpecialIsAuto: false,
            RenewBookIsAuto: false,
            HeroRenewHPIsAuto: true,
            HeroRenewMPIsAuto: true,
            HeroRenewSpecialIsAuto: true,
            HeroSidestep: false,
            RenewSpecialIsAutoMP: true,
            RenewHPTime: 4000,
            RenewMPTime: 4000,
            RenewSpecialTime: 4000,
            RenewBookTime: 4000,
            HeroRenewHPTime: 4000,
            HeroRenewMPTime: 4000,
            HeroRenewSpecialTime: 1000,
            RenewHPPercent: 10,
            RenewMPPercent: 10,
            RenewSpecialPercent: 10,
            RenewBookPercent: 10,
            RenewBookNowBookIndex: 0,
            HeroRenewHPPercent: 88,
            HeroRenewMPPercent: 88,
            HeroRenewSpecialPercent: 88,
            HeroPerSidestep: 20);
    }

    public readonly record struct HotkeySettings(
        bool UseHotkey,
        int HeroCallHero,
        int HeroSetAttackState,
        int HeroSetGuard,
        int HeroSetTarget,
        int HeroUnionHit,
        int SwitchAttackMode,
        int SwitchMiniMap,
        int SerieSkill)
    {
        public static HotkeySettings Defaults => new(
            UseHotkey: false,
            HeroCallHero: 0,
            HeroSetAttackState: 0,
            HeroSetGuard: 0,
            HeroSetTarget: 0,
            HeroUnionHit: 0,
            SwitchAttackMode: 0,
            SwitchMiniMap: 0,
            SerieSkill: 0);
    }

    public static BasicSettings LoadBasic(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return BasicSettings.Defaults;

        BasicSettings d = BasicSettings.Defaults;
        return new BasicSettings(
            ShowActorName: ReadBool(filePath, SectionBasic, "ShowActorName", d.ShowActorName),
            DuraWarning: ReadBool(filePath, SectionBasic, "DuraWarning", d.DuraWarning),
            AutoFixItem: ReadBool(filePath, SectionBasic, "AutoFixItem", d.AutoFixItem),
            AutoAttack: ReadBool(filePath, SectionBasic, "AutoAttack", d.AutoAttack),
            ShowDropItems: ReadBool(filePath, SectionBasic, "ShowDropItems", d.ShowDropItems),
            ShowDropItemsFilter: ReadBool(filePath, SectionBasic, "ShowDropItemsFilter", d.ShowDropItemsFilter),
            AutoPickUpFilter: ReadBool(filePath, SectionBasic, "AutoPickUpFilter", d.AutoPickUpFilter),
            AutoPickUp: ReadBool(filePath, SectionBasic, "AutoPickUp", d.AutoPickUp),
            PickUpAllItems: ReadBool(filePath, SectionBasic, "PickUpAllItem", d.PickUpAllItems),
            HideDeathBody: ReadBool(filePath, SectionBasic, "HideDeathBody", d.HideDeathBody),
            ShowHumanWing: ReadBool(filePath, SectionBasic, "ShowHumanWing", d.ShowHumanWing),
            ShakeScreen: ReadBool(filePath, SectionBasic, "ShakeScreen", d.ShakeScreen),
            StruckShow: ReadBool(filePath, SectionBasic, "StruckShow", d.StruckShow),
            ShowPerfOverlay: ReadBool(filePath, SectionBasic, "ShowPerfOverlay", d.ShowPerfOverlay),
            HitSpeedRate: ReadInt(filePath, SectionBasic, "HitSpeedRate", d.HitSpeedRate),
            MagSpeedRate: ReadInt(filePath, SectionBasic, "MagSpeedRate", d.MagSpeedRate),
            MoveSpeedRate: ReadInt(filePath, SectionBasic, "MoveSpeedRate", d.MoveSpeedRate));
    }

    public static void SaveBasic(string filePath, BasicSettings settings)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        _ = WriteBool(filePath, SectionBasic, "ShowActorName", settings.ShowActorName);
        _ = WriteBool(filePath, SectionBasic, "DuraWarning", settings.DuraWarning);
        _ = WriteBool(filePath, SectionBasic, "AutoFixItem", settings.AutoFixItem);
        _ = WriteBool(filePath, SectionBasic, "AutoAttack", settings.AutoAttack);
        _ = WriteBool(filePath, SectionBasic, "ShowDropItems", settings.ShowDropItems);
        _ = WriteBool(filePath, SectionBasic, "ShowDropItemsFilter", settings.ShowDropItemsFilter);
        _ = WriteBool(filePath, SectionBasic, "AutoPickUpFilter", settings.AutoPickUpFilter);
        _ = WriteBool(filePath, SectionBasic, "AutoPickUp", settings.AutoPickUp);
        _ = WriteBool(filePath, SectionBasic, "PickUpAllItem", settings.PickUpAllItems);
        _ = WriteBool(filePath, SectionBasic, "HideDeathBody", settings.HideDeathBody);
        _ = WriteBool(filePath, SectionBasic, "ShowHumanWing", settings.ShowHumanWing);
        _ = WriteBool(filePath, SectionBasic, "ShakeScreen", settings.ShakeScreen);
        _ = WriteBool(filePath, SectionBasic, "StruckShow", settings.StruckShow);
        _ = WriteBool(filePath, SectionBasic, "ShowPerfOverlay", settings.ShowPerfOverlay);
        _ = WriteInt(filePath, SectionBasic, "HitSpeedRate", settings.HitSpeedRate);
        _ = WriteInt(filePath, SectionBasic, "MagSpeedRate", settings.MagSpeedRate);
        _ = WriteInt(filePath, SectionBasic, "MoveSpeedRate", settings.MoveSpeedRate);
    }

    public static AssistantSettings LoadAssistant(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return AssistantSettings.Defaults;

        AssistantSettings d = AssistantSettings.Defaults;
        return new AssistantSettings(
            ReturnTownWhenHpDrugEmpty: ReadBool(filePath, SectionAssistant, "1", d.ReturnTownWhenHpDrugEmpty),
            ReturnTownWhenMpDrugEmpty: ReadBool(filePath, SectionAssistant, "2", d.ReturnTownWhenMpDrugEmpty),
            ReturnTownWhenBujukEmpty: ReadBool(filePath, SectionAssistant, "3", d.ReturnTownWhenBujukEmpty),
            ReturnTownWhenBagFull: ReadBool(filePath, SectionAssistant, "4", d.ReturnTownWhenBagFull),
            CustomItemFilter: ReadBool(filePath, SectionAssistant, "5", d.CustomItemFilter),
            CustomMonsterFilter: ReadBool(filePath, SectionAssistant, "6", d.CustomMonsterFilter));
    }

    public static void SaveAssistant(string filePath, AssistantSettings settings)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        _ = WriteBool(filePath, SectionAssistant, "1", settings.ReturnTownWhenHpDrugEmpty);
        _ = WriteBool(filePath, SectionAssistant, "2", settings.ReturnTownWhenMpDrugEmpty);
        _ = WriteBool(filePath, SectionAssistant, "3", settings.ReturnTownWhenBujukEmpty);
        _ = WriteBool(filePath, SectionAssistant, "4", settings.ReturnTownWhenBagFull);
        _ = WriteBool(filePath, SectionAssistant, "5", settings.CustomItemFilter);
        _ = WriteBool(filePath, SectionAssistant, "6", settings.CustomMonsterFilter);
    }

    public static FloatingBeltSettings LoadFloatingBelt(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return FloatingBeltSettings.Defaults;

        FloatingBeltSettings d = FloatingBeltSettings.Defaults;
        return new FloatingBeltSettings(
            BeltMode: ReadBool(filePath, SectionOptions, LegacyFloatingBeltWindowRules.BeltModeKey, d.BeltMode),
            BeltPositionX: ReadInt(filePath, SectionOptions, LegacyFloatingBeltWindowRules.BeltPositionXKey, d.BeltPositionX),
            BeltPositionY: ReadInt(filePath, SectionOptions, LegacyFloatingBeltWindowRules.BeltPositionYKey, d.BeltPositionY));
    }

    public static void SaveFloatingBelt(string filePath, FloatingBeltSettings settings)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        _ = WriteBool(filePath, SectionOptions, LegacyFloatingBeltWindowRules.BeltModeKey, settings.BeltMode);
        _ = WriteInt(filePath, SectionOptions, LegacyFloatingBeltWindowRules.BeltPositionXKey, settings.BeltPositionX);
        _ = WriteInt(filePath, SectionOptions, LegacyFloatingBeltWindowRules.BeltPositionYKey, settings.BeltPositionY);
    }

    public static ProtectSettings LoadProtect(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return ProtectSettings.Defaults;

        ProtectSettings d = ProtectSettings.Defaults;
        return new ProtectSettings(
            RenewHPIsAuto: ReadBool(filePath, SectionProtect, "RenewHPIsAuto", d.RenewHPIsAuto),
            RenewMPIsAuto: ReadBool(filePath, SectionProtect, "RenewMPIsAuto", d.RenewMPIsAuto),
            RenewSpecialIsAuto: ReadBool(filePath, SectionProtect, "RenewSpecialIsAuto", d.RenewSpecialIsAuto),
            RenewBookIsAuto: ReadBool(filePath, SectionProtect, "RenewBookIsAuto", d.RenewBookIsAuto),
            HeroRenewHPIsAuto: ReadBool(filePath, SectionProtect, "HeroRenewHPIsAuto", d.HeroRenewHPIsAuto),
            HeroRenewMPIsAuto: ReadBool(filePath, SectionProtect, "HeroRenewMPIsAuto", d.HeroRenewMPIsAuto),
            HeroRenewSpecialIsAuto: ReadBool(filePath, SectionProtect, "HeroRenewSpecialIsAuto", d.HeroRenewSpecialIsAuto),
            HeroSidestep: ReadBool(filePath, SectionProtect, "HeroSidestep", d.HeroSidestep),
            RenewSpecialIsAutoMP: ReadBool(filePath, SectionProtect, "RenewSpecialIsAuto_MP", d.RenewSpecialIsAutoMP),
            RenewHPTime: ReadInt(filePath, SectionProtect, "RenewHPTime", d.RenewHPTime),
            RenewMPTime: ReadInt(filePath, SectionProtect, "RenewMPTime", d.RenewMPTime),
            RenewSpecialTime: ReadInt(filePath, SectionProtect, "RenewSpecialTime", d.RenewSpecialTime),
            RenewBookTime: ReadInt(filePath, SectionProtect, "RenewBookTime", d.RenewBookTime),
            HeroRenewHPTime: ReadInt(filePath, SectionProtect, "HeroRenewHPTime", d.HeroRenewHPTime),
            HeroRenewMPTime: ReadInt(filePath, SectionProtect, "HeroRenewMPTime", d.HeroRenewMPTime),
            HeroRenewSpecialTime: ReadInt(filePath, SectionProtect, "HeroRenewSpecialTime", d.HeroRenewSpecialTime),
            RenewHPPercent: ReadInt(filePath, SectionProtect, "RenewHPPercent", d.RenewHPPercent),
            RenewMPPercent: ReadInt(filePath, SectionProtect, "RenewMPPercent", d.RenewMPPercent),
            RenewSpecialPercent: ReadInt(filePath, SectionProtect, "RenewSpecialPercent", d.RenewSpecialPercent),
            RenewBookPercent: ReadInt(filePath, SectionProtect, "RenewBookPercent", d.RenewBookPercent),
            RenewBookNowBookIndex: ReadInt(filePath, SectionProtect, "RenewBookNowBookIndex", d.RenewBookNowBookIndex),
            HeroRenewHPPercent: ReadInt(filePath, SectionProtect, "HeroRenewHPPercent", d.HeroRenewHPPercent),
            HeroRenewMPPercent: ReadInt(filePath, SectionProtect, "HeroRenewMPPercent", d.HeroRenewMPPercent),
            HeroRenewSpecialPercent: ReadInt(filePath, SectionProtect, "HeroRenewSpecialPercent", d.HeroRenewSpecialPercent),
            HeroPerSidestep: ReadInt(filePath, SectionProtect, "HeroPerSidestep", d.HeroPerSidestep));
    }

    public static void SaveProtect(string filePath, ProtectSettings settings)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        _ = WriteBool(filePath, SectionProtect, "RenewHPIsAuto", settings.RenewHPIsAuto);
        _ = WriteBool(filePath, SectionProtect, "RenewMPIsAuto", settings.RenewMPIsAuto);
        _ = WriteBool(filePath, SectionProtect, "RenewSpecialIsAuto", settings.RenewSpecialIsAuto);
        _ = WriteBool(filePath, SectionProtect, "HeroRenewHPIsAuto", settings.HeroRenewHPIsAuto);
        _ = WriteBool(filePath, SectionProtect, "HeroRenewMPIsAuto", settings.HeroRenewMPIsAuto);
        _ = WriteBool(filePath, SectionProtect, "HeroRenewSpecialIsAuto", settings.HeroRenewSpecialIsAuto);
        _ = WriteBool(filePath, SectionProtect, "HeroSidestep", settings.HeroSidestep);
        _ = WriteBool(filePath, SectionProtect, "RenewSpecialIsAuto_MP", settings.RenewSpecialIsAutoMP);
        _ = WriteBool(filePath, SectionProtect, "RenewBookIsAuto", settings.RenewBookIsAuto);
        _ = WriteInt(filePath, SectionProtect, "RenewHPTime", settings.RenewHPTime);
        _ = WriteInt(filePath, SectionProtect, "RenewMPTime", settings.RenewMPTime);
        _ = WriteInt(filePath, SectionProtect, "RenewSpecialTime", settings.RenewSpecialTime);
        _ = WriteInt(filePath, SectionProtect, "HeroRenewHPTime", settings.HeroRenewHPTime);
        _ = WriteInt(filePath, SectionProtect, "HeroRenewMPTime", settings.HeroRenewMPTime);
        _ = WriteInt(filePath, SectionProtect, "HeroRenewSpecialTime", settings.HeroRenewSpecialTime);
        _ = WriteInt(filePath, SectionProtect, "RenewBookTime", settings.RenewBookTime);
        _ = WriteInt(filePath, SectionProtect, "RenewHPPercent", settings.RenewHPPercent);
        _ = WriteInt(filePath, SectionProtect, "RenewMPPercent", settings.RenewMPPercent);
        _ = WriteInt(filePath, SectionProtect, "RenewSpecialPercent", settings.RenewSpecialPercent);
        _ = WriteInt(filePath, SectionProtect, "HeroRenewHPPercent", settings.HeroRenewHPPercent);
        _ = WriteInt(filePath, SectionProtect, "HeroRenewMPPercent", settings.HeroRenewMPPercent);
        _ = WriteInt(filePath, SectionProtect, "HeroRenewSpecialPercent", settings.HeroRenewSpecialPercent);
        _ = WriteInt(filePath, SectionProtect, "HeroPerSidestep", settings.HeroPerSidestep);
        _ = WriteInt(filePath, SectionProtect, "RenewBookPercent", settings.RenewBookPercent);
        _ = WriteInt(filePath, SectionProtect, "RenewBookNowBookIndex", settings.RenewBookNowBookIndex);
    }

    public static HotkeySettings LoadHotkeys(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            return HotkeySettings.Defaults;

        HotkeySettings d = HotkeySettings.Defaults;
        return new HotkeySettings(
            UseHotkey: ReadBool(filePath, SectionHotkey, "UseHotkey", d.UseHotkey),
            HeroCallHero: ReadInt(filePath, SectionHotkey, "HeroCallHero", d.HeroCallHero),
            HeroSetAttackState: ReadInt(filePath, SectionHotkey, "HeroSetAttackState", d.HeroSetAttackState),
            HeroSetGuard: ReadInt(filePath, SectionHotkey, "HeroSetGuard", d.HeroSetGuard),
            HeroSetTarget: ReadInt(filePath, SectionHotkey, "HeroSetTarget", d.HeroSetTarget),
            HeroUnionHit: ReadInt(filePath, SectionHotkey, "HeroUnionHit", d.HeroUnionHit),
            SwitchAttackMode: ReadInt(filePath, SectionHotkey, "SwitchAttackMode", d.SwitchAttackMode),
            SwitchMiniMap: ReadInt(filePath, SectionHotkey, "SwitchMiniMap", d.SwitchMiniMap),
            SerieSkill: ReadInt(filePath, SectionHotkey, "SerieSkill", d.SerieSkill));
    }

    public static void SaveHotkeys(string filePath, HotkeySettings settings)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return;

        string? dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        _ = WriteBool(filePath, SectionHotkey, "UseHotkey", settings.UseHotkey);
        _ = WriteInt(filePath, SectionHotkey, "HeroCallHero", settings.HeroCallHero);
        _ = WriteInt(filePath, SectionHotkey, "HeroSetAttackState", settings.HeroSetAttackState);
        _ = WriteInt(filePath, SectionHotkey, "HeroSetGuard", settings.HeroSetGuard);
        _ = WriteInt(filePath, SectionHotkey, "HeroSetTarget", settings.HeroSetTarget);
        _ = WriteInt(filePath, SectionHotkey, "HeroUnionHit", settings.HeroUnionHit);
        _ = WriteInt(filePath, SectionHotkey, "SwitchAttackMode", settings.SwitchAttackMode);
        _ = WriteInt(filePath, SectionHotkey, "SwitchMiniMap", settings.SwitchMiniMap);
        _ = WriteInt(filePath, SectionHotkey, "SerieSkill", settings.SerieSkill);
    }

    private static bool ReadBool(string filePath, string section, string key, bool defaultValue)
    {
        var sb = new StringBuilder(128);
        _ = GetPrivateProfileString(section, key, defaultValue ? "1" : "0", sb, sb.Capacity, filePath);
        string value = sb.ToString().Trim();
        if (value.Length == 0)
            return defaultValue;

        if (value == "1")
            return true;
        if (value == "0")
            return false;

        if (bool.TryParse(value, out bool b))
            return b;

        return defaultValue;
    }

    private static bool WriteBool(string filePath, string section, string key, bool value)
    {
        return WritePrivateProfileString(section, key, value ? "1" : "0", filePath);
    }

    private static int ReadInt(string filePath, string section, string key, int defaultValue)
    {
        var sb = new StringBuilder(128);
        _ = GetPrivateProfileString(section, key, defaultValue.ToString(), sb, sb.Capacity, filePath);
        return int.TryParse(sb.ToString().Trim(), out int value) ? value : defaultValue;
    }

    private static bool WriteInt(string filePath, string section, string key, int value)
    {
        return WritePrivateProfileString(section, key, value.ToString(), filePath);
    }
}
