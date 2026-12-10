using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyZombieDigOutRules
{
    public const int Race = 41;
    public const int DigOutEventFrame = 6;

    public static bool UsesDigUpDeathFrames(int race, ushort action) =>
        race == Race && action == Grobal2.SM_DIGUP;

    public static bool ShouldCreateDigOutEvent(int race, ushort action, int currentEvent, int frame) =>
        UsesDigUpDeathFrames(race, action) &&
        currentEvent > 0 &&
        frame >= DigOutEventFrame;
}
