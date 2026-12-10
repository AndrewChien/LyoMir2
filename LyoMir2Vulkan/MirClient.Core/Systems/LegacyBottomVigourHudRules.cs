namespace MirClient.Core.Systems;

public readonly record struct LegacyBottomVigourHudLayout(
    int BackgroundImageIndex,
    int FillImageIndex,
    int X,
    int Y,
    LegacyBottomHudHintRect HitRect);

public readonly record struct LegacyBottomVigourHudFillCrop(
    int SourceTop,
    int SourceWidth,
    int SourceHeight,
    int DestinationX,
    int DestinationY);

public static class LegacyBottomVigourHudRules
{
    public const int BackgroundImageIndex = 64;
    public const int FillImageIndex = 65;
    public const int BottomPanelHeight = LegacyBottomHudButtonHintRules.BottomPanelHeight;
    public const int ImageX = 78;
    public const int ImageTop = 90;
    public const int ButtonLeft = 62;
    public const int ButtonTop = 91;
    public const int ButtonWidth = 45;
    public const int ButtonHeight = 90;
    public const int ImageRightCrop = 2;

    public static bool ShouldDraw(int maxHitPoint) =>
        maxHitPoint > 0;

    public static bool ShouldDrawFill(int hitPoint, int maxHitPoint) =>
        hitPoint > 0 && maxHitPoint > 0;

    public static int GetBottomTop(int screenHeight) =>
        Math.Max(0, Math.Max(0, screenHeight) - BottomPanelHeight);

    public static LegacyBottomVigourHudLayout GetLayout(int screenHeight)
    {
        int bottomTop = GetBottomTop(screenHeight);
        return new LegacyBottomVigourHudLayout(
            BackgroundImageIndex,
            FillImageIndex,
            ImageX,
            bottomTop + ImageTop,
            new LegacyBottomHudHintRect(
                LegacyBottomHudHintKind.Vigour,
                ButtonLeft,
                bottomTop + ButtonTop,
                ButtonWidth,
                ButtonHeight));
    }

    public static int GetCroppedWidth(int textureWidth) =>
        Math.Max(0, textureWidth - ImageRightCrop);

    public static int GetFillSourceTop(int textureHeight, int hitPoint, int maxHitPoint)
    {
        if (textureHeight <= 0 || hitPoint <= 0 || maxHitPoint <= 0)
            return Math.Max(0, textureHeight);

        int safeHitPoint = Math.Clamp(hitPoint, 0, maxHitPoint);
        int sourceTop = (int)Math.Round(textureHeight / (double)maxHitPoint * (maxHitPoint - safeHitPoint));
        return Math.Clamp(sourceTop, 0, textureHeight);
    }

    public static bool TryBuildFillCrop(
        int textureWidth,
        int textureHeight,
        int screenHeight,
        int hitPoint,
        int maxHitPoint,
        out LegacyBottomVigourHudFillCrop crop)
    {
        int sourceWidth = GetCroppedWidth(textureWidth);
        int sourceTop = GetFillSourceTop(textureHeight, hitPoint, maxHitPoint);
        int sourceHeight = Math.Max(0, textureHeight - sourceTop);
        if (!ShouldDrawFill(hitPoint, maxHitPoint) || sourceWidth <= 0 || sourceHeight <= 0)
        {
            crop = default;
            return false;
        }

        LegacyBottomVigourHudLayout layout = GetLayout(screenHeight);
        crop = new LegacyBottomVigourHudFillCrop(
            sourceTop,
            sourceWidth,
            sourceHeight,
            layout.X,
            layout.Y + sourceTop);
        return true;
    }

    public static bool TryBuildHint(
        int mouseX,
        int mouseY,
        int screenHeight,
        int hitPoint,
        int maxHitPoint,
        out LegacyBottomHudHint hint)
    {
        LegacyBottomVigourHudLayout layout = GetLayout(screenHeight);
        if (!layout.HitRect.Contains(mouseX, mouseY) || !ShouldDrawFill(hitPoint, maxHitPoint))
        {
            hint = default;
            return false;
        }

        int safeHitPoint = Math.Clamp(hitPoint, 0, maxHitPoint);
        hint = new LegacyBottomHudHint(
            LegacyBottomHudHintKind.Vigour,
            $"龙影剑气 {safeHitPoint.ToString(System.Globalization.CultureInfo.InvariantCulture)}/{maxHitPoint.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
            layout.HitRect.X,
            layout.HitRect.Y - 2,
            LegacyBottomHudTextRules.ClBlack,
            DrawUp: true);
        return true;
    }
}
