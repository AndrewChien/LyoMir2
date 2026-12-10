using DrawingSize = System.Drawing.Size;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using DrawingPixelFormat = System.Drawing.Imaging.PixelFormat;

namespace MirClient.Rendering.Vulkan;

public sealed class VulkanTextRenderer : IDisposable
{
    private const int MaxCachedEntries = 2048;

    private sealed class CachedText : IDisposable
    {
        public CachedText(string text, float fontSizeDip, bool bold, VulkanTexture2D texture)
        {
            Text = text;
            FontSizeDip = fontSizeDip;
            Bold = bold;
            Texture = texture;
        }

        public string Text { get; }
        public float FontSizeDip { get; }
        public bool Bold { get; }
        public VulkanTexture2D Texture { get; }

        public void Dispose() => Texture.Dispose();
    }

    private readonly record struct TextKey(string Text, int SizeTimes100, bool Bold);

    private readonly VulkanDevice _device;
    private readonly VulkanSpriteBatch _spriteBatch;
    private readonly string _fontFamily;
    private readonly float _defaultFontSizeDip;
    private readonly Dictionary<TextKey, CachedText> _cache = new();
    private readonly List<CachedText> _retired = new();

    private bool _drawing;
    private bool _forceGrayscale;

    public VulkanTextRenderer(VulkanDevice device, string fontFamily = "SimSun", float fontSizeDip = 12.0f)
    {
        _device = device ?? throw new ArgumentNullException(nameof(device));
        _spriteBatch = new VulkanSpriteBatch(_device, maxSprites: 4096);
        _fontFamily = string.IsNullOrWhiteSpace(fontFamily) ? "SimSun" : fontFamily;
        _defaultFontSizeDip = fontSizeDip > 0 ? fontSizeDip : 12.0f;
    }

    public bool ForceGrayscale
    {
        get => _forceGrayscale;
        set
        {
            _forceGrayscale = value;
            _spriteBatch.ForceGrayscale = value;
        }
    }

    public void Dispose()
    {
        End();

        foreach (CachedText t in _cache.Values)
            t.Dispose();
        _cache.Clear();

        foreach (CachedText t in _retired)
            t.Dispose();
        _retired.Clear();

        _spriteBatch.Dispose();
    }

    public void Begin(VulkanCommandList commandList, DrawingSize backBufferSize)
    {
        ArgumentNullException.ThrowIfNull(commandList);

        if (_drawing)
            throw new InvalidOperationException("Begin called twice without End.");

        DisposeRetired();
        _spriteBatch.ForceGrayscale = _forceGrayscale;
        _spriteBatch.Begin(commandList, backBufferSize, SpriteSampler.Linear, SpriteBlendMode.AlphaBlend);
        _drawing = true;
    }

    public void End()
    {
        if (!_drawing)
            return;

        _drawing = false;
        _spriteBatch.End();
    }

    public float MeasureTextWidth(string text) => MeasureTextWidth(text, _defaultFontSizeDip, bold: false);

    public (float Width, float Height) MeasureText(string text) => MeasureText(text, _defaultFontSizeDip, bold: false);

    public void DrawText(string text, float x, float y, Color4 color) =>
        DrawText(text, x, y, color, _defaultFontSizeDip, bold: false);

    public void DrawTextInRect(string text, float x, float y, Rectangle clipRect, Color4 color) =>
        DrawTextInRect(text, x, y, clipRect, color, _defaultFontSizeDip, bold: false);

    public float MeasureTextWidth(string text, float fontSizeDip, bool bold)
    {
        if (string.IsNullOrEmpty(text))
            return 0f;

        return MeasureTextInternal(text, fontSizeDip, bold).Width;
    }

    public (float Width, float Height) MeasureText(string text, float fontSizeDip, bool bold)
    {
        if (string.IsNullOrEmpty(text))
            return (0f, 0f);

        return MeasureTextInternal(text, fontSizeDip, bold);
    }

    public void DrawText(string text, float x, float y, Color4 color, float fontSizeDip, bool bold)
    {
        if (!_drawing)
            throw new InvalidOperationException("DrawText must be called between Begin/End.");

        if (string.IsNullOrEmpty(text))
            return;

        CachedText cached = GetOrCreateText(text, fontSizeDip, bold);
        var dst = new Rectangle(
            x: (int)MathF.Round(x),
            y: (int)MathF.Round(y),
            width: cached.Texture.Width,
            height: cached.Texture.Height);

        _spriteBatch.Draw(cached.Texture, dst, color: color);
    }

    public void DrawTextInRect(string text, float x, float y, Rectangle clipRect, Color4 color, float fontSizeDip, bool bold)
    {
        if (!_drawing)
            throw new InvalidOperationException("DrawTextInRect must be called between Begin/End.");

        if (string.IsNullOrEmpty(text) || clipRect.Width <= 0 || clipRect.Height <= 0)
            return;

        Rectangle? previous = _spriteBatch.CurrentScissorRect;
        Rectangle effectiveClip = previous is { } current
            ? Rectangle.Intersect(current, clipRect)
            : clipRect;
        if (effectiveClip.Width <= 0 || effectiveClip.Height <= 0)
            return;

        _spriteBatch.SetScissorRect(effectiveClip);
        try
        {
            DrawText(text, x, y, color, fontSizeDip, bold);
        }
        finally
        {
            _spriteBatch.SetScissorRect(previous);
        }
    }

    private CachedText GetOrCreateText(string text, float fontSizeDip, bool bold)
    {
        int sizeTimes100 = (int)MathF.Round(MathF.Max(1f, fontSizeDip) * 100f);
        var key = new TextKey(text, sizeTimes100, bold);
        if (_cache.TryGetValue(key, out CachedText? cached))
            return cached;

        if (_cache.Count >= MaxCachedEntries)
        {
            foreach (CachedText t in _cache.Values)
                _retired.Add(t);
            _cache.Clear();
        }

        float actualSize = sizeTimes100 / 100f;
        VulkanTexture2D texture = RasterizeTextToTexture(text, actualSize, bold);
        cached = new CachedText(text, actualSize, bold, texture);
        _cache.Add(key, cached);
        return cached;
    }

    private void DisposeRetired()
    {
        if (_retired.Count == 0)
            return;

        foreach (CachedText t in _retired)
            t.Dispose();

        _retired.Clear();
    }

    private (float Width, float Height) MeasureTextInternal(string text, float fontSizeDip, bool bold)
    {
        float size = MathF.Max(1f, fontSizeDip);
        using Font font = CreateFont(size, bold);
        using var bmp = new Bitmap(1, 1, DrawingPixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bmp);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using var fmt = CreateStringFormat();
        SizeF measured = g.MeasureString(text, font, int.MaxValue, fmt);
        return (MathF.Ceiling(measured.Width), MathF.Ceiling(measured.Height));
    }

    private VulkanTexture2D RasterizeTextToTexture(string text, float fontSizeDip, bool bold)
    {
        (float w, float h) = MeasureTextInternal(text, fontSizeDip, bold);
        int width = Math.Max(1, (int)w);
        int height = Math.Max(1, (int)h);

        using Font font = CreateFont(fontSizeDip, bold);
        using var bmp = new Bitmap(width, height, DrawingPixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using var fmt = CreateStringFormat();
        using var brush = new SolidBrush(Color.White);
        g.DrawString(text, font, brush, new PointF(0, 0), fmt);

        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, DrawingPixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            byte[] bgra = new byte[checked(width * height * 4)];

            unsafe
            {
                byte* pSrc = (byte*)data.Scan0;

                fixed (byte* pDst = bgra)
                {
                    for (int y = 0; y < height; y++)
                    {
                        System.Buffer.MemoryCopy(
                            source: pSrc + (y * stride),
                            destination: pDst + (y * width * 4),
                            destinationSizeInBytes: width * 4,
                            sourceBytesToCopy: width * 4);
                    }
                }
            }

            return VulkanTexture2D.CreateFromBgra32(_device, bgra, width, height);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private Font CreateFont(float sizePx, bool bold)
    {
        FontStyle style = bold ? FontStyle.Bold : FontStyle.Regular;
        try
        {
            return new Font(_fontFamily, sizePx, style, GraphicsUnit.Pixel);
        }
        catch
        {
            return new Font(SystemFonts.DefaultFont.FontFamily, sizePx, style, GraphicsUnit.Pixel);
        }
    }

    private static StringFormat CreateStringFormat()
    {
        var fmt = (StringFormat)StringFormat.GenericTypographic.Clone();
        fmt.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        fmt.Trimming = StringTrimming.None;
        return fmt;
    }
}
