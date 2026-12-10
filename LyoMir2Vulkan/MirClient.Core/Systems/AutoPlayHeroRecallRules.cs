using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class AutoPlayHeroRecallRules
{
    public const long UnRecallCooldownMs = 3000;
    public const long RecallCooldownMs = 62000;
    public const long InitialRecallTickOffsetMs = 58000;
    public const long ClientCallHeroSendCooldownMs = 500;
    public const int RecallNearbyHumanLimit = 3;
    public const int LowHpPercentThreshold = 20;

    public static long GetInitialLastTickForRouteStart(long nowMs, bool hasHero)
    {
        return hasHero ? 0 : nowMs - InitialRecallTickOffsetMs;
    }

    public static AutoPlayHeroRecallDecision Evaluate(
        bool openAutoPlay,
        bool timerAutoPlayEnabled,
        bool heroEnabled,
        bool hasHero,
        int heroHp,
        int heroMaxHp,
        int nearbyHumanCount,
        long lastDecisionMs,
        long nowMs)
    {
        if (!openAutoPlay || !timerAutoPlayEnabled || !heroEnabled)
            return AutoPlayHeroRecallDecision.None(lastDecisionMs);

        if (hasHero)
        {
            if (nowMs - lastDecisionMs <= UnRecallCooldownMs)
                return AutoPlayHeroRecallDecision.None(lastDecisionMs);

            if (ShouldUnRecallHero(heroHp, heroMaxHp))
                return AutoPlayHeroRecallDecision.Send(AutoPlayHeroRecallAction.UnRecall, nowMs);

            return AutoPlayHeroRecallDecision.None(lastDecisionMs);
        }

        if (nowMs - lastDecisionMs <= RecallCooldownMs)
            return AutoPlayHeroRecallDecision.None(lastDecisionMs);

        if (nearbyHumanCount <= RecallNearbyHumanLimit)
            return AutoPlayHeroRecallDecision.Send(AutoPlayHeroRecallAction.Recall, nowMs);

        return AutoPlayHeroRecallDecision.None(lastDecisionMs);
    }

    public static bool ShouldUnRecallHero(int hp, int maxHp)
    {
        if (hp <= 0 || maxHp <= 0)
            return false;

        int percent = (int)Math.Round(hp * 100.0 / maxHp, MidpointRounding.AwayFromZero);
        return percent < LowHpPercentThreshold;
    }

    public static int CountLegacyNearbyHumans(
        IEnumerable<AutoPlayHeroNearbyActor> actors,
        int selfX,
        int selfY)
    {
        int count = 0;
        foreach (AutoPlayHeroNearbyActor actor in actors)
        {
            if (Math.Abs(actor.X - selfX) >= 8 && Math.Abs(actor.Y - selfY) >= 8)
                continue;

            if (actor.Dead)
                continue;

            if (actor.Race == 0 || actor.IsHero)
                count++;
        }

        return count;
    }
}

public enum AutoPlayHeroRecallAction
{
    None,
    Recall,
    UnRecall
}

public readonly record struct AutoPlayHeroRecallDecision(
    AutoPlayHeroRecallAction Action,
    long LastDecisionMs,
    bool ShouldSend)
{
    public static AutoPlayHeroRecallDecision None(long lastDecisionMs) =>
        new(AutoPlayHeroRecallAction.None, lastDecisionMs, ShouldSend: false);

    public static AutoPlayHeroRecallDecision Send(AutoPlayHeroRecallAction action, long nowMs) =>
        new(action, nowMs, ShouldSend: true);
}

public readonly record struct AutoPlayHeroNearbyActor(
    int X,
    int Y,
    byte Race,
    bool IsHero,
    bool Dead);
