using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyUserStateWindowHeaderLayout(
    int NameCenterX,
    int NameTextY,
    int GuildTextX,
    int GuildTextY,
    int RendererNameYOffset,
    int RendererGuildYOffset);

public static class LegacyUserStateWindowRules
{
    public const int WindowImageIndex = LegacyStateWindowRules.WindowImageIndex;
    public const int WindowRightInset = LegacyStateWindowRules.WindowRightInset;
    public const int DefaultWidth = LegacyStateWindowRules.DefaultWidth;
    public const int DefaultHeight = LegacyStateWindowRules.DefaultHeight;

    public const int CloseImageIndex = LegacyStateWindowRules.CloseImageIndex;
    public const int CloseLeft = LegacyStateWindowRules.CloseLeft;
    public const int CloseTop = LegacyStateWindowRules.CloseTop;

    public const int PaperDollMaleImageIndex = LegacyStatePaperDollRules.MaleBackgroundImageIndex;
    public const int PaperDollFemaleImageIndex = LegacyStatePaperDollRules.FemaleBackgroundImageIndex;
    public const int PaperDollLeft = 38;
    public const int PaperDollTop = 52;
    public const int PaperDollOverlayLeft = 31;
    public const int PaperDollOverlayTop = 96;
    public const int HairBaseImageIndex = LegacyStatePaperDollRules.HairBaseImageIndex;

    public const int NameCenterX = 122;
    public const int NameTextY = 23;
    public const int GuildTextX = 45;
    public const int GuildTextY = 58;
    public const int GuildClickLeftExclusive = 42;
    public const int GuildClickRightExclusive = 201;
    public const int GuildClickTopExclusive = 54;
    public const int GuildClickBottomExclusive = 71;

    // The current renderer uses top-left text placement; these offsets keep the old TCanvas TextOut rows visually
    // aligned with the existing DStateWin/DHStateWin migration while preserving the original source coordinates above.
    public const int RendererNameYOffset = -6;
    public const int RendererGuildYOffset = -3;

    public static LegacyStateWindowRect GetInitialWindowRect(
        int screenWidth,
        int windowWidth = DefaultWidth,
        int windowHeight = DefaultHeight) =>
        new(Math.Max(0, screenWidth - WindowRightInset), 0, Math.Max(0, windowWidth), Math.Max(0, windowHeight));

    public static LegacyStateWindowRect GetCloseRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + CloseLeft, windowTop + CloseTop, Math.Max(0, width), Math.Max(0, height));

    public static int GetPaperDollBackgroundImageIndex(int sex) =>
        sex == 1 ? PaperDollFemaleImageIndex : PaperDollMaleImageIndex;

    public static LegacyStateWindowRect GetPaperDollBackgroundRect(int windowLeft, int windowTop, int width, int height) =>
        new(windowLeft + PaperDollLeft, windowTop + PaperDollTop, Math.Max(0, width), Math.Max(0, height));

    public static (int X, int Y) GetPaperDollOverlayBasePoint(int windowLeft, int windowTop) =>
        (windowLeft + PaperDollOverlayLeft, windowTop + PaperDollOverlayTop);

    public static int GetHairImageIndex(int feature)
    {
        int hair = FeatureCodec.Hair(feature) % 10;
        return HairBaseImageIndex + Math.Max(0, hair);
    }

    public static bool TryGetUseSlotRect(int windowLeft, int windowTop, int slotIndex, out LegacyStateWindowRect rect) =>
        LegacyStateWindowRules.TryGetUseSlotRect(windowLeft, windowTop, slotIndex, out rect);

    public static LegacyStateWindowRect GetGuildClickRect(int windowLeft, int windowTop) =>
        new(
            windowLeft + GuildClickLeftExclusive + 1,
            windowTop + GuildClickTopExclusive + 1,
            Math.Max(0, GuildClickRightExclusive - GuildClickLeftExclusive - 1),
            Math.Max(0, GuildClickBottomExclusive - GuildClickTopExclusive - 1));

    public static bool ContainsGuildClickPoint(int localX, int localY) =>
        localX > GuildClickLeftExclusive &&
        localX < GuildClickRightExclusive &&
        localY > GuildClickTopExclusive &&
        localY < GuildClickBottomExclusive;

    public static bool TryBuildGuildChatInputText(string? guildName, out string inputText)
    {
        inputText = guildName?.Trim() ?? string.Empty;
        return inputText.Length > 0;
    }

    public static bool TryBuildHumAttributeTextLine(
        byte attribute,
        int windowLeft,
        int windowTop,
        out LegacyStateWindowTextLine line) =>
        LegacyStateWindowRules.TryBuildHumAttributeTextLine(attribute, windowLeft, windowTop, out line);

    public static LegacyUserStateWindowHeaderLayout GetHeaderLayout() =>
        new(
            NameCenterX,
            NameTextY,
            GuildTextX,
            GuildTextY,
            RendererNameYOffset,
            RendererGuildYOffset);
}
