using DrawingRectangle = System.Drawing.Rectangle;

namespace MirClient.Rendering.Vulkan;

public enum LegacySpriteEffect
{
    Normal,
    None,
    Shadow,
    Add,
    Blend,
    Bright,
    SourceColor,
    SourceColorAdd,
    Multiply,
    InverseMultiply,
    FxBlend,
    FxAnti,
    Grayscale
}

public enum LegacyColorEffect
{
    None = 0,
    GrayScale = 1,
    Bright = 2,
    Black = 3,
    White = 4,
    Red = 5,
    Green = 6,
    Blue = 7,
    Yellow = 8,
    Fuchsia = 9,
    Purple = 10
}

public enum LegacyActorColorEffect
{
    None = 0,
    GrayScale = 1,
    GrayScaleMmx = 2,
    Bright = 3,
    Red = 4,
    Green = 5,
    Blue = 6,
    Yellow = 7,
    Fuchsia = 8,
    Cyan = 9,
    Dark = 10,
    Black = 11,
    Wihte = 12,
    Purple = 13,
    Purple2 = 14
}

public enum LegacySpriteReversal
{
    None,
    Horizontal,
    Vertical
}

public readonly record struct LegacySpriteOffset(short Px, short Py);

public readonly record struct LegacyNinePatch(int Left, int Top, int Right, int Bottom)
{
    public bool IsValidFor(int width, int height) =>
        Left >= 0 && Top >= 0 && Right >= 0 && Bottom >= 0 &&
        Left + Right <= width && Top + Bottom <= height;
}

public sealed unsafe partial class VulkanSpriteBatch
{
    public const byte LegacyAlphaValue = 150;

    public void DrawLegacy(
        VulkanTexture2D texture,
        int x,
        int y,
        LegacySpriteOffset offset = default,
        DrawingRectangle? source = null,
        LegacySpriteEffect effect = LegacySpriteEffect.Normal,
        Color4? color = null,
        byte alpha = 255,
        LegacySpriteReversal reversal = LegacySpriteReversal.None)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));

        DrawingRectangle src = source ?? new DrawingRectangle(0, 0, texture.Width, texture.Height);
        if (src.Width <= 0 || src.Height <= 0 || alpha == 0)
            return;

        LegacySpriteEffect resolvedEffect = ResolveLegacyTextureEffect(texture, effect);
        Color4 tint = WithAlpha(color ?? LegacyEffectTint(resolvedEffect), alpha);
        SpriteBlendMode previousBlend = _blendMode;
        SpriteBlendMode desiredBlend = LegacyEffectBlendMode(resolvedEffect);
        bool previousGrayscale = ForceGrayscale;
        bool forceGrayscale = resolvedEffect == LegacySpriteEffect.Grayscale;

        SetBlendMode(desiredBlend);
        ForceGrayscale = previousGrayscale || forceGrayscale;

        try
        {
            DrawInternal(
                texture,
                new DrawingRectangle(x + offset.Px, y + offset.Py, src.Width, src.Height),
                src,
                tint,
                reversal == LegacySpriteReversal.Horizontal,
                reversal == LegacySpriteReversal.Vertical);
        }
        finally
        {
            ForceGrayscale = previousGrayscale;
            SetBlendMode(previousBlend);
        }
    }

    public void DrawLegacyInRect(
        VulkanTexture2D texture,
        DrawingRectangle bounds,
        int x,
        int y,
        LegacySpriteOffset offset = default,
        DrawingRectangle? source = null,
        LegacySpriteEffect effect = LegacySpriteEffect.Normal,
        Color4? color = null,
        byte alpha = 255,
        LegacySpriteReversal reversal = LegacySpriteReversal.None)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        DrawingRectangle? previous = _scissorRect;
        SetResolvedScissorRect(IntersectNullable(previous, ResolveScissorRect(bounds)));
        try
        {
            DrawLegacy(texture, x, y, offset, source, effect, color, alpha, reversal);
        }
        finally
        {
            SetResolvedScissorRect(previous);
        }
    }

    public void DrawLegacyStretched(
        VulkanTexture2D texture,
        DrawingRectangle destination,
        DrawingRectangle? source = null,
        LegacySpriteEffect effect = LegacySpriteEffect.Normal,
        Color4? color = null,
        byte alpha = 255,
        LegacySpriteReversal reversal = LegacySpriteReversal.None)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));
        if (destination.Width <= 0 || destination.Height <= 0 || alpha == 0)
            return;

        DrawingRectangle src = source ?? new DrawingRectangle(0, 0, texture.Width, texture.Height);
        if (src.Width <= 0 || src.Height <= 0)
            return;

        LegacySpriteEffect resolvedEffect = ResolveLegacyTextureEffect(texture, effect);
        Color4 tint = WithAlpha(color ?? LegacyEffectTint(resolvedEffect), alpha);
        SpriteBlendMode previousBlend = _blendMode;
        SpriteBlendMode desiredBlend = LegacyEffectBlendMode(resolvedEffect);
        bool previousGrayscale = ForceGrayscale;
        bool forceGrayscale = resolvedEffect == LegacySpriteEffect.Grayscale;

        SetBlendMode(desiredBlend);
        ForceGrayscale = previousGrayscale || forceGrayscale;

        try
        {
            DrawInternal(
                texture,
                destination,
                src,
                tint,
                reversal == LegacySpriteReversal.Horizontal,
                reversal == LegacySpriteReversal.Vertical);
        }
        finally
        {
            ForceGrayscale = previousGrayscale;
            SetBlendMode(previousBlend);
        }
    }

    public void DrawLegacyTiled(
        VulkanTexture2D texture,
        DrawingRectangle destination,
        DrawingRectangle? source = null,
        LegacySpriteEffect effect = LegacySpriteEffect.Normal,
        Color4? color = null,
        byte alpha = 255)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));
        if (destination.Width <= 0 || destination.Height <= 0 || alpha == 0)
            return;

        DrawingRectangle src = source ?? new DrawingRectangle(0, 0, texture.Width, texture.Height);
        if (src.Width <= 0 || src.Height <= 0)
            return;

        DrawingRectangle? previous = _scissorRect;
        SetResolvedScissorRect(IntersectNullable(previous, ResolveScissorRect(destination)));
        try
        {
            for (int y = destination.Top; y < destination.Bottom; y += src.Height)
            {
                for (int x = destination.Left; x < destination.Right; x += src.Width)
                    DrawLegacy(texture, x, y, source: src, effect: effect, color: color, alpha: alpha);
            }
        }
        finally
        {
            SetResolvedScissorRect(previous);
        }
    }

    public void DrawLegacyNinePatch(
        VulkanTexture2D texture,
        DrawingRectangle destination,
        LegacyNinePatch patch,
        LegacySpriteEffect effect = LegacySpriteEffect.Normal,
        Color4? color = null,
        byte alpha = 255)
    {
        if (texture == null)
            throw new ArgumentNullException(nameof(texture));
        if (destination.Width <= 0 || destination.Height <= 0 || alpha == 0)
            return;
        if (!patch.IsValidFor(texture.Width, texture.Height))
            throw new ArgumentOutOfRangeException(nameof(patch), "Nine-patch borders must fit inside the source texture.");

        int srcCenterW = texture.Width - patch.Left - patch.Right;
        int srcCenterH = texture.Height - patch.Top - patch.Bottom;
        int dstCenterW = Math.Max(0, destination.Width - patch.Left - patch.Right);
        int dstCenterH = Math.Max(0, destination.Height - patch.Top - patch.Bottom);

        DrawSegment(0, 0, patch.Left, patch.Top, destination.Left, destination.Top, patch.Left, patch.Top);
        DrawSegment(texture.Width - patch.Right, 0, patch.Right, patch.Top, destination.Right - patch.Right, destination.Top, patch.Right, patch.Top);
        DrawSegment(0, texture.Height - patch.Bottom, patch.Left, patch.Bottom, destination.Left, destination.Bottom - patch.Bottom, patch.Left, patch.Bottom);
        DrawSegment(texture.Width - patch.Right, texture.Height - patch.Bottom, patch.Right, patch.Bottom, destination.Right - patch.Right, destination.Bottom - patch.Bottom, patch.Right, patch.Bottom);

        DrawSegment(patch.Left, 0, srcCenterW, patch.Top, destination.Left + patch.Left, destination.Top, dstCenterW, patch.Top);
        DrawSegment(patch.Left, texture.Height - patch.Bottom, srcCenterW, patch.Bottom, destination.Left + patch.Left, destination.Bottom - patch.Bottom, dstCenterW, patch.Bottom);
        DrawSegment(0, patch.Top, patch.Left, srcCenterH, destination.Left, destination.Top + patch.Top, patch.Left, dstCenterH);
        DrawSegment(texture.Width - patch.Right, patch.Top, patch.Right, srcCenterH, destination.Right - patch.Right, destination.Top + patch.Top, patch.Right, dstCenterH);
        DrawSegment(patch.Left, patch.Top, srcCenterW, srcCenterH, destination.Left + patch.Left, destination.Top + patch.Top, dstCenterW, dstCenterH);

        void DrawSegment(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            if (sw <= 0 || sh <= 0 || dw <= 0 || dh <= 0)
                return;

            DrawLegacyStretched(
                texture,
                new DrawingRectangle(dx, dy, dw, dh),
                new DrawingRectangle(sx, sy, sw, sh),
                effect,
                color,
                alpha);
        }
    }

    public void DrawLegacyColorEffect(
        VulkanTexture2D texture,
        int x,
        int y,
        LegacyColorEffect colorEffect,
        bool transparent,
        LegacySpriteOffset offset = default,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None)
    {
        LegacyColorEffectRender render = LegacyColorEffectRender.For(colorEffect, transparent);
        DrawLegacy(texture, x, y, offset, source, render.SpriteEffect, render.Color, render.Alpha, reversal);
    }

    public void DrawLegacyColorEffectInRect(
        VulkanTexture2D texture,
        DrawingRectangle bounds,
        int x,
        int y,
        LegacyColorEffect colorEffect,
        bool transparent,
        LegacySpriteOffset offset = default,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None)
    {
        LegacyColorEffectRender render = LegacyColorEffectRender.For(colorEffect, transparent);
        DrawLegacyInRect(texture, bounds, x, y, offset, source, render.SpriteEffect, render.Color, render.Alpha, reversal);
    }

    public void DrawLegacyActorColorEffect(
        VulkanTexture2D texture,
        int x,
        int y,
        LegacyActorColorEffect colorEffect,
        bool transparent,
        LegacySpriteOffset offset = default,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None)
    {
        LegacyColorEffectRender render = LegacyColorEffectRender.For(colorEffect, transparent);
        DrawLegacy(texture, x, y, offset, source, render.SpriteEffect, render.Color, render.Alpha, reversal);
    }

    public void DrawLegacyActorColorEffectInRect(
        VulkanTexture2D texture,
        DrawingRectangle bounds,
        int x,
        int y,
        LegacyActorColorEffect colorEffect,
        bool transparent,
        LegacySpriteOffset offset = default,
        DrawingRectangle? source = null,
        LegacySpriteReversal reversal = LegacySpriteReversal.None)
    {
        LegacyColorEffectRender render = LegacyColorEffectRender.For(colorEffect, transparent);
        DrawLegacyInRect(texture, bounds, x, y, offset, source, render.SpriteEffect, render.Color, render.Alpha, reversal);
    }

    public static SpriteBlendMode LegacyEffectBlendMode(LegacySpriteEffect effect) => effect switch
    {
        LegacySpriteEffect.None => SpriteBlendMode.AlphaBlend,
        LegacySpriteEffect.Shadow => SpriteBlendMode.Shadow,
        LegacySpriteEffect.Add => SpriteBlendMode.Additive,
        LegacySpriteEffect.Blend => SpriteBlendMode.BeBlend,
        LegacySpriteEffect.Bright => SpriteBlendMode.AlphaBlend,
        LegacySpriteEffect.SourceColor => SpriteBlendMode.SourceColor,
        LegacySpriteEffect.SourceColorAdd => SpriteBlendMode.SourceColorAdd,
        LegacySpriteEffect.Multiply => SpriteBlendMode.Multiply,
        LegacySpriteEffect.InverseMultiply => SpriteBlendMode.InverseMultiply,
        LegacySpriteEffect.FxBlend => SpriteBlendMode.AlphaBlend,
        LegacySpriteEffect.FxAnti => SpriteBlendMode.FxAnti,
        LegacySpriteEffect.Grayscale => SpriteBlendMode.AlphaBlend,
        _ => SpriteBlendMode.AlphaBlend
    };

    public static Color4 LegacyEffectTint(LegacySpriteEffect effect) => effect switch
    {
        LegacySpriteEffect.Bright => new Color4(1.412f, 1.412f, 1.412f, 0.502f),
        _ => new Color4(1f, 1f, 1f, 1f)
    };

    public static LegacySpriteEffect ResolveLegacyTextureEffect(VulkanTexture2D texture, LegacySpriteEffect effect)
    {
        ArgumentNullException.ThrowIfNull(texture);
        return texture.IsLegacyPngTexture && effect == LegacySpriteEffect.Blend
            ? LegacySpriteEffect.Normal
            : effect;
    }

    public static Color4 LegacyColorEffectTint(LegacyColorEffect colorEffect) => colorEffect switch
    {
        LegacyColorEffect.Black => new Color4(0f, 0f, 0f, 1f),
        LegacyColorEffect.White => new Color4(1f, 1f, 1f, 1f),
        LegacyColorEffect.Red => new Color4(1f, 0f, 0f, 1f),
        LegacyColorEffect.Green => new Color4(0f, 222f / 255f, 0f, 1f),
        LegacyColorEffect.Blue => new Color4(0f, 0f, 1f, 1f),
        LegacyColorEffect.Yellow => new Color4(1f, 1f, 0f, 1f),
        LegacyColorEffect.Fuchsia => new Color4(1f, 0f, 1f, 1f),
        LegacyColorEffect.Purple => new Color4(0.502f, 0f, 0.502f, 1f),
        _ => new Color4(1f, 1f, 1f, 1f)
    };

    public static Color4 LegacyActorColorEffectTint(LegacyActorColorEffect colorEffect) => colorEffect switch
    {
        LegacyActorColorEffect.Black or LegacyActorColorEffect.Dark => new Color4(0f, 0f, 0f, 1f),
        LegacyActorColorEffect.Wihte => new Color4(1f, 1f, 1f, 1f),
        LegacyActorColorEffect.Red => new Color4(1f, 0f, 0f, 1f),
        LegacyActorColorEffect.Green => new Color4(0f, 222f / 255f, 0f, 1f),
        LegacyActorColorEffect.Blue => new Color4(0f, 0f, 1f, 1f),
        LegacyActorColorEffect.Yellow => new Color4(1f, 1f, 0f, 1f),
        LegacyActorColorEffect.Fuchsia => new Color4(1f, 0f, 1f, 1f),
        LegacyActorColorEffect.Cyan => new Color4(0f, 1f, 1f, 1f),
        LegacyActorColorEffect.Purple or LegacyActorColorEffect.Purple2 => new Color4(0.502f, 0f, 0.502f, 1f),
        _ => new Color4(1f, 1f, 1f, 1f)
    };

    private static Color4 WithAlpha(Color4 color, byte alpha)
    {
        float scale = alpha / 255f;
        return new Color4(color.R, color.G, color.B, color.A * scale);
    }

    private static DrawingRectangle? IntersectNullable(DrawingRectangle? a, DrawingRectangle b) =>
        a is { } aa ? DrawingRectangle.Intersect(aa, b) : b;

    private static DrawingRectangle? IntersectNullable(DrawingRectangle? a, DrawingRectangle? b) => (a, b) switch
    {
        ({ } aa, { } bb) => DrawingRectangle.Intersect(aa, bb),
        ({ } aa, null) => aa,
        (null, { } bb) => bb,
        _ => null
    };

    private readonly record struct LegacyColorEffectRender(LegacySpriteEffect SpriteEffect, Color4? Color, byte Alpha)
    {
        public static LegacyColorEffectRender For(LegacyColorEffect colorEffect, bool transparent)
        {
            byte alpha = transparent ? LegacyAlphaValue : byte.MaxValue;

            return colorEffect switch
            {
                LegacyColorEffect.None => new LegacyColorEffectRender(LegacySpriteEffect.Normal, null, alpha),
                LegacyColorEffect.GrayScale => new LegacyColorEffectRender(LegacySpriteEffect.Grayscale, null, alpha),
                LegacyColorEffect.Bright when transparent => new LegacyColorEffectRender(LegacySpriteEffect.Bright, null, byte.MaxValue),
                LegacyColorEffect.Bright => new LegacyColorEffectRender(LegacySpriteEffect.FxBlend, LegacyColorEffectTint(LegacyColorEffect.White), byte.MaxValue),
                _ => new LegacyColorEffectRender(LegacySpriteEffect.Normal, LegacyColorEffectTint(colorEffect), alpha)
            };
        }

        public static LegacyColorEffectRender For(LegacyActorColorEffect colorEffect, bool transparent)
        {
            byte alpha = transparent ? LegacyAlphaValue : byte.MaxValue;

            return colorEffect switch
            {
                LegacyActorColorEffect.None => new LegacyColorEffectRender(LegacySpriteEffect.Normal, null, alpha),
                LegacyActorColorEffect.GrayScale or LegacyActorColorEffect.GrayScaleMmx => new LegacyColorEffectRender(LegacySpriteEffect.Grayscale, null, alpha),
                LegacyActorColorEffect.Bright when transparent => new LegacyColorEffectRender(LegacySpriteEffect.Bright, null, byte.MaxValue),
                LegacyActorColorEffect.Bright => new LegacyColorEffectRender(LegacySpriteEffect.FxBlend, new Color4(1f, 1f, 1f, 1f), byte.MaxValue),
                _ => new LegacyColorEffectRender(LegacySpriteEffect.Normal, LegacyActorColorEffectTint(colorEffect), alpha)
            };
        }
    }
}
