using MirClient.Core.World;

namespace MirClient.Core.Systems;

public readonly record struct LegacyMiningStartDecision(
    bool ShouldStart,
    byte Direction,
    int FrontX,
    int FrontY);

public readonly record struct LegacyMiningSendDecision(
    bool ShouldSendNow,
    bool ShouldStartAutoDig);

public static class LegacyMiningActionRules
{
    public const byte PickAxeShape = 19;

    public static bool IsPickAxeEquipped(bool hasWeapon, int makeIndex, byte shape) =>
        hasWeapon && makeIndex != 0 && shape == PickAxeShape;

    public static LegacyMiningStartDecision ResolveStart(
        bool hasMapCell,
        int selfX,
        int selfY,
        byte selfDir,
        int targetX,
        int targetY,
        bool hasPickAxe,
        bool shiftHeld,
        Func<int, int, bool> isWalkable,
        bool mounted = false)
    {
        ArgumentNullException.ThrowIfNull(isWalkable);

        if (!hasMapCell || !hasPickAxe || mounted)
            return default;

        byte dir = targetX != selfX || targetY != selfY
            ? MirDirection.GetFlyDirection(selfX, selfY, targetX, targetY)
            : (byte)(selfDir & 7);

        (int frontX, int frontY) = MirDirection.StepByDir(selfX, selfY, dir, steps: 1);
        bool frontWalkable = isWalkable(frontX, frontY);
        bool shouldStart = !frontWalkable || shiftHeld;

        return new LegacyMiningStartDecision(shouldStart, dir, frontX, frontY);
    }

    public static LegacyMiningSendDecision ResolveSend(
        bool requested,
        bool actionInputLocked,
        bool actionGateAllowsSend,
        bool commandThrottleAllowsSend)
    {
        if (!requested)
            return default;

        bool sendNow = !actionInputLocked && actionGateAllowsSend && commandThrottleAllowsSend;
        return new LegacyMiningSendDecision(sendNow, ShouldStartAutoDig: true);
    }
}
