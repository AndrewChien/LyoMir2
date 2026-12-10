namespace MirClient.Core.Systems;

public sealed class LegacyScreenShakeRules
{
    public const bool DefaultEnabled = true;

    private AxisState _x;
    private AxisState _y;

    public LegacyShakeOffset Tick(long nowMs)
    {
        int x = TickAxis(ref _x, nowMs);
        int y = TickAxis(ref _y, nowMs);
        return new LegacyShakeOffset(x, y);
    }

    public void SetShakeX(int count, long nowMs, bool enabled = DefaultEnabled)
    {
        if (!enabled || count <= 0 || _x.Active)
            return;

        _x = AxisState.Start(count, nowMs);
    }

    public void SetShakeY(int count, long nowMs, bool enabled = DefaultEnabled)
    {
        if (!enabled || count <= 0 || _y.Active)
            return;

        _y = AxisState.Start(count, nowMs);
    }

    public void Clear()
    {
        _x = default;
        _y = default;
    }

    public static LegacyShakeOffset ResolveSceneDrawOffset(LegacyShakeOffset sourceRectOffset) =>
        new(-sourceRectOffset.X, -sourceRectOffset.Y);

    private static int TickAxis(ref AxisState axis, long nowMs)
    {
        if (!axis.Active || axis.LoopCount <= 0)
            return 0;

        if (axis.Count < axis.Range)
        {
            if (nowMs - axis.LastTickMs > axis.IntervalMs)
            {
                axis.LastTickMs = nowMs;
                int offset = axis.Range - axis.Count;
                axis.Count++;
                return offset;
            }

            return 0;
        }

        if (axis.Range > 1)
            axis.Range--;

        axis.Count = 0;
        axis.LoopCount--;
        if (axis.LoopCount <= 0)
            axis.Active = false;

        return 0;
    }

    private struct AxisState
    {
        public bool Active;
        public int Count;
        public int LoopCount;
        public int Range;
        public long LastTickMs;
        public long IntervalMs;

        public static AxisState Start(int count, long nowMs) => new()
        {
            Active = true,
            Count = 0,
            LoopCount = count,
            Range = count,
            LastTickMs = nowMs,
            IntervalMs = 0
        };
    }
}

public readonly record struct LegacyShakeOffset(int X, int Y)
{
    public bool HasOffset => X != 0 || Y != 0;
}

public readonly record struct LegacyScreenShakeDecision(bool ShouldShake, int XCount, int YCount)
{
    public static LegacyScreenShakeDecision None { get; } = new(false, 0, 0);
}
