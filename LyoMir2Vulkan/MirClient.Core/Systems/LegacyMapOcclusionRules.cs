using MirClient.Core.Effects;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public enum LegacyMapOcclusionLayer
{
    ForegroundObject = 0,
    MapEvent = 1,
    DropItem = 2,
    GroundMagic = 3,
    Actor = 4,
    ActorFrontMagic = 5,
    FlyingMagic = 6
}

public static class LegacyMapOcclusionRules
{
    public const int RowSortScale = 1024;

    public static int GetLayerPriority(LegacyMapOcclusionLayer layer) =>
        layer switch
        {
            LegacyMapOcclusionLayer.ForegroundObject => 0,
            LegacyMapOcclusionLayer.MapEvent => 100,
            LegacyMapOcclusionLayer.DropItem => 200,
            LegacyMapOcclusionLayer.GroundMagic => 250,
            LegacyMapOcclusionLayer.Actor => 300,
            LegacyMapOcclusionLayer.ActorFrontMagic => 400,
            LegacyMapOcclusionLayer.FlyingMagic => 450,
            _ => 600
        };

    public static int GetActorLayerPriority(int actorRowPriority) =>
        GetLayerPriority(LegacyMapOcclusionLayer.Actor) + actorRowPriority;

    public static bool TryGetMapMagicOcclusionLayer(LegacyMapMagicDrawLayer drawLayer, out LegacyMapOcclusionLayer layer)
    {
        switch (drawLayer)
        {
            case LegacyMapMagicDrawLayer.Ground:
                layer = LegacyMapOcclusionLayer.GroundMagic;
                return true;
            case LegacyMapMagicDrawLayer.ActorFront:
                layer = LegacyMapOcclusionLayer.ActorFrontMagic;
                return true;
            default:
                layer = default;
                return false;
        }
    }

    public static int GetMapRowSortKey(int mapY) => mapY * RowSortScale;

    public static int GetActorRowSortKey(int mapY, int downDrawLevel, int pixelOffsetY, int unitY)
    {
        float row = mapY - downDrawLevel;
        if (unitY > 0)
            row += pixelOffsetY / (float)unitY;

        return (int)MathF.Round(row * RowSortScale);
    }

    public static int GetActorDownDrawLevel(ActorMarker actor)
    {
        byte race = FeatureCodec.Race(actor.Feature);
        if (race == 0 || race == Grobal2.RCC_MERCHANT)
            return 0;

        ushort action = actor.Action;
        bool legacyDead = actor.IsDead || action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON;

        // TCastleDoor (HerbActor.pas): default=1, open/death=2.
        if (race == 99)
        {
            int dir = actor.Dir & 7;
            bool open = dir >= 3;
            return (open || legacyDead) ? 2 : 1;
        }

        // TSkeletonOma (AxeMon.pas): certain appearances shift down on death.
        if (legacyDead && race is >= 117 and <= 120)
        {
            ushort appearance = FeatureCodec.Appearance(actor.Feature);
            if ((appearance >= 30 && appearance <= 34) || appearance == 151)
                return 1;
        }

        return 0;
    }

    public static int GetActorRowPriority(ActorMarker actor)
    {
        byte race = FeatureCodec.Race(actor.Feature);
        if (race == 98)
            return 0;

        ushort action = actor.Action;
        if (actor.IsDead || action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON)
            return 1;

        return 2;
    }

    public static bool ShouldDrawBeforeActor(int drawRow, int drawPriority, int actorRow, int actorPriority) =>
        drawRow < actorRow || (drawRow == actorRow && drawPriority < actorPriority);

    public static int CompareDrawOrder(
        int row,
        int priority,
        int sortX,
        long sequence,
        int otherRow,
        int otherPriority,
        int otherSortX,
        long otherSequence)
    {
        int cmp = row.CompareTo(otherRow);
        if (cmp != 0)
            return cmp;

        cmp = priority.CompareTo(otherPriority);
        if (cmp != 0)
            return cmp;

        cmp = sortX.CompareTo(otherSortX);
        if (cmp != 0)
            return cmp;

        return sequence.CompareTo(otherSequence);
    }
}
