namespace MirClient.Core.LegacyUi;

public readonly record struct MirLegacyDirectPaintEntry(
    MirLegacyUiControl Control,
    MirLegacyUiControl? Parent,
    int ChildIndex,
    int Depth,
    int SurfaceLeft,
    int SurfaceTop,
    int Width,
    int Height,
    int ImageIndex,
    bool Background)
{
    public bool HasImage => ImageIndex > 0;
}
