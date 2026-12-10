using DrawingRectangle = System.Drawing.Rectangle;

namespace MirClient.Rendering.Vulkan;

public enum LegacyCanvasBlendEffect
{
    Unknown = 0,
    None = 1,
    Normal = 2,
    Shadow = 3,
    Add = 4,
    Multiply = 5,
    InverseMultiply = 6,
    SourceColor = 7,
    SourceColorAdd = 8,
    BeGrayscale = 9,
    BeSrcColorAdd = 10,
    BeBlend = 11,
    BeBright = 12,
    FxBlend = 13,
    FxAnti = 14
}

public sealed unsafe partial class VulkanSpriteBatch
{
    public static LegacyCanvasBlendEffect LegacyCanvasBlendEffectFromOrdinal(int blendMode) =>
        blendMode >= (int)LegacyCanvasBlendEffect.None && blendMode <= (int)LegacyCanvasBlendEffect.BeBright
            ? (LegacyCanvasBlendEffect)blendMode
            : LegacyCanvasBlendEffect.BeBlend;

    public static LegacySpriteEffect LegacyCanvasSpriteEffect(LegacyCanvasBlendEffect effect) => effect switch
    {
        LegacyCanvasBlendEffect.Shadow => LegacySpriteEffect.Shadow,
        LegacyCanvasBlendEffect.Add => LegacySpriteEffect.Add,
        LegacyCanvasBlendEffect.Multiply => LegacySpriteEffect.Multiply,
        LegacyCanvasBlendEffect.InverseMultiply => LegacySpriteEffect.InverseMultiply,
        LegacyCanvasBlendEffect.SourceColor => LegacySpriteEffect.SourceColor,
        LegacyCanvasBlendEffect.SourceColorAdd => LegacySpriteEffect.SourceColorAdd,
        LegacyCanvasBlendEffect.BeGrayscale => LegacySpriteEffect.Grayscale,
        LegacyCanvasBlendEffect.BeSrcColorAdd => LegacySpriteEffect.SourceColorAdd,
        LegacyCanvasBlendEffect.BeBlend => LegacySpriteEffect.Blend,
        LegacyCanvasBlendEffect.BeBright => LegacySpriteEffect.Bright,
        LegacyCanvasBlendEffect.FxBlend => LegacySpriteEffect.FxBlend,
        LegacyCanvasBlendEffect.FxAnti => LegacySpriteEffect.FxAnti,
        _ => LegacySpriteEffect.Normal
    };

    public static Color4 LegacyIntColorToColor4(uint intColor)
    {
        byte b = (byte)(intColor & 0xFF);
        byte g = (byte)((intColor >> 8) & 0xFF);
        byte r = (byte)((intColor >> 16) & 0xFF);
        byte a = (byte)((intColor >> 24) & 0xFF);
        return new Color4(r / 255f, g / 255f, b / 255f, a / 255f);
    }

    public static Color4 LegacyColorRefToColor4(int colorRef, byte alpha = byte.MaxValue)
    {
        int rgb = colorRef & 0x00FFFFFF;
        byte r = (byte)(rgb & 0xFF);
        byte g = (byte)((rgb >> 8) & 0xFF);
        byte b = (byte)((rgb >> 16) & 0xFF);
        return new Color4(r / 255f, g / 255f, b / 255f, alpha / 255f);
    }

    public void DrawLegacyCanvas(
        VulkanTexture2D texture,
        int x,
        int y,
        DrawingRectangle? source = null,
        Color4? color = null,
        LegacyCanvasBlendEffect effect = LegacyCanvasBlendEffect.Normal,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacy(texture, x, y, offset, source, LegacyCanvasSpriteEffect(effect), color, byte.MaxValue, reversal);
    }

    public void DrawLegacyCanvas(
        VulkanTexture2D texture,
        DrawingRectangle source,
        DrawingRectangle destination,
        Color4? color = null,
        LegacyCanvasBlendEffect effect = LegacyCanvasBlendEffect.Normal,
        LegacySpriteReversal reversal = LegacySpriteReversal.None)
    {
        DrawLegacyStretched(texture, destination, source, LegacyCanvasSpriteEffect(effect), color, byte.MaxValue, reversal);
    }

    public void DrawLegacyCanvasTransparent(
        VulkanTexture2D texture,
        int x,
        int y,
        bool transparent,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacy(texture, x, y, offset, source, TransparentEffect(transparent), null, byte.MaxValue, reversal);
    }

    public void DrawLegacyCanvasAlpha(
        VulkanTexture2D texture,
        int x,
        int y,
        byte alpha,
        DrawingRectangle? source = null,
        LegacyCanvasBlendEffect effect = LegacyCanvasBlendEffect.Normal,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacy(texture, x, y, offset, source, LegacyCanvasSpriteEffect(effect), null, alpha, reversal);
    }

    public void DrawLegacyCanvasBlend(
        VulkanTexture2D texture,
        int x,
        int y,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacy(texture, x, y, offset, source, LegacySpriteEffect.Blend, null, byte.MaxValue, reversal);
    }

    public void DrawLegacyCanvasBlendAdd(
        VulkanTexture2D texture,
        int x,
        int y,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacy(texture, x, y, offset, source, LegacySpriteEffect.SourceColorAdd, null, byte.MaxValue, reversal);
    }

    public void DrawLegacyCanvasBlendEffect(
        VulkanTexture2D texture,
        int x,
        int y,
        int blendMode,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacyCanvas(texture, x, y, source, null, LegacyCanvasBlendEffectFromOrdinal(blendMode), reversal, offset);
    }

    public void DrawLegacyCanvasColor(
        VulkanTexture2D texture,
        int x,
        int y,
        Color4 color,
        bool transparent = true,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacy(texture, x, y, offset, source, TransparentEffect(transparent), color, byte.MaxValue, reversal);
    }

    public void DrawLegacyCanvasColorAlpha(
        VulkanTexture2D texture,
        int x,
        int y,
        Color4 color,
        bool transparent,
        int alpha,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacy(texture, x, y, offset, source, TransparentEffect(transparent), color, ClampLegacyAlpha(alpha), reversal);
    }

    public void DrawLegacyCanvasInRect(
        VulkanTexture2D texture,
        DrawingRectangle bounds,
        int x,
        int y,
        Color4 color,
        LegacyCanvasBlendEffect effect = LegacyCanvasBlendEffect.Normal,
        LegacySpriteReversal reversal = LegacySpriteReversal.None,
        LegacySpriteOffset offset = default)
    {
        DrawLegacyInRect(texture, bounds, x, y, offset, null, LegacyCanvasSpriteEffect(effect), color, byte.MaxValue, reversal);
    }

    public void DrawLegacyCanvasStretch(
        VulkanTexture2D texture,
        DrawingRectangle destination,
        DrawingRectangle? source = null,
        bool transparent = true)
    {
        DrawLegacyStretched(texture, destination, source, TransparentEffect(transparent));
    }

    public void DrawLegacyCanvasTiled(
        VulkanTexture2D texture,
        DrawingRectangle destination,
        DrawingRectangle? source = null,
        bool transparent = true)
    {
        DrawLegacyTiled(texture, destination, source, TransparentEffect(transparent));
    }

    public void DrawLegacyCanvasHorFill(
        VulkanTexture2D texture,
        int x1,
        int x2,
        int y,
        bool transparent = true)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));

        int width = x2 - x1;
        if (width <= 0)
            return;

        LegacySpriteEffect effect = TransparentEffect(transparent);
        if (width < texture.Width)
        {
            DrawLegacyStretched(texture, new DrawingRectangle(x1, y, width, texture.Height), effect: effect);
            return;
        }

        for (int x = x1; x + texture.Width <= x2; x += texture.Width)
            DrawLegacy(texture, x, y, effect: effect);

        int lastX = x2 - texture.Width;
        if (lastX > x1)
            DrawLegacy(texture, lastX, y, effect: effect);
    }

    public void DrawLegacyCanvasVerFill(
        VulkanTexture2D texture,
        int x,
        int y1,
        int y2,
        bool transparent = true)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));

        int height = y2 - y1;
        if (height <= 0)
            return;

        LegacySpriteEffect effect = TransparentEffect(transparent);
        if (height < texture.Height)
        {
            DrawLegacyStretched(texture, new DrawingRectangle(x, y1, texture.Width, height), effect: effect);
            return;
        }

        for (int y = y1; y + texture.Height <= y2; y += texture.Height)
            DrawLegacy(texture, x, y, effect: effect);

        int lastY = y2 - texture.Height;
        if (lastY > y1)
            DrawLegacy(texture, x, lastY, effect: effect);
    }

    private static LegacySpriteEffect TransparentEffect(bool transparent) =>
        transparent ? LegacySpriteEffect.Normal : LegacySpriteEffect.None;

    private static byte ClampLegacyAlpha(int alpha) => (byte)Math.Clamp(alpha, 0, 255);
}
