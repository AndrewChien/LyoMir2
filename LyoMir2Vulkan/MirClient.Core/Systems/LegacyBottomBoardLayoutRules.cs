namespace MirClient.Core.Systems;

public enum LegacyBottomBoardMode
{
    None,
    DynamicNewOpUi,
    ClassicWMain3
}

public readonly record struct LegacyBottomBoardRect(
    int X,
    int Y,
    int Width,
    int Height);

public readonly record struct LegacyBottomBoardImageRect(
    int ImageIndex,
    int X,
    int Y,
    int Width,
    int Height);

public readonly record struct LegacyBottomBoardCrop(
    int ImageIndex,
    int SourceLeft,
    int SourceTop,
    int SourceWidth,
    int SourceHeight,
    int DestinationX,
    int DestinationY);

public static class LegacyBottomBoardLayoutRules
{
    public const int ClassicBoardImageIndex = 371;
    public const int NonHeroRightOverlayImageIndex = 291;
    public const int NonHeroRightOverlayWidth = 163;

    public const int AlphaFillTColor = 0xF8FCF8;
    public const int AlphaFillOpacity = 255;
    public const int AlphaFillLeft = 100;
    public const int AlphaFillTopFromBottom = 120;
    public const int AlphaFillBottomFromBottom = 40;

    public const int LeftColumnX = 194;
    public const int RightColumnInset = 241;
    public const int TopRowFromBottom = 158;
    public const int BottomRowFromBottom = 48;
    public const int RowStep = 48;
    public const int CenterPanelTopFromBottom = 211;
    public const int CenterPanelXOffset = 11;

    public static readonly int[] RequiredNewOpUiImageIndices =
    [
        0, 1, 2, 3, 10, 11, 12, 13, 14, 15, 16, 17
    ];

    public static bool HasCompleteNewOpUiBottom(Func<int, bool> hasImage)
    {
        ArgumentNullException.ThrowIfNull(hasImage);

        foreach (int imageIndex in RequiredNewOpUiImageIndices)
        {
            if (!hasImage(imageIndex))
                return false;
        }

        return true;
    }

    public static LegacyBottomBoardMode ResolveMode(bool hasCompleteNewOpUiBottom, bool hasClassicBoard) =>
        hasCompleteNewOpUiBottom
            ? LegacyBottomBoardMode.DynamicNewOpUi
            : hasClassicBoard
                ? LegacyBottomBoardMode.ClassicWMain3
                : LegacyBottomBoardMode.None;

    public static LegacyBottomBoardRect GetClassicBoardRect(int screenHeight, int imageWidth, int imageHeight) =>
        new(0, screenHeight - imageHeight, Math.Max(0, imageWidth), Math.Max(0, imageHeight));

    public static LegacyBottomBoardRect GetDynamicAlphaFillRect(int screenWidth, int screenHeight)
    {
        int top = screenHeight - AlphaFillTopFromBottom;
        int bottom = screenHeight - AlphaFillBottomFromBottom;
        return new(
            AlphaFillLeft,
            top,
            Math.Max(0, screenWidth - AlphaFillLeft),
            Math.Max(0, bottom - top));
    }

    public static IReadOnlyList<LegacyBottomBoardImageRect> GetDynamicImageRects(
        int imageIndex,
        int screenWidth,
        int screenHeight,
        int imageWidth,
        int imageHeight)
    {
        int width = Math.Max(0, imageWidth);
        int height = Math.Max(0, imageHeight);
        if (width <= 0 || height <= 0)
            return [];

        return imageIndex switch
        {
            0 => [new LegacyBottomBoardImageRect(imageIndex, 0, screenHeight - height, width, height)],
            1 => [new LegacyBottomBoardImageRect(imageIndex, screenWidth - width, screenHeight - height, width, height)],
            2 => [new LegacyBottomBoardImageRect(imageIndex, ((screenWidth - width) / 2) + CenterPanelXOffset, screenHeight - CenterPanelTopFromBottom, width, height)],
            10 => [new LegacyBottomBoardImageRect(imageIndex, LeftColumnX, screenHeight - TopRowFromBottom, width, height)],
            11 => BuildStretchRects(imageIndex, screenWidth, screenHeight - TopRowFromBottom, width, height),
            12 => [new LegacyBottomBoardImageRect(imageIndex, screenWidth - RightColumnInset, screenHeight - TopRowFromBottom, width, height)],
            13 =>
            [
                new LegacyBottomBoardImageRect(imageIndex, LeftColumnX, screenHeight - TopRowFromBottom + RowStep, width, height),
                new LegacyBottomBoardImageRect(imageIndex, LeftColumnX, screenHeight - TopRowFromBottom + (RowStep * 2), width, height)
            ],
            14 =>
            [
                new LegacyBottomBoardImageRect(imageIndex, screenWidth - RightColumnInset, screenHeight - TopRowFromBottom + RowStep, width, height),
                new LegacyBottomBoardImageRect(imageIndex, screenWidth - RightColumnInset, screenHeight - TopRowFromBottom + (RowStep * 2), width, height)
            ],
            15 => [new LegacyBottomBoardImageRect(imageIndex, LeftColumnX, screenHeight - BottomRowFromBottom, width, height)],
            16 => BuildStretchRects(imageIndex, screenWidth, screenHeight - BottomRowFromBottom, width, height),
            17 => [new LegacyBottomBoardImageRect(imageIndex, screenWidth - RightColumnInset, screenHeight - BottomRowFromBottom, width, height)],
            _ => []
        };
    }

    public static bool TryBuildNonHeroRightOverlayCrop(
        int imageWidth,
        int imageHeight,
        int screenWidth,
        int screenHeight,
        out LegacyBottomBoardCrop crop)
    {
        if (imageWidth <= 0 || imageHeight <= 0)
        {
            crop = default;
            return false;
        }

        int sourceLeft = Math.Max(0, imageWidth - NonHeroRightOverlayWidth);
        int sourceWidth = Math.Max(0, imageWidth - sourceLeft);
        if (sourceWidth <= 0)
        {
            crop = default;
            return false;
        }

        crop = new LegacyBottomBoardCrop(
            NonHeroRightOverlayImageIndex,
            sourceLeft,
            0,
            sourceWidth,
            imageHeight,
            screenWidth - NonHeroRightOverlayWidth,
            screenHeight - imageHeight);
        return true;
    }

    private static IReadOnlyList<LegacyBottomBoardImageRect> BuildStretchRects(
        int imageIndex,
        int screenWidth,
        int y,
        int width,
        int height)
    {
        int tileCount = Math.Max(0, (screenWidth - RightColumnInset - LeftColumnX) / RowStep);
        if (tileCount <= 0)
            return [];

        var rects = new LegacyBottomBoardImageRect[tileCount];
        for (int i = 1; i <= tileCount; i++)
            rects[i - 1] = new LegacyBottomBoardImageRect(imageIndex, LeftColumnX + (RowStep * i), y, width, height);

        return rects;
    }
}
