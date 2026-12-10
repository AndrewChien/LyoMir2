using System.Collections.ObjectModel;
using System.Globalization;
using MirClient.Core.Systems;

namespace MirClient.Core.LegacyUi;

public enum MirLegacyTooltipStyle
{
    Normal = 0,
    Bold = 1,
    Underline = 2
}

public enum MirLegacyTooltipBackground
{
    WMain394,
    Blue,
    Olive,
    Yellow
}

public enum MirLegacyTooltipSource
{
    DxHint,
    OldHintManager
}

public enum MirLegacyTooltipTripleFrameKind
{
    None,
    DxHintQuad,
    OldHintManagerLines
}

public sealed record MirLegacyTooltipShowOptions
{
    public static MirLegacyTooltipShowOptions Default { get; } = new();

    public MirLegacyTooltipSource Source { get; init; } = MirLegacyTooltipSource.DxHint;
    public int ScreenWidth { get; init; } = 800;
    public int ScreenHeight { get; init; } = 600;
    public int? NormalBackgroundMaxWidth { get; init; }
    public int? NormalBackgroundMaxHeight { get; init; }
    public int? YellowBackgroundMaxWidth { get; init; }
    public int? YellowBackgroundMaxHeight { get; init; }
    public int? FixedWidth { get; init; }
    public bool ParseColorMarkers { get; init; } = true;
    public bool ParseCustomSegments { get; init; } = true;
    public bool ParseSeparatorLines { get; init; } = true;
    public bool BoldFirstLine { get; init; }
    public bool HintLines { get; init; }
    public bool HintTakeOn { get; init; }
    public int HintLinesFixedWidth { get; init; } = 148;
    public int BoldFirstLineHeightBonus { get; init; } = 12;
    public int BoldFirstLineWidthByteBonus { get; init; } = 3;
    public int FixedItemWidth { get; init; } = 177;
    public int DefaultFontSize { get; init; } = 9;
    public int TextByteWidth { get; init; } = 6;
    public int LineHeight { get; init; } = 14;
    public int WidthPadding { get; init; } = 8;
    public int HeightPadding { get; init; } = 6;
    public int BoldSegmentHeightBonus { get; init; } = 2;

    public MirLegacyTooltipShowOptions ToOldHintManagerOptions(
        bool boldFirstLine,
        bool lines,
        bool takeOn)
    {
        return this with
        {
            Source = MirLegacyTooltipSource.OldHintManager,
            BoldFirstLine = boldFirstLine,
            HintLines = lines,
            HintTakeOn = takeOn,
            FixedWidth = lines ? HintLinesFixedWidth : FixedWidth,
            ParseCustomSegments = false,
            ParseSeparatorLines = false
        };
    }

    internal MirLegacyTooltipShowOptions Normalize()
    {
        if (Source == MirLegacyTooltipSource.OldHintManager && HintLines && FixedWidth != HintLinesFixedWidth)
            return this with { FixedWidth = HintLinesFixedWidth };

        return this;
    }
}

public readonly record struct MirLegacyTooltipLineSegment(
    int X1,
    int Y1,
    int X2,
    int Y2,
    int Color);

public readonly record struct MirLegacyTooltipSurfaceDraw(
    byte PaletteIndex,
    int Alpha,
    int NominalWidth,
    int NominalHeight);

public readonly record struct MirLegacyTooltipFramePass(
    MirLegacyRect Rect,
    byte PaletteIndex);

public readonly record struct MirLegacyTooltipContentPoint(int X, int Y);

public readonly record struct MirLegacyTooltipImagePlaceholderDraw(
    int X,
    int Y,
    int Width,
    int Height,
    int AdvanceX)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool SuppressesTextFallback => Width > 0 && Height > 0;
}

public sealed class MirLegacyTooltipSegment
{
    public const int ContentOffsetX = 4;
    public const int ContentOffsetY = 4;
    public const int ImageAdvancePadding = 2;
    public const int ImagePlaceholderShowType = 0;
    public const string ImagePlaceholderArchiveName = "ui1";
    public const string ImagePlaceholderOldDataPath = @"Data\ui1.data";

    public MirLegacyTooltipSegment(
        string text,
        int image,
        int offsetX,
        int indexY,
        int size,
        int color,
        MirLegacyTooltipStyle style,
        bool showLine)
    {
        Text = text;
        Image = image;
        OffsetX = offsetX;
        IndexY = indexY;
        Size = size;
        Color = color;
        Style = style;
        ShowLine = showLine;
    }

    public string Text { get; }
    public int Image { get; }
    public int OffsetX { get; }
    public int IndexY { get; }
    public int Size { get; }
    public int Color { get; }
    public MirLegacyTooltipStyle Style { get; }
    public bool ShowLine { get; }
    public bool UsesImagePlaceholder => Image > 0 && Text.StartsWith("u", StringComparison.Ordinal);

    public bool CanDrawImagePlaceholder(MirLegacyTooltipSource source, int showType)
    {
        return source == MirLegacyTooltipSource.DxHint &&
               showType == ImagePlaceholderShowType &&
               UsesImagePlaceholder;
    }

    public MirLegacyTooltipContentPoint GetContentOrigin(int tooltipX, int tooltipY)
    {
        return new MirLegacyTooltipContentPoint(
            tooltipX + OffsetX + ContentOffsetX,
            tooltipY + 14 * IndexY + ContentOffsetY);
    }

    public bool TryGetImagePlaceholderDraw(
        int tooltipX,
        int tooltipY,
        int imageWidth,
        int imageHeight,
        out MirLegacyTooltipImagePlaceholderDraw draw)
    {
        return TryGetImagePlaceholderDraw(
            tooltipX,
            tooltipY,
            MirLegacyTooltipSource.DxHint,
            ImagePlaceholderShowType,
            imageWidth,
            imageHeight,
            out draw);
    }

    public bool TryGetImagePlaceholderDraw(
        int tooltipX,
        int tooltipY,
        MirLegacyTooltipSource source,
        int showType,
        int imageWidth,
        int imageHeight,
        out MirLegacyTooltipImagePlaceholderDraw draw)
    {
        draw = default;
        if (!CanDrawImagePlaceholder(source, showType) || imageWidth <= 0 || imageHeight <= 0)
            return false;

        MirLegacyTooltipContentPoint origin = GetContentOrigin(tooltipX, tooltipY);
        draw = new MirLegacyTooltipImagePlaceholderDraw(
            origin.X,
            origin.Y,
            imageWidth,
            imageHeight,
            imageWidth + ImageAdvancePadding);
        return true;
    }

    public MirLegacyTooltipLineSegment GetPrimarySeparatorLine(int tooltipX, int tooltipY, int tooltipWidth)
    {
        int y = tooltipY + 14 * IndexY + 10;
        return new MirLegacyTooltipLineSegment(
            tooltipX + OffsetX + 3,
            y,
            tooltipX + OffsetX + tooltipWidth - 3,
            y,
            MirLegacyTooltipColors.Gray);
    }

    public MirLegacyTooltipLineSegment GetShadowSeparatorLine(int tooltipX, int tooltipY, int tooltipWidth)
    {
        int y = tooltipY + 14 * IndexY + 11;
        return new MirLegacyTooltipLineSegment(
            tooltipX + OffsetX + 3,
            y,
            tooltipX + OffsetX + tooltipWidth - 3,
            y,
            MirLegacyTooltipColors.Black);
    }
}

public sealed class MirLegacyTooltipLine
{
    private readonly List<MirLegacyTooltipSegment> _segments;

    public MirLegacyTooltipLine(int index, string rawText, bool separator, IEnumerable<MirLegacyTooltipSegment> segments)
    {
        Index = index;
        RawText = rawText;
        IsSeparator = separator;
        _segments = new List<MirLegacyTooltipSegment>(segments);
        Segments = new ReadOnlyCollection<MirLegacyTooltipSegment>(_segments);
    }

    public int Index { get; }
    public string RawText { get; }
    public bool IsSeparator { get; }
    public IReadOnlyList<MirLegacyTooltipSegment> Segments { get; }
}

public sealed class MirLegacyTooltip
{
    private readonly List<MirLegacyTooltipLine> _lines;
    private readonly List<MirLegacyTooltipSegment> _segments;

    internal MirLegacyTooltip(
        string cacheKey,
        string rawText,
        int showType,
        int requestedX,
        int requestedY,
        int width,
        int height,
        bool showItem,
        bool itemWearing,
        MirLegacyTooltipSource source,
        bool hintLines,
        bool hintTakeOn,
        bool boldFirstLine,
        long lastTickMs,
        IEnumerable<MirLegacyTooltipLine> lines,
        IEnumerable<MirLegacyTooltipSegment> segments)
    {
        CacheKey = cacheKey;
        RawText = rawText;
        ShowType = showType;
        X = requestedX;
        Y = requestedY;
        Width = width;
        Height = height;
        Quad = showItem;
        Brush = itemWearing;
        Source = source;
        HintLines = hintLines;
        HintTakeOn = hintTakeOn;
        BoldFirstLine = boldFirstLine;
        Show = true;
        LastTickMs = lastTickMs;
        _lines = new List<MirLegacyTooltipLine>(lines);
        _segments = new List<MirLegacyTooltipSegment>(segments);
        Lines = new ReadOnlyCollection<MirLegacyTooltipLine>(_lines);
        Segments = new ReadOnlyCollection<MirLegacyTooltipSegment>(_segments);
        LayoutWidth = Width;
        LayoutHeight = Height;
        LayoutX = X;
        LayoutY = Y;
    }

    public string CacheKey { get; }
    public string RawText { get; }
    public int X { get; private set; }
    public int Y { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }
    public bool Show { get; internal set; }
    public int ShowType { get; }
    public bool Quad { get; private set; }
    public bool Brush { get; private set; }
    public MirLegacyTooltipSource Source { get; private set; }
    public bool HintLines { get; private set; }
    public bool HintTakeOn { get; private set; }
    public bool BoldFirstLine { get; private set; }
    public long LastTickMs { get; private set; }
    public int LayoutX { get; private set; }
    public int LayoutY { get; private set; }
    public int LayoutWidth { get; private set; }
    public int LayoutHeight { get; private set; }
    public MirLegacyTooltipBackground Background
    {
        get
        {
            if (ShowType == 1)
                return MirLegacyTooltipBackground.Yellow;

            if (Source == MirLegacyTooltipSource.OldHintManager && (HintLines || BoldFirstLine))
            {
                return HintTakeOn
                    ? MirLegacyTooltipBackground.Olive
                    : MirLegacyTooltipBackground.Blue;
            }

            return Quad || Brush
                ? MirLegacyTooltipBackground.Blue
                : MirLegacyTooltipBackground.WMain394;
        }
    }

    public MirLegacyTooltipTripleFrameKind TripleFrameKind =>
        MirLegacyTooltipVisualRules.ResolveTripleFrameKind(Source, Quad, HintLines, ShowType);
    public bool DrawTripleFrame => TripleFrameKind != MirLegacyTooltipTripleFrameKind.None;
    public IReadOnlyList<MirLegacyTooltipLine> Lines { get; }
    public IReadOnlyList<MirLegacyTooltipSegment> Segments { get; }

    internal void MoveTo(
        int x,
        int y,
        bool drawUp,
        bool drawLeft,
        bool showItem,
        bool itemWearing,
        long lastTickMs,
        MirLegacyTooltipShowOptions options)
    {
        X = x;
        Y = y;
        Quad = showItem;
        Brush = itemWearing;
        Source = options.Source;
        HintLines = options.HintLines;
        HintTakeOn = options.HintTakeOn;
        BoldFirstLine = options.BoldFirstLine;
        Show = true;
        LastTickMs = lastTickMs;

        if (drawUp)
            Y -= Height;
        if (drawLeft)
            X -= Width;

        ApplyScreenLayout(options);
    }

    internal void ApplyScreenLayout(MirLegacyTooltipShowOptions options)
    {
        int maxWidth = ShowType == 1
            ? options.YellowBackgroundMaxWidth ?? int.MaxValue
            : options.NormalBackgroundMaxWidth ?? int.MaxValue;
        int maxHeight = ShowType == 1
            ? options.YellowBackgroundMaxHeight ?? int.MaxValue
            : options.NormalBackgroundMaxHeight ?? int.MaxValue;

        if (MirLegacyTooltipVisualRules.TryGetSurfaceDraw(
                Background,
                options.ScreenWidth,
                options.ScreenHeight,
                out MirLegacyTooltipSurfaceDraw surface))
        {
            maxWidth = Math.Min(maxWidth, surface.NominalWidth);
            maxHeight = Math.Min(maxHeight, surface.NominalHeight);
        }

        LayoutWidth = Math.Min(Width, maxWidth);
        LayoutHeight = Math.Min(Height, maxHeight);

        if (ShowType == 1)
        {
            LayoutX = X + LayoutWidth > options.ScreenWidth
                ? options.ScreenWidth - LayoutWidth
                : X;
            LayoutY = Y < 0 ? 0 : Y;
        }
        else
        {
            LayoutX = X + LayoutWidth + 3 > options.ScreenWidth
                ? options.ScreenWidth - LayoutWidth - 3
                : X;
            if (Y < 0)
                LayoutY = 0;
            else
                LayoutY = Y + LayoutHeight + 3 > options.ScreenHeight
                    ? options.ScreenHeight - LayoutHeight - 3
                    : Y;
        }

        if (LayoutX < 0)
            LayoutX = 0;
        if (LayoutY < 0)
            LayoutY = 0;
    }
}

public sealed class MirLegacyTooltipManager
{
    private readonly Dictionary<string, MirLegacyTooltip> _tooltips = new(StringComparer.Ordinal);

    public bool AutoClear { get; set; } = true;
    public TimeSpan HiddenRetention { get; set; } = TimeSpan.FromSeconds(10);
    public IReadOnlyDictionary<string, MirLegacyTooltip> Tooltips => _tooltips;

    public int ShowHint(
        int x,
        int y,
        string text,
        int color,
        bool drawUp = false,
        bool drawLeft = false,
        bool showItem = false,
        bool itemWearing = false,
        MirLegacyTooltipShowOptions? options = null,
        long? nowMs = null)
    {
        options ??= MirLegacyTooltipShowOptions.Default;
        return ShowHintCore(x, y, text, color, drawUp, drawLeft, showItem, itemWearing, options, nowMs);
    }

    public int ShowOldHint(
        int x,
        int y,
        string text,
        int color,
        bool drawUp = false,
        bool drawLeft = false,
        bool boldFirstLine = false,
        bool lines = false,
        bool takeOn = false,
        MirLegacyTooltipShowOptions? options = null,
        long? nowMs = null)
    {
        MirLegacyTooltipShowOptions oldOptions = (options ?? MirLegacyTooltipShowOptions.Default)
            .ToOldHintManagerOptions(boldFirstLine, lines, takeOn);
        return ShowHintCore(
            x,
            y,
            text,
            color,
            drawUp,
            drawLeft,
            showItem: false,
            itemWearing: false,
            oldOptions,
            nowMs);
    }

    private int ShowHintCore(
        int x,
        int y,
        string text,
        int color,
        bool drawUp,
        bool drawLeft,
        bool showItem,
        bool itemWearing,
        MirLegacyTooltipShowOptions options,
        long? nowMs)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        options = options.Normalize();
        long tick = nowMs ?? Environment.TickCount64;
        if (AutoClear)
            ClearHint();

        int showType = color == MirLegacyTooltipColors.Black ? 1 : 0;
        string cacheKey = BuildCacheKey(showType, text, options);

        if (_tooltips.TryGetValue(cacheKey, out MirLegacyTooltip? cached))
        {
            cached.MoveTo(x, y, drawUp, drawLeft, showItem, itemWearing, tick, options);
            return cached.Height;
        }

        MirLegacyTooltip tooltip = MirLegacyTooltipParser.Parse(
            cacheKey,
            x,
            y,
            text,
            color,
            showType,
            showItem,
            itemWearing,
            tick,
            options);

        tooltip.MoveTo(x, y, drawUp, drawLeft, showItem, itemWearing, tick, options);
        _tooltips.Add(cacheKey, tooltip);
        return tooltip.Height;
    }

    private static string BuildCacheKey(int showType, string text, MirLegacyTooltipShowOptions options)
    {
        if (options.Source != MirLegacyTooltipSource.OldHintManager)
        {
            return string.Create(
                CultureInfo.InvariantCulture,
                $"{showType}{text}");
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"old:{showType}:{(options.BoldFirstLine ? 1 : 0)}:{(options.HintLines ? 1 : 0)}:{(options.HintTakeOn ? 1 : 0)}:{options.FixedWidth ?? 0}:{text}");
    }

    public void ClearHint()
    {
        foreach (MirLegacyTooltip tooltip in _tooltips.Values)
        {
            if (tooltip.Show)
                tooltip.Show = false;
        }
    }

    public void PurgeExpired(long? nowMs = null)
    {
        long tick = nowMs ?? Environment.TickCount64;
        long retentionMs = (long)HiddenRetention.TotalMilliseconds;
        foreach (string key in _tooltips
                     .Where(pair => !pair.Value.Show && tick - pair.Value.LastTickMs > retentionMs)
                     .Select(pair => pair.Key)
                     .ToArray())
        {
            _tooltips.Remove(key);
        }
    }

    public IEnumerable<MirLegacyTooltip> EnumerateVisible()
    {
        foreach (MirLegacyTooltip tooltip in _tooltips.Values)
        {
            if (tooltip.Show)
                yield return tooltip;
        }
    }
}

public sealed class MirLegacyTooltipSystem
{
    private readonly MirLegacyTooltipManager[] _managers =
    [
        new MirLegacyTooltipManager(),
        new MirLegacyTooltipManager(),
        new MirLegacyTooltipManager()
    ];

    public IReadOnlyList<MirLegacyTooltipManager> Managers => _managers;

    public MirLegacyTooltipManager GetManager(int managerId)
    {
        if (managerId is < 1 or > 3)
            throw new ArgumentOutOfRangeException(nameof(managerId), "Legacy tooltip manager id must be 1, 2 or 3.");

        return _managers[managerId - 1];
    }

    public int ShowHint(
        int x,
        int y,
        string text,
        int color,
        bool drawUp = false,
        bool drawLeft = false,
        bool showItem = false,
        bool itemWearing = false,
        byte managerId = 1,
        MirLegacyTooltipShowOptions? options = null,
        long? nowMs = null)
    {
        if (managerId is >= 1 and <= 3)
        {
            return _managers[managerId - 1].ShowHint(
                x,
                y,
                text,
                color,
                drawUp,
                drawLeft,
                showItem,
                itemWearing,
                options,
                nowMs);
        }

        int result = 0;
        for (int i = 0; i < _managers.Length; i++)
        {
            result += _managers[i].ShowHint(
                x,
                y,
                text,
                color,
                drawUp,
                drawLeft,
                showItem,
                itemWearing,
                options,
                nowMs);
        }

        return result;
    }

    public int ShowOldHint(
        int x,
        int y,
        string text,
        int color,
        bool drawUp = false,
        bool drawLeft = false,
        bool boldFirstLine = false,
        bool lines = false,
        bool takeOn = false,
        byte managerId = 1,
        MirLegacyTooltipShowOptions? options = null,
        long? nowMs = null)
    {
        if (managerId is >= 1 and <= 3)
        {
            return _managers[managerId - 1].ShowOldHint(
                x,
                y,
                text,
                color,
                drawUp,
                drawLeft,
                boldFirstLine,
                lines,
                takeOn,
                options,
                nowMs);
        }

        int result = 0;
        for (int i = 0; i < _managers.Length; i++)
        {
            result += _managers[i].ShowOldHint(
                x,
                y,
                text,
                color,
                drawUp,
                drawLeft,
                boldFirstLine,
                lines,
                takeOn,
                options,
                nowMs);
        }

        return result;
    }

    public void ClearHint()
    {
        for (int i = 0; i < _managers.Length; i++)
            _managers[i].ClearHint();
    }

    public void PurgeExpired(long? nowMs = null)
    {
        for (int i = 0; i < _managers.Length; i++)
            _managers[i].PurgeExpired(nowMs);
    }

    public IEnumerable<MirLegacyTooltip> EnumerateVisible()
    {
        for (int i = 0; i < _managers.Length; i++)
        {
            foreach (MirLegacyTooltip tooltip in _managers[i].EnumerateVisible())
                yield return tooltip;
        }
    }
}

public static class MirLegacyTooltipTextRules
{
    public const int OutlineColor = LegacyTextRenderingRules.ClBlack;

    public static LegacyTextDrawMode ResolveDrawMode(int showType, MirLegacyTooltipSegment segment)
    {
        ArgumentNullException.ThrowIfNull(segment);

        return showType == 1
            ? LegacyTextDrawMode.Plain
            : LegacyTextDrawMode.BoldOutline;
    }

    public static bool ShouldUseBoldFont(MirLegacyTooltipSegment segment)
    {
        ArgumentNullException.ThrowIfNull(segment);
        return segment.Style == MirLegacyTooltipStyle.Bold;
    }

    public static float ResolveFontSizeDip(int legacyFontSize)
    {
        int size = legacyFontSize > 0
            ? legacyFontSize
            : LegacyTextRenderingRules.DefaultFontSize;
        return size * (LegacyTextRenderingRules.DefaultFontSizeDip / (float)LegacyTextRenderingRules.DefaultFontSize);
    }
}

public static class MirLegacyTooltipVisualRules
{
    public static bool TryGetSurfaceDraw(
        MirLegacyTooltipBackground background,
        int screenWidth,
        int screenHeight,
        out MirLegacyTooltipSurfaceDraw draw)
    {
        draw = background switch
        {
            MirLegacyTooltipBackground.Blue => new MirLegacyTooltipSurfaceDraw(
                MirLegacyTooltipColors.BlueSurfacePaletteIndex,
                MirLegacyTooltipColors.ColorAlphaValue,
                Math.Max(1, screenWidth - MirLegacyTooltipColors.BlueSurfaceWidthScreenInset),
                Math.Max(1, screenHeight - MirLegacyTooltipColors.BlueSurfaceHeightScreenInset)),
            MirLegacyTooltipBackground.Olive => new MirLegacyTooltipSurfaceDraw(
                MirLegacyTooltipColors.OliveSurfacePaletteIndex,
                MirLegacyTooltipColors.ColorAlphaValue,
                MirLegacyTooltipColors.OliveSurfaceWidth,
                MirLegacyTooltipColors.OliveSurfaceHeight),
            MirLegacyTooltipBackground.Yellow => new MirLegacyTooltipSurfaceDraw(
                MirLegacyTooltipColors.YellowSurfacePaletteIndex,
                byte.MaxValue,
                MirLegacyTooltipColors.YellowSurfaceWidth,
                MirLegacyTooltipColors.YellowSurfaceHeight),
            _ => default
        };

        return background is MirLegacyTooltipBackground.Blue or
            MirLegacyTooltipBackground.Olive or
            MirLegacyTooltipBackground.Yellow;
    }

    public static MirLegacyTooltipTripleFrameKind ResolveTripleFrameKind(
        MirLegacyTooltipSource source,
        bool quad,
        bool hintLines,
        int showType)
    {
        if (showType == 1)
            return MirLegacyTooltipTripleFrameKind.None;
        if (source == MirLegacyTooltipSource.OldHintManager && hintLines)
            return MirLegacyTooltipTripleFrameKind.OldHintManagerLines;
        return quad
            ? MirLegacyTooltipTripleFrameKind.DxHintQuad
            : MirLegacyTooltipTripleFrameKind.None;
    }

    public static IReadOnlyList<MirLegacyTooltipFramePass> GetTripleFramePasses(
        MirLegacyTooltipTripleFrameKind kind,
        int x,
        int y,
        int width,
        int height)
    {
        if (width <= 0 || height <= 0)
            return Array.Empty<MirLegacyTooltipFramePass>();

        return kind switch
        {
            MirLegacyTooltipTripleFrameKind.DxHintQuad =>
            [
                new(new MirLegacyRect(x, y, x + width, y + height), MirLegacyTooltipColors.FramePaletteIndex1),
                new(new MirLegacyRect(x - 1, y - 1, x + width + 1, y + height + 1), MirLegacyTooltipColors.FramePaletteIndex2),
                new(new MirLegacyRect(x - 2, y - 2, x + width + 2, y + height + 2), MirLegacyTooltipColors.FramePaletteIndex3)
            ],
            MirLegacyTooltipTripleFrameKind.OldHintManagerLines =>
            [
                new(new MirLegacyRect(x - 1, y, x + width, y + height), MirLegacyTooltipColors.FramePaletteIndex1),
                new(new MirLegacyRect(x - 2, y - 1, x + width + 1, y + height + 1), MirLegacyTooltipColors.FramePaletteIndex2),
                new(new MirLegacyRect(x - 3, y - 2, x + width + 2, y + height + 2), MirLegacyTooltipColors.FramePaletteIndex3)
            ],
            _ => Array.Empty<MirLegacyTooltipFramePass>()
        };
    }

    public static MirLegacyRect GetYellowFrameRect(
        MirLegacyTooltipSource source,
        int x,
        int y,
        int width,
        int height)
    {
        return source == MirLegacyTooltipSource.OldHintManager
            ? new MirLegacyRect(x - 1, y, x + width, y + height)
            : new MirLegacyRect(x - 1, y, x - 1 + width, y + height);
    }
}

public static class MirLegacyTooltipColors
{
    public const int NormalBackgroundImageIndex = 394;
    public const byte BlueSurfacePaletteIndex = 162;
    public const byte YellowSurfacePaletteIndex = 161;
    public const byte OliveSurfacePaletteIndex = 2;
    public const int ColorAlphaPaletteIndex = BlueSurfacePaletteIndex;
    public const int ColorAlphaValue = 100;
    public const int BlueSurfaceWidthScreenInset = 100;
    public const int BlueSurfaceHeightScreenInset = 5;
    public const int YellowSurfaceWidth = 550;
    public const int YellowSurfaceHeight = 550;
    public const int OliveSurfaceWidth = 550;
    public const int OliveSurfaceHeight = 550;
    public const byte FramePaletteIndex1 = 85;
    public const byte FramePaletteIndex2 = 87;
    public const byte FramePaletteIndex3 = 84;
    public const int YellowFrameColor = Black;

    public const int Black = 0x000000;
    public const int Maroon = 0x000080;
    public const int Green = 0x008000;
    public const int Olive = 0x008080;
    public const int Navy = 0x800000;
    public const int Purple = 0x800080;
    public const int Teal = 0x808000;
    public const int Gray = 0x808080;
    public const int Silver = 0xC0C0C0;
    public const int Red = 0x0000FF;
    public const int Lime = 0x00FF00;
    public const int Yellow = 0x00FFFF;
    public const int Blue = 0xFF0000;
    public const int Fuchsia = 0xFF00FF;
    public const int Aqua = 0xFFFF00;
    public const int White = 0xFFFFFF;
    public const int DkGray = 0x808080;
    public const int LtGray = 0xC0C0C0;

    private static readonly Dictionary<string, int> NamedColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["clBlack"] = Black,
        ["clMaroon"] = Maroon,
        ["clGreen"] = Green,
        ["clOlive"] = Olive,
        ["clNavy"] = Navy,
        ["clPurple"] = Purple,
        ["clTeal"] = Teal,
        ["clGray"] = Gray,
        ["clDkGray"] = DkGray,
        ["clSilver"] = Silver,
        ["clLtGray"] = LtGray,
        ["clRed"] = Red,
        ["clLime"] = Lime,
        ["clYellow"] = Yellow,
        ["clBlue"] = Blue,
        ["clFuchsia"] = Fuchsia,
        ["clAqua"] = Aqua,
        ["clWhite"] = White,
        ["clMoneyGreen"] = 0xC0DCC0,
        ["clSkyBlue"] = 0xF0CAA6,
        ["clCream"] = 0xF0FBFF,
        ["clMedGray"] = 0xA4A0A0
    };

    public static bool TryParse(string value, out int color)
    {
        color = 0;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        string text = value.Trim();
        if (NamedColors.TryGetValue(text, out color))
            return true;

        if (text.StartsWith("GetRGB(", StringComparison.OrdinalIgnoreCase) && text.EndsWith(')'))
        {
            string inner = text[7..^1];
            return int.TryParse(inner, NumberStyles.Integer, CultureInfo.InvariantCulture, out color);
        }

        if (text[0] == '$')
            return int.TryParse(text[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color);

        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return int.TryParse(text[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color);

        if (text[0] == '#')
            return int.TryParse(text[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color);

        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out color);
    }

    public static int ParseOrDefault(string value, int fallback)
    {
        return TryParse(value, out int color) ? color : fallback;
    }
}

internal static class MirLegacyTooltipParser
{
    public static MirLegacyTooltip Parse(
        string cacheKey,
        int x,
        int y,
        string rawText,
        int color,
        int showType,
        bool showItem,
        bool itemWearing,
        long lastTickMs,
        MirLegacyTooltipShowOptions options)
    {
        var lines = new List<MirLegacyTooltipLine>();
        var segments = new List<MirLegacyTooltipSegment>();
        int width = 0;
        int boldSegmentCount = 0;
        int lineCount = 0;

        foreach (string rawLine in SplitLegacyLines(rawText))
        {
            int lineColor = color;
            string lineText = options.ParseColorMarkers
                ? ExtractColorMarker(rawLine, color, out lineColor)
                : rawLine;

            bool firstLine = lineCount == 0;
            ParsedLine parsed = ParseLine(lineText, rawLine, lineCount, lineColor, firstLine, options);
            lines.Add(new MirLegacyTooltipLine(lineCount, rawLine, parsed.IsSeparator, parsed.Segments));
            segments.AddRange(parsed.Segments);
            width = Math.Max(width, parsed.Width);
            boldSegmentCount += parsed.BoldSegmentCount;
            lineCount++;
        }

        if (showItem && width != options.FixedItemWidth)
            width = options.FixedItemWidth;
        if (options.FixedWidth is { } fixedWidth && width != fixedWidth)
            width = fixedWidth;

        int height = options.LineHeight * lineCount
            + boldSegmentCount * options.BoldSegmentHeightBonus
            + options.HeightPadding;
        if (options.BoldFirstLine && lineCount > 0)
            height += options.BoldFirstLineHeightBonus;

        return new MirLegacyTooltip(
            cacheKey,
            rawText,
            showType,
            x,
            y,
            width,
            height,
            showItem,
            itemWearing,
            options.Source,
            options.HintLines,
            options.HintTakeOn,
            options.BoldFirstLine,
            lastTickMs,
            lines,
            segments);
    }

    private static ParsedLine ParseLine(
        string lineText,
        string rawLine,
        int indexY,
        int color,
        bool firstLine,
        MirLegacyTooltipShowOptions options)
    {
        var segments = new List<MirLegacyTooltipSegment>();
        if (lineText.Length == 0)
            return new ParsedLine(false, 0, 0, segments);

        if (options.ParseSeparatorLines && lineText[0] == '-')
        {
            segments.Add(new MirLegacyTooltipSegment(
                rawLine,
                0,
                0,
                indexY,
                options.DefaultFontSize,
                color,
                MirLegacyTooltipStyle.Normal,
                true));
            return new ParsedLine(true, options.TextByteWidth + options.WidthPadding, 0, segments);
        }

        int x = 0;
        int width = 0;
        int boldCount = 0;
        string remaining = lineText;
        if (!options.ParseCustomSegments)
        {
            AddTextSegment(lineText, 0, options.DefaultFontSize, color, GetDefaultStyle(firstLine, options), false);
            width = Measure(lineText, options) + options.WidthPadding;
            if (firstLine && options.Source == MirLegacyTooltipSource.OldHintManager && options.BoldFirstLine)
                width += MirLegacyAnsiText.ByteCount(lineText) * options.BoldFirstLineWidthByteBonus;
            return new ParsedLine(false, width, 0, segments);
        }

        while (remaining.Length > 0)
        {
            int open = remaining.IndexOf('<', StringComparison.Ordinal);
            int close = open >= 0 ? remaining.IndexOf('>', open + 1) : -1;
            if (open < 0 || close < 0)
            {
                AddTextSegment(remaining, 0, options.DefaultFontSize, color, GetDefaultStyle(firstLine, options), false);
                width += Measure(remaining, options) + options.WidthPadding;
                break;
            }

            if (open > 0)
            {
                string prefix = remaining[..open];
                AddTextSegment(prefix, 0, options.DefaultFontSize, color, GetDefaultStyle(firstLine, options), false);
                int prefixWidth = Measure(prefix, options);
                x += prefixWidth;
                width += prefixWidth;
            }

            string custom = remaining[(open + 1)..close];
            ParsedCustomSegment customSegment = ParseCustomSegment(custom, color, options);
            if (customSegment.Text.Length > 0)
            {
                AddTextSegment(
                    customSegment.Text,
                    customSegment.Image,
                    customSegment.Size,
                    customSegment.Color,
                    customSegment.Style,
                    false);
                if (customSegment.Style == MirLegacyTooltipStyle.Bold)
                    boldCount++;

                int segmentWidth = Measure(customSegment.Text, options);
                x += segmentWidth;
                width += segmentWidth;
            }

            remaining = remaining[(close + 1)..];
            if (remaining.Length == 0)
                width += options.WidthPadding;
        }

        if (firstLine && options.Source == MirLegacyTooltipSource.OldHintManager && options.BoldFirstLine)
            width += MirLegacyAnsiText.ByteCount(lineText) * options.BoldFirstLineWidthByteBonus;

        return new ParsedLine(false, width, boldCount, segments);

        void AddTextSegment(string text, int image, int size, int segmentColor, MirLegacyTooltipStyle style, bool showLine)
        {
            if (text.Length == 0)
                return;

            MirLegacyTooltipStyle effectiveStyle = style;
            if (firstLine && options.BoldFirstLine)
                effectiveStyle = MirLegacyTooltipStyle.Bold;

            segments.Add(new MirLegacyTooltipSegment(
                text,
                image,
                x,
                indexY,
                size,
                segmentColor,
                effectiveStyle,
                showLine));
        }
    }

    private static ParsedCustomSegment ParseCustomSegment(
        string custom,
        int defaultColor,
        MirLegacyTooltipShowOptions options)
    {
        string text = custom;
        string settings = string.Empty;
        int pipe = custom.IndexOf('|', StringComparison.Ordinal);
        if (pipe >= 0)
        {
            text = custom[..pipe];
            settings = custom[(pipe + 1)..];
        }

        int image = 0;
        int color = defaultColor;
        int size = options.DefaultFontSize;
        MirLegacyTooltipStyle style = MirLegacyTooltipStyle.Normal;

        foreach (string token in settings.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (token.Length < 3 || token[1] != '=')
                continue;

            string value = token[2..];
            switch (char.ToUpperInvariant(token[0]))
            {
                case 'I':
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedImage))
                        image = parsedImage;
                    break;
                case 'C':
                    color = MirLegacyTooltipColors.ParseOrDefault(value, color);
                    break;
                case 'S':
                    if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedSize))
                        size = parsedSize;
                    break;
                case 'B':
                    if (string.Equals(value, "BOLD", StringComparison.OrdinalIgnoreCase))
                        style = MirLegacyTooltipStyle.Bold;
                    else if (string.Equals(value, "UNDERLINE", StringComparison.OrdinalIgnoreCase))
                        style = MirLegacyTooltipStyle.Underline;
                    else
                        style = MirLegacyTooltipStyle.Normal;
                    break;
            }
        }

        return new ParsedCustomSegment(text, image, color, size, style);
    }

    private static IEnumerable<string> SplitLegacyLines(string text)
    {
        int start = 0;
        while (start < text.Length)
        {
            int slash = text.IndexOf('\\', start);
            if (slash < 0)
            {
                yield return text[start..];
                yield break;
            }

            yield return text[start..slash];
            start = slash + 1;
        }
    }

    private static string ExtractColorMarker(string line, int defaultColor, out int color)
    {
        color = defaultColor;
        string trimmed = line.TrimStart();
        if (!trimmed.StartsWith("COLOR=", StringComparison.OrdinalIgnoreCase))
            return line;

        int tokenEnd = trimmed.IndexOfAny([' ', '\t', ',']);
        string token = tokenEnd >= 0 ? trimmed[..tokenEnd] : trimmed;
        string value = token.Length > 6 ? token[6..] : string.Empty;
        color = MirLegacyTooltipColors.ParseOrDefault(value, defaultColor);
        return tokenEnd >= 0 ? trimmed[(tokenEnd + 1)..].TrimStart(' ', '\t', ',') : string.Empty;
    }

    private static MirLegacyTooltipStyle GetDefaultStyle(bool firstLine, MirLegacyTooltipShowOptions options)
    {
        return firstLine && options.BoldFirstLine ? MirLegacyTooltipStyle.Bold : MirLegacyTooltipStyle.Normal;
    }

    private static int Measure(string text, MirLegacyTooltipShowOptions options)
    {
        return MirLegacyAnsiText.ByteCount(text) * options.TextByteWidth;
    }

    private readonly record struct ParsedLine(
        bool IsSeparator,
        int Width,
        int BoldSegmentCount,
        List<MirLegacyTooltipSegment> Segments);

    private readonly record struct ParsedCustomSegment(
        string Text,
        int Image,
        int Color,
        int Size,
        MirLegacyTooltipStyle Style);
}
