using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyAutoMoveStopRules
{
    public static bool ShouldStopByMouseDown(
        bool left,
        bool right,
        bool middle,
        bool clickInsideUi,
        bool inPlayScene)
    {
        return inPlayScene &&
               !clickInsideUi &&
               (left || right || middle);
    }

    public static bool ShouldStopBySelfAction(ushort action)
    {
        return action is Grobal2.SM_STRUCK or
            Grobal2.SM_DEATH or
            Grobal2.SM_NOWDEATH or
            Grobal2.SM_SKELETON;
    }
}
