namespace MirClient.Core.Systems;

public enum LegacyMapDrawPassKind
{
    GroundTiles = 0,
    MiddleTiles = 1,
    ShortObjects = 2,
    ForegroundCellLayers = 3
}

public enum LegacyMapDrawCellLayerKind
{
    DoorEffectMiddleTile = 0,
    AnimatedMapTile = 1,
    ForegroundObject = 2
}

public enum LegacyMapDrawSource
{
    Tiles = 0,
    SmTiles = 1,
    Objects = 2,
    AniTiles = 3
}

public enum LegacyMapDrawBlend
{
    Opaque = 0,
    AlphaBlend = 1,
    Additive = 2
}

public readonly record struct LegacyMapDrawScan(
    int LeftOffset,
    int RightOffset,
    int TopOffset,
    int BottomOffset,
    int BaseYOffset);

public readonly record struct LegacyMapDrawPass(
    int Order,
    LegacyMapDrawPassKind Kind,
    LegacyMapDrawSource Source,
    LegacyMapDrawBlend Blend,
    LegacyMapDrawScan Scan);

public readonly record struct LegacyMapDrawCellLayer(
    int Order,
    LegacyMapDrawCellLayerKind Kind,
    LegacyMapDrawSource Source,
    LegacyMapDrawBlend Blend,
    bool AppliesDoorFrameOffset);

public static class LegacyMapDrawPlanRules
{
    public const int LongHeightImage = 35;

    private static readonly LegacyMapDrawScan TileScan = new(
        LeftOffset: -2,
        RightOffset: 1,
        TopOffset: -1,
        BottomOffset: 1,
        BaseYOffset: -1);

    private static readonly LegacyMapDrawScan ObjectScan = new(
        LeftOffset: -2,
        RightOffset: 2,
        TopOffset: 0,
        BottomOffset: LongHeightImage,
        BaseYOffset: -1);

    private static readonly LegacyMapDrawPass[] Plan =
    [
        new(0, LegacyMapDrawPassKind.GroundTiles, LegacyMapDrawSource.Tiles, LegacyMapDrawBlend.Opaque, TileScan),
        new(1, LegacyMapDrawPassKind.MiddleTiles, LegacyMapDrawSource.SmTiles, LegacyMapDrawBlend.AlphaBlend, TileScan),
        new(2, LegacyMapDrawPassKind.ShortObjects, LegacyMapDrawSource.Objects, LegacyMapDrawBlend.AlphaBlend, ObjectScan),
        new(3, LegacyMapDrawPassKind.ForegroundCellLayers, LegacyMapDrawSource.Objects, LegacyMapDrawBlend.AlphaBlend, ObjectScan)
    ];

    private static readonly LegacyMapDrawCellLayer[] ForegroundCellLayers =
    [
        new(0, LegacyMapDrawCellLayerKind.DoorEffectMiddleTile, LegacyMapDrawSource.SmTiles, LegacyMapDrawBlend.AlphaBlend, AppliesDoorFrameOffset: false),
        new(1, LegacyMapDrawCellLayerKind.AnimatedMapTile, LegacyMapDrawSource.AniTiles, LegacyMapDrawBlend.AlphaBlend, AppliesDoorFrameOffset: false),
        new(2, LegacyMapDrawCellLayerKind.ForegroundObject, LegacyMapDrawSource.Objects, LegacyMapDrawBlend.AlphaBlend, AppliesDoorFrameOffset: true)
    ];

    public static IReadOnlyList<LegacyMapDrawPass> BuildDrawPlan() => Plan;

    public static IReadOnlyList<LegacyMapDrawCellLayer> BuildForegroundCellLayerPlan() => ForegroundCellLayers;
}
