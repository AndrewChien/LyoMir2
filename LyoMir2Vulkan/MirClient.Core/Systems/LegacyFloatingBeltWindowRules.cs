namespace MirClient.Core.Systems;

public enum LegacyFloatingBeltControlKind
{
    BottomEntry,
    Window,
    Close,
    Swap
}

public enum LegacyFloatingBeltEntryAction
{
    None
}

public readonly record struct LegacyFloatingBeltRect(
    LegacyFloatingBeltControlKind Kind,
    int X,
    int Y,
    int Width,
    int Height)
{
    public int RightExclusive => X + Width;
    public int BottomExclusive => Y + Height;

    public bool Contains(int x, int y) =>
        x >= X && x < RightExclusive && y >= Y && y < BottomExclusive;
}

public readonly record struct LegacyFloatingBeltHint(
    LegacyFloatingBeltControlKind Kind,
    string Text,
    int X,
    int Y,
    int ColorTColor,
    bool DrawUp,
    bool DrawLeft);

public readonly record struct LegacyFloatingBeltDragBounds(
    int MinX,
    int MaxX,
    int MinY,
    int MaxY);

public static class LegacyFloatingBeltWindowRules
{
    public const string OptionsSectionName = "Options";
    public const string BeltModeKey = "BeltMode";
    public const string BeltPositionXKey = "BeltPositionX";
    public const string BeltPositionYKey = "BeltPositionY";

    public const bool DefaultBeltMode = true;
    public const int DefaultBeltPositionX = 408;
    public const int DefaultBeltPositionY = 487;
    public const bool InitialWindowVisible = false;

    public const int BottomEntryDfmLeft = 277;
    public const int BottomEntryDfmTop = 368;
    public const int BottomEntryDfmWidth = 25;
    public const int BottomEntryDfmHeight = 21;

    public const int WindowDfmLeft = 128;
    public const int WindowDfmTop = 372;
    public const int WindowDfmWidth = 130;
    public const int WindowDfmHeight = 25;

    public const int CloseButtonDfmLeft = 213;
    public const int CloseButtonDfmTop = 375;
    public const int CloseButtonDfmWidth = 15;
    public const int CloseButtonDfmHeight = 11;

    public const int SwapButtonDfmLeft = 234;
    public const int SwapButtonDfmTop = 374;
    public const int SwapButtonDfmWidth = 15;
    public const int SwapButtonDfmHeight = 11;

    public const int ModeFalseMinX = -118;
    public const int ModeFalseMaxX = 408;
    public const int ModeFalseMinY = -8;
    public const int ModeFalseMaxY = 487;

    public const int ModeTrueMinX = 0;
    public const int ModeTrueMaxX = 750;
    public const int ModeTrueMinY = -2;
    public const int ModeTrueMaxY = 271;

    public const string BottomEntryHintText = "物品快捷栏(R)";
    public const string CloseHintText = "关闭";
    public const string SwapHintText = "调转方向";
    public const int HintColorTColor = LegacyTextRenderingRules.ClBlack;
    public const int BottomEntryHintYOffset = -2;
    public const int WindowButtonHintXOffset = 16;
    public const bool WindowButtonHintDrawUp = false;
    public const bool WindowButtonHintDrawLeft = false;

    public static LegacyFloatingBeltRect GetDfmRect(LegacyFloatingBeltControlKind kind) =>
        kind switch
        {
            LegacyFloatingBeltControlKind.BottomEntry => new(kind, BottomEntryDfmLeft, BottomEntryDfmTop, BottomEntryDfmWidth, BottomEntryDfmHeight),
            LegacyFloatingBeltControlKind.Window => new(kind, WindowDfmLeft, WindowDfmTop, WindowDfmWidth, WindowDfmHeight),
            LegacyFloatingBeltControlKind.Close => new(kind, CloseButtonDfmLeft, CloseButtonDfmTop, CloseButtonDfmWidth, CloseButtonDfmHeight),
            LegacyFloatingBeltControlKind.Swap => new(kind, SwapButtonDfmLeft, SwapButtonDfmTop, SwapButtonDfmWidth, SwapButtonDfmHeight),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown floating belt control kind.")
        };

    public static LegacyFloatingBeltDragBounds GetDragBounds(bool beltMode) =>
        beltMode
            ? new(ModeTrueMinX, ModeTrueMaxX, ModeTrueMinY, ModeTrueMaxY)
            : new(ModeFalseMinX, ModeFalseMaxX, ModeFalseMinY, ModeFalseMaxY);

    public static LegacyFloatingBeltRect ClampWindowRect(LegacyFloatingBeltRect rect, bool beltMode)
    {
        LegacyFloatingBeltDragBounds bounds = GetDragBounds(beltMode);
        return rect with
        {
            X = Math.Clamp(rect.X, bounds.MinX, bounds.MaxX),
            Y = Math.Clamp(rect.Y, bounds.MinY, bounds.MaxY)
        };
    }

    public static (bool Visible, bool SaveConfig) ToggleCloseButton(bool currentVisible)
    {
        bool visible = !currentVisible;
        return (visible, SaveConfig: !visible);
    }

    public static bool ToggleMode(bool currentMode) =>
        !currentMode;

    public static bool ShouldBottomEntryHotkeyConsume(bool chatInputVisible) =>
        !chatInputVisible;

    public static LegacyFloatingBeltEntryAction ResolveBottomEntryClickAction() =>
        LegacyFloatingBeltEntryAction.None;

    public static bool TryBuildHint(
        LegacyFloatingBeltControlKind kind,
        LegacyFloatingBeltRect rect,
        out LegacyFloatingBeltHint hint)
    {
        string text = kind switch
        {
            LegacyFloatingBeltControlKind.BottomEntry => BottomEntryHintText,
            LegacyFloatingBeltControlKind.Close => CloseHintText,
            LegacyFloatingBeltControlKind.Swap => SwapHintText,
            _ => string.Empty
        };

        if (text.Length == 0)
        {
            hint = default;
            return false;
        }

        int x = rect.X;
        int y = rect.Y;
        bool drawUp = true;
        if (kind == LegacyFloatingBeltControlKind.BottomEntry)
        {
            y += BottomEntryHintYOffset;
        }
        else if (kind is LegacyFloatingBeltControlKind.Close or LegacyFloatingBeltControlKind.Swap)
        {
            x += WindowButtonHintXOffset;
            drawUp = WindowButtonHintDrawUp;
        }

        hint = new(
            kind,
            text,
            x,
            y,
            HintColorTColor,
            drawUp,
            WindowButtonHintDrawLeft);
        return true;
    }
}
