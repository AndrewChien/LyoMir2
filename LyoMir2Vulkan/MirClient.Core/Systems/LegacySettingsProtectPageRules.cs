using System.Globalization;

namespace MirClient.Core.Systems;

public enum LegacySettingsProtectField
{
    None = 0,
    RenewHPPercent = 1,
    RenewHPTime = 2,
    RenewMPPercent = 3,
    RenewMPTime = 4,
    RenewSpecialPercent = 5,
    RenewSpecialTime = 6,
    RenewBookPercent = 7,
    RenewBookTime = 8,
    HeroRenewHPPercent = 9,
    HeroRenewHPTime = 10,
    HeroRenewMPPercent = 11,
    HeroRenewMPTime = 12,
    HeroRenewSpecialPercent = 13,
    HeroRenewSpecialTime = 14,
    HeroPerSidestep = 15
}

public readonly record struct LegacySettingsProtectTextLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    bool Bold);

public readonly record struct LegacySettingsProtectToggleRow(
    int Index,
    LegacyStateWindowRect CheckBoxRect,
    LegacyStateWindowRect HitRect,
    string Caption,
    int CaptionX,
    int CaptionY,
    int CaptionTColor);

public readonly record struct LegacySettingsProtectTextEdit(
    LegacySettingsProtectField Field,
    int ProtectIndex,
    LegacyStateWindowRect Rect,
    int DefaultValue,
    bool IsTime);

public static class LegacySettingsProtectPageRules
{
    public const int PageIndex = 2;
    public const int ProtectOptionCount = 12;
    public const int TextPercentWidth = 30;
    public const int TextTimeWidth = 40;
    public const int TextHeight = 16;
    public const int PercentLeftOffset = 60;
    public const int TimeLeftOffset = 100;
    public const int EditTopOffset = 4;
    public const int RenewBookComboWidth = 80;
    public const int RenewBookComboHeight = 16;
    public const int RenewBookListWidth = 84;
    public const int RenewBookListItemHeight = 15;
    public const int DefaultEatItemInvTimeMs = 200;
    public const int DefaultRenewPercent = 10;
    public const int DefaultHeroRenewPercent = 88;
    public const int DefaultHeroSidestepPercent = 20;
    public const int DefaultRenewHPTimeMs = 4000;
    public const int DefaultRenewMPTimeMs = 4000;
    public const int DefaultRenewSpecialTimeMs = 500;
    public const int DefaultRenewBookTimeMs = 4000;
    public const int DefaultHeroRenewHPTimeMs = 400;
    public const int DefaultHeroRenewMPTimeMs = 400;
    public const int DefaultHeroRenewSpecialTimeMs = 500;

    public static readonly string[] RenewBooks =
    [
        "随机传送卷",
        "地牢逃脱卷",
        "回城卷",
        "行会回城卷",
        "盟重传送石",
        "比奇传送石",
        "随机传送石"
    ];

    private static readonly (int Left, int Top, int Right, int Bottom)[] ProtectRects =
    [
        (35, 70 + 24 * 0, 35 + 20, 70 + 24 * 0 + 16),
        (35, 70 + 24 * 1, 35 + 20, 70 + 24 * 1 + 16),
        (35, 70 + 24 * 2, 35 + 20, 70 + 24 * 2 + 16),
        (35, 70 + 24 * 3, 35 + 20, 70 + 24 * 3 + 16),
        (35, 70 + 24 * 4, 35 + 20, 70 + 24 * 4 + 16),
        (35, 70 + 24 * 5, 35 + 20, 70 + 24 * 5 + 16),
        (35, 70 + 24 * 6, 35 + 72, 70 + 24 * 6 + 16),
        (35 + 180, 70 + 24 * 0, 35 + 180 + 20, 70 + 24 * 0 + 16),
        (35 + 180, 70 + 24 * 1, 35 + 180 + 20, 70 + 24 * 1 + 16),
        (35 + 180, 70 + 24 * 3, 35 + 180 + 20, 70 + 24 * 3 + 16),
        (35 + 180, 70 + 24 * 5, 35 + 180 + 20, 70 + 24 * 5 + 16),
        (35 + 180, 70 + 24 * 6, 35 + 180 + 20, 70 + 24 * 6 + 16)
    ];

    private static readonly string[] Captions =
    [
        "HP               毫秒",
        "MP               毫秒",
        string.Empty,
        "HP               毫秒",
        string.Empty,
        "HP               毫秒",
        "卷轴类型",
        "HP               毫秒",
        "MP               毫秒",
        "HP               毫秒",
        "HP",
        "MP不足允许使用特殊药品"
    ];

    public const int ClBlack = LegacyTextRenderingRules.ClBlack;
    public const int ClSilver = LegacyTextRenderingRules.ClSilver;
    public const int ClLime = LegacyTextRenderingRules.ClLime;

    public static IReadOnlyList<LegacySettingsProtectTextLine> BuildHeaderTextLines(int windowLeft, int windowTop, bool hasHero)
    {
        var lines = new List<LegacySettingsProtectTextLine>(hasHero ? 7 : 4)
        {
            CreateText("普通药品(百分比)", windowLeft + ProtectRects[0].Left, windowTop + ProtectRects[0].Top - 20),
            CreateText("特殊药品(百分比)", windowLeft + ProtectRects[0].Left, windowTop + ProtectRects[2].Top + 4),
            CreateText("随机保护(百分比)", windowLeft + ProtectRects[0].Left, windowTop + ProtectRects[4].Top + 4),
            CreateText(Captions[6], windowLeft + ProtectRects[0].Left, windowTop + ProtectRects[6].Top + 4)
        };

        if (hasHero)
        {
            lines.Add(CreateText("英雄普通药品(百分比)", windowLeft + ProtectRects[7].Left, windowTop + ProtectRects[0].Top - 20));
            lines.Add(CreateText("英雄特殊药品(百分比)", windowLeft + ProtectRects[7].Left, windowTop + ProtectRects[2].Top + 4));
            lines.Add(CreateText("英雄躲避保护(百分比)", windowLeft + ProtectRects[7].Left, windowTop + ProtectRects[4].Top + 4));
        }

        return lines;

        static LegacySettingsProtectTextLine CreateText(string text, int x, int y) =>
            new(text, x, y, ClSilver, ClBlack, Bold: true);
    }

    public static IReadOnlyList<LegacySettingsProtectToggleRow> BuildVisibleToggleRows(
        int windowLeft,
        int windowTop,
        bool hasHero,
        int checkBoxWidth,
        int checkBoxHeight)
    {
        var rows = new List<LegacySettingsProtectToggleRow>(9);
        for (int i = 0; i < ProtectOptionCount; i++)
        {
            if (!ShouldShowToggle(i, hasHero))
                continue;

            LegacyStateWindowRect rect = GetProtectRect(windowLeft, windowTop, i);
            int captionOffset = i == 11 ? 5 : 20;
            rows.Add(new LegacySettingsProtectToggleRow(
                i,
                new LegacyStateWindowRect(rect.Left, rect.Top, checkBoxWidth, checkBoxHeight),
                rect,
                Captions[i],
                rect.Left + checkBoxWidth + captionOffset,
                rect.Top + 3,
                i == 11 ? ClLime : ClSilver));
        }

        return rows;
    }

    public static IReadOnlyList<LegacySettingsProtectTextEdit> BuildVisibleTextEdits(int windowLeft, int windowTop, bool hasHero)
    {
        var edits = new List<LegacySettingsProtectTextEdit>(hasHero ? 15 : 8)
        {
            BuildPercent(windowLeft, windowTop, LegacySettingsProtectField.RenewHPPercent, 0, DefaultRenewPercent),
            BuildTime(windowLeft, windowTop, LegacySettingsProtectField.RenewHPTime, 0, DefaultRenewHPTimeMs),
            BuildPercent(windowLeft, windowTop, LegacySettingsProtectField.RenewMPPercent, 1, DefaultRenewPercent),
            BuildTime(windowLeft, windowTop, LegacySettingsProtectField.RenewMPTime, 1, DefaultRenewMPTimeMs),
            BuildPercent(windowLeft, windowTop, LegacySettingsProtectField.RenewSpecialPercent, 3, DefaultRenewPercent),
            BuildTime(windowLeft, windowTop, LegacySettingsProtectField.RenewSpecialTime, 3, DefaultRenewSpecialTimeMs),
            BuildPercent(windowLeft, windowTop, LegacySettingsProtectField.RenewBookPercent, 5, DefaultRenewPercent),
            BuildTime(windowLeft, windowTop, LegacySettingsProtectField.RenewBookTime, 5, DefaultRenewBookTimeMs)
        };

        if (hasHero)
        {
            edits.Add(BuildPercent(windowLeft, windowTop, LegacySettingsProtectField.HeroRenewHPPercent, 7, DefaultHeroRenewPercent));
            edits.Add(BuildTime(windowLeft, windowTop, LegacySettingsProtectField.HeroRenewHPTime, 7, DefaultHeroRenewHPTimeMs));
            edits.Add(BuildPercent(windowLeft, windowTop, LegacySettingsProtectField.HeroRenewMPPercent, 8, DefaultHeroRenewPercent));
            edits.Add(BuildTime(windowLeft, windowTop, LegacySettingsProtectField.HeroRenewMPTime, 8, DefaultHeroRenewMPTimeMs));
            edits.Add(BuildPercent(windowLeft, windowTop, LegacySettingsProtectField.HeroRenewSpecialPercent, 9, DefaultHeroRenewPercent));
            edits.Add(BuildTime(windowLeft, windowTop, LegacySettingsProtectField.HeroRenewSpecialTime, 9, DefaultHeroRenewSpecialTimeMs));
            edits.Add(BuildPercent(windowLeft, windowTop, LegacySettingsProtectField.HeroPerSidestep, 10, DefaultHeroSidestepPercent));
        }

        return edits;
    }

    public static LegacyStateWindowRect GetRenewBookComboRect(int windowLeft, int windowTop)
    {
        LegacyStateWindowRect rect = GetProtectRect(windowLeft, windowTop, 6);
        return new LegacyStateWindowRect(
            rect.Left + PercentLeftOffset,
            rect.Top + EditTopOffset,
            RenewBookComboWidth,
            RenewBookComboHeight);
    }

    public static LegacyStateWindowRect GetRenewBookListRect(int windowLeft, int windowTop) =>
        new(
            GetRenewBookComboRect(windowLeft, windowTop).Left - 4,
            GetRenewBookComboRect(windowLeft, windowTop).Top + RenewBookComboHeight,
            RenewBookListWidth,
            RenewBookListItemHeight * RenewBooks.Length + 1);

    public static LegacyStateWindowRect GetRenewBookListItemRect(int windowLeft, int windowTop, int index)
    {
        LegacyStateWindowRect list = GetRenewBookListRect(windowLeft, windowTop);
        return new LegacyStateWindowRect(
            list.Left,
            list.Top + RenewBookListItemHeight * Math.Clamp(index, 0, Math.Max(0, RenewBooks.Length - 1)),
            list.Width,
            RenewBookListItemHeight);
    }

    public static int ClampRenewBookIndex(int index) =>
        Math.Clamp(index, 0, Math.Max(0, RenewBooks.Length - 1));

    public static string GetRenewBookCaption(int index) =>
        RenewBooks[ClampRenewBookIndex(index)];

    public static bool ShouldShowToggle(int index, bool hasHero) =>
        IsToggleIndex(index) && (hasHero || index < 7);

    public static bool IsToggleIndex(int index) =>
        index is 0 or 1 or 3 or 5 or 7 or 8 or 9 or 10 or 11;

    public static int ParseLegacyInt(string? text, int defaultValue)
    {
        if (string.IsNullOrWhiteSpace(text))
            return defaultValue;

        return int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? value
            : defaultValue;
    }

    public static int NormalizeEatItemInvTime(int eatItemInvTime) =>
        Math.Max(DefaultEatItemInvTimeMs, eatItemInvTime);

    public static int NormalizeRenewTime(int value, int eatItemInvTime) =>
        Math.Max(NormalizeEatItemInvTime(eatItemInvTime), value);

    public static int NormalizeRenewBookTime(int value) =>
        Math.Max(DefaultEatItemInvTimeMs, value);

    public static LegacyStateWindowRect GetProtectRect(int windowLeft, int windowTop, int index)
    {
        int safe = Math.Clamp(index, 0, ProtectRects.Length - 1);
        (int left, int top, int right, int bottom) = ProtectRects[safe];
        return new LegacyStateWindowRect(windowLeft + left, windowTop + top, right - left, bottom - top);
    }

    private static LegacySettingsProtectTextEdit BuildPercent(
        int windowLeft,
        int windowTop,
        LegacySettingsProtectField field,
        int protectIndex,
        int defaultValue)
    {
        LegacyStateWindowRect rect = GetProtectRect(windowLeft, windowTop, protectIndex);
        return new LegacySettingsProtectTextEdit(
            field,
            protectIndex,
            new LegacyStateWindowRect(rect.Left + PercentLeftOffset, rect.Top + EditTopOffset, TextPercentWidth, TextHeight),
            defaultValue,
            IsTime: false);
    }

    private static LegacySettingsProtectTextEdit BuildTime(
        int windowLeft,
        int windowTop,
        LegacySettingsProtectField field,
        int protectIndex,
        int defaultValue)
    {
        LegacyStateWindowRect rect = GetProtectRect(windowLeft, windowTop, protectIndex);
        return new LegacySettingsProtectTextEdit(
            field,
            protectIndex,
            new LegacyStateWindowRect(rect.Left + TimeLeftOffset, rect.Top + EditTopOffset, TextTimeWidth, TextHeight),
            defaultValue,
            IsTime: true);
    }
}
