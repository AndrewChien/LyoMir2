using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public enum LegacyMapEventArchiveKind
{
    Event = 0,
    Effect = 1,
    Magic = 2,
    Magic7 = 3,
    Mon6 = 4,
    Mon7 = 5,
    StateEffect = 6
}

public readonly record struct LegacyMapEventFrame(
    LegacyMapEventArchiveKind Archive,
    int ImageIndex,
    bool Blend,
    int Light);

public static class LegacyMapEventRules
{
    public const int FrameIntervalMs = 20;
    public const int KeepAliveTileDistance = 21;

    public static bool TryResolveFrame(
        MapEventMarker ev,
        bool hasEventArchive,
        bool hasMagic7Archive,
        out LegacyMapEventFrame frame)
    {
        frame = default;
        long curFrame = Math.Max(0, ev.CurrentFrame);

        switch (ev.EventType)
        {
            case Grobal2.ET_PILESTONES:
            {
                int param = Math.Clamp(ev.EventParam <= 0 ? 1 : ev.EventParam, 1, 5);
                frame = new LegacyMapEventFrame(
                    hasEventArchive ? LegacyMapEventArchiveKind.Event : LegacyMapEventArchiveKind.Effect,
                    hasEventArchive ? 10 + (param - 1) : 64 + (param - 1),
                    Blend: false,
                    Light: 0);
                return true;
            }
            case Grobal2.ET_HOLYCURTAIN:
                frame = new LegacyMapEventFrame(
                    hasEventArchive ? LegacyMapEventArchiveKind.Event : LegacyMapEventArchiveKind.Magic,
                    (hasEventArchive ? 20 : 1390) + (int)(curFrame % 10),
                    Blend: true,
                    Light: 1);
                return true;
            case Grobal2.ET_FIRE:
                if (ev.EventLevel is >= 1 and <= 3 && hasMagic7Archive)
                {
                    frame = new LegacyMapEventFrame(
                        LegacyMapEventArchiveKind.Magic7,
                        80 + (ev.EventLevel * 10) + (int)((curFrame / 2) % 8),
                        Blend: true,
                        Light: 1);
                    return true;
                }

                frame = new LegacyMapEventFrame(
                    LegacyMapEventArchiveKind.Magic,
                    1630 + (int)((curFrame / 2) % 6),
                    Blend: true,
                    Light: 1);
                return true;
            case Grobal2.ET_SCULPEICE:
                frame = new LegacyMapEventFrame(
                    hasEventArchive ? LegacyMapEventArchiveKind.Event : LegacyMapEventArchiveKind.Mon7,
                    hasEventArchive ? 59 : 1349,
                    Blend: false,
                    Light: 0);
                return true;
            case Grobal2.ET_NIMBUS_1:
            case Grobal2.ET_NIMBUS_2:
            case Grobal2.ET_NIMBUS_3:
                frame = new LegacyMapEventFrame(
                    LegacyMapEventArchiveKind.StateEffect,
                    (int)(curFrame % 19),
                    Blend: true,
                    Light: 1);
                return true;
            case Grobal2.ET_DIGOUTZOMBI:
            case Grobal2.ET_MINE:
            {
                int dir = ev.Dir;
                if (dir < 0 || dir > 7)
                    dir = Math.Clamp(ev.EventParam, 0, 7);

                frame = new LegacyMapEventFrame(
                    hasEventArchive ? LegacyMapEventArchiveKind.Event : LegacyMapEventArchiveKind.Mon6,
                    hasEventArchive ? dir : 420 + dir,
                    Blend: false,
                    Light: 0);
                return true;
            }
        }

        return false;
    }

    public static bool TryAdvanceFrame(MapEventMarker ev, long nowMs, out MapEventMarker advanced)
    {
        advanced = ev;
        long frameTimestampMs = ev.FrameTimestampMs > 0 ? ev.FrameTimestampMs : ev.StartTimestampMs;
        if (nowMs - frameTimestampMs <= FrameIntervalMs)
            return false;

        advanced = ev with
        {
            FrameTimestampMs = nowMs,
            CurrentFrame = ev.CurrentFrame + 1
        };
        return true;
    }

    public static bool ShouldKeepNearSelf(MapEventMarker ev, int selfX, int selfY) =>
        Math.Abs(ev.X - selfX) <= KeepAliveTileDistance &&
        Math.Abs(ev.Y - selfY) <= KeepAliveTileDistance;

    public static LegacyMapOcclusionLayer GetOcclusionLayer(MapEventMarker ev) =>
        LegacyMapOcclusionLayer.MapEvent;
}
