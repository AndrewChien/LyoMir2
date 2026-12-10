namespace MirClient.Core.Systems;

public static class LegacyMouseActionStateRules
{
    public static bool ShouldClearActionStateByMouseDown(
        bool left,
        bool right,
        bool clickInsideUi,
        bool inPlayScene)
    {
        return inPlayScene &&
               !clickInsideUi &&
               (left || right);
    }

    public static bool ShouldKeepAutoDigOrSit(bool active, bool inPlayScene, bool hasSelf, bool chatInputActive)
    {
        return active && inPlayScene && hasSelf && !chatInputActive;
    }

    public static bool ShouldSendAutoDigOrSit(long lastSendMs, long nowMs, int actionCooldownMs)
    {
        if (actionCooldownMs < 0)
            actionCooldownMs = 0;

        return lastSendMs == 0 || nowMs - lastSendMs >= actionCooldownMs;
    }

    public static bool CanSendAutoDigOrSitAction(
        bool cooldownReady,
        bool serverAcceptNextAction,
        bool actionUnlocked)
    {
        return cooldownReady && serverAcceptNextAction && actionUnlocked;
    }

    public static bool IsRunWarmupReady(long warmupSentMs, long nowMs, long warmupWindowMs)
    {
        if (warmupSentMs <= 0 || warmupWindowMs < 0)
            return false;

        return nowMs - warmupSentMs <= warmupWindowMs;
    }

    public static bool ShouldResetRunWarmupAfterMoveFail(
        bool holdMoveActive,
        bool holdMoveWantsRun,
        bool hadAutoMove,
        bool rolledBack)
    {
        return holdMoveActive && holdMoveWantsRun && hadAutoMove && rolledBack;
    }
}
