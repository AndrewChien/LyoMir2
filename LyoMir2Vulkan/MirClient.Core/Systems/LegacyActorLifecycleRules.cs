namespace MirClient.Core.Systems;

public static class LegacyActorLifecycleRules
{
    public const long FreeActorRetainMs = 60 * 1000;
    public const long CorpseRetainMs = FreeActorRetainMs;
    public const long StaleActorMessageTimeoutMs = 2 * 1000;
    public const int StaleActorDistance = 16;

    public static bool ShouldReleaseFreeActor(long nowMs, long deleteTimeMs) =>
        nowMs - deleteTimeMs > FreeActorRetainMs;

    public static long GetCorpseExpireMs(long nowMs) => nowMs + CorpseRetainMs;

    public static bool ShouldReleaseCorpseMarker(long nowMs, long corpseExpireMs) =>
        nowMs > corpseExpireMs;

    public static bool ShouldClearCorpseMarkerForAcceptedActorAction(bool actorActionAccepted) =>
        actorActionAccepted;

    public static bool ShouldRemoveStaleFarActor(long nowMs, long lastMessageMs, int actorX, int actorY, int selfX, int selfY) =>
        lastMessageMs > 0 &&
        nowMs - lastMessageMs > StaleActorMessageTimeoutMs &&
        (Math.Abs(actorX - selfX) > StaleActorDistance || Math.Abs(actorY - selfY) > StaleActorDistance);
}
