namespace MirClient.Core.Systems;

public readonly record struct LegacySettingsHotkeyHeaderLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor);

public readonly record struct LegacySettingsHotkeyRowLayout(
    int Index,
    LegacyStateWindowRect HitRect,
    LegacyStateWindowRect CheckBoxRect,
    LegacyStateWindowRect DefaultHotkeyRect,
    LegacyStateWindowRect CustomHotkeyRect,
    string Caption,
    string DefaultHotkeyCaption,
    string ConfigKey,
    int CaptionTColor,
    bool RequiresHero);

public enum LegacySettingsCustomHotkeyAction
{
    None = 0,
    HeroCallHero = 1,
    HeroSetTarget = 2,
    HeroUnionHit = 3,
    HeroSetAttackState = 4,
    HeroSetGuard = 5,
    SwitchAttackMode = 6,
    SwitchMiniMap = 7,
    SerieSkill = 8
}

public static class LegacySettingsHotkeyPageRules
{
    public const int PageIndex = 4;
    public const int EnableCustomHotkeysRowIndex = 0;
    public const int FirstCustomHotkeyRowIndex = 1;
    public const int SeriesSkillRowIndex = 8;
    public const int LastCustomHotkeyRowIndex = SeriesSkillRowIndex;
    public const int RowCount = 9;

    public const int RowLeft = 25;
    public const int RowTop = 43;
    public const int RowStepY = 20;
    public const int RowHeight = 16;
    public const int EnableRowWidth = 109;
    public const int ActionRowWidth = 90;

    public const int CheckBoxLeftOffset = 2;
    public const int DefaultHotkeyLeftOffset = 95;
    public const int CustomHotkeyLeftOffset = 205;
    public const int HotkeyEditWidth = 100;
    public const int HotkeyEditHeight = 16;
    public const int HeaderTopOffset = RowTop + 22;

    public const int DescriptionHeaderLeftOffset = RowLeft + 3;
    public const int DefaultHeaderLeftOffset = RowLeft + 108 + 3;
    public const int CustomHeaderLeftOffset = RowLeft + 208 + 3;

    public const int CaptionTextLeftOffset = 3;
    public const int CaptionTextTopOffset = 1;
    public const int EnableCaptionTextTopOffset = 3;

    public const int ClBlack = LegacyTextRenderingRules.ClBlack;
    public const int ClSilver = LegacyTextRenderingRules.ClSilver;
    public const int ClLime = 0x00FF00;

    public const int VirtualKeyTab = 0x09;
    public const int VirtualKeyBack = 0x08;
    public const int VirtualKeyDelete = 0x2E;
    public const int VirtualKeyA = 0x41;
    public const int VirtualKeyZ = 0x5A;

    public const int LegacyModifierShift = 0x2000;
    public const int LegacyModifierControl = 0x4000;
    public const int LegacyModifierAlt = 0x8000;
    public const int LegacyModifierWin = 0x10000;

    public const string SeriesSkillHotkeyConfigKey = "SerieSkill";

    private static readonly string[] Captions =
    [
        "启用自定快捷键",
        "召唤英雄",
        "英雄攻击目标",
        "使用合击技能",
        "英雄攻击模式",
        "英雄守护模式",
        "切换攻击模式",
        "切换小地图",
        "释放连击"
    ];

    private static readonly string[] DefaultHotkeyCaptions =
    [
        "",
        "",
        "Ctrl+W",
        "Ctrl+S",
        "Ctrl+E",
        "Ctrl+Q",
        "Ctrl+H",
        "Ctrl+M",
        "Ctrl+D"
    ];

    private static readonly string[] ConfigKeys =
    [
        "UseHotkey",
        "HeroCallHero",
        "HeroSetTarget",
        "HeroUnionHit",
        "HeroSetAttackState",
        "HeroSetGuard",
        "SwitchAttackMode",
        "SwitchMiniMap",
        SeriesSkillHotkeyConfigKey
    ];

    public static IReadOnlyList<LegacySettingsHotkeyHeaderLine> BuildHeaderTextLines(int windowLeft, int windowTop) =>
    [
        new("功能描述", windowLeft + DescriptionHeaderLeftOffset, windowTop + HeaderTopOffset, ClSilver, ClBlack),
        new("默认快捷键", windowLeft + DefaultHeaderLeftOffset, windowTop + HeaderTopOffset, ClSilver, ClBlack),
        new("自定义快捷键", windowLeft + CustomHeaderLeftOffset, windowTop + HeaderTopOffset, ClSilver, ClBlack)
    ];

    public static IReadOnlyList<LegacySettingsHotkeyRowLayout> BuildVisibleRows(int windowLeft, int windowTop, bool hasHero)
    {
        var rows = new List<LegacySettingsHotkeyRowLayout>(RowCount);
        for (int i = 0; i < RowCount; i++)
        {
            if (IsHeroHotkeyRow(i) && !hasHero)
                continue;

            if (TryGetRowLayout(windowLeft, windowTop, i, out LegacySettingsHotkeyRowLayout row))
                rows.Add(row);
        }

        return rows;
    }

    public static bool TryGetRowLayout(int windowLeft, int windowTop, int index, out LegacySettingsHotkeyRowLayout layout)
    {
        layout = default;
        if ((uint)index >= RowCount)
            return false;

        int top = GetRowTop(index);
        int width = index == EnableCustomHotkeysRowIndex ? EnableRowWidth : ActionRowWidth;
        var hitRect = new LegacyStateWindowRect(windowLeft + RowLeft, windowTop + top, width, RowHeight);
        var checkRect = index == EnableCustomHotkeysRowIndex
            ? new LegacyStateWindowRect(windowLeft + RowLeft + CheckBoxLeftOffset, windowTop + top, RowHeight, RowHeight)
            : default;

        layout = new LegacySettingsHotkeyRowLayout(
            index,
            hitRect,
            checkRect,
            new LegacyStateWindowRect(windowLeft + RowLeft + DefaultHotkeyLeftOffset, windowTop + top, HotkeyEditWidth, HotkeyEditHeight),
            new LegacyStateWindowRect(windowLeft + RowLeft + CustomHotkeyLeftOffset, windowTop + top, HotkeyEditWidth, HotkeyEditHeight),
            Captions[index],
            DefaultHotkeyCaptions[index],
            ConfigKeys[index],
            index == SeriesSkillRowIndex ? ClLime : ClSilver,
            IsHeroHotkeyRow(index));
        return true;
    }

    public static int GetRowTop(int index)
    {
        int safe = Math.Clamp(index, 0, RowCount - 1);
        return safe == EnableCustomHotkeysRowIndex
            ? RowTop
            : RowTop + (RowStepY * (safe + 1));
    }

    public static bool IsHeroHotkeyRow(int index) =>
        index is >= 1 and <= 5;

    public static bool CanEditCustomHotkeyRow(int index) =>
        index is >= FirstCustomHotkeyRowIndex and <= LastCustomHotkeyRowIndex;

    public static IEnumerable<int> EnumerateCustomHotkeyRowOrder()
    {
        for (int i = FirstCustomHotkeyRowIndex; i <= LastCustomHotkeyRowIndex; i++)
            yield return i;
    }

    public static LegacySettingsCustomHotkeyAction GetActionForRow(int index) =>
        CanEditCustomHotkeyRow(index)
            ? (LegacySettingsCustomHotkeyAction)index
            : LegacySettingsCustomHotkeyAction.None;

    public static string GetConfigKey(int index) =>
        index >= 0 && index < ConfigKeys.Length ? ConfigKeys[index] : string.Empty;

    public static string GetCaption(int index) =>
        index >= 0 && index < Captions.Length ? Captions[index] : string.Empty;

    public static bool IsClearHotkeyKey(int keyCode) =>
        keyCode is VirtualKeyBack or VirtualKeyDelete;

    public static bool CanCaptureHotkeyKey(int keyCode)
    {
        return keyCode == VirtualKeyTab || keyCode is >= VirtualKeyA and <= VirtualKeyZ;
    }

    public static bool TryBuildCapturedHotkey(
        int keyCode,
        bool control,
        bool alt,
        bool shift,
        bool win,
        out int hotkey)
    {
        hotkey = 0;
        int key = keyCode;
        if (!CanCaptureHotkeyKey(key))
            return false;

        hotkey = BuildHotkey(control, alt, shift, win, key);
        return hotkey != 0;
    }

    public static int BuildHotkey(bool control, bool alt, bool shift, bool win, int keyCode)
    {
        int key = keyCode & 0xFF;
        if (key == 0)
            return 0;

        int hotkey = key;
        if (shift)
            hotkey |= LegacyModifierShift;
        if (control)
            hotkey |= LegacyModifierControl;
        if (alt)
            hotkey |= LegacyModifierAlt;
        if (win)
            hotkey |= LegacyModifierWin;
        return hotkey;
    }

    public static void SeparateHotkey(int hotkey, out bool control, out bool alt, out bool shift, out bool win, out int keyCode)
    {
        control = (hotkey & LegacyModifierControl) != 0;
        alt = (hotkey & LegacyModifierAlt) != 0;
        shift = (hotkey & LegacyModifierShift) != 0;
        win = (hotkey & LegacyModifierWin) != 0;
        keyCode = hotkey & 0xFF;
    }

    public static bool HasAnyModifier(int hotkey) =>
        (hotkey & (LegacyModifierControl | LegacyModifierAlt | LegacyModifierShift | LegacyModifierWin)) != 0;

    public static bool MatchesHotkey(int hotkey, int keyCode, bool control, bool alt, bool shift, bool win)
    {
        if (hotkey == 0)
            return false;

        SeparateHotkey(hotkey, out bool expectedControl, out bool expectedAlt, out bool expectedShift, out bool expectedWin, out int expectedKey);
        return expectedKey == (keyCode & 0xFF) &&
               expectedControl == control &&
               expectedAlt == alt &&
               expectedShift == shift &&
               expectedWin == win;
    }

    public static bool CanTriggerWhenChatVisible(int hotkey) =>
        hotkey != 0 && HasAnyModifier(hotkey);

    public static bool ShouldTriggerCustomHotkey(
        int hotkey,
        int keyCode,
        bool control,
        bool alt,
        bool shift,
        bool win,
        bool chatVisible)
    {
        if (hotkey == 0)
            return false;

        if (chatVisible && !CanTriggerWhenChatVisible(hotkey))
            return false;

        return MatchesHotkey(hotkey, keyCode, control, alt, shift, win);
    }

    public static string FormatHotkeyCaption(int hotkey)
    {
        SeparateHotkey(hotkey, out bool control, out bool alt, out bool shift, out bool win, out int keyCode);
        if (keyCode == 0)
            return string.Empty;

        var parts = new List<string>(5);
        if (control)
            parts.Add("Ctrl");
        if (shift)
            parts.Add("Shift");
        if (alt)
            parts.Add("Alt");
        if (win)
            parts.Add("Win");

        parts.Add(FormatHotkeyKeyName(keyCode));
        return string.Join("+", parts);
    }

    private static string FormatHotkeyKeyName(int keyCode)
    {
        int key = keyCode & 0xFF;
        if (key is >= VirtualKeyA and <= VirtualKeyZ)
            return ((char)key).ToString();
        if (key == VirtualKeyTab)
            return "Tab";
        return key.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
