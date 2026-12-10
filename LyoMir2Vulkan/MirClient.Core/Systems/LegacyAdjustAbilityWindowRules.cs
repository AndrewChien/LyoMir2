using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyAdjustAbilityStat
{
    DC = 0,
    MC = 1,
    SC = 2,
    AC = 3,
    MAC = 4,
    HP = 5,
    MP = 6,
    Hit = 7,
    Speed = 8
}

public enum LegacyAdjustAbilityButton
{
    None = 0,
    Close = 1,
    Ok = 2,
    Plus = 3,
    Minus = 4
}

public readonly record struct LegacyAdjustAbilityRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;

    public bool Contains(int x, int y) =>
        x >= Left &&
        x < RightExclusive &&
        y >= Top &&
        y < BottomExclusive;
}

public readonly record struct LegacyAdjustAbilityTextLine(
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    LegacyTextDrawMode DrawMode);

public readonly record struct LegacyAdjustAbilityHint(
    string Text,
    int X,
    int Y,
    int ColorTColor,
    bool DrawUp,
    bool DrawLeft);

public readonly record struct LegacyAdjustAbilityMinMaxDelta(int Low, int High);

public static class LegacyAdjustAbilityWindowRules
{
    public const int ClWhite = LegacyTextRenderingRules.ClWhite;
    public const int ClSilver = LegacyTextRenderingRules.ClSilver;
    public const int ClYellow = 0x00FFFF;

    public const int BottomButtonImageIndex = 140;
    public const int BottomButtonDownImageIndex = BottomButtonImageIndex + 1;
    public const int BottomButtonBlinkImageIndex = BottomButtonImageIndex + 2;
    public const int BottomButtonLeft = 209 + (30 * 8);
    public const int BottomButtonTop = 104;
    public const int BottomButtonSize = 30;

    public const int WindowImageIndex = 226;
    public const int DefaultLeft = 0;
    public const int DefaultTop = 0;
    public const int DefaultWidth = 338;
    public const int DefaultHeight = 328;

    public const int CloseImageIndex = 64;
    public const int CloseLeft = 316;
    public const int CloseTop = 1;
    public const int OkImageIndex = 224;
    public const int OkLeft = 220;
    public const int OkTop = 298;
    public const int PlusImageIndex = 212;
    public const int PlusLeft = 217;
    public const int MinusImageIndex = 214;
    public const int MinusLeft = 237;

    public const int TextIntroLeft = 22;
    public const int TextIntroTop = 22;
    public const int TextIntroLineHeight = 14;
    public const int ValueTextLeft = 100;
    public const int ChangeTextLeft = 155;
    public const int StatTextTop = 101;
    public const int StatLineHeight = 20;
    public const int RemainingPointRow = 9;

    public const int HintLocalLeftInclusive = 50;
    public const int HintLocalRightExclusive = 150;
    public const int HintLocalTop = 98;
    public const int HintXOffset = 10;
    public const int HintYOffset = 5;

    private static readonly int[] ButtonTops =
    [
        101,
        121,
        140,
        160,
        181,
        201,
        220,
        240,
        261
    ];

    private static readonly string[] Hints =
    [
        "攻击力",
        "魔法(魔法师)",
        "道术(道士)",
        "防御",
        "魔法防御",
        "生命值",
        "魔法值",
        "准确",
        "敏捷"
    ];

    private static readonly string[] IntroLines =
    [
        "你当前还有剩余部份的属性点未分配，可根据自己的",
        "意向，调整其中属性值，分配后的属性点数，不可以",
        "重新分配，所以请在分配属性点时务必要小心选择。"
    ];

    public static LegacyAdjustAbilityRect GetBottomButtonRect(int bottomTop, int width = BottomButtonSize, int height = BottomButtonSize) =>
        new(BottomButtonLeft, bottomTop + BottomButtonTop, width, height);

    public static bool ShouldShowBottomButton(int bonusPoint) => bonusPoint > 0;

    public static int GetBottomButtonImageIndex(bool downed, bool blinkEven, bool windowVisible)
    {
        if (downed)
            return BottomButtonDownImageIndex;

        return blinkEven && !windowVisible ? BottomButtonImageIndex : BottomButtonBlinkImageIndex;
    }

    public static LegacyAdjustAbilityRect GetDefaultWindowRect(int width = DefaultWidth, int height = DefaultHeight) =>
        new(DefaultLeft, DefaultTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyAdjustAbilityRect GetButtonRect(
        LegacyAdjustAbilityButton button,
        LegacyAdjustAbilityStat stat,
        int windowLeft,
        int windowTop,
        int width,
        int height)
    {
        return button switch
        {
            LegacyAdjustAbilityButton.Close => new(windowLeft + CloseLeft, windowTop + CloseTop, Math.Max(0, width), Math.Max(0, height)),
            LegacyAdjustAbilityButton.Ok => new(windowLeft + OkLeft, windowTop + OkTop, Math.Max(0, width), Math.Max(0, height)),
            LegacyAdjustAbilityButton.Plus => new(windowLeft + PlusLeft, windowTop + GetStatButtonTop(stat), Math.Max(0, width), Math.Max(0, height)),
            LegacyAdjustAbilityButton.Minus => new(windowLeft + MinusLeft, windowTop + GetStatButtonTop(stat), Math.Max(0, width), Math.Max(0, height)),
            _ => new(windowLeft, windowTop, 0, 0)
        };
    }

    public static int GetStatButtonTop(LegacyAdjustAbilityStat stat)
    {
        int index = (int)stat;
        if ((uint)index >= (uint)ButtonTops.Length)
            return ButtonTops[0];

        return ButtonTops[index];
    }

    public static bool TryGetHint(
        int mouseX,
        int mouseY,
        int windowLeft,
        int windowTop,
        out LegacyAdjustAbilityHint hint)
    {
        int lx = mouseX - windowLeft;
        int ly = mouseY - windowTop;
        if (lx < HintLocalLeftInclusive || lx >= HintLocalRightExclusive)
        {
            hint = default;
            return false;
        }

        for (int i = 0; i < Hints.Length; i++)
        {
            int top = HintLocalTop + (i * StatLineHeight);
            if (ly < top || ly >= top + StatLineHeight)
                continue;

            hint = new LegacyAdjustAbilityHint(
                Hints[i],
                windowLeft + lx + HintXOffset,
                windowTop + ly + HintYOffset,
                ClWhite,
                DrawUp: false,
                DrawLeft: false);
            return true;
        }

        hint = default;
        return false;
    }

    public static IReadOnlyList<LegacyAdjustAbilityTextLine> BuildTextLines(
        Ability ability,
        byte hitPoint,
        byte speedPoint,
        NakedAbility baseNaked,
        NakedAbility bonusTick,
        NakedAbility bonusChange,
        int remainingPoint,
        int windowLeft,
        int windowTop)
    {
        var lines = new List<LegacyAdjustAbilityTextLine>(IntroLines.Length + 19);
        for (int i = 0; i < IntroLines.Length; i++)
        {
            lines.Add(new LegacyAdjustAbilityTextLine(
                IntroLines[i],
                windowLeft + TextIntroLeft,
                windowTop + TextIntroTop + (i * TextIntroLineHeight),
                ClSilver,
                LegacyTextDrawMode.Plain));
        }

        int valueX = windowLeft + ValueTextLeft;
        int changeX = windowLeft + ChangeTextLeft;
        int statY = windowTop + StatTextTop;

        AddStatLines(LegacyAdjustAbilityStat.DC, FormatAdjustedMinMax(ability.DC, baseNaked.DC, bonusChange.DC, bonusTick.DC));
        AddStatLines(LegacyAdjustAbilityStat.MC, FormatAdjustedMinMax(ability.MC, baseNaked.MC, bonusChange.MC, bonusTick.MC));
        AddStatLines(LegacyAdjustAbilityStat.SC, FormatAdjustedMinMax(ability.SC, baseNaked.SC, bonusChange.SC, bonusTick.SC));
        AddStatLines(LegacyAdjustAbilityStat.AC, FormatAdjustedMinMax(ability.AC, baseNaked.AC, bonusChange.AC, bonusTick.AC));
        AddStatLines(LegacyAdjustAbilityStat.MAC, FormatAdjustedMinMax(ability.MAC, baseNaked.MAC, bonusChange.MAC, bonusTick.MAC));
        AddStatLines(LegacyAdjustAbilityStat.HP, (ability.MaxHP + DivideByTick(bonusChange.HP, bonusTick.HP)).ToString());
        AddStatLines(LegacyAdjustAbilityStat.MP, (ability.MaxMP + DivideByTick(bonusChange.MP, bonusTick.MP)).ToString());
        AddStatLines(LegacyAdjustAbilityStat.Hit, (hitPoint + DivideByTick(bonusChange.Hit, bonusTick.Hit)).ToString());
        AddStatLines(LegacyAdjustAbilityStat.Speed, (speedPoint + DivideByTick(bonusChange.Speed, bonusTick.Speed)).ToString());

        lines.Add(new LegacyAdjustAbilityTextLine(
            Math.Max(0, remainingPoint).ToString(),
            valueX,
            statY + (RemainingPointRow * StatLineHeight),
            ClYellow,
            LegacyTextDrawMode.Plain));

        return lines;

        void AddStatLines(LegacyAdjustAbilityStat stat, string valueText)
        {
            int row = (int)stat;
            int y = statY + (row * StatLineHeight);
            ushort change = GetValue(bonusChange, stat);
            ushort tick = GetValue(bonusTick, stat);

            lines.Add(new LegacyAdjustAbilityTextLine(
                valueText,
                valueX,
                y,
                ClWhite,
                LegacyTextDrawMode.Plain));

            lines.Add(new LegacyAdjustAbilityTextLine(
                $"{change}/{tick}",
                changeX,
                y,
                change > 0 ? ClWhite : ClSilver,
                LegacyTextDrawMode.Plain));
        }
    }

    public static string FormatAdjustedMinMax(int packedAbility, ushort nakedAbility, ushort change, ushort tick)
    {
        int count = DivideByTick(change, tick);
        LegacyAdjustAbilityMinMaxDelta delta = AdjustMinMax(nakedAbility, count);
        int low = (packedAbility & 0xFFFF) + delta.Low;
        int high = ((packedAbility >> 16) & 0xFFFF) + delta.High;
        return $"{low}-{high}";
    }

    public static LegacyAdjustAbilityMinMaxDelta AdjustMinMax(ushort nakedAbility, int addCount)
    {
        int low = nakedAbility & 0xFF;
        int high = (nakedAbility >> 8) & 0xFF;
        int lowDelta = 0;
        int highDelta = 0;

        for (int i = 0; i < Math.Max(0, addCount); i++)
        {
            if (low + 2 < high)
            {
                low++;
                lowDelta++;
            }
            else
            {
                high++;
                highDelta++;
            }
        }

        return new LegacyAdjustAbilityMinMaxDelta(lowDelta, highDelta);
    }

    public static int DivideByTick(ushort value, ushort tick) =>
        tick == 0 ? 0 : value / tick;

    public static int GetPlusStep(int remainingPoint, bool controlPressed) =>
        controlPressed && remainingPoint > 10 ? 10 : 1;

    public static int GetMinusStep(int remainingPoint, bool controlPressed) =>
        controlPressed && remainingPoint - 10 > 0 ? 10 : 1;

    public static bool TryApplyPlus(
        NakedAbility current,
        int remainingPoint,
        LegacyAdjustAbilityStat stat,
        bool controlPressed,
        out NakedAbility updated,
        out int updatedRemainingPoint)
    {
        updated = current;
        updatedRemainingPoint = remainingPoint;
        if (remainingPoint <= 0)
            return false;

        int step = GetPlusStep(remainingPoint, controlPressed);
        updatedRemainingPoint = remainingPoint - step;
        SetValue(ref updated, stat, AddSaturating(GetValue(updated, stat), step));
        return true;
    }

    public static bool TryApplyMinus(
        NakedAbility current,
        int remainingPoint,
        LegacyAdjustAbilityStat stat,
        bool controlPressed,
        out NakedAbility updated,
        out int updatedRemainingPoint)
    {
        updated = current;
        updatedRemainingPoint = remainingPoint;
        int step = GetMinusStep(remainingPoint, controlPressed);
        ushort value = GetValue(updated, stat);
        if (value < step)
            return false;

        SetValue(ref updated, stat, (ushort)(value - step));
        updatedRemainingPoint = remainingPoint + step;
        return true;
    }

    public static ushort GetValue(NakedAbility ability, LegacyAdjustAbilityStat stat) =>
        stat switch
        {
            LegacyAdjustAbilityStat.DC => ability.DC,
            LegacyAdjustAbilityStat.MC => ability.MC,
            LegacyAdjustAbilityStat.SC => ability.SC,
            LegacyAdjustAbilityStat.AC => ability.AC,
            LegacyAdjustAbilityStat.MAC => ability.MAC,
            LegacyAdjustAbilityStat.HP => ability.HP,
            LegacyAdjustAbilityStat.MP => ability.MP,
            LegacyAdjustAbilityStat.Hit => ability.Hit,
            LegacyAdjustAbilityStat.Speed => ability.Speed,
            _ => 0
        };

    private static void SetValue(ref NakedAbility ability, LegacyAdjustAbilityStat stat, ushort value)
    {
        switch (stat)
        {
            case LegacyAdjustAbilityStat.DC:
                ability.DC = value;
                break;
            case LegacyAdjustAbilityStat.MC:
                ability.MC = value;
                break;
            case LegacyAdjustAbilityStat.SC:
                ability.SC = value;
                break;
            case LegacyAdjustAbilityStat.AC:
                ability.AC = value;
                break;
            case LegacyAdjustAbilityStat.MAC:
                ability.MAC = value;
                break;
            case LegacyAdjustAbilityStat.HP:
                ability.HP = value;
                break;
            case LegacyAdjustAbilityStat.MP:
                ability.MP = value;
                break;
            case LegacyAdjustAbilityStat.Hit:
                ability.Hit = value;
                break;
            case LegacyAdjustAbilityStat.Speed:
                ability.Speed = value;
                break;
        }
    }

    private static ushort AddSaturating(ushort value, int delta)
    {
        int next = value + Math.Max(0, delta);
        return next > ushort.MaxValue ? ushort.MaxValue : (ushort)next;
    }
}
