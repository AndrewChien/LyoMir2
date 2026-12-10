using GameSvr.Scripting;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

public partial class UserEngine
{
    private readonly MonsterEcsRolloutOptions _monsterEcsRollout = MonsterEcsRolloutOptions.FromEnvironment();
    private MonsterEcsShadowHost _monsterEcsShadowHost;

    public MonsterEcsRolloutMode MonsterEcsMode => _monsterEcsRollout.Mode;
    public MonsterEcsRolloutMode EffectiveMonsterEcsMode =>
        _monsterEcsRollout.Mode == MonsterEcsRolloutMode.Authority && _monsterEcsShadowHost?.IsAuthorityActive == false
            ? MonsterEcsRolloutMode.Shadow
            : _monsterEcsRollout.Mode;
    public MonsterEcsShadowMetrics MonsterEcsShadowMetrics => _monsterEcsShadowHost?.Metrics ?? default;
    public long MonsterEcsHydratedMonsters => _monsterEcsShadowHost?.HydratedMonsters ?? 0;
    public long MonsterEcsAuthorityFallbacks => _monsterEcsShadowHost?.AuthorityFallbacks ?? 0;
    public string MonsterEcsAuthorityFallbackReason => _monsterEcsShadowHost?.AuthorityFallbackReason ?? string.Empty;
    public MonsterCooldownSchedulerMode EffectiveMonsterCooldownSchedulerMode =>
        _monsterEcsShadowHost?.EffectiveCooldownSchedulerMode ?? MonsterCooldownSchedulerMode.Disabled;
    public MonsterCooldownSchedulerMetrics MonsterCooldownSchedulerMetrics =>
        _monsterEcsShadowHost?.CooldownSchedulerMetrics ?? default;
    public string MonsterCooldownSchedulerFallbackReason =>
        _monsterEcsShadowHost?.CooldownSchedulerFallbackReason ?? string.Empty;
    public ScriptEcsCommandMetrics ScriptEcsCommandMetrics =>
        _monsterEcsShadowHost?.ScriptEcsCommandMetrics ?? default;

    private void BeginMonsterEcsAuthority()
    {
        if (_monsterEcsRollout.Mode != MonsterEcsRolloutMode.Authority || MonsterList.Count == 0) return;
        if (_monsterEcsShadowHost == null)
        {
            _monsterEcsShadowHost = new MonsterEcsShadowHost(
                MonsterList,
                _monsterEcsRollout,
                ScriptEcsCommandOptions.FromConfig(M2Share.g_Config));
            MonsterScriptCommandBridge.Install(_monsterEcsShadowHost);
            TBaseObjectEcsFacadeBridge.InstallMonster(_monsterEcsShadowHost);
        }
        _monsterEcsShadowHost.BeginAuthorityTick(m_MonGenList, WorldTickSnapshotContext.Current.TickCount);
    }

    private void CompleteMonsterEcsAuthority()
    {
        if (_monsterEcsRollout.Mode != MonsterEcsRolloutMode.Authority || _monsterEcsShadowHost == null) return;
        GameServerMetrics.RecordMonsterEcsShadow(
            _monsterEcsShadowHost.CompleteAuthorityTick(m_MonGenList, WorldTickSnapshotContext.Current.TickCount));
    }

    private void ProcessMonsterEcsShadow()
    {
        if (_monsterEcsRollout.Mode != MonsterEcsRolloutMode.Shadow || MonsterList.Count == 0) return;
        _monsterEcsShadowHost ??= new MonsterEcsShadowHost(MonsterList, _monsterEcsRollout);
        int currentTick = WorldTickSnapshotContext.Current.TickCount;
        _monsterEcsShadowHost.BeginTick();
        for (var spawnIndex = 0; spawnIndex < m_MonGenList.Count; spawnIndex++)
        {
            MonGenInfo spawn = m_MonGenList[spawnIndex];
            if (spawn?.CertList == null) continue;
            for (var monsterIndex = 0; monsterIndex < spawn.CertList.Count; monsterIndex++)
            {
                if (spawn.CertList[monsterIndex] is AnimalObject monster)
                    _monsterEcsShadowHost.Observe(monster, spawn, spawnIndex + 1, currentTick);
            }
        }
        GameServerMetrics.RecordMonsterEcsShadow(_monsterEcsShadowHost.CompleteTick());
    }

    private void DisposeMonsterEcsShadow()
    {
        _monsterEcsShadowHost?.Dispose();
        _monsterEcsShadowHost = null;
    }
}
