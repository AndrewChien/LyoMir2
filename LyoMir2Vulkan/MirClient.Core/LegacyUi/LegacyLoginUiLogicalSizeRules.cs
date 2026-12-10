using DrawingSize = System.Drawing.Size;

namespace MirClient.Core.LegacyUi;

public static class LegacyLoginUiLogicalSizeRules
{
    public const int DefaultScreenWidth = 800;
    public const int DefaultScreenHeight = 600;

    public static readonly DrawingSize DefaultScreenSize = new(DefaultScreenWidth, DefaultScreenHeight);

    public static DrawingSize Resolve(DrawingSize lastLogicalSize, DrawingSize clientSize)
    {
        if (lastLogicalSize.Width > 0 && lastLogicalSize.Height > 0)
            return lastLogicalSize;

        if (clientSize.Width > 0 && clientSize.Height > 0)
            return clientSize;

        return DefaultScreenSize;
    }

    public static int GetCenteredBaseLeft(int screenWidth) =>
        (screenWidth - DefaultScreenWidth) / 2;

    public static int GetCenteredBaseTop(int screenHeight) =>
        (screenHeight - DefaultScreenHeight) / 2;
}
