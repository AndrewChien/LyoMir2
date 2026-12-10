using GameSvr.Simulation;

namespace GameSvr;

public partial class UserEngine
{
    private readonly MapSimulationThrottlePolicy _mapSimulationThrottlePolicy =
        new(MapSimulationThrottleOptions.FromEnvironment());

    internal MapSimulationThrottleOptions MapSimulationThrottleOptions =>
        _mapSimulationThrottlePolicy.Options;

    internal MapSimulationThrottleMetrics MapSimulationThrottleMetrics =>
        _mapSimulationThrottlePolicy.GetMetrics();

    private bool ShouldRunMonsterForMapActivity(AnimalObject monster, int currentTick)
    {
        Envirnoment map = monster?.m_PEnvir;
        if (map == null)
        {
            return true;
        }

        bool shouldRun = _mapSimulationThrottlePolicy.ShouldRun(
            map.HumCount,
            map.MonCount,
            IsCriticalMapSimulationMonster(monster),
            currentTick,
            ref monster.m_dwMapThrottleTick,
            out MapSimulationThrottleDecision decision);
        if (decision.IsThrottled)
        {
            GameServerMetrics.MapSimulationThrottleObserved(decision.Activity, shouldRun);
        }
        else if (decision.CriticalBypass)
        {
            GameServerMetrics.MapSimulationCriticalBypassed(decision.Activity);
        }
        return shouldRun;
    }

    private int GetMinimumMonsterAiCadenceForMap(AnimalObject monster)
    {
        Envirnoment map = monster?.m_PEnvir;
        if (map == null)
        {
            return 0;
        }

        MapSimulationThrottleDecision decision = _mapSimulationThrottlePolicy.Decide(
            map.HumCount,
            map.MonCount,
            IsCriticalMapSimulationMonster(monster));
        if (decision.CriticalBypass)
        {
            GameServerMetrics.MapSimulationCriticalBypassed(decision.Activity);
        }
        return decision.MinimumCadenceMilliseconds;
    }

    private static bool IsCriticalMapSimulationMonster(AnimalObject monster)
    {
        return monster == null
               || monster.m_boGhost
               || monster.m_boDeath
               || monster.m_TargetCret != null
               || monster.m_boRunAwayMode
               || (monster.m_MsgList?.Count ?? 0) > 0;
    }
}
