namespace GameSvr
{
    public sealed class MiniMapRangeInfo
    {
        public string MapName { get; init; } = string.Empty;
        public int PointType { get; init; }
        public IReadOnlyList<PointInfo> Points { get; init; } = Array.Empty<PointInfo>();
        public int CenterX { get; init; }
        public int CenterY { get; init; }
        public int Radius { get; init; }
        public int FillMode { get; init; }
        public int FillColor { get; init; }
        public int BoundaryType { get; init; }
        public DateTime ExpiresAtUtc { get; init; } = DateTime.MaxValue;

        public bool IsExpired(DateTime utcNow)
        {
            return ExpiresAtUtc != DateTime.MaxValue && utcNow >= ExpiresAtUtc;
        }
    }
}
