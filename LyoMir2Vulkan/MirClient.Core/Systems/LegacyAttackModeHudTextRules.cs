using MirClient.Protocol;

namespace MirClient.Core.Systems;

public enum LegacyAttackModeHudVisualState
{
    Normal,
    Arrived,
    Downed
}

public readonly record struct LegacyAttackModeHudRect(
    int X,
    int Y,
    int Width,
    int Height);

public readonly record struct LegacyAttackModeHudTextLine(
    string Text,
    int X,
    int Y,
    int ForegroundValue,
    bool ForegroundIsPaletteIndex,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public static class LegacyAttackModeHudTextRules
{
    public const int ButtonRightInset = 162;
    public const int ButtonWidth = 79;
    public const int ButtonHeight = 14;
    public const int HeroTop = 126;
    public const int NoHeroTop = 113;

    public const int NormalPaletteIndex = 246;
    public const int DownedPaletteIndex = 161;
    public const int ArrivedTColor = LegacyTextRenderingRules.ClWhite;
    public const int BackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode DrawMode = LegacyTextDrawMode.BoldOutline;

    public static LegacyAttackModeHudRect GetButtonRect(int screenWidth, int bottomTop, bool heroHud) =>
        new(
            screenWidth - ButtonRightInset,
            bottomTop + (heroHud ? HeroTop : NoHeroTop),
            ButtonWidth,
            ButtonHeight);

    public static bool TryBuildTextLine(
        int mode,
        int screenWidth,
        int bottomTop,
        bool heroHud,
        LegacyAttackModeHudVisualState state,
        out LegacyAttackModeHudTextLine line)
    {
        if (!TryGetCaption(mode, out string caption))
        {
            line = default;
            return false;
        }

        LegacyAttackModeHudRect rect = GetButtonRect(screenWidth, bottomTop, heroHud);
        int foregroundValue;
        bool foregroundIsPaletteIndex;
        switch (state)
        {
            case LegacyAttackModeHudVisualState.Downed:
                foregroundValue = DownedPaletteIndex;
                foregroundIsPaletteIndex = true;
                break;
            case LegacyAttackModeHudVisualState.Arrived:
                foregroundValue = ArrivedTColor;
                foregroundIsPaletteIndex = false;
                break;
            default:
                foregroundValue = NormalPaletteIndex;
                foregroundIsPaletteIndex = true;
                break;
        }

        int textX = rect.X;
        int textY = rect.Y;
        if (state == LegacyAttackModeHudVisualState.Downed)
        {
            textX++;
            textY++;
        }

        line = new(
            caption,
            textX,
            textY,
            foregroundValue,
            foregroundIsPaletteIndex,
            BackgroundTColor,
            DrawMode);
        return true;
    }

    public static bool TryGetCaption(int mode, out string caption)
    {
        caption = mode switch
        {
            Grobal2.HAM_ALL => "[全体攻击模式]",
            Grobal2.HAM_PEACE => "[和平攻击模式]",
            Grobal2.HAM_DEAR => "[夫妻攻击模式]",
            Grobal2.HAM_MASTER => "[师徒攻击模式]",
            Grobal2.HAM_GROUP => "[编组攻击模式]",
            Grobal2.HAM_GUILD => "[行会攻击模式]",
            Grobal2.HAM_PKATTACK => "[善恶攻击模式]",
            _ => string.Empty
        };

        return caption.Length > 0;
    }
}
